using ReduxLib.Logging;
using UitkForKsp2.API;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kerbalkind
{
    public class CultureSelectController : MonoBehaviour
    {
        // PanelRenderer, not UIDocument - see MainGuiController for the full story.
        public PanelRenderer Renderer { get; set; }
        public VisualElement Root { get; set; }
        public VisualElement Body { get; set; }
        public Button CloseButton { get; set; }

        // Set at the top of BuildWindow, so OnEnable can tell whether registering the reload callback
        // already triggered a build. See OnEnable.
        private bool _windowBuilt;

        private readonly ReduxLib.Logging.ILogger _logger = ReduxLib.ReduxLib.GetLogger($"kerbalkind|{nameof(CultureSelectController)}");

        public void OnEnable()
        {
            Renderer = GetComponent<PanelRenderer>();

            // Re-wire if UI Toolkit rebuilds the panel: the culture buttons are added to Body, which
            // a rebuild replaces, so without this the window would come back empty.
            if (Renderer == null)
            {
                _logger.LogError("No PanelRenderer on the window GameObject - UitkForKsp2's Window.Create contract changed again; the culture select window cannot be built.");
                return;
            }

            // RegisterUIReloadCallback invokes the callback SYNCHRONOUSLY when the panel already has a
            // live visual tree, so the registration below is itself the first build - see
            // MainGuiController.OnEnable for the full story.
            _windowBuilt = false;

            Renderer.UnregisterUIReloadCallback(OnPanelUiReloaded);
            Renderer.RegisterUIReloadCallback(OnPanelUiReloaded);

            if (!_windowBuilt)
                BuildWindow();
        }

        private void OnPanelUiReloaded(PanelRenderer renderer, VisualElement rootElement)
        {
            _logger.LogDebug("Panel UI reloaded - re-resolving the window root and re-wiring the window.");
            BuildWindow();
        }

        public void OnDisable()
        {
            if (Renderer != null)
                Renderer.UnregisterUIReloadCallback(OnPanelUiReloaded);
        }

        private void BuildWindow()
        {
            _windowBuilt = true;

            // PanelRenderer.rootVisualElement is internal; GetPanelRoot() is UitkForKsp2's public
            // stand-in for it.
            Root = Renderer != null ? Renderer.GetPanelRoot() : null;
            if (Root == null)
            {
                _logger.LogError(
                    Renderer == null
                        ? "No PanelRenderer on the window GameObject - UitkForKsp2's Window.Create contract changed again; the culture select window cannot be built."
                        : "PanelRenderer.GetPanelRoot() returned null - the culture select UXML did not resolve; the window cannot be built.");
                return;
            }

            Body = Root.Q<VisualElement>("body");

            BuildCultureSelectButtons();

            CloseButton = Root.Q<Button>("close-button");
            CloseButton.RegisterCallback<ClickEvent>(OnCloseButton);
        }

        private void BuildCultureSelectButtons()
        {
            // Body is authored empty in the UXML, so everything in it is ours. Clearing keeps a build
            // that re-runs over an already-populated visual tree from stacking a second row of
            // culture buttons on top of the first.
            Body.Clear();

            foreach (var culture in CultureNationPresets.Instance.Cultures)
            {
                var cultureSelectControl = new CultureControl(culture.Name, culture.Name, culture.Picture);
                cultureSelectControl.CulturePictureButton.RegisterCallback<ClickEvent>(_ => OnCultureSelectionClicked(culture));
                cultureSelectControl.CultureNameLabel.RegisterCallback<MouseDownEvent>(_ => OnCultureSelectionClicked(culture));

                Body.Add(cultureSelectControl);
            }
        }

        private void OnCultureSelectionClicked(Culture selectedCulture)
        {
            _logger.LogDebug($"Culture selection clicked. Culture: {selectedCulture.Name}.");
            Manager.Instance.OnCultureSelected(selectedCulture);

            KscSceneController.Instance.ShowMainGui = true;
            KscSceneController.Instance.ShowCultureSelect = false;
        }

        private void OnCloseButton(ClickEvent evt)
        {
            KscSceneController.Instance.ShowCultureSelect = false;
        }
    }
}

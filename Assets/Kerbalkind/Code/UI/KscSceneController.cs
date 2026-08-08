using System;
using UitkForKsp2.API;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kerbalkind
{
    public class KscSceneController
    {
        // PanelRenderer, not UIDocument: as of KSP2 0.2.9.0 / Unity 6.5 / UitkForKsp2 26w32b,
        // Window.Create builds windows on Unity's PanelRenderer and never adds a UIDocument to the
        // window GameObject.
        public PanelRenderer MainGui { get; set; }
        public PanelRenderer CultureSelect { get; set; }

        private static KscSceneController _instance;
        public static KscSceneController Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new KscSceneController();

                return _instance;
            }
        }

        private bool _showMainGui;
        public bool ShowMainGui
        {
            get => _showMainGui;
            set
            {
                // Override of MainGui activation in case that campaigns hasn't been initialized yet => Culture must be selected first
                if (value && !Manager.Instance.LoadedCampaign.IsInitialized)
                {
                    ShowCultureSelect = true;
                    return;
                }

                _showMainGui = value;
                MainGui = RebuildUi(MainGui, value, Uxmls.Instance.MainGui, "MainGui", typeof(MainGuiController));
            }
        }

        private bool _showCultureSelect;
        public bool ShowCultureSelect
        {
            get => _showCultureSelect;
            set
            {
                _showCultureSelect = value;
                CultureSelect = RebuildUi(CultureSelect, value, Uxmls.Instance.CultureSelect, "CultureSelect", typeof(CultureSelectController));
            }
        }

        private PanelRenderer RebuildUi(PanelRenderer renderer, bool showWindow, VisualTreeAsset visualTree, string windowId, Type controllerType)
        {
            DestroyObject(renderer);
            if (showWindow)
                return BuildUi(visualTree, windowId, controllerType);
            else
                return null;
        }

        public void DestroyObject(PanelRenderer renderer)
        {
            if (renderer != null && renderer.gameObject != null)
                UnityEngine.Object.Destroy(renderer.gameObject);
        }

        private PanelRenderer BuildUi(VisualTreeAsset visualTree, string windowId, Type controllerType)
        {
            var options = WindowOptions.Default;
            options.WindowId = windowId;

            // Spell the type out rather than using `var`: Window.Create's return type changed
            // (UIDocument -> PanelRenderer) in UitkForKsp2 26w32b, and `var` would absorb the next
            // such change silently - the controllers would just start NREing on GetComponent.
            PanelRenderer renderer = Window.Create(options, visualTree);
            renderer.gameObject.AddComponent(controllerType);

            // GetWindowRoot() descends through the TemplateContainer wrappers to the element
            // UitkForKsp2 actually makes draggable - it replaces the old rootVisualElement[0], so it
            // must NOT be indexed again. CenterByDefault is UitkForKsp2's one-shot centering (it
            // unregisters its own GeometryChangedEvent handler, which the hand-rolled version this
            // replaces never managed to do because it passed a fresh lambda to UnregisterCallback).
            renderer.GetWindowRoot()?.CenterByDefault();

            return renderer;
        }
    }
}

using System.Linq;
using KSP.Game;
using ReduxLib.Logging;
using UitkForKsp2.API;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kerbalkind
{
    public class MainGuiController : MonoBehaviour
    {
        // The window GameObject carries a PanelRenderer, not a UIDocument, as of KSP2 0.2.9.0 /
        // Unity 6.5 / UitkForKsp2 26w32b. GetComponent<UIDocument>() still compiled after that
        // change but returned null, so this was a silent NRE rather than a build error.
        public PanelRenderer MainGui { get; set; }
        public VisualElement Root { get; set; }
        public VisualElement RightBody { get; set; }
        public Button Previous { get; set; }
        public Button Next { get; set; }
        public VisualElement PortraitContainer { get; set; }
        public VisualElement Portrait { get; set; }

        public VisualElement Flag { get; set; }
        public Label Fullname { get; set; }
        public Label Nation { get; set; }

        public Button Tab1_Button { get; set; }
        public Button Tab2_Button { get; set; }
        public Button Tab3_Button { get; set; }
        public VisualElement Tab1_Contents { get; set; }
        public VisualElement Tab2_Contents { get; set; }
        public VisualElement Tab3_Contents { get; set; }
        public Label Biography { get; set; }

        public Button CloseButton { get; set; }

        private int _selectedKerbalId = 0;
        private KerbalInfo _kerbal;
        private Human _human;

        private TextField _firstName;
        private TextField _lastName;
        private ListPresetControl _nationControl;
        private ListPresetControl _skinColorControl;
        private ListPresetControl _hairColorControl;
        private ListPresetControl _hairStyleControl;

        private ColorChangeControl _suitBaseColor;
        private ColorChangeControl _suitAccentColor;

        private float _timeOfLastUpdate;

        // False until OnEnable has resolved Root and finished wiring every element below it. Gates
        // Update(), which otherwise dereferences the cached elements every frame - against either
        // null (the root never resolved) or elements released by a panel rebuild.
        private bool _isWired;

        // Set at the top of BuildWindow, so OnEnable can tell whether registering the reload
        // callback already triggered a build. See OnEnable.
        private bool _windowBuilt;

        private readonly ReduxLib.Logging.ILogger _logger = ReduxLib.ReduxLib.GetLogger($"kerbalkind|{nameof(MainGuiController)}");

        public MainGuiController()
        { }

        public void OnEnable()
        {
            KerbalUtility.TakeKerbalPortraits(Utility.AllKerbals);

            MainGui = GetComponent<PanelRenderer>();

            // Re-wire whenever UI Toolkit rebuilds the panel's visual tree. PanelRenderer clears the
            // old tree with RecursiveReleaseResources and clones a fresh one, which leaves every
            // element cached below pointing at RELEASED elements - and touching a released element's
            // style doesn't fail as a clean NRE, it throws from inside UnmanagedDataStore, once per
            // frame from Update(). Unregistered in OnDisable so a re-enable doesn't stack callbacks.
            if (MainGui == null)
            {
                _logger.LogError("No PanelRenderer on the window GameObject - UitkForKsp2's Window.Create contract changed again; the window cannot be built.");
                return;
            }

            // RegisterUIReloadCallback invokes the callback SYNCHRONOUSLY when the panel already has
            // a live visual tree - which it does by the time Window.Create has returned - so the
            // registration below is itself the first build. Calling BuildWindow unconditionally
            // afterwards was building the window twice and appending a second set of controls.
            _windowBuilt = false;

            MainGui.UnregisterUIReloadCallback(OnPanelUiReloaded);
            MainGui.RegisterUIReloadCallback(OnPanelUiReloaded);

            if (!_windowBuilt)
                BuildWindow();
        }

        // Fired by PanelRenderer after it rebuilds the visual tree. The rebuilt root is a different
        // element, so re-resolve it and re-run the whole wiring - which is already re-runnable, since
        // OnEnable itself re-runs on every re-enable, and the fresh elements carry no callbacks from
        // the previous tree.
        private void OnPanelUiReloaded(PanelRenderer renderer, VisualElement rootElement)
        {
            _logger.LogDebug("Panel UI reloaded - re-resolving the window root and re-wiring the window.");
            BuildWindow();
        }

        public void OnDisable()
        {
            // Whatever the player was dragging or typing when they closed the window still has to
            // land, rather than waiting on a settle timer that may never get another frame here.
            DeferredKerbalUpdate.FlushNow();

            // The PanelRenderer outlives this component, so a reload callback left registered would
            // re-run the wiring against a disabled controller.
            if (MainGui != null)
                MainGui.UnregisterUIReloadCallback(OnPanelUiReloaded);

            _isWired = false;
        }

        private void BuildWindow()
        {
            _isWired = false;
            _windowBuilt = true;

            // PanelRenderer.rootVisualElement is internal; GetPanelRoot() is UitkForKsp2's public
            // stand-in for it and returns the same panel-level root the Q<> lookups below expect.
            Root = MainGui != null ? MainGui.GetPanelRoot() : null;
            if (Root == null)
            {
                // Bail out loudly rather than NREing partway through the wiring: every lookup below
                // dereferences Root, so a null here would produce a wall of unrelated errors.
                _logger.LogError(
                    MainGui == null
                        ? "No PanelRenderer on the window GameObject - UitkForKsp2's Window.Create contract changed again; the window cannot be built."
                        : "PanelRenderer.GetPanelRoot() returned null - the window UXML did not resolve; the window cannot be built.");
                return;
            }

            RightBody = Root.Q<VisualElement>("right-body");

            // Left column
            Previous = Root.Q<Button>("prev");
            Previous.RegisterCallback<PointerUpEvent>(OnPrevClicked);
            Next = Root.Q<Button>("next");
            Next.RegisterCallback<PointerUpEvent>(OnNextClicked);
            PortraitContainer = Root.Q<VisualElement>("portrait-container");
            Portrait = Root.Q<VisualElement>("portrait");
            Flag = Root.Q<VisualElement>("flag");
            Fullname = Root.Q<Label>("fullname");
            Nation = Root.Q<Label>("nation");

            // Tabs
            Tab1_Button = Root.Q<Button>("tab-1__button");
            Tab1_Button.RegisterCallback<PointerUpEvent>(OnTab1Clicked);
            Tab1_Button.AddToClassList("button-tab--clicked");
            Tab2_Button = Root.Q<Button>("tab-2__button");
            Tab2_Button.RegisterCallback<PointerUpEvent>(OnTab2Clicked);
            Tab2_Button.AddToClassList("button-tab--notclicked");
            Tab3_Button = Root.Q<Button>("tab-3__button");
            Tab3_Button.RegisterCallback<PointerUpEvent>(OnTab3Clicked);
            Tab3_Button.AddToClassList("button-tab--notclicked");

            CloseButton = Root.Q<Button>("close-button");
            CloseButton.RegisterCallback<ClickEvent>(OnCloseButton);

            InitializeTab1();
            InitializeTab2();
            InitializeTab3();

            LoadHuman();

            // Only now is it safe for Update() to touch the cached elements.
            _isWired = true;
        }

        public void InitializeTab1()
        {
            Tab1_Contents = Root.Q<VisualElement>("tab-1__contents");
            Tab1_Contents.style.display = DisplayStyle.Flex;

            Biography = Tab1_Contents.Q<Label>("biography");
        }

        public void InitializeTab2()
        {
            Tab2_Contents = Root.Q<VisualElement>("tab-2__contents");
            Tab2_Contents.style.display = DisplayStyle.None;

            // The controls below are appended, not authored in the UXML, so a build that re-runs over
            // a visual tree we already populated would stack a second set on top of the first. Drop
            // any earlier pass's controls first. Removing by type rather than clearing the container
            // preserves the authored children (cust__fullname and its two text fields), and querying
            // the live tree avoids touching elements a panel rebuild may have released.
            foreach (var stale in Tab2_Contents.Query<ListPresetControl>().ToList())
                stale.RemoveFromHierarchy();
            foreach (var stale in Tab2_Contents.Query<ColorChangeControl>().ToList())
                stale.RemoveFromHierarchy();

            _firstName = Tab2_Contents.Q<TextField>("cust__firstname");
            _firstName.RegisterValueChangedCallback(evt => { _human.Rename(evt.newValue, _lastName.value); LoadHuman(); });
            _lastName = Tab2_Contents.Q<TextField>("cust__surname");
            _lastName.RegisterValueChangedCallback(evt => { _human.Rename(_firstName.value, evt.newValue); LoadHuman(); });

            _nationControl = new ListPresetControl("nation__control", "Nation");
            _nationControl.PrevButton.clicked += () => { CultureNationPresets.Instance.PreviousNation(_human); LoadHuman(); };
            _nationControl.NextButton.clicked += () => { CultureNationPresets.Instance.NextNation(_human); LoadHuman(); };

            _skinColorControl = new ListPresetControl("skin-color__control", "Skin color");
            _skinColorControl.PrevButton.clicked += () => { HumanPresets.Instance.PreviousSkinColor(_human); LoadHuman(); };
            _skinColorControl.NextButton.clicked += () => { HumanPresets.Instance.NextSkinColor(_human); LoadHuman(); };

            _hairColorControl = new ListPresetControl("skin-color__control", "Hair color");
            _hairColorControl.PrevButton.clicked += () => { HumanPresets.Instance.PreviousHairColor(_human); LoadHuman(); };
            _hairColorControl.NextButton.clicked += () => { HumanPresets.Instance.NextHairColor(_human); LoadHuman(); };

            _hairStyleControl = new ListPresetControl("hair-style__control", "Hair style");
            _hairStyleControl.PrevButton.clicked += () => { HumanPresets.Instance.PreviousHairStyle(_human); LoadHuman(); };
            _hairStyleControl.NextButton.clicked += () => { HumanPresets.Instance.NextHairStyle(_human); LoadHuman(); };

            _suitBaseColor = new ColorChangeControl("Suit Color A");
            _suitBaseColor.RedSlider.RegisterValueChangedCallback(evt => OnSuitBaseColorChanged(new Color32((byte)evt.newValue, (byte)_suitBaseColor.GreenValue, (byte)_suitBaseColor.BlueValue, 255)));
            _suitBaseColor.GreenSlider.RegisterValueChangedCallback(evt => OnSuitBaseColorChanged(new Color32((byte)_suitBaseColor.RedValue, (byte)evt.newValue, (byte)_suitBaseColor.BlueValue, 255)));
            _suitBaseColor.BlueSlider.RegisterValueChangedCallback(evt => OnSuitBaseColorChanged(new Color32((byte)_suitBaseColor.RedValue, (byte)_suitBaseColor.GreenValue, (byte)evt.newValue, 255)));

            _suitAccentColor = new ColorChangeControl("Suit Color B");
            _suitAccentColor.RedSlider.RegisterValueChangedCallback(evt => OnSuitAccentColorChanged(new Color32((byte)evt.newValue, (byte)_suitAccentColor.GreenValue, (byte)_suitAccentColor.BlueValue, 255)));
            _suitAccentColor.GreenSlider.RegisterValueChangedCallback(evt => OnSuitAccentColorChanged(new Color32((byte)_suitAccentColor.RedValue, (byte)evt.newValue, (byte)_suitAccentColor.BlueValue, 255)));
            _suitAccentColor.BlueSlider.RegisterValueChangedCallback(evt => OnSuitAccentColorChanged(new Color32((byte)_suitAccentColor.RedValue, (byte)_suitAccentColor.GreenValue, (byte)evt.newValue, 255)));

            Tab2_Contents.Add(_nationControl);
            Tab2_Contents.Add(_skinColorControl);
            Tab2_Contents.Add(_hairColorControl);
            Tab2_Contents.Add(_hairStyleControl);
            Tab2_Contents.Add(_suitBaseColor);
            Tab2_Contents.Add(_suitAccentColor);
        }

        public void InitializeTab3()
        {
            Tab3_Contents = Root.Q<VisualElement>("tab-3__contents");
            Tab3_Contents.style.display = DisplayStyle.None;

            // Authored empty in the UXML, so everything in here is ours to replace - see InitializeTab2.
            Tab3_Contents.Clear();
            Tab3_Contents.Add(new Label { text = "<under construction>" });
        }

        private void OnTab1Clicked(PointerUpEvent evt)
        {
            Tab1_Contents.style.display = DisplayStyle.Flex;
            Tab2_Contents.style.display = DisplayStyle.None;
            Tab3_Contents.style.display = DisplayStyle.None;

            Tab1_Button.AddToClassList("button-tab--clicked");
            Tab1_Button.RemoveFromClassList("button-tab--notclicked");
            Tab2_Button.AddToClassList("button-tab--notclicked");
            Tab2_Button.RemoveFromClassList("button-tab--clicked");
            Tab3_Button.AddToClassList("button-tab--notclicked");
            Tab3_Button.RemoveFromClassList("button-tab--clicked");
        }

        private void OnTab2Clicked(PointerUpEvent evt)
        {
            Tab1_Contents.style.display = DisplayStyle.None;
            Tab2_Contents.style.display = DisplayStyle.Flex;
            Tab3_Contents.style.display = DisplayStyle.None;

            Tab1_Button.AddToClassList("button-tab--notclicked");
            Tab1_Button.RemoveFromClassList("button-tab--clicked");
            Tab2_Button.AddToClassList("button-tab--clicked");
            Tab2_Button.RemoveFromClassList("button-tab--notclicked");
            Tab3_Button.AddToClassList("button-tab--notclicked");
            Tab3_Button.RemoveFromClassList("button-tab--clicked");
        }

        private void OnTab3Clicked(PointerUpEvent evt)
        {
            Tab1_Contents.style.display = DisplayStyle.None;
            Tab2_Contents.style.display = DisplayStyle.None;
            Tab3_Contents.style.display = DisplayStyle.Flex;

            Tab1_Button.AddToClassList("button-tab--notclicked");
            Tab1_Button.RemoveFromClassList("button-tab--clicked");
            Tab2_Button.AddToClassList("button-tab--notclicked");
            Tab2_Button.RemoveFromClassList("button-tab--clicked");
            Tab3_Button.AddToClassList("button-tab--clicked");
            Tab3_Button.RemoveFromClassList("button-tab--notclicked");
        }

        private void LoadHuman()
        {
            _kerbal = Utility.AllKerbals?.ElementAtOrDefault(_selectedKerbalId);

            if (_kerbal == null) return;

            _human = Manager.Instance.LoadedCampaign?.Humans.Find(h => h.Id == _kerbal.Id);

            // A roster kerbal doesn't necessarily have a Human record: one recruited this session
            // only gets its attributes filled in the next time the game builds its 3D model (see
            // Patches), and a campaign saved against a different roster can have humans that no
            // longer match anyone. Every line below dereferences _human, so paging onto such a
            // kerbal used to throw an NRE out of the Next/Prev handler.
            if (_human == null)
            {
                _logger.LogWarning($"No Human record for roster kerbal {_kerbal.NameKey}; showing its stock name only.");

                Fullname.text = _kerbal.Attributes.GetFullName();
                Nation.text = string.Empty;
                Biography.text = string.Empty;
                return;
            }

            // Left column
            Fullname.text = _human.FirstName + " " + _human.Surname;
            Nation.text = _human.Nationality;
            Portrait.style.backgroundImage = _human.KerbalInfo.Portrait?.texture;

            if (_human.Nation != null && _human.Nation.Flag != null)
            {
                Flag.style.backgroundImage = _human.Nation.Flag;
            }

            // Tab1
            Biography.text = _human.Biography;

            // Tab2
            _firstName.SetValueWithoutNotify(_human.FirstName);
            _lastName.SetValueWithoutNotify(_human.Surname);
            _nationControl.UpdateDisplayValues(_human.Nationality);
            // Null until the record is initialized - a Human created from KerbalAddedToRoster carries
            // an id and nothing else until the kerbal's next 3D model build fills it in.
            _skinColorControl.UpdateDisplayValues(_human.SkinColor == null ? string.Empty : $"{_human.SkinColor.Type}\n{_human.SkinColor.Name}");
            _hairColorControl.UpdateDisplayValues(_human.HairColor == null ? string.Empty : $"{_human.HairColor.Type}\n{_human.HairColor.Name}");
            _hairStyleControl.UpdateDisplayValues($"{_human.HairStyle}");
            _suitBaseColor.UpdateDisplayValues(_human.TeamColor1);
            _suitAccentColor.UpdateDisplayValues(_human.TeamColor2);
        }

        private void OnPrevClicked(PointerUpEvent evt)
        {
            if (_selectedKerbalId > 0)
            {
                _selectedKerbalId--;
                LoadHuman();
            }
        }

        private void OnNextClicked(PointerUpEvent evt)
        {
            if (_selectedKerbalId < Utility.AllKerbals.Count - 1)
            {
                _selectedKerbalId++;
                LoadHuman();
            }
        }

        // Deliberately not LoadHuman() - these fire on every tick of a slider drag, and LoadHuman
        // re-reads the roster and pushes stored values back into every control, including
        // SetValueWithoutNotify on the very slider being dragged. Only the colour swatch has to
        // follow the drag; the sliders already hold the value the player is dragging, and the
        // portrait catches up once the change settles (see DeferredKerbalUpdate).
        private void OnSuitBaseColorChanged(Color32 newColor)
        {
            _human.ChangeSuitBaseColor(newColor);
            _suitBaseColor.ColorValue = newColor;
        }

        private void OnSuitAccentColorChanged(Color32 newColor)
        {
            _human.ChangeSuitAccentColor(newColor);
            _suitAccentColor.ColorValue = newColor;
        }

        public void Update()
        {
            // Everything below dereferences the cached UXML elements, so it must not run against a
            // window that failed to build or is between a panel rebuild and its re-wire.
            if (!_isWired)
                return;

            if (KscSceneController.Instance.ShowMainGui)
            {
                // update portrait every second. Portrait generation is async
                if (Time.time - _timeOfLastUpdate >= 1.0f)
                {
                    try
                    {
                        Portrait.style.backgroundImage = _human.KerbalInfo.Portrait?.texture;
                    }
                    catch
                    {
                        // Sometimes game doesn't generate the portrait and leaves it as null
                    }

                    _timeOfLastUpdate = Time.time;
                }
            }
        }

        private void OnCloseButton(ClickEvent evt)
        {
            KscSceneController.Instance.ShowMainGui = false;
        }
    }
}

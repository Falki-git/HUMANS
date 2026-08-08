using KSP.Game;
using ReduxLib.Logging;
using UnityEngine.UIElements;

namespace Kerbalkind
{
    /// <summary>
    /// Loads the mod's UXML window templates and caches them.
    ///
    /// PORT NOTE: legacy H.U.M.A.N.S. loaded these via SpaceWarp 1.x's AssetManager keyed by
    /// "{GUID}/humans/humans.uxml". Under Redux/SW2 UXML must be a Unity Addressable asset. The
    /// .uxml/.uss files therefore have to be imported into Assets/Kerbalkind/ and added to the
    /// mod's addressable group in the editor, then loaded here by their addressable address. The
    /// address constants below MUST match whatever addresses are assigned in the editor.
    ///
    /// Loading is asynchronous (kicked off at init) so the templates are cached well before the
    /// KSC scene is reached and the user opens a window.
    /// </summary>
    public class Uxmls
    {
        // Addressable addresses — must match the addresses assigned to the imported UXML assets.
        public const string MAIN_GUI_ADDRESS = "Assets/Kerbalkind/UI/kerbalkind.uxml";
        public const string CULTURE_SELECT_ADDRESS = "Assets/Kerbalkind/UI/culture_select.uxml";

        public VisualTreeAsset MainGui;
        public VisualTreeAsset CultureSelect;

        private static Uxmls _instance;
        private static readonly ReduxLib.Logging.ILogger _logger = ReduxLib.ReduxLib.GetLogger($"Kerbalkind|{nameof(Uxmls)}");

        public static Uxmls Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new Uxmls();

                return _instance;
            }
        }

        public Uxmls()
        {
            Initialize();
        }

        public void Initialize()
        {
            LoadAsset(MAIN_GUI_ADDRESS, asset => MainGui = asset);
            LoadAsset(CULTURE_SELECT_ADDRESS, asset => CultureSelect = asset);
        }

        private void LoadAsset(string address, System.Action<VisualTreeAsset> onLoaded)
        {
            GameManager.Instance.Assets.Load<VisualTreeAsset>(address, asset =>
            {
                if (asset == null)
                    _logger.LogError($"Loaded a null VisualTreeAsset for address \"{address}\".");
                else
                    _logger.LogInfo($"Loaded VisualTreeAsset \"{address}\".");

                onLoaded(asset);
            });
        }
    }
}

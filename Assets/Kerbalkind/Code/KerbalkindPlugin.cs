using SpaceWarp2.API.Mods;
using SpaceWarp2.UI.API.Appbar;
using UnityEngine;

namespace Kerbalkind
{
    /// <summary>
    /// Entry point for Kerbalkind (Redux port of H.U.M.A.N.S.). Extends MonoBehaviourMod so we keep
    /// a Unity Update loop for hotkeys and per-frame work, like the legacy SpaceWarp 1.x plugin.
    /// </summary>
    public class KerbalkindPlugin : MonoBehaviourMod
    {
        private const string ToolbarKscButtonID = "BTN-KerbalkindKSC";

        public static KerbalkindPlugin Instance { get; private set; }

        public override void OnInitialized()
        {
            Instance = this;

            CreateHarmonyAndPatchAll();

            var icon = ModAssets.LoadTexture("images/icon.png");
            Appbar.RegisterKSCAppButton(
                "Kerbalkind",
                ToolbarKscButtonID,
                icon,
                () => KscSceneController.Instance.ShowMainGui = !KscSceneController.Instance.ShowMainGui
            );

            Manager.Instance.Initialize();

            // Kick off async UXML loading now so the window templates are cached well before the
            // user can open a window in the KSC scene.
            _ = Uxmls.Instance;
        }

        private void Update()
        {
            // Ctrl+H toggles the main Kerbalkind window
            if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.H))
            {
                KscSceneController.Instance.ShowMainGui = !KscSceneController.Instance.ShowMainGui;
            }

            Manager.Instance.Update();

            // Drives the portrait/save coalescing the colour sliders rely on.
            DeferredKerbalUpdate.Tick();
        }
    }
}

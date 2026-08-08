using KSP.Game;
using UnityEngine;

namespace Kerbalkind
{
    /// <summary>
    /// Coalesces the two expensive side effects of an attribute change - retaking the kerbal's
    /// portrait and writing Campaigns.json - so that dragging an RGB slider doesn't trigger one of
    /// each on every tick.
    /// </summary>
    /// <remarks>
    /// Both are far heavier than they look. A portrait retake makes the photo booth rebuild the
    /// kerbal's <c>Kerbal3DModel</c>, which runs the mod's own Harmony prefix (re-applying ~26
    /// attributes and swapping the agency colors) and then renders; the save serializes every
    /// campaign and synchronously writes ~30 KB to disk. A single drag across one slider fired
    /// roughly a hundred of each.
    /// <para>
    /// The portrait is throttled rather than debounced so a slow, continuous drag still shows the
    /// suit recoloring instead of freezing until the player lets go. The save is debounced outright -
    /// only the value the player settles on is worth persisting.
    /// </para>
    /// <para>Ticked from <see cref="KerbalkindPlugin.Update"/>.</para>
    /// </remarks>
    internal static class DeferredKerbalUpdate
    {
        /// While changes keep arriving, retake the portrait at most this often.
        private const float PortraitThrottleSeconds = 0.25f;

        /// Once changes stop for this long, retake the portrait once more and write the save.
        private const float SettleSeconds = 0.35f;

        private static KerbalInfo _kerbal;
        private static bool _pending;
        private static float _lastRequestTime;
        private static float _lastPortraitTime;

        /// <summary>
        /// Records that <paramref name="kerbal"/>'s appearance changed. Cheap enough to call on every
        /// tick of a slider drag.
        /// </summary>
        public static void Request(KerbalInfo kerbal)
        {
            // Switching to a different kerbal mid-flight would otherwise drop the previous one's
            // pending portrait and leave it showing a stale suit.
            if (_pending && _kerbal != null && !ReferenceEquals(_kerbal, kerbal))
                Commit(save: true);

            _kerbal = kerbal;
            _pending = true;
            _lastRequestTime = Time.unscaledTime;
        }

        /// <summary>
        /// Records a change that only needs persisting, with no portrait to refresh. Renaming runs on
        /// every keystroke, and each one used to rewrite the whole save.
        /// </summary>
        public static void RequestSave() => Request(null);

        /// <summary>Drives the throttle/debounce. Safe to call every frame; no-ops when idle.</summary>
        public static void Tick()
        {
            if (!_pending)
                return;

            var now = Time.unscaledTime;

            if (now - _lastRequestTime >= SettleSeconds)
                Commit(save: true);
            else if (now - _lastPortraitTime >= PortraitThrottleSeconds)
                Commit(save: false);
        }

        /// <summary>
        /// Commits any pending change immediately. Call when the edit surface goes away (the window
        /// closing, say) rather than trusting the settle timer to have fired first.
        /// </summary>
        public static void FlushNow()
        {
            if (_pending)
                Commit(save: true);
        }

        private static void Commit(bool save)
        {
            _lastPortraitTime = Time.unscaledTime;

            // Roster is null once the session is torn down. The portrait is only a refresh of what's
            // already stored on the Human, so dropping it is harmless - but the save is not.
            if (_kerbal != null && Utility.Roster != null)
                KerbalUtility.TakeKerbalPortrait(_kerbal);

            if (!save)
                return;

            _pending = false;
            _kerbal = null;
            Utility.SaveCampaigns();
        }
    }
}

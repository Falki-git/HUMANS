using System;
using System.Collections.Generic;
using HarmonyLib;
using KSP.Game;
using KSP.Modding.Variety;
using ReduxLib.Logging;
using UnityEngine;

namespace Kerbalkind
{
    // The class-level [HarmonyPatch] is load-bearing, not decoration. SpaceWarp2's
    // CreateHarmonyAndPatchAll() calls Harmony.PatchAll(assembly), which builds one
    // PatchClassProcessor per type - and that processor's constructor returns early unless the
    // TYPE ITSELF carries a HarmonyPatch attribute, so the method-level attributes below are never
    // even looked at. Nothing is logged when a class is skipped this way. The legacy plugin got
    // away without it by calling Harmony.CreateAndPatchAll(typeof(Patches)), an overload the
    // Harmony the game now ships doesn't have.
    [HarmonyPatch]
    public class Patches
    {
        private static readonly ReduxLib.Logging.ILogger _logger = ReduxLib.ReduxLib.GetLogger($"kerbalkind|{nameof(Patches)}");

        // The player's real agency colors, parked here across the prefix/finalizer pair below.
        private static Color _previousAgencyColorBase;
        private static Color _previousAgencyColorAccent;
        private static bool _colorSwapApplied;

        [HarmonyPatch(typeof(Kerbal3DModel), "BuildCharacterFromLoadedAttributes"), HarmonyPrefix]
        [HarmonyPatch(new Type[] { typeof(Dictionary<string, KerbalVarietyAttributeRule>), typeof(Dictionary<string, VarietyPreloadInfo>) })]
        private static bool LoadAttributesBeforeKerbal3DModelIsCreated(
            Dictionary<string, KerbalVarietyAttributeRule> attributeRules,
            Dictionary<string, VarietyPreloadInfo> preloadedAttributes, Kerbal3DModel __instance)
        {
            // Debug, not Info: this runs on every model build, which includes every portrait - and a
            // portrait is retaken on each tick of an RGB slider drag.
            string name = preloadedAttributes["NAME"].value.ToString();
            _logger.LogDebug($"LoadAttributesBeforeKerbal3DModelIsCreated triggered. Kerbal name is: {name}");

            // Reset each call; only set true below if this invocation actually swaps agency colors,
            // so the finalizer never restores colors from a stale previous invocation.
            _colorSwapApplied = false;

            // Campaign must be initialized (culture selected, kerbal humanized) in order to apply new attributes
            if (Manager.Instance.LoadedCampaign?.IsInitialized ?? false)
            {
                var kerbalId = __instance.ThisKerbalInfo?.Id;

                if (kerbalId == null)
                {
                    _logger.LogError("Error fetching kerbalId.");
                }

                var human = Manager.Instance.LoadedCampaign.Humans.Find(h => h.Id == kerbalId);

                if (human != null)
                {
                    _logger.LogDebug("Found human!");

                    // Newly created kerbals won't have their attributes created on "KerbalAddedToRoster" event
                    // but they will have them at this point, so we initialize them here
                    if (!human.HasCustomAttributesApplied)
                    {
                        _logger.LogDebug("Human doesn't have custom attributes applied yet. Initializing and applying attributes.");
                        human.InitializeUniversalAttributes();

                        if (Manager.Instance.LoadedCampaign.Culture.Name == CultureNationPresets.KERBALCULTURE)
                        {
                            // Kerbal culture picked. Just initialize kerbals attributes; don't convert them to humans
                            human.InitializeKerbalAttributes();
                        }
                        else
                        {
                            // Human culture picked. Initialize as humans - skin color, nationality, first and last names, etc.
                            human.InitializeHumanAttributes();
                        }

                        human.ApplyAllAtributes();

                        // on kerbaladdedtoroster kerbalphotobooth gets stuck with an old model, so we need to clear it
                        ClearPortraitRendererModels();

                        KerbalUtility.TakeKerbalPortrait(human.KerbalInfo);
                        Utility.SaveCampaigns();
                    }
                    else
                    {
                        human.ApplyAllAttributes(__instance.ThisKerbalInfo);
                    }

                    // Custom suit colors have to be laundered through the agency, because the stock
                    // method overwrites preloadedAttributes["TEAMCOLOR1"/"TEAMCOLOR2"] from
                    // AgencyUtils.GetBestInitialStartingColors right after this prefix returns -
                    // whatever ApplyAllAttributes wrote onto the KerbalInfo is ignored for the model:
                    // 1. Save the player's real agency colors (prefix)
                    // 2. Point the agency at the TeamColors this Human should wear (prefix)
                    // 3. Let the stock method read them back out and build the model (stock method)
                    // 4. Restore the player's real agency colors (finalizer)
                    //
                    // AgencyUtils.GetBestInitialStartingColors reads agency index 0 first, but then
                    // unconditionally overrides that with the LOCAL PLAYER'S OWN agency (looked up by
                    // AgencyId, not index). Whenever the player's agency isn't index 0 (more than one
                    // agency registered), swapping index 0 has no effect on the color the stock method
                    // actually uses. Target the player's own agency the same way the stock method does.
                    //
                    // Mind the crossover: the stock method fills TEAMCOLOR1 from the agency's ACCENT
                    // and TEAMCOLOR2 from its BASE. The assignments below are deliberately reversed so
                    // the model ends up with the same TEAMCOLOR1/TEAMCOLOR2 the Human stores - without
                    // it the two suit colors come out swapped relative to what the UI shows.
                    if (Utility.AgencyManager.TryGetMyAgencyEntry(out var agencyEntry))
                    {
                        _previousAgencyColorBase = agencyEntry.ColorBase;
                        _previousAgencyColorAccent = agencyEntry.ColorAccent;

                        agencyEntry.SetColorBase(human.TeamColor2);
                        agencyEntry.SetColorAccent(human.TeamColor1);
                        _colorSwapApplied = true;

                        _logger.LogDebug("Kerbal humanized.");
                    }
                    else
                    {
                        _colorSwapApplied = false;
                        _logger.LogError("Could not find the local player's agency entry; suit colors will not be applied.");
                    }
                }
                else
                {
                    _logger.LogDebug("Did NOT find human!");
                }
            }

            return true;
        }

        /// <summary>
        /// Puts the player's own agency colors back after the prefix borrowed them for this kerbal.
        /// A finalizer rather than a postfix: the agency entry is persistent campaign state that
        /// gets written to the save, so if the stock method throws part-way through building the
        /// model the player must not be left permanently wearing this kerbal's suit colors.
        /// Returning void leaves any in-flight exception untouched for Harmony to rethrow.
        /// </summary>
        [HarmonyPatch(typeof(Kerbal3DModel), "BuildCharacterFromLoadedAttributes"), HarmonyFinalizer]
        [HarmonyPatch(new Type[] { typeof(Dictionary<string, KerbalVarietyAttributeRule>), typeof(Dictionary<string, VarietyPreloadInfo>) })]
        private static void RestoreAgencyColors()
        {
            if (!_colorSwapApplied)
                return;

            _colorSwapApplied = false;

            if (Utility.AgencyManager.TryGetMyAgencyEntry(out var agencyEntry))
            {
                agencyEntry.SetColorBase(_previousAgencyColorBase);
                agencyEntry.SetColorAccent(_previousAgencyColorAccent);
            }
        }

        /// <summary>
        /// Clears the photo booth's in-use / waiting model caches so a stale model isn't reused
        /// for a freshly re-attributed kerbal. Both dictionaries are private on KerbalPhotoBooth.
        /// </summary>
        private static void ClearPortraitRendererModels()
        {
            var portraitRenderer = Utility.PortraitRenderer;
            if (portraitRenderer == null)
                return;

            ReflectionUtil.GetPrivateField<Dictionary<KerbalInfo, Kerbal3DModel>>(portraitRenderer, "_modelsInUse")?.Clear();
            ReflectionUtil.GetPrivateField<Dictionary<string, KerbalInfo>>(portraitRenderer, "_waitingForModel")?.Clear();
        }
    }
}

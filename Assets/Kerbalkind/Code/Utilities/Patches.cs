using System;
using System.Collections.Generic;
using HarmonyLib;
using KSP.Game;
using KSP.Modding.Variety;
using ReduxLib.Logging;
using UnityEngine;

namespace Kerbalkind
{
    public class Patches
    {
        private static readonly ReduxLib.Logging.ILogger _logger = ReduxLib.ReduxLib.GetLogger($"kerbalkind|{nameof(Patches)}");
        private static Color _previousTeamColor1;
        private static Color _previousTeamColor2;
        private static bool _colorSwapApplied;

        [HarmonyPatch(typeof(Kerbal3DModel), "BuildCharacterFromLoadedAttributes"), HarmonyPrefix]
        [HarmonyPatch(new Type[] { typeof(Dictionary<string, KerbalVarietyAttributeRule>), typeof(Dictionary<string, VarietyPreloadInfo>) })]
        private static bool LoadAttributesBeforeKerbal3DModelIsCreated(
            Dictionary<string, KerbalVarietyAttributeRule> attributeRules,
            Dictionary<string, VarietyPreloadInfo> preloadedAttributes, Kerbal3DModel __instance)
        {
            string name = preloadedAttributes["NAME"].value.ToString();
            _logger.LogInfo($"LoadAttributesBeforeKerbal3DModelIsCreated triggered. Kerbal name is: {name}");

            // Reset each call; only set true below if this invocation actually swaps agency colors,
            // so the postfix never restores colors from a stale previous invocation.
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

                    // Process to have custom kerbal suit colors:
                    // 1. Save current agency colors (prefix)
                    // 2. Change agency colors to TeamColors this Human will use (prefix)
                    // 3. Let the original "GetBestInitialStartingColors" method grab the new colors and assign them to the kerbal (stock method)
                    // 4. Restore previous agency colors (postfix)
                    //
                    // AgencyUtils.GetBestInitialStartingColors reads agency index 0 first, but then
                    // unconditionally overrides that with the LOCAL PLAYER'S OWN agency (looked up by
                    // AgencyId, not index). Whenever the player's agency isn't index 0 (more than one
                    // agency registered), swapping index 0 has no effect on the color the stock method
                    // actually uses. Target the player's own agency the same way the stock method does.
                    if (Utility.AgencyManager.TryGetMyAgencyEntry(out var agencyEntry))
                    {
                        _previousTeamColor1 = agencyEntry.ColorBase;
                        _previousTeamColor2 = agencyEntry.ColorAccent;

                        agencyEntry.SetColorBase(human.TeamColor1);
                        agencyEntry.SetColorAccent(human.TeamColor2);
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

        [HarmonyPatch(typeof(Kerbal3DModel), "BuildCharacterFromLoadedAttributes"), HarmonyPostfix]
        [HarmonyPatch(new Type[] { typeof(Dictionary<string, KerbalVarietyAttributeRule>), typeof(Dictionary<string, VarietyPreloadInfo>) })]
        private static void RestoreAgencyColors(
            Dictionary<string, KerbalVarietyAttributeRule> attributeRules,
            Dictionary<string, VarietyPreloadInfo> preloadedAttributes, Kerbal3DModel __instance)
        {
            _logger.LogDebug("RestoreAgencyColors triggered.");

            if (!_colorSwapApplied)
                return;

            if (Utility.AgencyManager.TryGetMyAgencyEntry(out var agencyEntry))
            {
                agencyEntry.SetColorBase(_previousTeamColor1);
                agencyEntry.SetColorAccent(_previousTeamColor2);
            }

            _colorSwapApplied = false;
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

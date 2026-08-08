using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using KSP.Game;
using KSP.Sim.impl;
using Newtonsoft.Json;
using ReduxLib.Logging;

namespace Kerbalkind
{
    public static class Utility
    {
        public static string CampaignsPath
        {
            get
            {
                string path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "data");
                if (!Directory.Exists(path))
                    Directory.CreateDirectory(path);

                return Path.Combine(path, "Campaigns.json");
            }
        }

        private static readonly ReduxLib.Logging.ILogger _logger = ReduxLib.ReduxLib.GetLogger($"kerbalkind|{nameof(Utility)}");

        public static KerbalRosterManager Roster => GameManager.Instance?.Game?.SessionManager?.KerbalRosterManager;
        public static List<KerbalInfo> AllKerbals => Roster.GetAllKerbals();
        public static List<KerbalInfo> KerbalsInVessel(IGGuid guid) => Roster.GetAllKerbalsInVessel(guid);
        public static KerbalVarietySystem VarietySystem => Roster.VarietySystem;

        // Private on KerbalRosterManager; reached via reflection (publicizer not used, see CLAUDE.md).
        public static KerbalPhotoBooth PortraitRenderer =>
            ReflectionUtil.GetPrivateField<KerbalPhotoBooth>(Roster, "_portraitRenderer");

        public static string SessionGuidString => GameManager.Instance?.Game?.SessionGuidString;
        public static SessionManager SessionManager => GameManager.Instance?.Game?.SessionManager;
        public static AgencyManager AgencyManager => GameManager.Instance?.Game?.AgencyManager;

        public static void SaveCampaigns()
        {
            try
            {
                File.WriteAllText(CampaignsPath, JsonConvert.SerializeObject(Manager.Instance.Campaigns));
                _logger.LogDebug("Campaigns saved.");
            }
            catch (Exception ex)
            {
                _logger.LogError("Error trying to save campaigns.\n" + ex);
            }
        }

        public static List<CampaignParameters> LoadCampaigns()
        {
            try
            {
                var json = File.ReadAllText(CampaignsPath);
                var toReturn = JsonConvert.DeserializeObject<List<CampaignParameters>>(json);
                _logger.LogInfo($"Loaded Campaigns from path {CampaignsPath}. Number of campaigns: {toReturn.Count}");
                return toReturn;
            }
            catch (FileNotFoundException)
            {
                _logger.LogWarning($"Campaigns file not found on location {CampaignsPath}. This is normal if this mod was just installed.");
                return new List<CampaignParameters>();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error loading Campaigns from {CampaignsPath}.\n" + ex);
                return new List<CampaignParameters>();
            }
        }

        public static T LoadPresets<T>(string path)
        {
            string typeName = TypeName<T>();
            try
            {
                var toReturn = JsonConvert.DeserializeObject<T>(File.ReadAllText(path));
                _logger.LogInfo($"Loaded presets {typeName} from path {path}.");
                return toReturn;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error loading {typeName} presets from {path}.\n" + ex);
                return default;
            }
        }

        public static void SavePresets<T>(T toSave, string path)
        {
            try
            {
                File.WriteAllText(path, JsonConvert.SerializeObject(toSave));
                _logger.LogInfo($"Saved presets {TypeName<T>()} to path {path}.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex);
            }
        }

        private static string TypeName<T>() =>
            typeof(T).IsGenericType
                ? $"{typeof(T).Name}<{string.Join(", ", Array.ConvertAll(typeof(T).GetGenericArguments(), t => t.Name))}>"
                : typeof(T).Name;

        // Window centering used to live here as a hand-rolled GeometryChangedEvent handler. It now
        // uses UitkForKsp2's VisualElement.CenterByDefault() extension (see KscSceneController):
        // same behaviour, but it unregisters itself correctly and doesn't go through the obsolete
        // VisualElement.transform.position.
    }
}

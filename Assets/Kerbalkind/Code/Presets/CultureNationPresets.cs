using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using KSP.Game;
using ReduxLib.Logging;
using UnityEngine;

namespace Kerbalkind
{
    public class CultureNationPresets
    {
        public const string KERBALNATION = "Kerbal";
        public const string KERBALCULTURE = "Kerbalkind";

        public List<Culture> Cultures = new();
        public List<Nation> Nations = new();

        private readonly string _culturesPath = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "data", "culture_presets.json");
        private readonly string _nationsPath = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "data", "nation_presets.json");
        private static CultureNationPresets _instance;
        private readonly ReduxLib.Logging.ILogger _logger = ReduxLib.ReduxLib.GetLogger($"kerbalkind|{nameof(CultureNationPresets)}");

        private CultureNationPresets() { }
        public static CultureNationPresets Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new CultureNationPresets();

                return _instance;
            }
        }

        public void Initialize()
        {
            Cultures = Utility.LoadPresets<List<Culture>>(_culturesPath);
            _logger.LogInfo($"Number of Culture presets: {Cultures.Count}");
            Nations = Utility.LoadPresets<List<Nation>>(_nationsPath);
            _logger.LogInfo($"Number of Nation presets: {Nations.Count}");

            foreach (var nation in Nations)
            {
                var flagPath = $"images/{nation.FlagPath}";
                nation.Flag = ModAssets.LoadTexture(flagPath);
                if (nation.Flag != null)
                    _logger.LogInfo($"Successfully loaded {nation.Name}'s flag.");
            }
            _logger.LogInfo($"Number of Nations with flags: {Nations.Count(n => n.Flag != null)}");

            foreach (var culture in Cultures)
            {
                var picturePath = $"images/{culture.PicturePath}";
                culture.Picture = ModAssets.LoadTexture(picturePath);
                if (culture.Picture != null)
                    _logger.LogInfo($"Successfully loaded {culture.Name} picture.");
            }

            InitializeKerbalCulture();
        }

        private void InitializeKerbalCulture()
        {
            var kerbalNation = new Nation
            {
                Name = KERBALNATION,
            };

            Nations.Add(kerbalNation);

            var nationalityWeights = new Dictionary<string, int>
            {
                { KERBALNATION, 100 }
            };

            var skinColorWeights = new Dictionary<string, int>
            {
                { KERBALNATION, 100 }
            };

            var kerbalCulture = new Culture
            {
                Name = KERBALCULTURE,
                NationalityWeights = nationalityWeights,
                SkinColorTypeWeights = skinColorWeights
            };

            kerbalCulture.Picture = ModAssets.LoadTexture($"images/culture_pictures/{KERBALCULTURE}.png");

            // First in the list, so Kerbalkind leads the culture picker - the picker just enumerates
            // Cultures in order. Every other lookup is by name, so the index is safe to change.
            Cultures.Insert(0, kerbalCulture);
        }

        public void LoadDefaultKerbalFlag()
        {
            GameManager.Instance.Assets.LoadByLabel<Sprite>("flag_AGY_Default", sprite =>
            {
                var kerbalNation = Nations.Find(n => n.Name == KERBALNATION);
                kerbalNation.Flag = sprite?.texture ?? new Texture2D(1, 1);
            });
        }

        public void PreviousNation(Human human)
        {
            var index = Nations.FindIndex(n => n.Name == human.Nationality);

            if (index == -1)
            {
                _logger.LogError($"Error retrieving Nation property {human.Nationality} for kerbal ID {human.Id}.");
                return;
            }

            if (index > 0)
            {
                human.Nationality = Nations[--index].Name;
                Utility.SaveCampaigns();
            }
        }

        public void NextNation(Human human)
        {
            var index = Nations.FindIndex(n => n.Name == human.Nationality);

            if (index == -1)
            {
                _logger.LogError($"Error retrieving Nation property {human.Nationality} for kerbal ID {human.Id}.");
                return;
            }

            if (index < Nations.Count - 1)
            {
                human.Nationality = Nations[++index].Name;
                Utility.SaveCampaigns();
            }
        }
    }
}

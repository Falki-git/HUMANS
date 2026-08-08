using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ReduxLib.Logging;
using Random = UnityEngine.Random;

namespace Kerbalkind
{
    public class HumanPresets
    {
        private HumanPresets() { }
        private static HumanPresets _instance;
        public static HumanPresets Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new HumanPresets();

                return _instance;
            }
        }

        public List<SkinColor> SkinColors;
        public List<string> HairStyles;
        public List<string> Helmets;
        public List<HairColor> HairColors;
        public List<string> Eyes;
        public List<string> FacialHairs;
        public List<string> FaceDecorations;
        public List<int> VoiceSelection;
        public List<string> Bodies;
        public List<Head> Heads;
        public List<string> FacePaints;

        private static readonly ReduxLib.Logging.ILogger _logger = ReduxLib.ReduxLib.GetLogger($"kerbalkind|{nameof(HumanPresets)}");
        private readonly string _baseDataPath = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "data");
        private string _skinColorsPath => Path.Combine(_baseDataPath, "skin_color_presets.json");
        private string _hairStylesPath => Path.Combine(_baseDataPath, "hair_style_presets.json");
        private string _helmetsPath => Path.Combine(_baseDataPath, "helmet_presets.json");
        private string _eyesPath => Path.Combine(_baseDataPath, "eyes_presets.json");
        private string _hairColorsPath => Path.Combine(_baseDataPath, "hair_color_presets.json");
        private string _faceDecorationsPath => Path.Combine(_baseDataPath, "face_decoration_presets.json");
        private string _facialHairPath => Path.Combine(_baseDataPath, "facial_hair_presets.json");
        private string _bodiesPath => Path.Combine(_baseDataPath, "body_presets.json");
        private string _headsPath => Path.Combine(_baseDataPath, "head_presets.json");
        private string _facePaintsPath => Path.Combine(_baseDataPath, "face_paint_presets.json");

        public void Initialize()
        {
            SkinColors = Utility.LoadPresets<List<SkinColor>>(_skinColorsPath);
            HairStyles = Utility.LoadPresets<List<string>>(_hairStylesPath);
            Helmets = Utility.LoadPresets<List<string>>(_helmetsPath);
            HairColors = Utility.LoadPresets<List<HairColor>>(_hairColorsPath);
            Eyes = Utility.LoadPresets<List<string>>(_eyesPath);
            FacialHairs = Utility.LoadPresets<List<string>>(_facialHairPath);
            FaceDecorations = Utility.LoadPresets<List<string>>(_faceDecorationsPath);
            VoiceSelection = new() { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
            Bodies = Utility.LoadPresets<List<string>>(_bodiesPath);
            Heads = Utility.LoadPresets<List<Head>>(_headsPath);
            FacePaints = Utility.LoadPresets<List<string>>(_facePaintsPath);
        }

        public SkinColor GetRandomSkinColor(string skinType)
        {
            var skinsWithSkinType = SkinColors.FindAll(s => s.Type == skinType);

            if (skinsWithSkinType.Count == 0)
            {
                _logger.LogError($"Error retrieving skins for skin type '{skinType}'");
                return null;
            }

            return skinsWithSkinType[Random.Range(0, skinsWithSkinType.Count())];
        }

        public HairColor GetRandomHairColor()
        {
            int totalWeight = 0;
            foreach (var weight in HairColors.Select(hc => hc.Weight).ToList())
                totalWeight += weight;

            int randomValue = Random.Range(0, totalWeight + 1);

            foreach (var hc in HairColors)
            {
                randomValue -= hc.Weight;
                if (randomValue < 0)
                {
                    return hc;
                }
            }

            _logger.LogError("Error generating random hair color. Weights are not properly defined.");
            return null;
        }

        public void PreviousSkinColor(Human human) => StepSkinColor(human, -1);
        public void NextSkinColor(Human human) => StepSkinColor(human, +1);
        public void PreviousHairColor(Human human) => StepHairColor(human, -1);
        public void NextHairColor(Human human) => StepHairColor(human, +1);
        public void PreviousHairStyle(Human human) => StepHairStyle(human, -1);
        public void NextHairStyle(Human human) => StepHairStyle(human, +1);

        private void StepSkinColor(Human human, int step)
        {
            if (!TryStep(SkinColors, human.SkinColor, step, nameof(SkinColor), human, out var next))
                return;

            human.SkinColor = next;
            new SkinColorAttribute().ApplyAttribute(human.KerbalInfo, human.SkinColor.Color);
            AfterPresetChanged(human);
        }

        private void StepHairColor(Human human, int step)
        {
            if (!TryStep(HairColors, human.HairColor, step, nameof(HairColor), human, out var next))
                return;

            human.HairColor = next;
            new HairColorAttribute().ApplyAttribute(human.KerbalInfo, human.HairColor.Color);
            AfterPresetChanged(human);
        }

        private void StepHairStyle(Human human, int step)
        {
            if (!TryStep(HairStyles, human.HairStyle, step, "HairStyle", human, out var next))
                return;

            human.HairStyle = next;
            new HairStyleAttribute().ApplyAttribute(human.KerbalInfo, human.HairStyle);
            AfterPresetChanged(human);
        }

        /// <summary>
        /// Resolves the preset one <paramref name="step"/> away from the human's current one, or
        /// false when there's nothing to move to.
        /// </summary>
        /// <remarks>
        /// Uses <see cref="List{T}.IndexOf"/> rather than a <c>FindIndex(c =&gt; c == current)</c>
        /// predicate: a Human restored from Campaigns.json holds a deserialized copy of the preset,
        /// so reference equality missed every time and the buttons went dead after a reload. IndexOf
        /// goes through EqualityComparer&lt;T&gt;.Default, which picks up the value equality defined
        /// on SkinColor/HairColor.
        /// </remarks>
        private bool TryStep<T>(List<T> presets, T current, int step, string presetName, Human human, out T next)
        {
            next = default;

            if (presets == null || presets.Count == 0)
            {
                _logger.LogError($"No {presetName} presets are loaded; cannot change the {presetName} of kerbal ID {human.Id}.");
                return false;
            }

            var index = presets.IndexOf(current);

            // The human's stored preset isn't in the list at all - it was renamed or dropped from the
            // preset JSON, or was never set (a kerbal recruited this session carries an id-only Human
            // until its next 3D model build). Recover onto a valid preset in whichever direction the
            // player pressed, rather than leaving the control permanently unresponsive.
            if (index == -1)
            {
                _logger.LogWarning($"{presetName} '{current?.ToString() ?? "n/a"}' of kerbal ID {human.Id} is not a known preset; snapping to the {(step < 0 ? "last" : "first")} one.");
                next = step < 0 ? presets[presets.Count - 1] : presets[0];
                return true;
            }

            var target = index + step;
            if (target < 0 || target >= presets.Count)
                return false;

            next = presets[target];
            return true;
        }

        private static void AfterPresetChanged(Human human)
        {
            KerbalUtility.TakeKerbalPortrait(human.KerbalInfo);
            Utility.SaveCampaigns();
        }
    }
}

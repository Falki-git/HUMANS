using System;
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
        public List<string> FaceDetails;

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
        private string _faceDetailsPath => Path.Combine(_baseDataPath, "face_detail_presets.json");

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
            FaceDetails = Utility.LoadPresets<List<string>>(_faceDetailsPath);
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
        public void PreviousHead(Human human) => StepHead(human, -1);
        public void NextHead(Human human) => StepHead(human, +1);
        public void PreviousEyes(Human human) => StepEyes(human, -1);
        public void NextEyes(Human human) => StepEyes(human, +1);
        public void PreviousFacialHair(Human human) => StepFacialHair(human, -1);
        public void NextFacialHair(Human human) => StepFacialHair(human, +1);
        public void PreviousFaceDecoration(Human human) => StepFaceDecoration(human, -1);
        public void NextFaceDecoration(Human human) => StepFaceDecoration(human, +1);
        public void PreviousFaceDetail(Human human) => StepFaceDetail(human, -1);
        public void NextFaceDetail(Human human) => StepFaceDetail(human, +1);
        public void PreviousHelmet(Human human) => StepHelmet(human, -1);
        public void NextHelmet(Human human) => StepHelmet(human, +1);

        private void StepSkinColor(Human human, int step) =>
            Step(SkinColors, human.SkinColor, step, nameof(SkinColor), human,
                next => { human.SkinColor = next; new SkinColorAttribute().ApplyAttribute(human.KerbalInfo, next.Color); });

        private void StepHairColor(Human human, int step) =>
            Step(HairColors, human.HairColor, step, nameof(HairColor), human,
                next => { human.HairColor = next; new HairColorAttribute().ApplyAttribute(human.KerbalInfo, next.Color); });

        private void StepHairStyle(Human human, int step) =>
            Step(HairStyles, Human.OrNone(human.HairStyle), step, "HairStyle", human,
                next => { human.HairStyle = next; new HairStyleAttribute().ApplyAttribute(human.KerbalInfo, next); });

        // No body cycler: KERBALATTRIBUTES_EVA can only host BODY_SPACESUIT_01, so Bodies has a
        // single entry and exists to bound Human.SanitizeBody rather than to be cycled through.

        private void StepHead(Human human, int step) =>
            Step(Heads, human.Head, step, nameof(Head), human,
                next => { human.Head = next; new HeadAttribute().ApplyAttribute(human.KerbalInfo, next.Name); });

        private void StepEyes(Human human, int step) =>
            Step(Eyes, human.Eyes, step, "Eyes", human,
                next => { human.Eyes = next; new EyesAttribute().ApplyAttribute(human.KerbalInfo, next); });

        private void StepFacialHair(Human human, int step) =>
            Step(FacialHairs, Human.OrNone(human.FacialHair), step, "FacialHair", human,
                next => { human.FacialHair = next; new FacialHairAttribute().ApplyAttribute(human.KerbalInfo, next); });

        private void StepFaceDecoration(Human human, int step) =>
            Step(FaceDecorations, Human.OrNone(human.FaceDecoration), step, "FaceDecoration", human,
                next => { human.FaceDecoration = next; new FaceDecorationAttribute().ApplyAttribute(human.KerbalInfo, next); });

        private void StepFaceDetail(Human human, int step) =>
            Step(FaceDetails, Human.OrNone(human.FaceDetail), step, "FaceDetail", human,
                next => { human.FaceDetail = next; new FaceDetailAttribute().ApplyAttribute(human.KerbalInfo, next); });

        private void StepHelmet(Human human, int step) =>
            Step(Helmets, Human.OrNone(human.Helmet), step, "Helmet", human,
                next => { human.Helmet = next; new HelmetAttribute().ApplyAttribute(human.KerbalInfo, next); });

        /// <summary>
        /// Moves <paramref name="human"/> one <paramref name="step"/> along <paramref name="presets"/>
        /// and, if that lands somewhere, hands the new preset to <paramref name="apply"/> - which
        /// stores it on the Human and writes the matching attribute onto the kerbal.
        /// </summary>
        private void Step<T>(List<T> presets, T current, int step, string presetName, Human human, Action<T> apply)
        {
            if (!TryStep(presets, current, step, presetName, human, out var next))
                return;

            apply(next);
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

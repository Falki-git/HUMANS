using System;
using System.Linq;
using KSP.Game;
using KSP.Sim;
using KSP.Sim.impl;
using Newtonsoft.Json;
using ReduxLib.Logging;
using UnityEngine;

namespace Kerbalkind
{
    [JsonObject(MemberSerialization.OptIn)]
    public class Human
    {
        /// <summary>
        /// The "this slot is deliberately empty" preset. Matches <c>EmptyOnPurpose.DATATAG</c>, the
        /// tag the game's own predefined-kerbal JSON uses for an empty FACIALHAIR / FACEDETAIL.
        /// </summary>
        public const string None = "NONE";

        /// <summary>
        /// Whether <paramref name="value"/> means "nothing in this slot". Covers the preset name
        /// above and the game's read-back form: an emptied attribute holds an
        /// <c>EmptyOnPurpose</c> instance, whose ToString() is "EMPTY ON PURPOSE".
        /// </summary>
        public static bool IsNone(string value) =>
            string.IsNullOrEmpty(value) || value.ToUpperInvariant().Contains("EMPTY") || value.ToUpperInvariant() == None;

        /// <summary>
        /// Folds every "nothing here" spelling onto <see cref="None"/>, so a slot the game left
        /// empty lines up with the NONE entry in the preset list and the cycling buttons can step
        /// off it.
        /// </summary>
        public static string OrNone(string value) => IsNone(value) ? None : value;

        /// <summary>
        /// The body a roster kerbal falls back to when its stored one isn't wearable - see
        /// <see cref="SanitizeBody"/>.
        /// </summary>
        public const string DefaultBody = "BODY_SPACESUIT_01";

        /// <summary>
        /// Forces <paramref name="body"/> to something the kerbal's model can actually be built
        /// from.
        /// </summary>
        /// <remarks>
        /// A roster kerbal's model is always built with the KERBALATTRIBUTES_EVA rule set, whose
        /// BODY rule is KERBAL_SPACESUIT_OPTIONS - a category holding only BODY_SPACESUIT_01. The
        /// other five body prefabs belong to KerbalAttributes_Colonist (the jumpsuited KSC crowd),
        /// and the object tagged KerbalEVAModelsRoot comes with the spacesuit body. Give an EVA
        /// model one of the others and Kerbal3DModel.BuildCharacterFromLoadedAttributes applies
        /// every attribute fine, then throws a NullReferenceException on
        /// <c>_modelsRoot.SetActive(...)</c> once the loop ends, leaving the kerbal half-built.
        /// <para>
        /// This also repairs a kerbal already saved with an unwearable body: the stored value is
        /// re-applied on every model build, so without the coercion it would keep crashing forever.
        /// </para>
        /// </remarks>
        private static string SanitizeBody(string body)
        {
            var bodies = HumanPresets.Instance.Bodies;

            if (body != null && bodies != null && bodies.Contains(body))
                return body;

            _logger.LogWarning($"Body '{body ?? "n/a"}' is not one a roster kerbal can wear; falling back to {DefaultBody}.");
            return DefaultBody;
        }

        /// <summary>
        /// The helmet a kerbal is humanized with, regardless of what the game rolled for it.
        /// </summary>
        /// <remarks>
        /// The EVA HELMET range rule carries a probabilityOfEmpty, so a stock roster comes out
        /// part helmeted and part bare-headed. Reading that back would bake the dice roll into
        /// the campaign; instead every kerbal starts in the spacesuit helmet and the player takes
        /// it off deliberately through the Helmet cycler (that's what <see cref="None"/> is for).
        /// Only the initial value is forced - a stored <see cref="None"/> is a real choice and is
        /// re-applied as-is on every model build.
        /// </remarks>
        public const string DefaultHelmet = "HELM_SPACESUIT_01";

        public Human() { }
        public Human(KerbalInfo kerbal)
        {
            KerbalUtility.SetKerbal(kerbal);
            Id = KerbalUtility.IGGuid;
        }

        [JsonProperty]
        public IGGuid Id { get; set; }
        public KerbalInfo KerbalInfo { get => Utility.AllKerbals.Find(k => k.Id == this.Id); }
        [JsonProperty]
        public string Nationality { get; set; }
        public Nation Nation { get => CultureNationPresets.Instance.Nations.Find(n => n.Name == Nationality); }
        [JsonProperty]
        public string NameKey { get; set; }
        [JsonProperty]
        public string FirstName { get; set; }
        [JsonProperty]
        public string Surname { get; set; }
        [JsonProperty]
        public KerbalType KerbalType { get; set; }
        [JsonProperty]
        public string HairStyle { get; set; }
        [JsonProperty]
        public string Helmet { get; set; }
        [JsonProperty]
        public HairColor HairColor { get; set; }
        [JsonProperty]
        public string Eyes { get; set; }
        [JsonProperty]
        public Single EyeHeight { get; set; }
        [JsonProperty]
        public Single EyeSymmetry { get; set; }
        [JsonProperty]
        public SkinColor SkinColor { get; set; }
        [JsonProperty]
        public string FacialHair { get; set; }
        [JsonProperty]
        public string FaceDecoration { get; set; }
        [JsonProperty]
        public Color TeamColor1 { get; set; }
        [JsonProperty]
        public Color TeamColor2 { get; set; }
        [JsonProperty]
        public Single Stupidity { get; set; }
        [JsonProperty]
        public Single Bravery { get; set; }
        [JsonProperty]
        public Single Constitution { get; set; }
        [JsonProperty]
        public Single Optimism { get; set; }
        [JsonProperty]
        public bool IsVeteran { get; set; }
        [JsonProperty]
        public int VoiceSelection { get; set; }
        [JsonProperty]
        public Single VoiceType { get; set; }
        [JsonProperty]
        public string Body { get; set; }
        [JsonProperty]
        public Head Head { get; set; }
        /// Was FacePaint, which addressed an attribute the game doesn't have - see FaceDetailAttribute.
        /// A campaign saved before the rename simply has no value here and picks one up on the next
        /// model build, since the old FacePaint names never corresponded to anything.
        [JsonProperty]
        public string FaceDetail { get; set; }
        [JsonProperty]
        public Single Radiation { get; set; }
        [JsonProperty]
        public Single Happiness { get; set; }
        [JsonProperty]
        public int Experience { get; set; }
        [JsonProperty]
        public string Biography { get; set; }

        /// <summary>
        /// If kerbal with this ID has been initialized with custom attributes
        /// </summary>
        [JsonProperty]
        public bool HasCustomAttributesApplied { get; set; }

        private static readonly ReduxLib.Logging.ILogger _logger = ReduxLib.ReduxLib.GetLogger($"kerbalkind|{nameof(Human)}");

        public void InitializeUniversalAttributes()
        {
            KerbalUtility.SetKerbal(KerbalInfo);

            // Male kerbals are recognized by having "*_M_*" for Head type and "*_M_*" for Eyes type
            // Female kerbals are recognized by having "*_F_*" for Head type and "*_F_*" for Eyes type
            Head = new Head { Name = KerbalUtility.Head, Gender = KerbalUtility.Head.Contains("_M_") ? Gender.Male : Gender.Female };

            KerbalType = KerbalUtility.KerbalType;
            NameKey = KerbalUtility.NameKey;

            // list presets
            // +Head
            HairStyle = KerbalUtility.HairStyle;
            // Deliberately not read off the kerbal - see DefaultHelmet.
            Helmet = DefaultHelmet;
            Eyes = KerbalUtility.Eyes;
            FacialHair = KerbalUtility.FacialHair;
            FaceDecoration = KerbalUtility.FaceDecoration;
            VoiceSelection = KerbalUtility.VoiceSelection;
            Body = SanitizeBody(KerbalUtility.Body);
            FaceDetail = KerbalUtility.FaceDetail;

            // Single 0 - 1 controls?
            EyeHeight = KerbalUtility.EyeHeight;
            EyeSymmetry = KerbalUtility.EyeSymmetry;
            Stupidity = KerbalUtility.Stupidity;
            Bravery = KerbalUtility.Bravery;

            // Floats
            Constitution = KerbalUtility.Constitution;
            Optimism = KerbalUtility.Optimism;
            VoiceType = KerbalUtility.VoiceType;
            Radiation = KerbalUtility.Radiation;
            Happiness = KerbalUtility.Happiness;

            // Bools
            IsVeteran = KerbalUtility.IsVeteran;

            // Ints
            Experience = KerbalUtility.Experience;
        }

        public void InitializeHumanAttributes()
        {
            KerbalUtility.SetKerbal(KerbalInfo);
            var culture = Manager.Instance.LoadedCampaign.Culture;

            Nationality = culture.GetRandomNationality();
            FirstName = Nation.GetRandomFirstName(Head.Gender);
            Surname = Nation.GetRandomLastName();

            // list presets
            // +Head
            var skinType = culture.GetRandomSkinColorType();
            SkinColor = HumanPresets.Instance.GetRandomSkinColor(skinType);
            HairColor = HumanPresets.Instance.GetRandomHairColor();

            // Colors
            TeamColor1 = culture.SuitColor1;
            TeamColor2 = culture.SuitColor2;

            Biography = culture.GetRandomBiography() ?? KerbalUtility.Biography;
            Biography = Biography.Replace("<firstname>", FirstName);
            Biography = Biography.Replace("<lastname>", Surname);

            if (!string.IsNullOrEmpty(KerbalUtility.FirstName))
                Biography = Biography.Replace(KerbalUtility.FirstName, FirstName);

            if (!string.IsNullOrEmpty(KerbalUtility.Surname))
                Biography = Biography.Replace(KerbalUtility.Surname, Surname);
        }

        public void InitializeKerbalAttributes()
        {
            KerbalUtility.SetKerbal(KerbalInfo);

            Nationality = CultureNationPresets.KERBALNATION;
            FirstName = KerbalUtility.FirstName;
            Surname = KerbalUtility.Surname;

            // list presets
            SkinColor = HumanPresets.Instance.SkinColors.Find(sc => sc.Color == KerbalUtility.SkinColor)
                ?? HumanPresets.Instance.GetRandomSkinColor("Kerbal")
                ?? HumanPresets.Instance.GetRandomSkinColor("Human")
                ?? HumanPresets.Instance.SkinColors.First();

            HairColor = HumanPresets.Instance.HairColors.Find(hc => hc.Color == KerbalUtility.HairColor)
                ?? HumanPresets.Instance.GetRandomHairColor()
                ?? HumanPresets.Instance.HairColors.First();

            // Colors
            TeamColor1 = KerbalUtility.TeamColor1;
            TeamColor2 = KerbalUtility.TeamColor2;

            // Freetext
            Biography = KerbalUtility.Biography;

            if (!string.IsNullOrEmpty(KerbalUtility.FirstName))
                Biography = Biography.Replace(KerbalUtility.FirstName, FirstName);

            if (!string.IsNullOrEmpty(KerbalUtility.Surname))
                Biography = Biography.Replace(KerbalUtility.Surname, Surname);
        }

        public void ApplyAllAtributes() => ApplyAllAttributes(KerbalInfo);
        public void ApplyAllAttributes(KerbalInfo kerbal)
        {
            KerbalUtility.SetKerbal(kerbal);

            new FirstNameAttribute().ApplyAttribute(kerbal, FirstName);
            new SurnameAttribute().ApplyAttribute(kerbal, Surname);
            new SkinColorAttribute().ApplyAttribute(kerbal, (Color)SkinColor.Color);
            new HairColorAttribute().ApplyAttribute(kerbal, HairColor.Color);
            new KerbalTypeAttribute().ApplyAttribute(kerbal, KerbalType);
            new HeadAttribute().ApplyAttribute(kerbal, Head.Name);
            new HairStyleAttribute().ApplyAttribute(kerbal, HairStyle);
            new HelmetAttribute().ApplyAttribute(kerbal, Helmet);
            new EyesAttribute().ApplyAttribute(kerbal, Eyes);
            new EyeHeightAttribute().ApplyAttribute(kerbal, EyeHeight);
            new EyeSymmetryAttribute().ApplyAttribute(kerbal, EyeSymmetry);
            new FacialHairAttribute().ApplyAttribute(kerbal, FacialHair);
            new FaceDecorationAttribute().ApplyAttribute(kerbal, FaceDecoration);
            new TeamColor1Attribute().ApplyAttribute(kerbal, TeamColor1);
            new TeamColor2Attribute().ApplyAttribute(kerbal, TeamColor2);
            new StupidityAttribute().ApplyAttribute(kerbal, Stupidity);
            new BraveryAttribute().ApplyAttribute(kerbal, Bravery);
            new ConstitutionAttribute().ApplyAttribute(kerbal, Constitution);
            new OptimismAttribute().ApplyAttribute(kerbal, Optimism);
            new IsVeteranAttribute().ApplyAttribute(kerbal, IsVeteran);
            new VoiceSelectionAttribute().ApplyAttribute(kerbal, VoiceSelection);
            new VoiceTypeAttribute().ApplyAttribute(kerbal, VoiceType);
            // Re-sanitized on every build, not just at init: a campaign saved while the Body cycler
            // existed can still be carrying an unwearable body.
            Body = SanitizeBody(Body);
            new BodyAttribute().ApplyAttribute(kerbal, Body);
            new FaceDetailAttribute().ApplyAttribute(kerbal, FaceDetail);
            new RadiationAttribute().ApplyAttribute(kerbal, Radiation);
            new HappinessAttribute().ApplyAttribute(kerbal, Happiness);
            new ExperienceAttribute().ApplyAttribute(kerbal, Experience);
            new BiographyAttribute().ApplyAttribute(kerbal, Biography);

            KerbalUtility.SetFullName(kerbal, $"{FirstName} {Surname}");

            // Applying a CUSTOM value to ORIGINTYPE attribute is crucial for the game to generate portraits correctly
            new OriginTypeAttribute().ApplyAttribute(kerbal, "CUSTOM");
            var customName = string.Join("_", $"{FirstName} {Surname}".Split(' ')).ToUpper();
            new RawCustomNameAttribute().ApplyAttribute(kerbal, customName);

            HasCustomAttributesApplied = true;
        }

        public void Rename(string newFirstName, string newLastName)
        {
            Biography = Biography.Replace(FirstName, newFirstName);
            Biography = Biography.Replace(Surname, newLastName);

            FirstName = newFirstName;
            Surname = newLastName;

            new FirstNameAttribute().ApplyAttribute(KerbalInfo, FirstName);
            new SurnameAttribute().ApplyAttribute(KerbalInfo, Surname);
            new BiographyAttribute().ApplyAttribute(KerbalInfo, Biography);
            new RawCustomNameAttribute().ApplyAttribute(KerbalInfo, string.Join("_", $"{newFirstName} {newLastName}".Split(' ')).ToUpper());

            KerbalUtility.SetFullName(KerbalInfo, $"{FirstName} {Surname}");

            // Deferred: the name TextFields notify on every keystroke, so an inline save meant a
            // ~30 KB write per character typed.
            DeferredKerbalUpdate.RequestSave();
        }

        // The portrait retake and the Campaigns.json write are deferred rather than done inline:
        // these two run on every tick of an RGB slider drag, and both are expensive. See
        // DeferredKerbalUpdate.
        public void ChangeSuitBaseColor(Color32 newColor)
        {
            var kerbal = KerbalInfo;

            TeamColor1 = newColor;
            new TeamColor1Attribute().ApplyAttribute(kerbal, TeamColor1);
            DeferredKerbalUpdate.Request(kerbal);
        }

        public void ChangeSuitAccentColor(Color32 newColor)
        {
            var kerbal = KerbalInfo;

            TeamColor2 = newColor;
            new TeamColor2Attribute().ApplyAttribute(kerbal, TeamColor2);
            DeferredKerbalUpdate.Request(kerbal);
        }
    }
}

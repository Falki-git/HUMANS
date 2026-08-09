using System;
using System.Collections.Generic;
using KSP.Game;
using KSP.Sim;
using KSP.Sim.impl;
using ReduxLib.Logging;
using UnityEngine;

namespace Kerbalkind
{
    public static class KerbalUtility
    {
        public static void SetKerbal(KerbalInfo kerbalInfo) => _kerbalInfo = kerbalInfo;

        /// STRINGS ///

        public static IGGuid IGGuid => _kerbalInfo.Id;
        public static KerbalInfo KerbalInfo => _kerbalInfo;
        public static string NameKey => _kerbalInfo.NameKey ?? "";
        public static string FirstName => _kerbalInfo.Attributes.FirstName ?? "";
        public static string Surname => _kerbalInfo.Attributes.Surname ?? "";
        public static string FullName => _kerbalInfo.Attributes.GetFullName();
        public static string Body => _kerbalInfo.Attributes.GetAttribute("BODY")?.ToString() ?? "";
        public static string Head => _kerbalInfo.Attributes.GetAttribute("HEAD")?.ToString() ?? "";
        public static string Eyes => _kerbalInfo.Attributes.GetAttribute("EYES")?.ToString() ?? "";
        public static string Biography => _kerbalInfo.Attributes.GetAttribute("BIOGRAPHY")?.ToString() ?? "";

        // The slots the game may leave empty come back as "EMPTY ON PURPOSE" (an EmptyOnPurpose
        // instance), which is not a preset name. Human.OrNone folds that onto the NONE entry the
        // preset lists carry, so the cycling buttons can find the current value and step off it.
        public static string HairStyle => Human.OrNone(_kerbalInfo.Attributes.GetAttribute("HAIRSTYLE")?.ToString());
        public static string Helmet => Human.OrNone(_kerbalInfo.Attributes.GetAttribute("HELMET")?.ToString());
        public static string FacialHair => Human.OrNone(_kerbalInfo.Attributes.GetAttribute("FACIALHAIR")?.ToString());
        public static string FaceDecoration => Human.OrNone(_kerbalInfo.Attributes.GetAttribute("FACEDECORATION")?.ToString());
        public static string FaceDetail => Human.OrNone(_kerbalInfo.Attributes.GetAttribute("FACEDETAIL")?.ToString());

        /// SINGLES ///

        public static Single EyeHeight => ParseSingle("EYEHEIGHT");
        public static Single EyeSymmetry => ParseSingle("EYESYMMETRY");
        public static Single Stupidity => ParseSingle("STUPIDITY");
        public static Single Bravery => ParseSingle("BRAVERY");
        public static Single Constitution => ParseSingle("CONSTITUTION");
        public static Single Optimism => ParseSingle("OPTIMISM");
        public static Single VoiceType => ParseSingle("VOICETYPE");
        public static Single Radiation => ParseSingle("RADIATION");
        public static Single Happiness => ParseSingle("HAPPINESS");

        private static Single ParseSingle(string key)
        {
            string attributeValue = _kerbalInfo.Attributes.GetAttribute(key)?.ToString();
            return (attributeValue != null && Single.TryParse(attributeValue, out var toReturn)) ? toReturn : 0f;
        }

        /// INTS ///

        public static int VoiceSelection => ParseInt("VOICESELECTION");
        public static int Experience => ParseInt("EXPERIENCE");

        private static int ParseInt(string key)
        {
            string attributeValue = _kerbalInfo.Attributes.GetAttribute(key)?.ToString();
            return (attributeValue != null && int.TryParse(attributeValue, out var toReturn)) ? toReturn : 0;
        }

        /// BOOLS ///

        public static bool IsVeteran
        {
            get
            {
                string attributeValue = _kerbalInfo.Attributes.GetAttribute("ISVETERAN")?.ToString();
                return attributeValue != null && bool.TryParse(attributeValue, out var toReturn) && toReturn;
            }
        }

        /// COLORS ///

        public static Color SkinColor => GetColor("SKINCOLOR", Color.black);
        public static Color HairColor => GetColor("HAIRCOLOR", Color.black);
        public static Color TeamColor1 => GetColor("TEAMCOLOR1", Color.red);
        public static Color TeamColor2 => GetColor("TEAMCOLOR2", Color.white);

        private static Color GetColor(string key, Color fallback)
        {
            try
            {
                return (Color)_kerbalInfo.Attributes.GetAttribute(key);
            }
            catch { return fallback; }
        }

        /// OTHER ///

        public static KerbalType KerbalType
        {
            get
            {
                string attributeValue = _kerbalInfo.Attributes.GetAttribute("TYPE")?.ToString();
                return (attributeValue != null && Enum.TryParse(attributeValue, out KerbalType toReturn)) ? toReturn : KerbalType.CIRCLE;
            }
        }

        private static KerbalInfo _kerbalInfo;
        private static readonly ReduxLib.Logging.ILogger _logger = ReduxLib.ReduxLib.GetLogger($"kerbalkind|{nameof(KerbalUtility)}");

        /// <summary>
        /// Forces the cached full name inside the (struct) KerbalAttributes to match the new
        /// first/last name. Legacy wrote kerbal._kerbalAttributes._fullName directly; both
        /// members are private now so we reach them via reflection.
        /// </summary>
        public static void SetFullName(KerbalInfo kerbal, string fullName)
        {
            ReflectionUtil.SetNestedStructField(kerbal, "_kerbalAttributes", "_fullName", fullName);
        }

        public static void TakeKerbalPortraits(List<KerbalInfo> kerbals)
        {
            _logger.LogDebug($"Starting TakeKerbalPortraits. Number of kerbals: {kerbals.Count}.");

            foreach (var kerbal in kerbals)
                TakeKerbalPortrait(kerbal);
        }

        public static void TakeKerbalPortrait(KerbalInfo kerbal)
        {
            try
            {
                Utility.PortraitRenderer.TakeKerbalPortrait(kerbal);
                _logger.LogDebug($"Successfully created kerbal portrait for kerbal {kerbal.NameKey}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error taking kerbal portrait for kerbal {kerbal.NameKey}.\n" + ex);
            }
        }
    }
}

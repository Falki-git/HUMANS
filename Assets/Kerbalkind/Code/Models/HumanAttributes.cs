using System;
using KSP.Game;
using KSP.Sim;
using UnityEngine;

namespace Kerbalkind
{
    public class HumanAttribute<T>
    {
        public string Key { get; set; }
        public T Value { get; set; }
        public Type ValueType { get; set; }
        public string AttachToName { get; set; }

        /// <summary>
        /// True for the appearance slots the game is allowed to leave empty - the ones whose range
        /// rule in KerbalVarietyRangeRules.json carries a probabilityOfEmpty (hair style, facial
        /// hair, face decoration, face detail) plus the helmet, which we let the player take off.
        /// For these, <see cref="Human.None"/> is a real choice rather than "no value supplied".
        /// </summary>
        public bool IsOptional { get; set; }

        public VarietyPreloadInfo Variety => new VarietyPreloadInfo(Value, ValueType, AttachToName);

        public void ApplyAttribute(KerbalInfo kerbal, T value)
        {
            if (Human.IsNone(value?.ToString()))
            {
                // A slot with no empty state has nothing to write here - the value is simply absent,
                // so leave whatever the game already has (the original behaviour, which also keeps a
                // biography that happens to contain the word "empty" from being wiped).
                if (!IsOptional)
                    return;

                // An optional slot has to be emptied the way the game empties it: a preload info
                // whose value is an EmptyOnPurpose instance. Kerbal3DModel skips those, but writes
                // the value straight into an addressable key otherwise - so storing the literal
                // string would send it looking for "none.prefab".
                kerbal.Attributes.SetAttribute(Key, new VarietyPreloadInfo(new EmptyOnPurpose(), ValueType, AttachToName));
                return;
            }

            Value = value;
            // KerbalAttributes is a struct returned by the property, but SetAttribute mutates the
            // shared Attributes dictionary (a reference), so the write persists on the kerbal.
            kerbal.Attributes.SetAttribute(Key, Variety);
        }
    }

    public class FirstNameAttribute : HumanAttribute<string>
    {
        public FirstNameAttribute()
        {
            Key = "NAME";
            ValueType = typeof(string);
            AttachToName = null;
        }
    }

    public class SurnameAttribute : HumanAttribute<string>
    {
        public SurnameAttribute()
        {
            Key = "SURNAME";
            ValueType = typeof(string);
            AttachToName = null;
        }
    }

    public class KerbalTypeAttribute : HumanAttribute<KerbalType>
    {
        public KerbalTypeAttribute()
        {
            Key = "TYPE";
            ValueType = typeof(KerbalType);
            AttachToName = null;
        }
    }

    public class HairStyleAttribute : HumanAttribute<string>
    {
        public HairStyleAttribute()
        {
            Key = "HAIRSTYLE";
            ValueType = typeof(GameObject);
            AttachToName = "bone_kerbal_head";
            IsOptional = true;
        }
    }

    public class HelmetAttribute : HumanAttribute<string>
    {
        public HelmetAttribute()
        {
            Key = "HELMET";
            ValueType = typeof(GameObject);
            AttachToName = "bone_kerbal_helmet";
            IsOptional = true;
        }
    }

    public class HairColorAttribute : HumanAttribute<Color>
    {
        public HairColorAttribute()
        {
            Key = "HAIRCOLOR";
            ValueType = typeof(Color);
            AttachToName = null;
        }
    }

    public class EyesAttribute : HumanAttribute<string>
    {
        public EyesAttribute()
        {
            Key = "EYES";
            ValueType = typeof(GameObject);
            AttachToName = null;
        }
    }

    public class EyeHeightAttribute : HumanAttribute<Single>
    {
        public EyeHeightAttribute()
        {
            Key = "EYEHEIGHT";
            ValueType = typeof(Single);
            AttachToName = null;
        }
    }

    public class EyeSymmetryAttribute : HumanAttribute<Single>
    {
        public EyeSymmetryAttribute()
        {
            Key = "EYESYMMETRY";
            ValueType = typeof(Single);
            AttachToName = null;
        }
    }

    public class SkinColorAttribute : HumanAttribute<Color>
    {
        public SkinColorAttribute()
        {
            Key = "SKINCOLOR";
            ValueType = typeof(Color);
            AttachToName = null;
        }
    }

    public class FacialHairAttribute : HumanAttribute<string>
    {
        public FacialHairAttribute()
        {
            Key = "FACIALHAIR";
            ValueType = typeof(GameObject);
            AttachToName = null;
            IsOptional = true;
        }
    }

    public class FaceDecorationAttribute : HumanAttribute<string>
    {
        public FaceDecorationAttribute()
        {
            Key = "FACEDECORATION";
            ValueType = typeof(GameObject);
            AttachToName = "bone_kerbal_head";
            IsOptional = true;
        }
    }

    public class TeamColor1Attribute : HumanAttribute<Color>
    {
        public TeamColor1Attribute()
        {
            Key = "TEAMCOLOR1";
            ValueType = typeof(Color);
            AttachToName = null;
        }
    }

    public class TeamColor2Attribute : HumanAttribute<Color>
    {
        public TeamColor2Attribute()
        {
            Key = "TEAMCOLOR2";
            ValueType = typeof(Color);
            AttachToName = null;
        }
    }

    public class StupidityAttribute : HumanAttribute<Single>
    {
        public StupidityAttribute()
        {
            Key = "STUPIDITY";
            ValueType = typeof(Single);
            AttachToName = null;
        }
    }

    public class BraveryAttribute : HumanAttribute<Single>
    {
        public BraveryAttribute()
        {
            Key = "BRAVERY";
            ValueType = typeof(Single);
            AttachToName = null;
        }
    }

    public class ConstitutionAttribute : HumanAttribute<Single>
    {
        public ConstitutionAttribute()
        {
            Key = "CONSTITUTION";
            ValueType = typeof(Single);
            AttachToName = null;
        }
    }

    public class OptimismAttribute : HumanAttribute<Single>
    {
        public OptimismAttribute()
        {
            Key = "OPTIMISM";
            ValueType = typeof(Single);
            AttachToName = null;
        }
    }

    public class IsVeteranAttribute : HumanAttribute<bool>
    {
        public IsVeteranAttribute()
        {
            Key = "ISVETERAN";
            ValueType = typeof(bool);
            AttachToName = null;
        }
    }

    public class VoiceSelectionAttribute : HumanAttribute<Int32>
    {
        public VoiceSelectionAttribute()
        {
            Key = "VOICESELECTION";
            ValueType = typeof(Int32);
            AttachToName = null;
        }
    }

    public class VoiceTypeAttribute : HumanAttribute<Single>
    {
        public VoiceTypeAttribute()
        {
            Key = "VOICETYPE";
            ValueType = typeof(Single);
            AttachToName = null;
        }
    }

    public class BodyAttribute : HumanAttribute<string>
    {
        public BodyAttribute()
        {
            Key = "BODY";
            ValueType = typeof(GameObject);
            AttachToName = null;
        }
    }

    public class HeadAttribute : HumanAttribute<string>
    {
        public HeadAttribute()
        {
            Key = "HEAD";
            ValueType = typeof(GameObject);
            AttachToName = null;
        }
    }

    /// <summary>
    /// The freckles / rouge / beauty-mark overlay painted onto the head texture.
    /// </summary>
    /// <remarks>
    /// PORT NOTE: this used to be a "FACEPAINT" attribute holding a plain string, and it never did
    /// anything. The game has no FACEPAINT attribute - the string appears nowhere in
    /// Assembly-CSharp or in any kerbal_variety text asset. The real attribute is FACEDETAIL,
    /// declared in KerbalAttributes_EVA.json against the KERBAL_FACEDETAIL_OPTIONS range rule, and
    /// its value is a Texture2D addressable key. Kerbal3DModel only preloads attributes whose
    /// valueType is GameObject or Texture2D, so a string-typed one was dropped before anything ever
    /// looked the value up: it was written to the kerbal and silently never rendered.
    /// </remarks>
    public class FaceDetailAttribute : HumanAttribute<string>
    {
        public FaceDetailAttribute()
        {
            Key = "FACEDETAIL";
            ValueType = typeof(Texture2D);
            AttachToName = null;
            IsOptional = true;
        }
    }

    public class RadiationAttribute : HumanAttribute<Single>
    {
        public RadiationAttribute()
        {
            Key = "RADIATION";
            ValueType = typeof(Single);
            AttachToName = null;
        }
    }

    public class HappinessAttribute : HumanAttribute<Single>
    {
        public HappinessAttribute()
        {
            Key = "HAPPINESS";
            ValueType = typeof(Single);
            AttachToName = null;
        }
    }

    public class ExperienceAttribute : HumanAttribute<Int32>
    {
        public ExperienceAttribute()
        {
            Key = "EXPERIENCE";
            ValueType = typeof(Int32);
            AttachToName = null;
        }
    }

    public class BiographyAttribute : HumanAttribute<string>
    {
        public BiographyAttribute()
        {
            Key = "BIOGRAPHY";
            ValueType = typeof(string);
            AttachToName = null;
        }
    }

    public class RawCustomNameAttribute : HumanAttribute<string>
    {
        public RawCustomNameAttribute()
        {
            Key = "RAW_CUSTOM_NAME";
            ValueType = typeof(string);
            AttachToName = null;
        }
    }

    public class OriginTypeAttribute : HumanAttribute<string>
    {
        public OriginTypeAttribute()
        {
            Key = "ORIGINTYPE";
            ValueType = typeof(string);
            AttachToName = null;
        }
    }
}

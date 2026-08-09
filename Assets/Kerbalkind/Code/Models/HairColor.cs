using Newtonsoft.Json;
using UnityEngine;

namespace Kerbalkind
{
    [JsonObject(MemberSerialization.OptIn)]
    public class HairColor
    {
        [JsonProperty]
        public HairColorType Type;
        [JsonProperty]
        public string Name;
        [JsonProperty]
        public Color32 Color;
        [JsonProperty]
        public int Weight;

        // Value equality, for the same reason as SkinColor.Equals - see the note there.
        public override bool Equals(object obj) =>
            obj is HairColor other && Type == other.Type && Name == other.Name;

        public override int GetHashCode() =>
            Type.GetHashCode() * 397 ^ (Name?.GetHashCode() ?? 0);

        public override string ToString() => $"{Type} : {Name}";
    }
}

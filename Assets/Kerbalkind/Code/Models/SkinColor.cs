using Newtonsoft.Json;
using UnityEngine;

namespace Kerbalkind
{
    [JsonObject(MemberSerialization.OptIn)]
    public class SkinColor
    {
        [JsonProperty]
        public string Type;
        [JsonProperty]
        public string Name;
        [JsonProperty]
        public Color32 Color;

        // Presets have to compare by value. A Human restored from Campaigns.json carries its own
        // deserialized SkinColor, never the instance sitting in HumanPresets.SkinColors, so the
        // default reference equality made every "which preset is this?" lookup miss after a reload -
        // the skin/hair cycling buttons went dead and logged "Error retrieving SkinColor property".
        // Type+Name is the preset's natural key; Color is deliberately excluded so a human still
        // matches its preset after the colour is retuned in skin_color_presets.json.
        public override bool Equals(object obj) =>
            obj is SkinColor other && Type == other.Type && Name == other.Name;

        public override int GetHashCode() =>
            (Type?.GetHashCode() ?? 0) * 397 ^ (Name?.GetHashCode() ?? 0);

        public override string ToString() => $"{Type} : {Name}";
    }
}

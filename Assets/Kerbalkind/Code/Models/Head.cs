using Newtonsoft.Json;

namespace Kerbalkind
{
    [JsonObject(MemberSerialization.OptIn)]
    public class Head
    {
        [JsonProperty]
        public Gender Gender;
        [JsonProperty]
        public string Name;

        // Value equality, for the same reason as SkinColor.Equals - see the note there. Name alone
        // is the natural key: Gender is derived from it (the "_M_"/"_F_" tag), so two heads with the
        // same name can't disagree about it.
        public override bool Equals(object obj) =>
            obj is Head other && Name == other.Name;

        public override int GetHashCode() => Name?.GetHashCode() ?? 0;

        public override string ToString() => Name;
    }
}

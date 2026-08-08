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
    }
}

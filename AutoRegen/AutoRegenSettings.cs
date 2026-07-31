using Newtonsoft.Json;

namespace AutoRegen
{
    public class AutoRegenSettings
    {
        /// <summary>
        /// Masks (whole HP units) regenerated per second. 0 disables health regen.
        /// </summary>
        [JsonProperty]
        public float HealthPerSecond = 1f;

        /// <summary>
        /// Soul regenerated per second, in raw MP units (100 MP = 1 soul pip on the HUD).
        /// 0 disables soul regen.
        /// </summary>
        [JsonProperty]
        public float SoulPerSecond = 0f;
    }
}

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
        /// Soul regenerated per second, in raw MP units. Full soul is PlayerData.maxMP,
        /// which is 99 by default (66 in Steel Soul mode, 33 in Bound Soul), split across
        /// 9 HUD pips - so one pip is normally about 11 units. 0 disables soul regen.
        /// </summary>
        [JsonProperty]
        public float SoulPerSecond = 11f;
    }
}

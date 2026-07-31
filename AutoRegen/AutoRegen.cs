using Modding;
using UnityEngine;

namespace AutoRegen
{
    public class AutoRegen : Mod, ITogglableMod, IGlobalSettings<AutoRegenSettings>
    {
        internal static AutoRegen instance;
        internal static AutoRegenSettings Settings = new AutoRegenSettings();

        // Fractional carry-over so rates like 0.5/sec still work over multiple frames.
        private float healthAccumulator;
        private float soulAccumulator;
        private float statusLogTimer;
        private bool loadedExistingSettings;

        public AutoRegen() : base(nameof(AutoRegen))
        {
            instance = this;
        }

        public override string GetVersion() => "1.0.1.0";

        public override void Initialize()
        {
            instance.Log("Initializing");
            instance.Log($"HealthPerSecond={Settings.HealthPerSecond}, SoulPerSecond={Settings.SoulPerSecond}");

            // Write the settings file immediately so it exists to edit even if the
            // player never quits the game cleanly (ApplicationQuitHook otherwise
            // wouldn't fire).
            if (!loadedExistingSettings)
            {
                SaveGlobalSettings();
            }

            healthAccumulator = 0f;
            soulAccumulator = 0f;
            statusLogTimer = 0f;
            ModHooks.HeroUpdateHook += OnHeroUpdate;
        }

        public void Unload()
        {
            ModHooks.HeroUpdateHook -= OnHeroUpdate;
        }

        public void OnLoadGlobal(AutoRegenSettings s)
        {
            Settings = s ?? new AutoRegenSettings();
            loadedExistingSettings = s != null;
        }

        public AutoRegenSettings OnSaveGlobal() => Settings;

        private void OnHeroUpdate()
        {
            HeroController hc = HeroController.instance;
            PlayerData pd = PlayerData.instance;

            if (hc == null || pd == null)
            {
                return;
            }

            float dt = Time.deltaTime;

            statusLogTimer += dt;
            if (statusLogTimer >= 5f)
            {
                statusLogTimer = 0f;
                instance.Log($"status: health={pd.health}/{pd.maxHealth}, soul={pd.MPCharge}/{pd.maxMP}, rates(hp/s={Settings.HealthPerSecond}, soul/s={Settings.SoulPerSecond})");
            }

            if (Settings.HealthPerSecond > 0f)
            {
                healthAccumulator += Settings.HealthPerSecond * dt;
                int whole = Mathf.FloorToInt(healthAccumulator);

                if (whole > 0)
                {
                    hc.AddHealth(whole);
                    healthAccumulator -= whole;
                }
            }

            if (Settings.SoulPerSecond > 0f)
            {
                soulAccumulator += Settings.SoulPerSecond * dt;
                int whole = Mathf.FloorToInt(soulAccumulator);

                if (whole > 0)
                {
                    hc.AddMPCharge(whole);
                    soulAccumulator -= whole;
                }
            }
        }
    }
}

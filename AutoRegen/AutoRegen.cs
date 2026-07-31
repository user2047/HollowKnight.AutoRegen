using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Modding;
using UnityEngine;

namespace AutoRegen
{
    public class AutoRegen : Mod, ITogglableMod, IGlobalSettings<AutoRegenSettings>, IMenuMod
    {
        internal static AutoRegen instance;
        internal static AutoRegenSettings Settings = new AutoRegenSettings();

        // Preset rates shown in the in-game menu. Each list must include the
        // default value from AutoRegenSettings so the menu starts on an exact match.
        private static readonly float[] HealthRates = { 0f, 0.5f, 1f, 2f, 3f, 5f, 10f };
        private static readonly float[] SoulRates = { 0f, 5f, 11f, 22f, 33f, 50f, 99f };

        // Fractional carry-over so rates like 0.5/sec still work over multiple frames.
        private float healthAccumulator;
        private float soulAccumulator;
        private float statusLogTimer;
        private bool loadedExistingSettings;

        public AutoRegen() : base(nameof(AutoRegen))
        {
            instance = this;
        }

        public override string GetVersion() => "1.1.0.0";

        public bool ToggleButtonInsideMenu => true;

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

        public List<IMenuMod.MenuEntry> GetMenuData(IMenuMod.MenuEntry? toggleButtonEntry)
        {
            var entries = new List<IMenuMod.MenuEntry>();

            if (toggleButtonEntry.HasValue)
            {
                entries.Add(toggleButtonEntry.Value);
            }

            entries.Add(new IMenuMod.MenuEntry(
                "Health Regen",
                HealthRates.Select(FormatRate).ToArray(),
                "Masks regenerated per second",
                idx =>
                {
                    Settings.HealthPerSecond = HealthRates[idx];
                    SaveGlobalSettings();
                },
                () => ClosestIndex(HealthRates, Settings.HealthPerSecond)
            ));

            entries.Add(new IMenuMod.MenuEntry(
                "Soul Regen",
                SoulRates.Select(FormatRate).ToArray(),
                "Soul regenerated per second, in raw MP units (~11 = 1 HUD pip)",
                idx =>
                {
                    Settings.SoulPerSecond = SoulRates[idx];
                    SaveGlobalSettings();
                },
                () => ClosestIndex(SoulRates, Settings.SoulPerSecond)
            ));

            return entries;
        }

        private static string FormatRate(float rate) => rate.ToString(CultureInfo.InvariantCulture) + "/s";

        private static int ClosestIndex(float[] values, float current)
        {
            int best = 0;
            float bestDiff = float.MaxValue;

            for (int i = 0; i < values.Length; i++)
            {
                float diff = Mathf.Abs(values[i] - current);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    best = i;
                }
            }

            return best;
        }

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

            // Go through PlayerData directly rather than HeroController.AddHealth/
            // AddMPCharge - the HeroController wrappers also fire the hero-healed and
            // soul-orb "MP GAIN" FSM events (screen flash + sound), which would fire
            // on every accumulated tick instead of just on real, discrete pickups.
            if (Settings.HealthPerSecond > 0f)
            {
                healthAccumulator += Settings.HealthPerSecond * dt;
                int whole = Mathf.FloorToInt(healthAccumulator);

                if (whole > 0)
                {
                    pd.AddHealth(whole);
                    healthAccumulator -= whole;
                }
            }

            if (Settings.SoulPerSecond > 0f)
            {
                soulAccumulator += Settings.SoulPerSecond * dt;
                int whole = Mathf.FloorToInt(soulAccumulator);

                if (whole > 0)
                {
                    pd.AddMPCharge(whole);
                    soulAccumulator -= whole;
                }
            }
        }
    }
}

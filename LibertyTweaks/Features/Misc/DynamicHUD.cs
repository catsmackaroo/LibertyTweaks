using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using static IVSDKDotNet.Native.Natives;

// Credits: catsmackaroo

namespace LibertyTweaks
{
    internal class DynamicHUD
    {
        public static bool enable;
        public static bool dynamicMode = false;
        public static bool firstFrame = true;

        private const uint radarOn = 1;
        private const uint radarOff = 0;
        private const uint radarBlipsOnly = 2;
        public static string Section { get; private set; }

        private static int lastHudChangeTick = 0;
        private static bool lastHudOn = true;
        private static uint lastRadarMode = radarOn;

        private static int lastWeaponType = -1;
        private static int lastWeaponSwitchTick = 0;
        private const int weaponSwitchShowDurationMs = 2000;

        public enum DynamicHudElement
        {
            Hud,
            Radar
        }

        public enum DynamicHudTrigger
        {
            OnFoot,
            Combat,
            Damage,
            Armed,
            Aiming,
            RadarZoom,
            WeaponSwitch,
            Vehicle
        }

        public static readonly Dictionary<DynamicHudElement, HashSet<DynamicHudTrigger>> EnabledTriggers =
            new Dictionary<DynamicHudElement, HashSet<DynamicHudTrigger>>()
        {
            { DynamicHudElement.Hud, new HashSet<DynamicHudTrigger>() },
            { DynamicHudElement.Radar, new HashSet<DynamicHudTrigger>() }
        };

        public static readonly (DynamicHudTrigger Trigger, string Label)[] TriggerOptions =
        {
            (DynamicHudTrigger.OnFoot, "On Foot"),
            (DynamicHudTrigger.Combat, "Combat"),
            (DynamicHudTrigger.Damage, "Damage"),
            (DynamicHudTrigger.Armed, "Armed"),
            (DynamicHudTrigger.Aiming, "Aiming"),
            (DynamicHudTrigger.RadarZoom, "Radar Zoom"),
            (DynamicHudTrigger.WeaponSwitch, "Weapon Switching"),
            (DynamicHudTrigger.Vehicle, "Vehicle")
        };

        public static void Init(SettingsFile settings, string section)
        {
            DynamicHUD.Section = section;
            enable = settings.GetBoolean(section, "Dynamic HUD", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void IngameStartup()
        {
            firstFrame = true;
        }

        public static void Tick()
        {
            if (!enable || !IS_PLAYER_PLAYING(Main.PlayerIndex)) return;

            if (firstFrame)
                Load();

            Save();

            if (!dynamicMode || ImprovedWardrobe.wardrobeActive)
                return;

            int currentWeaponType = WeaponHelpers.GetCurrentWeaponType();
            int currentTick = Environment.TickCount;

            bool hasHUD = ShouldShowElement(
                DynamicHudElement.Hud,
                currentTick,
                currentWeaponType);

            bool hasRadar = ShouldShowElement(
                DynamicHudElement.Radar,
                currentTick,
                currentWeaponType);

            uint desiredRadarMode;
            bool desiredHudOn;

            if (hasRadar && hasHUD)
            {
                desiredRadarMode = radarOn;
                desiredHudOn = true;
            }
            else if (hasRadar && !hasHUD)
            {
                desiredRadarMode = radarOn;
                desiredHudOn = false;
            }
            else if (!hasRadar && hasHUD)
            {
                desiredRadarMode = radarBlipsOnly;
                desiredHudOn = true;
            }
            else
            {
                desiredRadarMode = radarOff;
                desiredHudOn = false;
            }

            int delayMs = 2000;

            bool hudEnabling = !lastHudOn && desiredHudOn;
            if ((desiredRadarMode != lastRadarMode || desiredHudOn != lastHudOn) &&
                (hudEnabling || (currentTick - lastHudChangeTick >= delayMs)))
            {
                IVMenuManager.RadarMode = desiredRadarMode;
                IVMenuManager.HudOn = desiredHudOn;

                lastRadarMode = desiredRadarMode;
                lastHudOn = desiredHudOn;
                lastHudChangeTick = currentTick;
            }

            if (currentWeaponType != lastWeaponType)
            {
                lastWeaponSwitchTick = currentTick;
            }
            lastWeaponType = currentWeaponType;
        }

        public static void Save()
        {
            if (Main.GameSaved)
            {
                var save = Main.GetTheSaveGame();
                save.SetBoolean("DynamicHUD", dynamicMode);

                // Save triggers as delimited strings
                save.SetValue("DynamicHUD_Triggers_Hud", string.Join(",", EnabledTriggers[DynamicHudElement.Hud]));
                save.SetValue("DynamicHUD_Triggers_Radar", string.Join(",", EnabledTriggers[DynamicHudElement.Radar]));
            }
        }

        public static void Load()
        {
            var save = Main.GetTheSaveGame();
            dynamicMode = save.GetBoolean("DynamicHUD", false);

            LoadTriggersForElement(save, DynamicHudElement.Hud, "DynamicHUD_Triggers_Hud", GetDefaultTriggers(DynamicHudElement.Hud));
            LoadTriggersForElement(save, DynamicHudElement.Radar, "DynamicHUD_Triggers_Radar", GetDefaultTriggers(DynamicHudElement.Radar));

            firstFrame = false;
        }

        private static void LoadTriggersForElement(
            CustomIVSave save,
            DynamicHudElement element,
            string key,
            IEnumerable<DynamicHudTrigger> defaultTriggers)
        {
            EnabledTriggers[element].Clear();
            string savedTriggers = save.GetValue(key, null);

            if (string.IsNullOrEmpty(savedTriggers))
            {
                foreach (var trigger in defaultTriggers)
                    EnabledTriggers[element].Add(trigger);
            }
            else
            {
                string[] parts = savedTriggers.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string part in parts)
                {
                    if (Enum.TryParse(part, out DynamicHudTrigger trigger))
                    {
                        EnabledTriggers[element].Add(trigger);
                    }
                }
            }
        }

        private static IEnumerable<DynamicHudTrigger> GetDefaultTriggers(DynamicHudElement element)
        {
            if (element == DynamicHudElement.Hud)
            {
                return new[]
                {
                    DynamicHudTrigger.OnFoot,
                    DynamicHudTrigger.Combat,
                    DynamicHudTrigger.Damage,
                    DynamicHudTrigger.Armed,
                    DynamicHudTrigger.Aiming,
                    DynamicHudTrigger.WeaponSwitch
                };
            }

            return new[] { DynamicHudTrigger.Vehicle };
        }

        private static bool ShouldShowElement(
            DynamicHudElement element,
            int currentTick,
            int currentWeaponType)
        {
            foreach (var trigger in EnabledTriggers[element])
            {
                if (EvaluateTrigger(
                    trigger,
                    currentTick,
                    currentWeaponType))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsEnabled(DynamicHudElement element, DynamicHudTrigger trigger)
        {
            return EnabledTriggers[element].Contains(trigger);
        }

        public static void Toggle(DynamicHudElement element, DynamicHudTrigger trigger)
        {
            if (!EnabledTriggers[element].Add(trigger))
                EnabledTriggers[element].Remove(trigger);
        }

        private static bool EvaluateTrigger(
            DynamicHudTrigger trigger,
            int currentTick,
            int currentWeaponType)
        {
            switch (trigger)
            {
                case DynamicHudTrigger.Combat:
                    return PlayerHelper.IsPlayerInOrNearCombat();

                case DynamicHudTrigger.Damage:
                    return PlayerHelper.HasPlayerBeenDamagedHealth()
                        || PlayerHelper.HasPlayerBeenDamagedArmor();

                case DynamicHudTrigger.Armed:
                    return currentWeaponType
                        != (int)eWeaponType.WEAPON_UNARMED;

                case DynamicHudTrigger.Aiming:
                    return PlayerHelper.IsAimKeyPressedOnController()
                        || WeaponHelpers.IsPlayerAiming()
                        || NativeControls.IsGameKeyPressed(0, GameKey.Aim)
                        || NativeControls.IsGameKeyPressed(0, GameKey.Attack);

                case DynamicHudTrigger.RadarZoom:
                    return NativeControls.IsGameKeyPressed(0, GameKey.RadarZoom);

                case DynamicHudTrigger.WeaponSwitch:
                    return (currentTick - lastWeaponSwitchTick) < weaponSwitchShowDurationMs;

                case DynamicHudTrigger.OnFoot:
                    return !IS_CHAR_IN_ANY_CAR(Main.PlayerHandle);

                case DynamicHudTrigger.Vehicle:
                    return IS_CHAR_IN_ANY_CAR(Main.PlayerHandle)
                        && !Main.PlayerVehicle.IsDead()
                        && Main.PlayerVehicle.IsDriver(Main.PlayerPed);
            }

            return false;
        }
    }
}
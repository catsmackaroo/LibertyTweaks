using CCL.GTAIV;
using DocumentFormat.OpenXml.EMMA;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Windows.Forms;
using static IVSDKDotNet.Native.Natives;

// Credits: catsmackaroo

namespace LibertyTweaks
{
    internal class WeaponSwapSlowTime
    {
        private static bool enable;
        private static float timescale;
        public static bool enableFOVChange;
        private static bool disableWithMelee;
        private static bool disableOnAim;
        private static bool disableOnShoot;
        private static float outofCombatDuration = 0.5f;
        private static float inCombatDuration = 1f;

        public static bool isRunning;
        private static bool wasInVehicle;

        private static DateTime? timeScaleResetTime;
        private static int previousWeapon;
        private static bool wasOnPhone;
        public static string section { get; private set; }

        private static DateTime? vehicleExitCooldownUntil;

        public static void Init(SettingsFile settings, string section)
        {
            WeaponSwapSlowTime.section = section;
            var name = "Weapon Swaps Slow Time";
            enable = settings.GetBoolean(section, name, false);
            timescale = settings.GetFloat(section, $"{name} - Timescale", 0.5f);
            enableFOVChange = settings.GetBoolean(section, $"{name} - FOV Change", false);
            disableWithMelee = settings.GetBoolean(section, $"{name} - Disable with Melee", false);
            disableOnAim = settings.GetBoolean(section, $"{name} - Disable on Aim", false);
            disableOnShoot = settings.GetBoolean(section, $"{name} - Disable on Shoot", false);
            outofCombatDuration = settings.GetFloat(section, $"{name} - Out of Combat Duration", 0.5f);
            inCombatDuration = settings.GetFloat(section, $"{name} - In Combat Duration", 1f);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable) return;
            var duration = outofCombatDuration;
            
            bool isInVehicle = IS_CHAR_IN_ANY_CAR(Main.PlayerHandle);

            if (wasInVehicle && !isInVehicle)
            {
                previousWeapon = WeaponHelpers.GetCurrentWeaponType();
                wasInVehicle = isInVehicle;
                vehicleExitCooldownUntil = DateTime.Now.AddMilliseconds(500);
                return;
            }

            if (vehicleExitCooldownUntil.HasValue && DateTime.Now < vehicleExitCooldownUntil.Value)
            {
                previousWeapon = WeaponHelpers.GetCurrentWeaponType();
                return;
            }
            else
            {
                vehicleExitCooldownUntil = null;
            }

            if (PlayerHelper.IsPlayerInOrNearCombat())
                duration = inCombatDuration;

            if (timeScaleResetTime.HasValue)
                isRunning = true;

            var currentWeapon = WeaponHelpers.GetCurrentWeaponType();
            if (currentWeapon != previousWeapon)
            {
                if (wasOnPhone)
                {
                    wasOnPhone = false;
                    previousWeapon = currentWeapon;
                    return;
                }
                previousWeapon = currentWeapon;
                NativeGame.TimeScale = timescale;
                timeScaleResetTime = DateTime.Now.AddSeconds(duration);
            }

            if (ShouldReset())
            {
                Reset();
            }
        }


        private static void Reset()
        {
            NativeGame.TimeScale = 1.0f;
            timeScaleResetTime = null;
            isRunning = false;
        }
        private static bool ShouldReset()
        {
            if (timeScaleResetTime.HasValue)
            {
                if (DateTime.Now >= timeScaleResetTime.Value)
                    return true;

                if (WeaponHelpers.GetCurrentWeaponType() == 46)
                {
                    wasOnPhone = true;
                    return true;
                }

                if (IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                    return true;

                if (disableOnAim)
                {
                    if (WeaponHelpers.IsPlayerAiming())
                        return true;

                    if (NativeControls.IsGameKeyPressed(0, GameKey.Aim) || NativeControls.IsGameKeyPressed(0, GameKey.Attack) || PlayerHelper.IsAimKeyPressedOnController())
                        return true;
                }

                if (disableOnShoot)
                {
                    if (IS_CHAR_SHOOTING(Main.PlayerHandle)) return true;
                }

                if (NativeGame.IsScriptRunning("gunlockup") ||
                    NativeGame.IsScriptRunning("gunlockupct"))
                {
                    return true;
                }

                if (IS_CHAR_DEAD(Main.PlayerHandle))
                    return true;

                var info = WeaponHelpers.GetCurrentWeaponInfo();

                if (disableWithMelee)
                {
                    if (!info.WeaponFlags.Gun && info.WeaponSlot != 8) return true;
                }
            }

            return false;
        }
    }
}

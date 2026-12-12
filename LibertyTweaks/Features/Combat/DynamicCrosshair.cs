using System;
using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class DynamicCrosshair
    {
        private static bool enable;
        private static bool enableComplexInCar;
        private static DateTime lastNotAimingTime;

        private static string Section { get; set; }
        public static void Init(SettingsFile settings, string section)
        {
            DynamicCrosshair.Section = section;
            enable = settings.GetBoolean(section, "Dynamic Crosshair", false);
            enableComplexInCar = settings.GetBoolean(section, "Dynamic Crosshair - Complex Crosshair In Car", false);

            if (enable)
                Main.Log("script initialized...");

            lastNotAimingTime = DateTime.MinValue;
        }

        public static void Tick()
        {
            if (!enable) return;

            var currentWeaponTargetSetting = IVMenuManager.GetSetting(IVSDKDotNet.Enums.eSettings.SETTING_WEAPON_TARGET);

            if (PlayerHelper.IsPlayerAimingAtAnyChar() || WeaponHelpers.GetCurrentWeaponInfo().WeaponSlot == 1 || WeaponHelpers.GetCurrentWeaponInfo().WeaponSlot == 0 || (enableComplexInCar && ShouldUseComplexInCar()))
            {
                if (currentWeaponTargetSetting == 0)
                {
                    IVMenuManager.SetSetting(IVSDKDotNet.Enums.eSettings.SETTING_WEAPON_TARGET, 1);
                }

                lastNotAimingTime = DateTime.MinValue;
            }
            else
            {
                if (lastNotAimingTime == DateTime.MinValue)
                {
                    lastNotAimingTime = DateTime.Now;
                }
                else if ((DateTime.Now - lastNotAimingTime).TotalMilliseconds >= 50)
                {
                    if (currentWeaponTargetSetting == 1)
                    {
                        IVMenuManager.SetSetting(IVSDKDotNet.Enums.eSettings.SETTING_WEAPON_TARGET, 0);
                    }
                }
            }
        }

        private static bool ShouldUseComplexInCar()
        {
            if (!IS_CHAR_IN_ANY_CAR(Main.PlayerHandle)) return false;

            if (enableComplexInCar)
            {
                return true;
            }

            return false;
        }
    }
}

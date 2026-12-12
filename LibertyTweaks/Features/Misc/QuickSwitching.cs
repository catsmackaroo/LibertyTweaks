using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class QuickSwitching
    {
        private static bool enable;
        private static int lastWeapon = 0;

        private static DateTime lastProcessTime = DateTime.MinValue;
        private static readonly TimeSpan delay = TimeSpan.FromMilliseconds(250);
        public static string section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            QuickSwitching.section = section;
            enable = settings.GetBoolean(section, "Quick Switching", false);

            if (enable)
                Main.Log("script initialized...");

        }

        public static void Tick()
        {
            var time = Main.PlayerPed.GetAnimationController().GetCurrentAnimationTime("gun@rocket", "fire");
            if (!enable || IS_CHAR_IN_ANY_CAR(Main.PlayerHandle) || time >= 0.8 || !CanSwitch()) return;

            if (DateTime.Now - lastProcessTime >= delay)
            {
                //foreach (MiscHelpers.ExtraGameKey extraKey in Enum.GetValues(typeof(MiscHelpers.ExtraGameKey)))
                //{
                //    if (NativeControls.IsGameKeyPressed(0, (GameKey)extraKey))
                //    {
                //        if (MiscHelpers.ExtraGameKeyToSlot.TryGetValue(extraKey, out int slotIndex))
                //        {
                //            GET_CHAR_WEAPON_IN_SLOT(Main.PlayerHandle, slotIndex, out int weaponInSlot, out _, out _);
                //            if (weaponInSlot != 0)
                //            {
                //                SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), false);
                //                SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), true);

                //                SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, weaponInSlot, true);
                //                return;
                //            }
                //        }
                //    }
                //}

                GET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, out int currentWeapon);

                if (currentWeapon != lastWeapon)
                {
                    SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, currentWeapon, true);
                    lastWeapon = currentWeapon;
                    lastProcessTime = DateTime.Now;
                }

                //if (NativeControls.MouseWheel > 0)
                //{
                //    SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), false);
                //    SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), true);
                //    int nextWeapon = WeaponHelpers.GetNextWeaponAsInt();

                //    SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, nextWeapon, true);
                //    lastProcessTime = DateTime.Now;
                //}

                //if (NativeControls.MouseWheel < 0)
                //{
                //    SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), false);
                //    SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), true);
                //    int lastWeapon = WeaponHelpers.GetPreviousWeaponAsInt();
                //    SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, lastWeapon, true);
                //    lastProcessTime = DateTime.Now;
                //}
            }
        }

        private static bool CanSwitch()
        {
            var isNotAiming = !PlayerHelper.IsAimKeyPressedOnController() || NativeControls.IsGameKeyPressed(0, GameKey.Attack) || NativeControls.IsGameKeyPressed(0, GameKey.Aim);

            if (isNotAiming)
                return true;

            if (isNotAiming)
                return true;

            if (!WeaponHelpers.IsPlayerAiming())
                return true;

            return false;
        }
    }
}

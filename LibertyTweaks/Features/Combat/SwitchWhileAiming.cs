using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using static IVSDKDotNet.Native.Natives;

// UNARMED - 1
// MELEE - 2
// HANDGUN - 3
// SHOTGUN - 4
// SMG - 5
// AR - 6
// SNIPER - 7
// HEAVY WEAPON - 8
// GRENADE - 9
// SPECIAL - 0

namespace LibertyTweaks
{
    internal class SwitchWhileAiming
    {
        private static bool enable;
        private static bool enableQuickSwitch;

        private static DateTime lastProcessTime = DateTime.MinValue;
        private static readonly TimeSpan delay = TimeSpan.FromMilliseconds(250);
        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            SwitchWhileAiming.section = section;
            enable = settings.GetBoolean(section, "Switch Weapons While Aiming", false);
            enableQuickSwitch = settings.GetBoolean(section, "Switch Weapons While Aiming - Quick Switch", false);

            if (enable)
            {
                Main.Log("script initialized...");

                if (enableQuickSwitch)
                {
                    Main.Log("Quick Switching enabled...");
                }
            }
        }

        public static void Tick()
        {
            var time = Main.PlayerPed.GetAnimationController().GetCurrentAnimationTime("gun@rocket", "fire");
            if (!enable || IS_CHAR_IN_ANY_CAR(Main.PlayerHandle) || time >= 0.8 || !CanSwitch()) return;

            if (NativeControls.MouseWheel != 0)
                return;

            if (DateTime.Now - lastProcessTime >= delay)
            {
                foreach (MiscHelpers.ExtraGameKey extraKey in Enum.GetValues(typeof(MiscHelpers.ExtraGameKey)))
                {
                    if (NativeControls.IsGameKeyPressed(0, (GameKey)extraKey))
                    {
                        if (MiscHelpers.ExtraGameKeyToSlot.TryGetValue(extraKey, out int slotIndex))
                        {
                            GET_CHAR_WEAPON_IN_SLOT(Main.PlayerHandle, slotIndex, out int weaponInSlot, out _, out _);
                            if (weaponInSlot != 0)
                            {
                                SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), false);
                                SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), true);

                                if (enableQuickSwitch)
                                {
                                    SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, weaponInSlot, true);
                                }
                                else
                                {
                                    GIVE_DELAYED_WEAPON_TO_CHAR(Main.PlayerHandle, weaponInSlot, 1, true);
                                    ADD_AMMO_TO_CHAR(Main.PlayerHandle, weaponInSlot, -1);
                                }
                                lastProcessTime = DateTime.Now;
                                return;
                            }
                        }
                    }
                }


                if (NativeControls.IsGameKeyPressed(0, GameKey.NextWeapon))
                {
                    SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), false);
                    SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), true);
                    int nextWeapon = WeaponHelpers.GetNextWeaponAsInt();

                    if (enableQuickSwitch)
                    {
                        SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, nextWeapon, true);
                    }
                    else
                    {
                        GIVE_DELAYED_WEAPON_TO_CHAR(Main.PlayerHandle, nextWeapon, 1, true);
                        ADD_AMMO_TO_CHAR(Main.PlayerHandle, nextWeapon, -1);
                    }
                    lastProcessTime = DateTime.Now;
                }
                
                if (NativeControls.IsGameKeyPressed(0, GameKey.LastWeapon))
                {
                    SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), false);
                    SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), true);
                    int lastWeapon = WeaponHelpers.GetPreviousWeaponAsInt();

                    if (enableQuickSwitch)
                    {
                        SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, lastWeapon, true);
                    }
                    else
                    {
                        GIVE_DELAYED_WEAPON_TO_CHAR(Main.PlayerHandle, lastWeapon, 1, true);
                        ADD_AMMO_TO_CHAR(Main.PlayerHandle, lastWeapon, -1);
                    }
                    lastProcessTime = DateTime.Now;
                }
            }
        }

        private static bool CanSwitch()
        {
            var isHoldingAim = PlayerHelper.IsAimKeyPressedOnController() || NativeControls.IsGameKeyPressed(0, GameKey.Attack) || NativeControls.IsGameKeyPressed(0, GameKey.Aim);
            var isHolstering = WeaponHelpers.IsPlayerHolstering() || WeaponHelpers.IsPlayerUnHolstering();

            if (isHoldingAim)
                return true;

            if (isHoldingAim && isHolstering)
                return true;

            if (WeaponHelpers.IsPlayerAiming())
                return true;

            return false;
        }
    }
}

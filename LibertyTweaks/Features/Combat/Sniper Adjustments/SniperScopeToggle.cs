using CCL.GTAIV;
using IVSDKDotNet;
using System;
using System.Collections.Generic;
using System.Windows.Forms;
using static IVSDKDotNet.Native.Natives;

// Credits: catsmackaroo

namespace LibertyTweaks
{
    internal class SniperScopeToggle
    {
        private static bool enable;
        private static bool enableToggleOnDamage;
        private static bool isFpEnabled;
        private static DateTime lastToggleTime;
        private static TimeSpan toggleCooldown = TimeSpan.FromMilliseconds(500);

        private static List<int> addedWeapons = new List<int>
        {

        };
        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            SniperScopeToggle.section = section;
            enable = settings.GetBoolean(section, "Toggle Sniper Scope", false);
            enableToggleOnDamage = settings.GetBoolean(section, "Toggle Sniper Scope On Health Damage", false);

            addedWeapons.Clear();
            string weaponsString = settings.GetValue(section, "Toggle Sniper Scope - Added Weapons", "");
            if (!string.IsNullOrWhiteSpace(weaponsString))
            {
                string[] weaponIds = weaponsString.Split(',');
                foreach (var id in weaponIds)
                {
                    if (int.TryParse(id.Trim(), out int weaponId))
                        addedWeapons.Add(weaponId);
                }
            }

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable) return;
            int currentWeapon = WeaponHelpers.GetCurrentWeaponType();
            if (currentWeapon == (int)IVSDKDotNet.Enums.eWeaponType.WEAPON_M40A1
                || currentWeapon == (int)IVSDKDotNet.Enums.eWeaponType.WEAPON_SNIPERRIFLE
                || currentWeapon == (int)IVSDKDotNet.Enums.eWeaponType.WEAPON_EPISODIC_15
                || addedWeapons.Contains(currentWeapon))
            {
                if (NativeControls.IsGameKeyPressed(0, GameKey.Aim) 
                    || NativeControls.IsGameKeyPressed(0, GameKey.Attack)
                    || PlayerHelper.IsAimKeyPressedOnController())
                {
                    // manual toggle
                    if (DateTime.Now - lastToggleTime > toggleCooldown)
                    {
                        if (NativeControls.IsGameKeyPressed(0, GameKey.LookBehind) || IS_USING_CONTROLLER() && NativeControls.IsGameKeyPressed(0, GameKey.SeekCover))
                        {
                            Process();
                        }
                    }

                    // toggle on damage
                    if (enableToggleOnDamage) 
                    {
                        isFpEnabled = IVWeaponInfo.GetWeaponInfo((uint)currentWeapon).WeaponFlags.FirstPerson;
                        if (PlayerHelper.HasPlayerBeenDamagedHealth() && isFpEnabled)
                        {
                            Process();
                        }
                    }
                }
            }
        }
        private static void Process()
        {
            int currentWeapon = WeaponHelpers.GetCurrentWeaponType();
            isFpEnabled = IVWeaponInfo.GetWeaponInfo((uint)currentWeapon).WeaponFlags.FirstPerson;

            if (isFpEnabled)
                IVWeaponInfo.GetWeaponInfo((uint)currentWeapon).WeaponFlags.FirstPerson = false;
            else
                IVWeaponInfo.GetWeaponInfo((uint)currentWeapon).WeaponFlags.FirstPerson = true;

            SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), false);

            Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(0.08), "Main", () =>
            {
                SET_PLAYER_CONTROL((int)GET_PLAYER_ID(), true);
            });

            IVWeaponInfo.GetWeaponInfo((uint)currentWeapon).Accuracy = 0;
            IVWeaponInfo.GetWeaponInfo((uint)currentWeapon).Damage = IVWeaponInfo.GetWeaponInfo((uint)currentWeapon).DamageFPS;

            lastToggleTime = DateTime.Now;
        }
    }
}
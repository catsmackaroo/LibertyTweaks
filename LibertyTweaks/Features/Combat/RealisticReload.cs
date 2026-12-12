using System;
using System.Collections.Generic;
using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class RealisticReload
    {
        public static bool enable;
        private static DateTime lastShotTime = DateTime.MinValue;
        private const int ReloadDelayMs = 100;

        private static readonly HashSet<int> ExcludedWeapons = new HashSet<int>
        {
            (int)eWeaponType.WEAPON_SHOTGUN,
            (int)eWeaponType.WEAPON_BARETTA,
            (int)eWeaponType.WEAPON_EPISODIC_11,
            (int)eWeaponType.WEAPON_EPISODIC_10,
            (int)eWeaponType.WEAPON_EPISODIC_2,
            (int)eWeaponType.WEAPON_EPISODIC_6
        };

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            RealisticReload.Section = section;
            enable = settings.GetBoolean(section, "Reload Depletes Mag", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            TrackShooting();
            HandleRealisticReload();
        }

        private static void TrackShooting()
        {
            if (IS_CHAR_SHOOTING(Main.PlayerHandle))
            {
                lastShotTime = DateTime.UtcNow;
            }
        }

        private static void HandleRealisticReload()
        {
            if (WeaponHelpers.IsHoldingGun() && Main.PlayerPed.RagdollStatus == 2 && !WeaponHelpers.FiringWeapon())
            {
                if ((DateTime.UtcNow - lastShotTime).TotalMilliseconds >= ReloadDelayMs)
                {
                    if (NativeControls.IsGameKeyPressed(0, GameKey.Reload))
                    {
                        PerformBasicRealReload();
                    }
                }
            }
        }

        private static void PerformBasicRealReload()
        {
            int currentWeapon = WeaponHelpers.GetCurrentWeaponType();
            if (ExcludedWeapons.Contains(currentWeapon) || !WeaponHelpers.CanReload())
                return;

            GET_AMMO_IN_CLIP(Main.PlayerHandle, currentWeapon, out int ammoInClip);
            GET_AMMO_IN_CHAR_WEAPON(Main.PlayerHandle, currentWeapon, out int totalAmmo);
            GET_MAX_AMMO_IN_CLIP(Main.PlayerHandle, currentWeapon, out int maxClipAmmo);

            // Reserve check: do not discard if current clip represents all remaining ammo
            int reserveAmmo = totalAmmo - ammoInClip;
            if (ammoInClip > 0 && reserveAmmo > 0 && totalAmmo > maxClipAmmo)
            {
                SET_AMMO_IN_CLIP(Main.PlayerHandle, currentWeapon, 0);
            }
        }
    }
}
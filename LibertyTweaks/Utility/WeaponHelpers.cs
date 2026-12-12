using CCL.GTAIV;
using DocumentFormat.OpenXml.Drawing.Diagrams;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    public enum WeaponGroup
    {
        SmallPistol = 5,
        HeavyPistol = 6,
        SMG = 8,
        Shotgun = 9,
        AssaultRifle = 10,
        Sniper = 11,
        Heavy = 12,
        Thrown = 13
    }

    public enum VanillaGuns
    {
        WEAPON_GRENADE,
        WEAPON_MOLOTOV,
        WEAPON_ROCKET,
        WEAPON_PISTOL,
        WEAPON_DEAGLE,
        WEAPON_SHOTGUN,
        WEAPON_BARETTA,
        WEAPON_MICRO_UZI,
        WEAPON_MP5,
        WEAPON_AK47,
        WEAPON_M4,
        WEAPON_SNIPERRIFLE,
        WEAPON_M40A1,
        WEAPON_RLAUNCHER,
        WEAPON_MINIGUN,
        WEAPON_EPISODIC_1,
        WEAPON_EPISODIC_2,
        WEAPON_EPISODIC_3,
        WEAPON_EPISODIC_4,
        WEAPON_EPISODIC_5,
        WEAPON_EPISODIC_6,
        WEAPON_EPISODIC_7,
        WEAPON_EPISODIC_8,
        WEAPON_EPISODIC_9,
        WEAPON_EPISODIC_10,
        WEAPON_EPISODIC_11,
        WEAPON_EPISODIC_12,
        WEAPON_EPISODIC_13,
        WEAPON_EPISODIC_14,
        WEAPON_EPISODIC_15,
        WEAPON_EPISODIC_16,
        WEAPON_EPISODIC_17,
        WEAPON_EPISODIC_18,
        WEAPON_EPISODIC_19,
        WEAPON_EPISODIC_20,
        WEAPON_EPISODIC_21,
        WEAPON_EPISODIC_22,
        WEAPON_EPISODIC_23,
        WEAPON_EPISODIC_24,
    }

    public class WeaponHelpers
    {
        public static readonly Dictionary<eWeaponType, string> WeaponDisplayNames = new Dictionary<eWeaponType, string>
        {
            { (eWeaponType)0, "Unarmed" },
            { (eWeaponType)1, "Baseball Bat" },
            { (eWeaponType)2, "Pool Cue" },
            { (eWeaponType)3, "Knife" },
            { (eWeaponType)4, "Grenade" },
            { (eWeaponType)5, "Molotov" },
            { (eWeaponType)6, "Rocket" },
            { (eWeaponType)7, "Pistol" },
            { (eWeaponType)8, "Unused 0" },
            { (eWeaponType)9, "Deagle" },
            { (eWeaponType)10, "Shotgun" },
            { (eWeaponType)11, "Baretta" },
            { (eWeaponType)12, "Micro Uzi" },
            { (eWeaponType)13, "MP5" },
            { (eWeaponType)14, "AK-47" },
            { (eWeaponType)15, "M4" },
            { (eWeaponType)16, "Sniper Rifle" },
            { (eWeaponType)17, "M40A1" },
            { (eWeaponType)18, "Rocket Launcher" },
            { (eWeaponType)19, "Flamethrower" },
            { (eWeaponType)20, "Minigun" },
            { (eWeaponType)21, "Grenade Launcher" },
            { (eWeaponType)22, "Assault Shotgun" },
            { (eWeaponType)23, "Unused 3" },
            { (eWeaponType)24, "Broken Pool Cue" },
            { (eWeaponType)25, "Grenade Launcher Grenade" },
            { (eWeaponType)26, "Sawn-Off Shotgun" },
            { (eWeaponType)27, "Automatic Pistol" },
            { (eWeaponType)28, "Pipe Bomb" },
            { (eWeaponType)29, "Pistol .44" },
            { (eWeaponType)30, "AA12 Explosive Shells" },
            { (eWeaponType)31, "AA12" },
            { (eWeaponType)32, "P90" },
            { (eWeaponType)33, "Golden Uzi" },
            { (eWeaponType)34, "M249" },
            { (eWeaponType)35, "Advanced Sniper" },
            { (eWeaponType)36, "Sticky Bomb" }
        };

        private static readonly List<string> addonAnimGroups = new List<string>();

        private static readonly string[] VanillaReloadAnimGroups = new string[]
        {
            "gun@handgun",
            "gun@deagle",
            "gun@cz75",
            "gun@44A",
            "gun@baretta",
            "gun@shotgun",
            "gun@aa12",
            "gun@test_gun",
            "gun@sawnoff",
            "gun@uzi",
            "gun@mp5k",
            "gun@p90",
            "gun@gold_uzi",
            "gun@ak47",
            "gun@m249",
            "gun@rifle",
            "gun@dsr1",
            "gun@rocket",
            "gun@grnde_launch"
        };

        public static void InitAddonAnims(SettingsFile settings)
        {
            string[] animGroups = settings.GetValue("LIBERTY TWEAKS", "Addon Anim Groups", "").Split(',');

            addonAnimGroups.Clear();
            addonAnimGroups.AddRange(animGroups);

            foreach (var group in addonAnimGroups)
            {
                if (!string.IsNullOrWhiteSpace(group))
                {
                    Main.Log($"Registering {group} to addon anim groups.");
                }
            }
        }

        private static bool IsPlayingReloadAnim(string animGroup)
        {
            var animController = Main.PlayerPed.GetAnimationController();
            if (IS_CHAR_DUCKING(Main.PlayerHandle))
            {
                return animController.IsPlaying(animGroup, "reload_crouch");
            }

            return animController.IsPlaying(animGroup, "reload") ||
                   animController.IsPlaying(animGroup, "p_load");
        }

        public static bool IsAddonWeaponReloading()
        {
            foreach (var group in addonAnimGroups)
            {
                if (!string.IsNullOrWhiteSpace(group) && IsPlayingReloadAnim(group))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsHandgunReloading() => IsPlayingReloadAnim("gun@handgun");
        public static bool IsDeagleReloading() => IsPlayingReloadAnim("gun@deagle");
        public static bool IsCzReloading() => IsPlayingReloadAnim("gun@cz75");
        public static bool Is44Reloading() => IsPlayingReloadAnim("gun@44A");
        public static bool IsBarettaReloading() => IsPlayingReloadAnim("gun@baretta");
        public static bool IsShotgunReloading() => IsPlayingReloadAnim("gun@shotgun");
        public static bool IsAA12Reloading() => IsPlayingReloadAnim("gun@aa12");
        public static bool IsStreetReloading() => IsPlayingReloadAnim("gun@test_gun");
        public static bool IsSawnReloading() => IsPlayingReloadAnim("gun@sawnoff");
        public static bool IsUziReloading() => IsPlayingReloadAnim("gun@uzi");
        public static bool IsMp5Reloading() => IsPlayingReloadAnim("gun@mp5k");
        public static bool IsP90Reloading() => IsPlayingReloadAnim("gun@p90");
        public static bool IsGoldUziReloading() => IsPlayingReloadAnim("gun@gold_uzi");
        public static bool IsAk47Reloading() => IsPlayingReloadAnim("gun@ak47");
        public static bool IsLmgReloading() => IsPlayingReloadAnim("gun@m249");
        public static bool IsRifleReloading() => IsPlayingReloadAnim("gun@rifle");
        public static bool IsDsrReloading() => IsPlayingReloadAnim("gun@dsr1");
        public static bool IsRPGReloading() => IsPlayingReloadAnim("gun@rocket");
        public static bool IsGLauncherReloading() => IsPlayingReloadAnim("gun@grnde_launch");

        public static bool IsReloading()
        {
            return GetReloadingAnimGroup() != null || IsAddonWeaponReloading();
        }

        public static string GetReloadingAnimGroup()
        {
            for (int i = 0; i < VanillaReloadAnimGroups.Length; i++)
            {
                if (IsPlayingReloadAnim(VanillaReloadAnimGroups[i]))
                    return VanillaReloadAnimGroups[i];
            }
            return null;
        }

        public static float GetShotgunReloadAnimTime()
        {
            var animController = Main.PlayerPed.GetAnimationController();
            bool isPlayerDucking = IS_CHAR_DUCKING(Main.PlayerHandle);

            string[] shotgunGroups = new string[] { "gun@baretta", "gun@shotgun", "gun@aa12", "gun@test_gun", "gun@sawnoff" };

            foreach (var group in shotgunGroups)
            {
                if (IsPlayingReloadAnim(group))
                {
                    if (isPlayerDucking)
                        return animController.GetCurrentAnimationTime(group, "reload_crouch");

                    if (animController.IsPlaying(group, "p_load"))
                        return animController.GetCurrentAnimationTime(group, "p_load");

                    return animController.GetCurrentAnimationTime(group, "reload");
                }
            }

            return 0.0f;
        }

        public static bool FiringWeapon() => (IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebylow", "ds_aim_loop") || FiringWeaponBike() || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebylow", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebystd", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebystd", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebystd", "bl_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebylow_conv", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebytruck", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebytruck", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebytruck", "bl_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyvan", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyvan", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyvan", "bl_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebytruck", "br_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyairtug", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyairtug", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebystd", "br_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyvan", "br_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyboat_spee", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyboat_spee", "ps_aim_loop_1h") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyboat_stnd", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyboat_stnd", "ps_aim_loop_1h") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyboat_stnd", "bl_aim_loop_1h") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyboat_stnd", "br_aim_loop_1h") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyboat_big", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyheli", "ps_aim_loop_1h") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyheli", "bl_aim_loop_1h") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyheli", "br_aim_loop_1h") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyboat_spees", "ps_aim_loop_1h") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyboat_stnds", "bl_aim_loop_1h") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyboat_stnds", "br_aim_loop_1h") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyheli", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyheli", "bl_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebyheli", "br_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@driveby_teststd", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@driveby_teststd", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@driveby_teststd", "bl_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@driveby_teststd", "br_aim_loop"));
        public static bool FiringWeaponBike() => (IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybike_chop", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybike_chop", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybike_dirt", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybike_dirt", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybike_free", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybike_free", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybike_scot", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybike_scot", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybike_spt", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybike_spt", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybk_chop_s", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybk_chop_s", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybk_dirt_s", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybk_dirt_s", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybk_free_s", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybk_free_s", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybk_scot_s", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybk_scot_s", "ps_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybk_spt_s", "ds_aim_loop") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "veh@drivebybk_spt_s", "ps_aim_loop"));

        public static bool IsPlayerAiming()
        {
            if (IS_USING_CONTROLLER() && !PlayerHelper.IsAimKeyPressedOnController()) return false;

            string[] predefinedAnimations = new string[]
            {
                "gun@handgun|fire", "gun@handgun|fire_crouch",
                "gun@deagle|fire", "gun@deagle|fire_crouch",
                "gun@uzi|fire", "gun@uzi|fire_crouch",
                "gun@mp5k|fire", "gun@mp5k|fire_crouch",
                "gun@sawnoff|fire", "gun@sawnoff|fire_crouch",
                "gun@shotgun|fire", "gun@shotgun|fire_crouch",
                "gun@baretta|fire", "gun@baretta|fire_crouch",
                "gun@cz75|fire", "gun@cz75|fire_crouch",
                "gun@grnde_launch|fire", "gun@grnde_launch|fire_crouch",
                "gun@p90|fire", "gun@p90|fire_crouch",
                "gun@gold_uzi|fire", "gun@gold_uzi|fire_crouch",
                "gun@aa12|fire", "gun@aa12|fire_crouch",
                "gun@44a|fire", "gun@44a|fire_crouch",
                "gun@ak47|fire", "gun@ak47|fire_crouch", "gun@ak47|fire_up", "gun@ak47|fire_down",
                "gun@test_gun|fire", "gun@test_gun|fire_crouch", "gun@test_gun|fire_up", "gun@test_gun|fire_down",
                "gun@m249|fire", "gun@m249|fire_crouch", "gun@m249|fire_up", "gun@m249|fire_down",
                "gun@rifle|fire", "gun@rifle|fire_crouch", "gun@rifle|fire_alt", "gun@rifle|fire_crouch_alt",
                "gun@dsr1|fire", "gun@dsr1|fire_crouch", "gun@dsr1|fire_alt", "gun@dsr1|fire_crouch_alt",
                "gun@rocket|fire", "gun@rocket|fire_crouch"
            };

            List<string> combinedAnimations = new List<string>(predefinedAnimations);
            foreach (var group in addonAnimGroups)
            {
                combinedAnimations.Add($"{group}|fire");
                combinedAnimations.Add($"{group}|fire_crouch");
            }

            foreach (var anim in combinedAnimations)
            {
                var parts = anim.Split('|');
                if (IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, parts[0], parts[1]))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool HasCarBeenDamagedByAnyWeapon(IVVehicle vehicleIV)
        {
            foreach (eWeaponType weapon in Enum.GetValues(typeof(VanillaGuns)))
            {
                if (HAS_CAR_BEEN_DAMAGED_BY_WEAPON(vehicleIV.GetHandle(), (int)weapon))
                {
                    return true;
                }
            }
            return false;
        }

        public static int GetCurrentWeaponType()
        {
            GET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, out int pWeapon);
            return pWeapon;
        }

        public static IVWeaponInfo GetCurrentWeaponInfo()
        {
            return IVWeaponInfo.GetWeaponInfo((uint)GetCurrentWeaponType());
        }

        public static WeaponGroup GetCurrentWeaponGroup()
        {
            return (WeaponGroup)GetCurrentWeaponInfo().Group;
        }

        public static bool IsTryingToDriveBy()
        {
            if (Main.PlayerPed.PlayerInfo.CanDoDriveby == 0) return false;

            if (IS_USING_CONTROLLER() && IsDrivebying()) return true;

            if (!IS_USING_CONTROLLER())
            {
                if (IsHoldingGun() && NativeControls.IsGameKeyPressed(0, GameKey.Aim)
                || IsHoldingGun() && NativeControls.IsGameKeyPressed(0, GameKey.Attack))
                {
                    return true;
                }
            }

            return false;
        }

        public static List<eWeaponType> GetWeaponInventory(bool IncludeMelee)
        {
            List<eWeaponType> inventory = new List<eWeaponType>();

            for (int i = 0; i <= 8; i++)
            {
                GET_CHAR_WEAPON_IN_SLOT(Main.PlayerHandle, i, out int weaponInSlot, out _, out _);
                if (weaponInSlot == 0) continue;

                var info = IVWeaponInfo.GetWeaponInfo((uint)weaponInSlot);
                if (info == null) continue;

                if (info.FireType != 0 || IncludeMelee)
                {
                    inventory.Add((eWeaponType)weaponInSlot);
                }
            }

            return inventory;
        }

        public static void PrintWeaponInventory()
        {
            List<eWeaponType> inventory = GetWeaponInventory(true);

            Main.Log("Player's Weapon Inventory:");
            foreach (eWeaponType weapon in inventory)
                Main.Log($"- {weapon}");
        }

        public static Dictionary<eWeaponType, int> GetWeaponAmmoCounts()
        {
            Dictionary<eWeaponType, int> ammoCounts = new Dictionary<eWeaponType, int>();

            foreach (eWeaponType weapon in GetWeaponInventory(false))
            {
                GET_AMMO_IN_CHAR_WEAPON(Main.PlayerHandle, (int)weapon, out int ammo);
                ammoCounts[weapon] = ammo;
            }

            return ammoCounts;
        }

        public static int GetSpecificWeaponAmmo(eWeaponType eWeaponType)
        {
            Dictionary<eWeaponType, int> ammoCounts = GetWeaponAmmoCounts();
            if (ammoCounts.ContainsKey(eWeaponType))
                return ammoCounts[eWeaponType];
            else
                return 0;
        }

        public static bool CanReload()
        {
            GET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, out int currentWeapon);
            GET_AMMO_IN_CLIP(Main.PlayerHandle, currentWeapon, out int clipAmmo);
            GET_MAX_AMMO_IN_CLIP(Main.PlayerHandle, currentWeapon, out int clipAmmoMax);

            return clipAmmo < clipAmmoMax && clipAmmo > 0;
        }

        public static bool IsHoldingGun()
        {
            return GetCurrentWeaponInfo().WeaponFlags.Gun;
        }

        public static eWeaponType GetNextAvailableWeapon()
        {
            eWeaponType currentWeapon = (eWeaponType)GetCurrentWeaponType();
            List<eWeaponType> inventory = GetWeaponInventory(false);

            if (inventory.Count == 0)
                return eWeaponType.WEAPON_UNARMED;

            int currentIndex = inventory.IndexOf(currentWeapon);
            int nextIndex = (currentIndex + 1) % inventory.Count;

            return inventory[nextIndex];
        }

        public static eWeaponType GetPreviousAvailableWeapon()
        {
            eWeaponType currentWeapon = (eWeaponType)GetCurrentWeaponType();
            List<eWeaponType> inventory = GetWeaponInventory(false);

            if (inventory.Count == 0)
                return eWeaponType.WEAPON_UNARMED;

            int currentIndex = inventory.IndexOf(currentWeapon);
            int previousIndex = (currentIndex - 1 + inventory.Count) % inventory.Count;

            return inventory[previousIndex];
        }

        public static int GetNextWeaponAsInt()
        {
            List<eWeaponType> inventory = GetWeaponInventory(false);

            if (inventory.Count == 0)
                return 0;

            int currentWeapon = GetCurrentWeaponType();
            int currentIndex = inventory.FindIndex(weapon => (int)weapon == currentWeapon);
            int nextIndex = (currentIndex + 1) % inventory.Count;

            return (int)inventory[nextIndex];
        }

        public static int GetPreviousWeaponAsInt()
        {
            List<eWeaponType> inventory = GetWeaponInventory(false);

            if (inventory.Count == 0)
                return 0;

            int currentWeapon = GetCurrentWeaponType();
            int currentIndex = inventory.FindIndex(weapon => (int)weapon == currentWeapon);
            int previousIndex = (currentIndex - 1 + inventory.Count) % inventory.Count;

            return (int)inventory[previousIndex];
        }

        public static bool IsPlayerBlindfiring()
        {
            if (!IS_PED_IN_COVER(Main.PlayerHandle))
                return false;

            string[] animGroups = new string[]
            {
                "cover_l_high_centre", "cover_l_high_corner", "cover_r_high_corner", "cover_r_high_centre",
                "cover_l_low_centre", "cover_l_low_corner", "cover_r_low_corner", "cover_r_low_centre"
            };

            string[] animNames = new string[]
            {
                "pistol_blindfire", "rifle_blindfire", "ak47_blindfire",
                "rocket_blindfire", "shotgun_blindfire", "uzi_blindfire"
            };

            foreach (var group in animGroups)
            {
                foreach (var name in animNames)
                {
                    if (IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, group, name))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static (string animGroup, string animName) GetCurrentPlayerWeaponAnim()
        {
            string[] predefinedAnimGroups = new string[]
            {
                "veh@drivebylow", "veh@drivebystd", "veh@drivebytruck", "veh@drivebyvan",
                "gun@handgun", "gun@deagle", "gun@uzi", "gun@mp5k", "gun@sawnoff", "gun@shotgun",
                "gun@baretta", "gun@cz75", "gun@grnde_launch", "gun@p90", "gun@gold_uzi",
                "gun@aa12", "gun@44a", "gun@ak47", "gun@test_gun", "gun@m249", "gun@rifle",
                "gun@dsr1", "cover_l_high_corner", "cover_l_low_corner", "cover_r_high_corner", "cover_r_low_corner",
                "jump_std", "jump_rifle"
            };

            string[] animGroups = new string[predefinedAnimGroups.Length + addonAnimGroups.Count];
            predefinedAnimGroups.CopyTo(animGroups, 0);
            addonAnimGroups.ToArray().CopyTo(animGroups, predefinedAnimGroups.Length);

            string[] animNames = new string[]
            {
                "ds_aim_in", "ds_aim_loop", "ds_aim_out", "fire", "fire_crouch", "holster", "holster_2_aim", "holster_crouch",
                "unholster", "unholster_crouch", "fire_up", "fire_down", "fire_alt", "fire_crouch_alt", "holster_up", "holster_down",
                "unholster_up", "unholster_down", "unholster_alt", "unholster_crouch_alt", "pistol_blindfire", "rifle_blindfire",
                "ak47_blindfire", "rocket_blindfire", "shotgun_blindfire", "jump_inair_l", "jump_inair_r", "reload", "reload_crouch", "p_load"
            };

            foreach (var group in animGroups)
            {
                foreach (var name in animNames)
                {
                    if (IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, group, name))
                    {
                        return (group, name);
                    }
                }
            }

            return (null, null);
        }

        public static bool IsDrivebying()
        {
            if (Main.PlayerPed.PlayerInfo.CanDoDriveby == 0) return false;

            string[] animations = new string[]
            {
                "veh@drivebylow|ds_aim_in", "veh@drivebylow|ds_aim_loop", "veh@drivebylow|ds_aim_out",
                "veh@drivebystd|ds_aim_in", "veh@drivebystd|ds_aim_loop", "veh@drivebystd|ds_aim_out",
                "veh@drivebytruck|ds_aim_in", "veh@drivebytruck|ds_aim_loop", "veh@drivebytruck|ds_aim_out",
                "veh@drivebyvan|ds_aim_in", "veh@drivebyvan|ds_aim_loop", "veh@drivebyvan|ds_aim_out"
            };

            foreach (var anim in animations)
            {
                var parts = anim.Split('|');
                if (IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, parts[0], parts[1]))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsPlayerHolstering()
        {
            string[] animations = new string[]
            {
                "gun@handgun|holster", "gun@handgun|holster_2_aim", "gun@handgun|holster_crouch",
                "gun@deagle|holster", "gun@deagle|holster_2_aim", "gun@deagle|holster_crouch",
                "gun@uzi|holster", "gun@uzi|holster_2_aim", "gun@uzi|holster_crouch",
                "gun@mp5k|holster", "gun@mp5k|holster_2_aim", "gun@mp5k|holster_crouch",
                "gun@sawnoff|holster", "gun@sawnoff|holster_2_aim", "gun@sawnoff|holster_crouch",
                "gun@shotgun|holster", "gun@shotgun|holster_2_aim", "gun@shotgun|holster_crouch",
                "gun@baretta|holster", "gun@baretta|holster_2_aim", "gun@baretta|holster_crouch",
                "gun@cz75|holster", "gun@cz75|holster_2_aim", "gun@cz75|holster_crouch",
                "gun@grnde_launch|holster", "gun@grnde_launch|holster_2_aim", "gun@grnde_launch|holster_crouch",
                "gun@p90|holster", "gun@p90|holster_2_aim", "gun@p90|holster_crouch",
                "gun@gold_uzi|holster", "gun@gold_uzi|holster_2_aim", "gun@gold_uzi|holster_crouch",
                "gun@aa12|holster", "gun@aa12|holster_2_aim", "gun@aa12|holster_crouch",
                "gun@44a|holster", "gun@44a|holster_2_aim", "gun@44a|holster_crouch",
                "gun@ak47|holster", "gun@ak47|holster_2_aim", "gun@ak47|holster_crouch", "gun@ak47|holster_up", "gun@ak47|holster_down",
                "gun@test_gun|holster", "gun@test_gun|holster_2_aim", "gun@test_gun|holster_crouch", "gun@test_gun|holster_up", "gun@test_gun|holster_down",
                "gun@m249|holster", "gun@m249|holster_2_aim", "gun@m249|holster_crouch", "gun@m249|holster_up", "gun@m249|holster_down",
                "gun@rifle|holster", "gun@rifle|holster_2_aim", "gun@rifle|holster_crouch", "gun@rifle|holster_alt", "gun@rifle|holster_crouch_alt",
                "gun@dsr1|holster", "gun@dsr1|holster_2_aim", "gun@dsr1|holster_crouch", "gun@dsr1|holster_alt", "gun@dsr1|holster_crouch_alt"
            };

            foreach (var anim in animations)
            {
                var parts = anim.Split('|');
                if (IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, parts[0], parts[1]))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsPlayerUnHolstering()
        {
            string[] animations = new string[]
            {
                "gun@handgun|unholster", "gun@handgun|unholster_crouch",
                "gun@deagle|unholster", "gun@deagle|unholster_crouch",
                "gun@uzi|unholster", "gun@uzi|unholster_crouch",
                "gun@mp5k|unholster", "gun@mp5k|unholster_crouch",
                "gun@sawnoff|unholster", "gun@sawnoff|unholster_crouch",
                "gun@shotgun|unholster", "gun@shotgun|unholster_crouch",
                "gun@baretta|unholster", "gun@baretta|unholster_crouch",
                "gun@cz75|unholster", "gun@cz75|unholster_crouch",
                "gun@grnde_launch|unholster", "gun@grnde_launch|unholster_crouch",
                "gun@p90|unholster", "gun@p90|unholster_crouch",
                "gun@gold_uzi|unholster", "gun@gold_uzi|unholster_crouch",
                "gun@aa12|unholster", "gun@aa12|unholster_crouch",
                "gun@44a|unholster", "gun@44a|unholster_crouch",
                "gun@ak47|unholster", "gun@ak47|unholster_crouch", "gun@ak47|unholster_up", "gun@ak47|unholster_down",
                "gun@test_gun|unholster", "gun@test_gun|unholster_crouch", "gun@test_gun|unholster_up", "gun@test_gun|unholster_down",
                "gun@m249|unholster", "gun@m249|unholster_crouch", "gun@m249|unholster_up", "gun@m249|unholster_down",
                "gun@rifle|unholster", "gun@rifle|unholster_crouch", "gun@rifle|unholster_alt", "gun@rifle|unholster_crouch_alt",
                "gun@dsr1|unholster", "gun@dsr1|unholster_crouch", "gun@dsr1|unholster_alt", "gun@dsr1|unholster_crouch_alt"
            };

            foreach (var anim in animations)
            {
                var parts = anim.Split('|');
                if (IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, parts[0], parts[1]))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsTwoHandedGun(int weapon)
        {
            if (weapon == 0) return false;
            return IVWeaponInfo.GetWeaponInfo((uint)weapon).WeaponFlags.TwoHanded;
        }

        public static bool IsHeavyGun(int weapon)
        {
            if (weapon == 0) return false;
            return IVWeaponInfo.GetWeaponInfo((uint)weapon).WeaponFlags.Heavy;
        }
    }
}
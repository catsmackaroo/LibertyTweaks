using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

// Credits: ClonkAndre & catsmackaroo

namespace LibertyTweaks
{
    internal class RemoveWeaponsOnDeath
    {
        private static bool enable;

        private static bool hadBat = false;
        private static bool hadKnife = false;
        private static bool hadParachute = false;

        private static bool inventoryRemoved = false;
        private static bool messageShown = false;

        private static List<eWeaponType> inventory = new List<eWeaponType>();
        private static Dictionary<eWeaponType, int> ammo = new Dictionary<eWeaponType, int>();

        private static int SmallPistolPrice;
        private static int HeavyPistolPrice;
        private static int SMGPrice;
        private static int ShotgunPrice;
        private static int AssaultRiflePrice;
        private static int SniperPrice;
        private static int HeavyPrice;
        private static int ThrownPrice;
        private static int CompletePrice = 0;

        private static Vector3? bribeNotificationPosition = null;
        private const float BribeRange = 20.0f;
        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            RemoveWeaponsOnDeath.Section = section;
            enable = settings.GetBoolean(section, "Remove Weapons On Death", false);

            SmallPistolPrice = settings.GetInteger(section, "Remove Weapons On Death - Small Pistol Price", 500);
            HeavyPistolPrice = settings.GetInteger(section, "Remove Weapons On Death - Heavy Pistol Price", 1000);
            SMGPrice = settings.GetInteger(section, "Remove Weapons On Death - SMG Price", 300);
            ShotgunPrice = settings.GetInteger(section, "Remove Weapons On Death - Shotgun Price", 1500);
            AssaultRiflePrice = settings.GetInteger(section, "Remove Weapons On Death - Assault Rifle Price", 4000);
            SniperPrice = settings.GetInteger(section, "Remove Weapons On Death - Sniper Price", 5000);
            HeavyPrice = settings.GetInteger(section, "Remove Weapons On Death - Heavy Price", 6000);
            ThrownPrice = settings.GetInteger(section, "Remove Weapons On Death - Thrown Price", 250);

            if (enable)
                Main.Log("script initialized...");
        }
        public static void Tick()
        {
            if (!enable)
                return;

            if (IS_CHAR_DEAD(Main.PlayerHandle) && !inventoryRemoved)
            {
                GrabAndRemoveInventory();
                inventoryRemoved = true;
            }

            int missionsComplete = GET_INT_STAT(253);

            if (missionsComplete == 0)
                return;

            if (!IS_CHAR_DEAD(Main.PlayerHandle) && inventoryRemoved)
            {
                ShowBribeNotification();
                inventoryRemoved = false;
            }

            if (messageShown && NativeControls.IsGameKeyPressed(0, GameKey.Action) && bribeNotificationPosition != null)
            {
                if (bribeNotificationPosition.HasValue)
                {
                    float distance = Vector3.Distance(Main.PlayerPos, bribeNotificationPosition.Value);
                    //IVGame.ShowSubtitleMessage(distance.ToString());

                    if (distance <= BribeRange)
                    {
                        RestoreWeapons();
                    }
                    else
                    {
                        bribeNotificationPosition = null;
                    }
                }
            }
        }

        private static void GrabAndRemoveInventory()
        {
            inventory = WeaponHelpers.GetWeaponInventory(false);
            ammo = WeaponHelpers.GetWeaponAmmoCounts();

            hadBat = HAS_CHAR_GOT_WEAPON(Main.PlayerHandle, (int)eWeaponType.WEAPON_BASEBALLBAT);
            hadKnife = HAS_CHAR_GOT_WEAPON(Main.PlayerHandle, (int)eWeaponType.WEAPON_KNIFE);
            hadParachute = HAS_CHAR_GOT_WEAPON(Main.PlayerHandle, (int)eWeaponType.WEAPON_EPISODIC_21);

            REMOVE_ALL_CHAR_WEAPONS(Main.PlayerHandle);

            if (hadBat)
                GIVE_WEAPON_TO_CHAR(Main.PlayerHandle, (int)eWeaponType.WEAPON_BASEBALLBAT, 1, true);
            if (hadKnife)
                GIVE_WEAPON_TO_CHAR(Main.PlayerHandle, (int)eWeaponType.WEAPON_KNIFE, 1, true);
            if (hadParachute)
                GIVE_WEAPON_TO_CHAR(Main.PlayerHandle, (int)eWeaponType.WEAPON_EPISODIC_21, 1, true);

            hadBat = false;
            hadKnife = false;
            hadParachute = false;
            SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, (int)eWeaponType.WEAPON_UNARMED, true);

            Main.Log($"Removed all player weapons...");
        }
        private static void ShowBribeNotification()
        {
            if (!IS_HELP_MESSAGE_BEING_DISPLAYED())
            {
                Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(10), "Main", () =>
                {
                    BribeForWeaponsNotification(inventory);
                    messageShown = true;
                    bribeNotificationPosition = Main.PlayerPos;
                    return;
                });
            }
        }
        private static void RestoreWeapons()
        {
            if (Main.PlayerPed.PlayerInfo.GetMoney() < CompletePrice)
                return;

            int oldWeap = WeaponHelpers.GetCurrentWeaponType();
            PLAY_SOUND_FRONTEND(-1, "FRONTEND_OTHER_INFO");

            foreach (var weapon in inventory)
            {
                int ammoToGive = ammo.ContainsKey(weapon) ? ammo[weapon] : 0;
                GIVE_WEAPON_TO_CHAR(Main.PlayerHandle, (int)weapon, ammoToGive, true);
                Main.Log($"Restored weapon: {weapon} with ammo: {ammoToGive}");
            }

            IVPlayerInfoExtensions.RemoveMoney(Main.PlayerPed.PlayerInfo, CompletePrice);
            SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, oldWeap, true);
            CompletePrice = 0;

            if (IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("PLACEHOLDER_1"))
                CLEAR_HELP();


            messageShown = false;
            bribeNotificationPosition = null;
        }

        private static void BribeForWeaponsNotification(List<eWeaponType> inventory)
        {
            CalculateBribePrice(inventory);
            string message;

            if (CompletePrice == 0) return;

            if (Main.PlayerPed.PlayerInfo.GetMoney() < CompletePrice)
            {
                message = $"You don't have enough money to bribe.";
            }
            else
            {
                message = $"Pay ~g~${CompletePrice} ~s~bribe to get back your weapons?" +
                $"~n~Press ~INPUT_PICKUP~ to pay.";
            }


            IVText.TheIVText.ReplaceTextOfTextLabel("PLACEHOLDER_1", message);
            PRINT_HELP("PLACEHOLDER_1");
        }

        private static void CalculateBribePrice(List<eWeaponType> inventory)
        {
            CompletePrice = 0;
            var weaponGroupPrices = new Dictionary<WeaponGroup, int>
            {
                { WeaponGroup.SmallPistol, SmallPistolPrice },
                { WeaponGroup.HeavyPistol, HeavyPistolPrice },
                { WeaponGroup.SMG, SMGPrice },
                { WeaponGroup.Shotgun, ShotgunPrice },
                { WeaponGroup.AssaultRifle, AssaultRiflePrice },
                { WeaponGroup.Sniper, SniperPrice },
                { WeaponGroup.Heavy, HeavyPrice},
                { WeaponGroup.Thrown, ThrownPrice}
            };

            foreach (eWeaponType weapon in inventory)
            {
                IVWeaponInfo weaponInfo = IVWeaponInfo.GetWeaponInfo((uint)weapon);
                WeaponGroup group = (WeaponGroup)weaponInfo.Group;

                if (weaponGroupPrices.ContainsKey(group))
                {
                    CompletePrice += weaponGroupPrices[group];
                }
            }

            foreach (var ammoCount in ammo.Values)
            {
                CompletePrice += ammoCount * 2;
            }

            CompletePrice = (int)Math.Ceiling(CompletePrice / 100.0) * 100;
        }
    }
}

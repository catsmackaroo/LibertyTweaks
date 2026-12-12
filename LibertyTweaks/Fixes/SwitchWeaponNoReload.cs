using CCL;
using CCL.GTAIV;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Presentation;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using static IVSDKDotNet.Native.Natives;

//Credits: Symbiote/AngryAmoeba for the original ScriptHook.Net mod | ServalEd for the IVSDK.NET port

namespace LibertyTweaks
{
    internal class SwitchWeapNoReload
    {
        private static bool enable;
        private static bool enableInVehicles;
        private static readonly List<int> gunList = new List<int>();        
        private static readonly List<int> ammoList = new List<int>();       
        private static int currWeaponIndex = 0;                    
        private static int currWeapon;                             
        private static int currClip = -1,                          
            bulletsFired = 0;                                      // Used to detect legitimate drops in clip ammo
        private static bool isReloading = false;
        private static readonly List<eWeaponType> exceptionList = new List<eWeaponType>();  // List of lose ammo in mag exceptions

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            Section = section;
            var name = "Switch Weapon No Reload";
            enable = settings.GetBoolean(section, name, false);
            enableInVehicles = settings.GetBoolean(section, $"{name} - Enable in Vehicles", false);
            gunList.Clear();
            ammoList.Clear();
            exceptionList.Clear();

            string weaponsString = settings.GetValue(section, $"{name} - Exceptions", "");
            foreach (var weaponName in weaponsString.Split(','))
            {
                eWeaponType weaponType = (eWeaponType)Enum.Parse(typeof(eWeaponType), weaponName.Trim(), true);
                exceptionList.Add(weaponType);
            }
        }
        public static void Tick()
        {
            if (!enable)
                return;

            if (!enableInVehicles && Main.IsPlayerInCarProper) return;

            GET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, out int currWeap);
            GET_WEAPONTYPE_SLOT(currWeap, out int wSlot);
            GET_AMMO_IN_CLIP(Main.PlayerHandle, currWeap, out int pAmmo);
            GET_AMMO_IN_CHAR_WEAPON(Main.PlayerHandle, currWeap, out int aAmmo);
            GET_MAX_AMMO_IN_CLIP(Main.PlayerHandle, currWeap, out int mAmmo);

            for (int i = 0; i < gunList.Count; i++)
            {
                if (!HAS_CHAR_GOT_WEAPON(Main.PlayerHandle, gunList[i]))
                {
                    gunList.RemoveAt(i);
                    ammoList.RemoveAt(i);
                }
            }

            if (!IS_CHAR_DEAD(Main.PlayerHandle) && currWeap != 56 && currWeap != 46 && wSlot != 8)
            {
                if (pAmmo != 0 && !IS_CHAR_GETTING_IN_TO_A_CAR(Main.PlayerHandle) && !(IS_CHAR_SITTING_IN_ANY_CAR(Main.PlayerHandle) && pAmmo != mAmmo))
                {
                    currWeapon = currWeap;
                    currClip = pAmmo;
                }

                if (!gunList.Contains(currWeap))
                {
                    gunList.Add(currWeapon);
                    ammoList.Add(currClip);
                }
                currWeaponIndex = gunList.IndexOf(currWeapon);

                if (currWeaponIndex < 0)
                    return;

                if (currWeapon != currWeap)
                    isReloading = false;

                if (IS_CHAR_SITTING_IN_ANY_CAR(Main.PlayerHandle) && currClip != mAmmo && WeaponHelpers.IsReloading() || (WeaponHelpers.FiringWeapon() && pAmmo == 0))
                {
                    currClip = mAmmo;
                    int ammoDiff = pAmmo - ammoList[currWeaponIndex];
                    if (!(WeaponHelpers.FiringWeapon() && pAmmo == 0))
                    {
                        SET_CHAR_AMMO(Main.PlayerHandle, currWeapon, (aAmmo + ammoDiff));
                        SET_AMMO_IN_CLIP(Main.PlayerHandle, currWeapon, 0);
                    }
                }
                else if (bulletsFired < GET_INT_STAT((int)eIntStatistic.STAT_BULLETS_FIRED) && currWeapon == currWeap)
                {
                    if (IS_CHAR_SITTING_IN_ANY_CAR(Main.PlayerHandle) || IS_CHAR_GETTING_IN_TO_A_CAR(Main.PlayerHandle))
                    {
                        if (pAmmo != 0)
                            currClip = pAmmo;
                        else
                        {
                            currClip = pAmmo;
                            isReloading = true;
                        }
                    }

                    ammoList[currWeaponIndex] = currClip;
                    if (!isReloading && pAmmo == 0 && !IS_CHAR_SITTING_IN_ANY_CAR(Main.PlayerHandle) && !IS_CHAR_GETTING_IN_TO_A_CAR(Main.PlayerHandle))
                    {
                        ammoList[currWeaponIndex] = pAmmo;
                        currClip = ammoList[currWeaponIndex];
                        isReloading = true;
                    }
                    bulletsFired = GET_INT_STAT(287);
                }

                if (WeaponHelpers.IsReloading() && pAmmo != mAmmo && !isReloading)
                {
                    bool dontLoseAmmo = false;
                    foreach (eWeaponType weaponType in exceptionList)
                    {
                        if (currWeapon == (int)weaponType)
                            dontLoseAmmo = true;
                    }
                    if (dontLoseAmmo)
                        ammoList[currWeaponIndex] = pAmmo;

                    currClip = ammoList[currWeaponIndex];
                    isReloading = true;
                }

                var weaponInfo = IVWeaponInfo.GetWeaponInfo((uint)currWeapon);
                bool isCurrentWeapon = currWeapon == currWeap;
                bool clipChanged = currClip != ammoList[currWeaponIndex];
                bool hasAnimReload = weaponInfo.WeaponFlags.AnimReload;

                if (isCurrentWeapon && clipChanged && hasAnimReload)
                {
                    if (WeaponHelpers.IsReloading() || isReloading)
                    {
                        if (pAmmo == mAmmo)
                        {
                            ammoList[currWeaponIndex] = mAmmo;
                            currClip = ammoList[currWeaponIndex];
                            isReloading = false;
                        }
                        else
                        {
                            ammoList[currWeaponIndex] = pAmmo;
                            currClip = ammoList[currWeaponIndex];
                        }
                    }
                    else if (currClip != ammoList[currWeaponIndex] && !(WeaponHelpers.FiringWeapon() && pAmmo == 0 && !isReloading && !WeaponHelpers.IsReloading()))
                        RevertAmmo(pAmmo, aAmmo);
                    else if (WeaponHelpers.IsPlayerUnHolstering() && !isReloading)
                        RevertAmmo(pAmmo, aAmmo);
                }
            }
        }

        private static void RevertAmmo(int pAmmo, int aAmmo)
        {
            int ammoDiff = currClip - ammoList[currWeaponIndex];
            if (ammoDiff != 0)
            {
                SET_CHAR_AMMO(Main.PlayerHandle, currWeapon, (aAmmo + ammoDiff));
                SET_AMMO_IN_CLIP(Main.PlayerHandle, currWeapon, ammoList[currWeaponIndex]);
                currClip = pAmmo;
            }
            if (IS_CHAR_SITTING_IN_ANY_CAR(Main.PlayerHandle))
            {
                SET_CHAR_AMMO(Main.PlayerHandle, currWeapon, (aAmmo));
                SET_AMMO_IN_CLIP(Main.PlayerHandle, currWeapon, ammoList[currWeaponIndex]);
                currClip = pAmmo;
            }
        }
    }
}
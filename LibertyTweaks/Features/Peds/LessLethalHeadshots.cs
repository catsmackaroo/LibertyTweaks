using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Linq;

namespace LibertyTweaks
{
    internal class LessLethalHeadshots
    {
        private static bool enable;
        private static float headshotChance = 0f;
        private static float dropWeaponChance = 0f;

        public static string section { get; private set; }

        private static readonly HashSet<int> processedPeds = new HashSet<int>();
        private static readonly Random rng = new Random();

        public static void Init(SettingsFile settings, string section)
        {
            LessLethalHeadshots.section = section;
            enable = settings.GetBoolean(section, "Less Lethal Headshots", false);
            headshotChance = settings.GetFloat(section, "Less Lethal Headshots - Headshotless Chance", 50f);
            dropWeaponChance = settings.GetFloat(section, "Less Lethal Headshots - Drop Weapon Chance", 70f);

            processedPeds.Clear();

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                int pedHandle = kvp.Value;

                if (IS_CHAR_DEAD(pedHandle) || IS_CHAR_IN_ANY_CAR(pedHandle) || IS_PED_IN_GROUP(pedHandle))
                    continue;

                IVPed ped = NativeWorld.GetPedInstanceFromHandle(pedHandle);

                if (!processedPeds.Contains(pedHandle))
                {
                    if (ped.CanCharSeeChar(Main.PlayerPed, 20, 90))
                    {
                        if (rng.NextDouble() * 100f < headshotChance)
                        {
                            ped.PedFlags.NoHeadshots = true;
                        }
                        processedPeds.Add(pedHandle);
                    }
                }

                if (ped.PedFlags.NoHeadshots)
                {
                    GET_CHAR_LAST_DAMAGE_BONE(pedHandle, out int pedBone);

                    if (pedBone != (int)eBone.BONE_HEAD)
                    {
                        continue;
                    }

                    if (HAS_CHAR_BEEN_DAMAGED_BY_CHAR(pedHandle, Main.PlayerHandle, true))
                    {
                        GET_CHAR_ARMOUR(pedHandle, out uint armor);

                        if (armor > 0)
                        {
                            ped.AddArmourToChar(-90);
                        }
                        else
                        {
                            if (ped.Health > 190)
                            {
                                var rnd = Main.GenerateRandomNumber(0, 99);
                                if (rnd < dropWeaponChance)
                                    FORCE_CHAR_TO_DROP_WEAPON(pedHandle);

                                SET_CHAR_HEALTH(pedHandle, 110);
                            }
                            else
                            {
                                ped.Health = -100f;
                            }
                        }
                    }
                }
            }
        }

    }
}

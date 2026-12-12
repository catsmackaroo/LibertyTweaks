using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Linq;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Office2010.Word;
using System.Numerics;

// Credits: ServalEd

namespace LibertyTweaks
{
    internal class LethalShotgunHeadshots
    {
        private static bool enable;
        private static int ArmorThresh;
        private static List<eWeaponType> Shotties = new List<eWeaponType>();
        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            LethalShotgunHeadshots.Section = section;
            var name = "Lethal Shotgun Headshots";
            enable = settings.GetBoolean(section, $"{name}", false);
            ArmorThresh = settings.GetInteger(section, $"{name} - Armor Threshold", 50);

            Shotties = new List<eWeaponType>();
            string shotguns = settings.GetValue(section, $"{name} - Shotguns", "");
            if (!string.IsNullOrWhiteSpace(shotguns))
                Shotties.AddRange(shotguns.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => (eWeaponType)Enum.Parse(typeof(eWeaponType), s.Trim(), true)));

            if (enable)
            {
                Main.Log("script initialized...");
                Main.Log($"Shotguns: {string.Join(", ", Shotties)}");
            }
        }
        public static void Tick()
        {
            foreach (var ped in PedAndVehicleHelper.PedHandles)
            {
                int pedHandle = ped.Value;
                if (IS_CHAR_DEAD(pedHandle))
                    continue;

                if (NativeWorld.GetPedInstanceFromHandle(pedHandle).PedFlags.NoHeadshots || NativeWorld.GetPedInstanceFromHandle(pedHandle).IsPlayer)
                    continue;

                GET_CHAR_ARMOUR(pedHandle, out uint pArmor);
                if (pArmor > ArmorThresh)
                    continue;

                GET_CHAR_LAST_DAMAGE_BONE(pedHandle, out int pedBone);

                if (pedBone == (int)(eBone.BONE_HEAD) || pedBone == (int)(eBone.BONE_HD_FACE_FOREHEAD) || pedBone == (int)(eBone.BONE_NECK))
                {
                    foreach (eWeaponType weaponType in Shotties)
                    {
                        if (HAS_CHAR_BEEN_DAMAGED_BY_WEAPON(pedHandle, (int)weaponType))
                        {
                            GET_CHAR_HEALTH(pedHandle, out uint health);
                            var killThresholdMin = 70;
                            var killThresholdMax = 40000000;

                            if (health - 90 < killThresholdMin || health - 90 > killThresholdMax)
                                return;

                            SET_CHAR_HEALTH(pedHandle, health - 0);
                            INCREMENT_INT_STAT((int)eIntStatistic.STAT_KILLS_BY_HEADSHOTS, 1);
                            INCREMENT_INT_STAT((int)eIntStatistic.STAT_PEOPLE_KILLED, 1);

                        }
                    }
                }
            }
        }
    }
}

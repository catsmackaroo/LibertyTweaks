using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Linq;

namespace LibertyTweaks
{
    internal class VariedPedHealth
    {
        private static bool enable;
        private static int range1 = 200;
        private static int range2 = 400;
        private static HashSet<int> processed = new HashSet<int>();
        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            VariedPedHealth.section = section;
            enable = settings.GetBoolean(section, "Varied Ped Health", false);
            range1 = settings.GetInteger(section, "Varied Ped Health - Health Min", 200);
            range2 = settings.GetInteger(section, "Varied Ped Health - Health Max", 400);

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

                if (IS_CHAR_DEAD(pedHandle))
                    continue;

                if (processed.Contains(pedHandle))
                    continue;

                GET_PED_TYPE(pedHandle, out uint pedType);
                if (pedType == (uint)ePedType.PED_TYPE_CIV_MALE || pedType == (uint)ePedType.PED_TYPE_CIV_FEMALE)
                    processed.Add(pedHandle);

                IVPed ped = NativeWorld.GetPedInstanceFromHandle(pedHandle);

                uint healthToAdd = (uint)Main.GenerateRandomNumber(range1, range2);

                if (ped.MaxHealth > healthToAdd || ped.Health > healthToAdd)
                {
                    processed.Add(pedHandle);
                    continue;
                }
                else
                {
                    SET_CHAR_MAX_HEALTH(pedHandle, healthToAdd);
                    SET_CHAR_HEALTH(pedHandle, healthToAdd);
                    processed.Add(pedHandle);
                }
            }
        }
    }
}

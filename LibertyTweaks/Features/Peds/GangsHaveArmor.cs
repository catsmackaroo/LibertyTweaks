using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Linq;

namespace LibertyTweaks
{
    internal class GangsHaveArmor
    {
        private static bool enable;
        private static HashSet<int> processed = new HashSet<int>();
        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            GangsHaveArmor.section = section;
            enable = settings.GetBoolean(section, "Gangs Can Have Armor", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            CleanProcessedList();

            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                int pedHandle = kvp.Value;

                if (IS_CHAR_DEAD(pedHandle))
                    continue;

                if (processed.Contains(pedHandle))
                    continue;

                IVPed ped = NativeWorld.GetPedInstanceFromHandle(pedHandle);
                GET_PED_TYPE(pedHandle, out uint pedType);

                if (!PedAndVehicleHelper.AnyGang.Contains(pedType))
                {
                    continue;
                }

                var rnd = Main.GenerateRandomNumber(0, 3); 
                if (rnd <= 1)
                    ADD_ARMOUR_TO_CHAR(pedHandle, 100);

                processed.Add(pedHandle);
            }
        }

        private static void CleanProcessedList()
        {
            foreach (var pedHandle in processed.ToList())
            {
                if (!DOES_CHAR_EXIST(pedHandle) || IS_CHAR_DEAD(pedHandle))
                {
                    processed.Remove(pedHandle);
                }
            }
        }
    }
}

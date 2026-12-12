using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Security.AccessControl;
using System.Windows;
using static IVSDKDotNet.Native.Natives;


namespace LibertyTweaks
{
    internal class PedFallRagdollFix
    {
        private static bool enable;
        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            PedFallRagdollFix.section = section;
            enable = settings.GetBoolean(section, "Ped Fall Ragdoll Fix", true);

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

                if (IS_CHAR_DEAD(pedHandle) || IS_CHAR_IN_ANY_CAR(pedHandle) || IS_PED_RAGDOLL(pedHandle) || IS_PED_IN_COVER(pedHandle) || !IS_PED_IN_COMBAT(pedHandle))
                    continue;

                IVPed ped = NativeWorld.GetPedInstanceFromHandle(pedHandle);

                var height = ped.GetHeightAboveGround();
                if (height > 15f)
                {
                    var duration = (int)height + 2000;
                    ped.ActivateDrunkRagdoll(duration);
                }
            }
        }
    }
}

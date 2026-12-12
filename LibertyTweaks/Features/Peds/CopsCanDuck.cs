using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Numerics;

namespace LibertyTweaks
{
    internal class CopsCanDuck
    {
        private static bool enable;

        private const uint nooseModel = 3290204350;
        private const uint fatCop = 3924571768;
        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            CopsCanDuck.Section = section;
            enable = settings.GetBoolean(section, "Cops Can Duck", true);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable || !PlayerHelper.IsPlayerInOrNearCombat())
                return;

            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                int pedHandle = kvp.Value;

                if (IS_CHAR_DEAD(pedHandle) || IS_CHAR_IN_ANY_CAR(pedHandle) || IS_PED_RAGDOLL(pedHandle) || IS_PED_IN_COVER(pedHandle) || !WeaponHelpers.IsHoldingGun())
                    continue;

                IVPed ped = NativeWorld.GetPedInstanceFromHandle(pedHandle);

                if (!ped.CanCharSeeChar(Main.PlayerPed, 20, 90))
                    continue;

                GET_PED_TYPE(pedHandle, out uint pedType);

                if (pedType == (uint)ePedType.PED_TYPE_COP)
                {
                    GET_CHAR_MODEL(pedHandle, out uint model);

                    if (model == nooseModel || model == fatCop)
                        continue;

                    var distance = Vector3.Distance(ped.Matrix.Pos, Main.PlayerPos);

                    if ((distance < 15f 
                        || IS_PLAYER_FREE_AIMING_AT_CHAR(Main.PlayerIndex, pedHandle) 
                        || IS_PLAYER_TARGETTING_CHAR(Main.PlayerIndex, pedHandle))
                        && IS_CHAR_DUCKING(pedHandle)) 
                    {
                        _TASK_TOGGLE_DUCK(pedHandle, 1000);
                        continue;
                    }
                    else
                    {
                        var rnd = Main.GenerateRandomNumber(0, 1000);
                        if (rnd < 500)
                        {
                            SET_CHAR_DUCKING_TIMED(pedHandle, Main.GenerateRandomNumber(5000, 20000));
                        }
                    }
                }
            }
        }
    }
}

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
    internal class CopsCanRoll
    {
        private static bool enable;
        private static Dictionary<int, DateTime> rollCooldowns = new Dictionary<int, DateTime>();
        private static readonly TimeSpan rollCooldownDuration = TimeSpan.FromSeconds(5);

        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            CopsCanRoll.section = section;
            enable = settings.GetBoolean(section, "Cops Can Combat Roll", false);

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

                if (IS_CHAR_DEAD(pedHandle) || IS_CHAR_IN_ANY_CAR(pedHandle) || IS_PED_RAGDOLL(pedHandle) || IS_PED_IN_COVER(pedHandle) || !WeaponHelpers.IsHoldingGun())
                    continue;
                IVPed ped = NativeWorld.GetPedInstanceFromHandle(pedHandle);
                
                if (!ped.CanCharSeeChar(Main.PlayerPed, 20, 90))
                    continue;

                if (IS_PLAYER_FREE_AIMING_AT_CHAR(Main.PlayerIndex, pedHandle) || IS_PLAYER_TARGETTING_CHAR(Main.PlayerIndex, pedHandle))
                {
                    GET_PED_TYPE(pedHandle, out uint pedType);

                    if (pedType == (uint)ePedType.PED_TYPE_COP)
                    {
                        if (rollCooldowns.TryGetValue(pedHandle, out DateTime lastRollTime))
                        {
                            if (DateTime.Now - lastRollTime < rollCooldownDuration)
                                continue; 
                        }

                        var rnd = Main.GenerateRandomNumber(0, 99);
                        if (rnd < 30)
                        {
                            SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(pedHandle, true);
                            var distance = Vector3.Distance(ped.Matrix.Pos, Main.PlayerPos);

                            if (distance < 5)
                            {
                                var rnd2 = Main.GenerateRandomNumber(0, 3);
                                _TASK_COMBAT_ROLL(pedHandle, rnd2);
                            }
                            else
                            {
                                var rnd2 = Main.GenerateRandomNumber(0, 1);
                                _TASK_COMBAT_ROLL(pedHandle, rnd2);
                            }

                            Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(1.5), "Main", () =>
                            {
                                SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(pedHandle, false);
                            });
                        }

                        rollCooldowns[pedHandle] = DateTime.Now;
                    }
                }
            }

            var expiredKeys = rollCooldowns
                .Where(kvp => DateTime.Now - kvp.Value > rollCooldownDuration)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in expiredKeys)
            {
                rollCooldowns.Remove(key);
            }
        }
    }
}

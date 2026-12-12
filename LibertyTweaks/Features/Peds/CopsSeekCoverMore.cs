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
    internal class CopsSeekCoverMore
    {
        private static bool enable;
        private static Dictionary<int, DateTime> rollCooldowns = new Dictionary<int, DateTime>();
        private static readonly TimeSpan rollCooldownDuration = TimeSpan.FromSeconds(5); 

        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            CopsSeekCoverMore.section = section;
            enable = settings.GetBoolean(section, "Cops Seek Cover More", false);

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

                if (IS_CHAR_DEAD(pedHandle) || IS_CHAR_IN_ANY_CAR(pedHandle) || IS_PED_RAGDOLL(pedHandle) 
                    || IS_PED_IN_COVER(pedHandle) || IS_CHAR_DUCKING(pedHandle) || !WeaponHelpers.IsHoldingGun() 
                    || IS_CHAR_INJURED(pedHandle) || IS_CHAR_FATALLY_INJURED (pedHandle))
                    continue;
                IVPed ped = NativeWorld.GetPedInstanceFromHandle(pedHandle);

                if (!ped.CanCharSeeChar(Main.PlayerPed, 20, 90))
                    continue;

                var distance = Vector3.Distance(Main.PlayerPos, ped.Matrix.Pos);
                if (distance < 5)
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
                        if (rnd < 50)
                        {
                            SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(pedHandle, true);
                            _TASK_SEEK_COVER_FROM_PED(pedHandle, Main.PlayerHandle, 5000);

                            Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(5), "Main", () =>
                            {
                                try
                                {
                                    if (ped != null && ped.Exists() && !ped.Dead)
                                    {
                                        SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(pedHandle, false);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Main.Log($"Error unblocking ped {pedHandle}: {ex.Message}");
                                }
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

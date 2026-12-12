using CCL.GTAIV;
using IVSDKDotNet;
using System.Collections.Generic;
using static IVSDKDotNet.Native.Natives;

// Credits: catsmackaroo

namespace LibertyTweaks
{
    internal class PedsLockDoors
    {
        private static bool enable;
        private static int lockChancePercent = 50;

        private static readonly Dictionary<int, uint> processedVehicles = new Dictionary<int, uint>();
        private static readonly Dictionary<int, int> pedToVehicleMap = new Dictionary<int, int>();
        private static readonly Dictionary<int, HashSet<int>> vehicleToPeds = new Dictionary<int, HashSet<int>>();
        public static string section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            PedsLockDoors.section = section;
            enable = settings.GetBoolean(section, "Peds Lock Car Doors", false);
            lockChancePercent = settings.GetInteger(section, "Peds Lock Car Doors Chance", 50);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            HandleLockingCars();
            HandleCancelling();
        }

        private static void HandleLockingCars()
        {
            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                int pedHandle = kvp.Value;

                if (pedHandle == 0 || !DOES_CHAR_EXIST(pedHandle) || IS_CHAR_DEAD(pedHandle))
                    continue;

                bool pedInCar = IS_CHAR_IN_ANY_CAR(pedHandle);

                if (!pedInCar)
                {
                    if (pedToVehicleMap.TryGetValue(pedHandle, out int exitedVehicle))
                    {
                        UnlockVehicle(exitedVehicle);
                        RemovePedFromVehicle(pedHandle, exitedVehicle);
                    }
                    continue;
                }

                GET_CAR_CHAR_IS_USING(pedHandle, out int pedVehicle);

                if (pedVehicle == 0 || !DOES_VEHICLE_EXIST(pedVehicle))
                    continue;

                GET_DRIVER_OF_CAR(pedVehicle, out int pedDriver);

                if (pedDriver == 0 || pedDriver == Main.PlayerHandle || IS_PED_A_MISSION_PED(pedDriver) || IS_CHAR_IN_TAXI(pedDriver))
                    continue;

                if (!processedVehicles.ContainsKey(pedVehicle))
                {
                    int randomValue = Main.GenerateRandomNumber(1, 100);
                    uint lockMode = (randomValue <= lockChancePercent) ? 7u : 1u;

                    LOCK_CAR_DOORS(pedVehicle, lockMode);
                    processedVehicles[pedVehicle] = lockMode;
                }

                pedToVehicleMap[pedHandle] = pedVehicle;

                if (!vehicleToPeds.ContainsKey(pedVehicle))
                    vehicleToPeds[pedVehicle] = new HashSet<int>();

                vehicleToPeds[pedVehicle].Add(pedHandle);
            }
        }

        private static void HandleCancelling()
        {
            var vehiclesToRemove = new List<int>();

            foreach (var kvp in processedVehicles)
            {
                int vehicleHandle = kvp.Key;
                uint originalLockMode = kvp.Value;

                if (!DOES_VEHICLE_EXIST(vehicleHandle))
                {
                    vehiclesToRemove.Add(vehicleHandle);
                    continue;
                }

                if (originalLockMode == 7u)
                {
                    GET_CAR_SPEED(vehicleHandle, out float speed);
                    LOCK_CAR_DOORS(vehicleHandle, speed > 2f ? 3u : 7u);
                }

                if (!vehicleToPeds.ContainsKey(vehicleHandle) || vehicleToPeds[vehicleHandle].Count == 0)
                {
                    UnlockVehicle(vehicleHandle);
                    vehiclesToRemove.Add(vehicleHandle);
                }
            }

            foreach (int vehicleHandle in vehiclesToRemove)
            {
                processedVehicles.Remove(vehicleHandle);
                vehicleToPeds.Remove(vehicleHandle);
            }
        }

        private static void UnlockVehicle(int vehicleHandle)
        {
            if (vehicleHandle != 0 && DOES_VEHICLE_EXIST(vehicleHandle))
                LOCK_CAR_DOORS(vehicleHandle, 1);
        }

        private static void RemovePedFromVehicle(int pedHandle, int vehicleHandle)
        {
            pedToVehicleMap.Remove(pedHandle);

            if (vehicleToPeds.ContainsKey(vehicleHandle))
            {
                vehicleToPeds[vehicleHandle].Remove(pedHandle);

                if (vehicleToPeds[vehicleHandle].Count == 0)
                    vehicleToPeds.Remove(vehicleHandle);
            }
        }
    }
}

using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

// Credits: catsmackaroo

namespace LibertyTweaks
{
    internal class ImprovedCarExplosions
    {
        public static bool enable;
        private static HashSet<int> monitoredCars = new HashSet<int>();
        private static HashSet<int> processedCars = new HashSet<int>();
        public static string section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            ImprovedCarExplosions.section = section;
            enable = settings.GetBoolean(section, "Improved Car Explosions", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (NativeGame.IsScriptRunning("gerry1"))
                return;

            GrabNearbyVehicles();
            HandleExplosions();
        }

        private static void GrabNearbyVehicles()
        {
            foreach (var kvp in PedAndVehicleHelper.VehHandles)
            {
                int carHandle = kvp.Value;

                if (!DOES_VEHICLE_EXIST(carHandle) || carHandle == Main.PlayerVehicle.GetHandle())
                    continue;

                if (!monitoredCars.Contains(carHandle) && !processedCars.Contains(carHandle))
                {
                    monitoredCars.Add(carHandle);
                }
            }
        }
        private static void HandleExplosions()
        {
            var carsToRemove = new List<int>();

            foreach (var carHandle in monitoredCars)
            {
                if (!DOES_VEHICLE_EXIST(carHandle))
                {
                    carsToRemove.Add(carHandle);
                    continue;
                }

                IVVehicle car = NativeWorld.GetVehicleInstanceFromHandle(carHandle);

                // Skip if car is near the player (within 5 meters)
                Vector3 carPosition = car.Matrix.Pos;
                float distance = Vector3.Distance(carPosition, Main.PlayerPos);
                

                var minHealth = 1;

                GET_CAR_MODEL(carHandle, out uint model);

                if (car.VehicleFlags.BigVehicle || IS_THIS_MODEL_A_HELI(model))
                    minHealth = 600;

                if (distance <= 5.0f)
                {
                    carsToRemove.Add(carHandle);
                    processedCars.Add(carHandle);
                    continue;
                }

                if (car.Health < minHealth && car.EngineHealth < minHealth)
                {
                    if (car.PetrolTankHealth > -1000)
                    {
                        Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(0.15), "Main", () =>
                        {
                            if (!car.Exists())
                                return;

                            ADD_EXPLOSION(carPosition.X, carPosition.Y, carPosition.Z, (int)eExplosion.EXPLOSION_PLANE, 1.0f, true, false, 1.0f);
                            car.PetrolTankHealth = -1000;
                        });
                    }

                    carsToRemove.Add(carHandle);
                    processedCars.Add(carHandle);
                }
            }

            foreach (var carHandle in carsToRemove)
            {
                monitoredCars.Remove(carHandle);
            }
        }

    }
}


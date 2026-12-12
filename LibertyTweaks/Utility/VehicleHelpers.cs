using CCL.GTAIV;
using IVSDKDotNet;
using System;
using System.Collections.Generic;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal static class VehicleHelpers
    {
        private static List<CoordLocation> ParkedCarLocations = new List<CoordLocation>();
        public static void LoadParkedCarLocations()
        {
            ParkedCarLocations = CoordLocationLoader.LoadFromFile(
            @"IVSDKDotNet\scripts\LibertyTweaks\ParkedCarLocations.txt",
            message => Main.Log(message));

            Main.Log($"Loaded {ParkedCarLocations.Count} delivery locations from file.");
        }

        // unfinished towing methods
        public static void AttachVehicleBehind(IVVehicle towingVehicle)
        {
            int towTruckHandle = towingVehicle.GetHandle();

            Vector3 truckPos = towingVehicle.Matrix.Pos;

            GET_OFFSET_FROM_CAR_IN_WORLD_COORDS(towTruckHandle, 0f, 0.6f, 0f, out float offsetBehindX, out float offsetBehindY, out float offsetBehindZ);

            DRAW_CHECKPOINT(offsetBehindX, offsetBehindY, offsetBehindZ, 2.0f, 255, 0, 0);
            int targetVehicle = GET_CLOSEST_CAR(offsetBehindX, offsetBehindY, offsetBehindZ, 4.0f, 0, 69);

            if (targetVehicle != 0 && targetVehicle != towTruckHandle)
            {
                GET_CAR_MODEL(targetVehicle, out uint targetModel);
                GET_MODEL_DIMENSIONS(targetModel, out Vector3 minDim, out Vector3 maxDim);

                GET_CAR_MODEL(towTruckHandle, out uint truckModel);
                GET_MODEL_DIMENSIONS(truckModel, out Vector3 truckMin, out Vector3 truckMax);

                float truckRearY = truckMin.Y + 0.2f;
                float targetFrontY = maxDim.Y - 0.2f;

                ATTACH_CAR_TO_CAR_PHYSICALLY(
                    towTruckHandle,     
                    targetVehicle,     
                    true,               
                    1,                  // Unk
                    0.0f, targetFrontY, 0.1f,   
                    0.0f, truckRearY, 0.0f,  
                    0.0f,               
                    0.0f,              
                    0.0f,               // Unk
                    0.0f,               // Unk
                    0.0f                // Unk
                );

                //currentTowedVehicle = targetVehicle;
                //isTowing = true;

                Main.Log($"Attached vehicle {targetVehicle} to tow truck.");
            }
        }

        /// <summary>
        /// Grabs the misalignment between the camera and the vehicle. Basically, how much the camera is turned compared to the car's heading.
        /// </summary>
        public static float GetCameraCarMisalignment(int vehicleHandle, NativeCamera cam)
        {
            if (vehicleHandle == 0 || cam == null) return 0.0f;

            GET_CAR_HEADING(vehicleHandle, out float carHeading);
            float camHeading = cam.Rotation.Z;

            float headingDifference = Math.Abs(carHeading - camHeading);
            if (headingDifference > 180.0f)
                headingDifference = 360.0f - headingDifference;

            return headingDifference;
        }

        /// <summary>
        /// Grabs locations from the DeliveryLocations.txt file and returns the nearest delivery location to the given position.
        /// </summary>
        public static CoordLocation GetNearestDeliveryLocation(Vector3 position)
        {
            return CoordLocationLoader.GetNearestLocation(position, ParkedCarLocations);
        }

        private static bool impoundDeliveryMessageShown = false;
        /// <summary>
        /// Attempts to deliver the given vehicle near the player, either by teleporting to a suitable location or replacing a parked vehicle.
        /// </summary>
        public static bool TeleportVehicleNearby(IVVehicle vehicle)
        {
            if (TrackedVehicle.CurrentVehicleData.IsImpounded)
            {
                Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(10), "Main", () =>
                {
                    if (!impoundDeliveryMessageShown)
                        impoundDeliveryMessageShown = true;

                    if (!impoundDeliveryMessageShown)
                        Main.TryShowMessage("You can't have your vehicle delivered while it is impounded.");
                });
                return true;
            }

            if (vehicle == null || vehicle.GetHandle() == 0 ||
            Main.PlayerPed == null || Main.PlayerHandle == 0 ||
            Main.PlayerPed.Matrix == null ||
            vehicle.Matrix == null || !vehicle.Exists())
                return false;

            if (IsVehicleNearby(vehicle))
            {
                Main.Log("Vehicle nearby, not delivering.");
                return false;
            }

            IVPool vehPool = IVPools.GetVehiclePool();
            if (vehPool == null)
                return false;

            float searchRadius = 1000f;
            List<int> nearbyVehicles = new List<int>();
            IVVehicle closestCarVeh = null;
            float closestDistance = float.MaxValue;
            float carHeading = 0;

            try
            {
                for (int i = 0; i < vehPool.Count; i++)
                {
                    int candidate = GET_CLOSEST_CAR(Main.PlayerPed.Matrix.Pos, searchRadius, 0, (uint)i);
                    if (candidate == 0 || nearbyVehicles.Contains(candidate))
                        continue;

                    GET_DRIVER_OF_CAR(candidate, out int carDriver);
                    GET_CAR_HEADING(candidate, out float vehicleHeading);
                    IVVehicle currentCarVeh = NativeWorld.GetVehicleInstanceFromHandle(candidate);

                    if (currentCarVeh != null &&
                        currentCarVeh.VehicleFlags != null &&
                        currentCarVeh.Matrix != null &&
                        !currentCarVeh.VehicleFlags.EngineOn && carDriver == 0 &&
                        candidate != vehicle.GetHandle() &&
                        !IS_CAR_A_MISSION_CAR(candidate) &&
                        !IS_THIS_MODEL_A_BOAT((uint)currentCarVeh.ModelIndex) &&
                        !IS_THIS_MODEL_A_HELI((uint)currentCarVeh.ModelIndex))
                    {
                        nearbyVehicles.Add(candidate);
                        if (Main.PlayerPed.Matrix == null)
                            continue;
                        float distanceToPlayer = (currentCarVeh.Matrix.Pos - Main.PlayerPed.Matrix.Pos).Length();

                        if (distanceToPlayer < closestDistance)
                        {
                            closestDistance = distanceToPlayer;
                            closestCarVeh = currentCarVeh;
                            carHeading = vehicleHeading;
                        }
                    }
                }

                CoordLocation nearestLocation = GetNearestDeliveryLocation(Main.PlayerPed.Matrix.Pos);
                if (nearestLocation != null && nearestLocation.ToVector3() != Vector3.Zero)
                {
                    float distanceToTeleport = Vector3.Distance(Main.PlayerPed.Matrix.Pos, nearestLocation.ToVector3());
                    if (distanceToTeleport < 150f)
                    {
                        GET_GAME_CAM(out int cam);
                        if (CAM_IS_SPHERE_VISIBLE(cam, nearestLocation.ToVector3(), 5f))
                        {
                            CommonHelpers.HandleScreenFade(2000, false, () =>
                            {
                                vehicle.Teleport(nearestLocation.ToVector3(), true, true);
                                SET_CAR_HEADING(vehicle.GetHandle(), nearestLocation.Heading);
                                SET_CAR_ON_GROUND_PROPERLY(vehicle.GetHandle());
                                SET_CAR_ENGINE_ON(vehicle.GetHandle(), false, false);
                                CLOSE_ALL_CAR_DOORS(vehicle.GetHandle());
                                PersonalVehicleHandler.ShouldDeliver = false;
                            });
                            return true;
                        }
                        else
                        {
                            vehicle.Teleport(nearestLocation.ToVector3(), true, true);
                            SET_CAR_HEADING(vehicle.GetHandle(), nearestLocation.Heading);
                            SET_CAR_ON_GROUND_PROPERLY(vehicle.GetHandle());
                            SET_CAR_ENGINE_ON(vehicle.GetHandle(), false, false);
                            CLOSE_ALL_CAR_DOORS(vehicle.GetHandle());
                            PersonalVehicleHandler.ShouldDeliver = false;
                            return true;
                        }
                    }
                }


                if (closestCarVeh != null && closestCarVeh.GetHandle() != 0 && closestCarVeh.Matrix != null)
                {
                    vehicle.Teleport(closestCarVeh.Matrix.Pos, false, true);
                    SET_CAR_HEADING(vehicle.GetHandle(), carHeading);
                    SET_CAR_ON_GROUND_PROPERLY(vehicle.GetHandle());
                    SET_CAR_ENGINE_ON(vehicle.GetHandle(), false, false);
                    CLOSE_ALL_CAR_DOORS(vehicle.GetHandle());

                    closestCarVeh.MarkAsNoLongerNeeded();
                    closestCarVeh.Delete();
                    PersonalVehicleHandler.ShouldDeliver = false;
                    return true;
                }
            }
            catch (Exception ex)
            {
                Main.LogError($"Error in PersonalVehicleDelivery.DeliverVehicle: {ex.Message}");
            }

            return false;
        }

        public static string GetVehicleModelName(IVVehicle vehicle)
        {
            if (vehicle == null || !vehicle.Exists())
                return "Unknown";

            string HandlingName = vehicle.Handling.Name;
            if (!string.IsNullOrEmpty(HandlingName))
            {
                return HandlingName;
            }

            return HandlingName;
        }
        private static void GrabNearbyParkedVehicle()
        {

        }

        private static readonly Dictionary<string, bool> previousFlagStates = new Dictionary<string, bool>();
        private static bool wasInVehicleLastFrame = false;

        public static void DebugCheckVehicleFlags()
        {
            if (!Main.IsPlayerInCarProper)
            {
                wasInVehicleLastFrame = false;
                previousFlagStates.Clear();
                return;
            }

            var vehicle = Main.PlayerVehicle;
            if (vehicle == null)
                return;

            IVVehicleFlags flags1 = vehicle.VehicleFlags;
            IVVehicleFlags2 flags2 = vehicle.VehicleFlags2;
            IVVehicleFlags3 flags3 = vehicle.VehicleFlags3;
            IVVehicleFlags4 flags4 = vehicle.VehicleFlags4;

            Dictionary<string, bool> currentFlagStates = new Dictionary<string, bool>();
            SnapshotFlags(flags1, "Flags", currentFlagStates);
            SnapshotFlags(flags2, "Flags2", currentFlagStates);
            SnapshotFlags(flags3, "Flags3", currentFlagStates);
            SnapshotFlags(flags4, "Flags4", currentFlagStates);

            if (!wasInVehicleLastFrame)
            {
                CopyDictionary(currentFlagStates, previousFlagStates);
                wasInVehicleLastFrame = true;
                return;
            }

            List<string> changes = new List<string>();

            foreach (var kvp in currentFlagStates)
            {
                string flagKey = kvp.Key;
                bool currVal = kvp.Value;

                if (previousFlagStates.TryGetValue(flagKey, out bool prevVal))
                {
                    if (prevVal != currVal)
                    {
                        string status = currVal ? "~g~+ " : "~r~- ";
                        changes.Add($"{status}{flagKey}");
                    }
                }
            }

            if (changes.Count > 0)
            {
                string message = string.Join(" ~n~ ", changes);
                IVGame.ShowSubtitleMessage(message, 3000);
            }

            CopyDictionary(currentFlagStates, previousFlagStates);
        }

        private static void SnapshotFlags(object flagObj, string groupName, Dictionary<string, bool> targetDict)
        {
            if (flagObj == null)
                return;

            Type type = flagObj.GetType();

            foreach (var prop in type.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                if (prop.PropertyType == typeof(bool))
                {
                    targetDict[$"{groupName}.{prop.Name}"] = (bool)prop.GetValue(flagObj);
                }
            }

            foreach (var field in type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                if (field.FieldType == typeof(bool))
                {
                    targetDict[$"{groupName}.{field.Name}"] = (bool)field.GetValue(flagObj);
                }
            }
        }

        private static void CopyDictionary(Dictionary<string, bool> source, Dictionary<string, bool> destination)
        {
            destination.Clear();
            foreach (var kvp in source)
            {
                destination[kvp.Key] = kvp.Value;
            }
        }
        /// <summary>
        /// Checks if the given vehicle is within a specified radius of the player.
        /// </summary>
        public static bool IsVehicleNearby(IVVehicle vehicle, float radius = 100f)
        {
            if (vehicle == null || !vehicle.Exists() || vehicle.Matrix == null)
                return false;

            if (Vector3.Distance(Main.PlayerPed.Matrix.Pos, vehicle.Matrix.Pos) < radius)
            {
                return true;
            }
            return false;
        }
    }
}

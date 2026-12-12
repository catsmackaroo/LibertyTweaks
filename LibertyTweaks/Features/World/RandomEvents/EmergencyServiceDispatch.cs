using CCL.GTAIV;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Office2010.Word;
using DocumentFormat.OpenXml.Spreadsheet;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    // TODO: Insanely buggy
    internal class EmergencyServiceDispatch
    {
        private static bool enable;
        private static DateTime nextEventTime;
        private static readonly Random rng = new Random();
        private const uint fireTruck = 1938952078;
        private const uint ambulance = 1171614426;
        private const uint police1 = 2046537925;
        private const uint police2 = 2667966721;
        private const uint policePatriot = 3944882114;

        private const uint fireman = 3684742681;
        private const uint paramedic = 3119890080;
        private const uint cop = 4111764146;

        private static readonly Dictionary<uint, List<uint>> vehicleToPedModels = new Dictionary<uint, List<uint>>
        {
            { fireTruck, new List<uint> { fireman } },
            { ambulance, new List<uint> { paramedic } },
            { police1, new List<uint> { cop } },
            { police2, new List<uint> { cop } },
            { policePatriot, new List<uint> { cop } }
        };

        private static readonly Dictionary<ePedType, List<uint>> pedTypeToModels = new Dictionary<ePedType, List<uint>>
        {
            { ePedType.PED_TYPE_FIREMAN, new List<uint> { fireman } },
            { ePedType.PED_TYPE_PARAMEDIC, new List<uint> { paramedic } },
            { ePedType.PED_TYPE_COP, new List<uint> { cop } }
        };

        private static readonly List<uint> activeVehicles = new List<uint>();

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            EmergencyServiceDispatch.Section = section;
            var name = "Random Events - Emergency Service Dispatches";
            enable = settings.GetBoolean(section, $"{name}", false);

            if (enable)
            {
                Main.Log("script initialized...");
                ScheduleNextEvent();
            }
        }

        private static void ScheduleNextEvent()
        {
            int seconds = rng.Next(60, 360);
            nextEventTime = DateTime.Now.AddSeconds(seconds);
        }

        public static void Tick()
        {
            if (!enable)
                return;

            //HandleActiveVehicles();

            if (IS_PAUSE_MENU_ACTIVE() || !IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
                return;

            NativeCamera cam = NativeCamera.GetGameCam();
            if (cam == null || !cam.IsValid)
                return;

            bool shouldSpawn = false;

            // Manual spawn for debugging
            //if (NativeControls.IsGameKeyPressed(0, GameKey.Jump))
            //    shouldSpawn = true;

            // Timer-based random spawn
            if (DateTime.Now >= nextEventTime)
            {
                shouldSpawn = true;
                ScheduleNextEvent();
            }

            if (shouldSpawn)
                SpawnEmergencyServiceScenario(cam);
        }

        //private static void HandleActiveVehicles()
        //{
        //    foreach (var vehicleHandle in activeVehicles.ToList())
        //    {
        //        if (!DOES_VEHICLE_EXIST((int)vehicleHandle))
        //        {
        //            activeVehicles.Remove(vehicleHandle);
        //            continue;
        //        }

        //        GET_CAR_COORDINATES((int)vehicleHandle, out Vector3 vehCoords);
        //        if (Vector3.Distance(Main.PlayerPos, vehCoords) < 100f)
        //        {
        //            DELETE_CAR(ref vehicleHandle);
        //            activeVehicles.Remove(vehicleHandle);
        //        }
        //    }
        //}
        private static bool TooManyActiveVehiclesActive()
        {
            return activeVehicles.Count > 0;
        }
        private static void SpawnEmergencyServiceScenario(NativeCamera cam)
        {
            if (TooManyActiveVehiclesActive())
                return;

            var range = Main.GenerateRandomNumberFloat(50f, 150f);

            Vector3 worldUp = Vector3.UnitZ;

            Vector3 behind = -cam.Direction;
            Vector3 right = Vector3.Normalize(Vector3.Cross(cam.Direction, worldUp));
            Vector3 left = -right;

            Vector3[] directions = new[] { behind, left, right };
            Vector3 chosenDirection = directions[rng.Next(directions.Length)];

            Vector3 spawnPos = cam.Position + chosenDirection * range;
            GET_CLOSEST_CAR_NODE(spawnPos.X, spawnPos.Y, spawnPos.Z, out float x, out float y, out float z);

            if (x != 0 && y != 0 && z != 0)
            {
                var vehicleModels = vehicleToPedModels.Keys.ToList();
                uint vehicleModel = vehicleModels[rng.Next(vehicleModels.Count)];

                var pedModels = vehicleToPedModels[vehicleModel];
                uint pedModel = pedModels[rng.Next(pedModels.Count)];

                ePedType pedType = ePedType.PED_TYPE_CIV_MALE; 
                foreach (var kvp in pedTypeToModels)
                {
                    if (kvp.Value.Contains(pedModel))
                    {
                        pedType = kvp.Key;
                        break;
                    }
                }

                if (!HAS_MODEL_LOADED((int)vehicleModel))
                {
                    REQUEST_MODEL((int)vehicleModel);
                    return;
                }

                CREATE_CAR((int)vehicleModel, x, y, z, out int vehicleHandle, false);

                if (!HAS_MODEL_LOADED((int)pedModel))
                {
                    REQUEST_MODEL((int)pedModel);
                    return;
                }

                CREATE_CHAR((int)pedType, (int)pedModel, x, y, z, out int pedHandle, false);
                WARP_CHAR_INTO_CAR(pedHandle, vehicleHandle);

                var isChasing = rng.NextDouble() < 0.5;
                if (isChasing)
                {
                    SWITCH_CAR_SIREN(vehicleHandle, true);
                    var speed = Main.GenerateRandomNumberFloat(20f, 50f);
                    _TASK_CAR_DRIVE_WANDER(pedHandle, vehicleHandle, speed, (int)eDrivingStyle.DRIVING_STYLE_IGNORE_LIGHTS_AND_LANES);
                }
                else
                {
                    _TASK_CAR_DRIVE_WANDER(pedHandle, vehicleHandle, 15f, (int)eDrivingStyle.DRIVING_STYLE_NORMAL);
                }

                MARK_CHAR_AS_NO_LONGER_NEEDED(pedHandle);
                MARK_MODEL_AS_NO_LONGER_NEEDED((int)vehicleModel);
                activeVehicles.Add((uint)vehicleHandle);
            }
        }
    }
}

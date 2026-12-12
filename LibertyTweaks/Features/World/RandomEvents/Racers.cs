using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal static class StreetRaces
    {
        private static bool enable;
        private static bool spawning;
        private static DateTime nextEventTime;
        private static int driveTick;

        private static readonly Random rng = new Random();

        private static readonly uint[] vehicleModels =
        {
            1349725314, // SENTINEL
            2609945748, // SABREGT
            970598228,  // SULTAN
            3999278268, // SULTANRS
            1821991593, // SUPERGT
            108773431   // COQUETTE
        };

        private static readonly uint[] jamaicanDrivers =
        {
            1609755055, 3964469865, 1117105909,
            2794569427, 3413608606
        };

        private static readonly uint[] africanDrivers =
        {
            869501081, 632613980,
            3993744036, 3151056432
        };

        private static readonly uint[] triadDrivers =
        {
            871281791, 683712035,
            3210959519, 4130031670
        };

        private static readonly Dictionary<uint, ePedType> driverPedTypes =
            new Dictionary<uint, ePedType>
            {
                { 1609755055, ePedType.PED_TYPE_GANG_JAMAICAN },
                { 3964469865, ePedType.PED_TYPE_GANG_JAMAICAN },
                { 1117105909, ePedType.PED_TYPE_GANG_JAMAICAN },
                { 2794569427, ePedType.PED_TYPE_GANG_JAMAICAN },
                { 3413608606, ePedType.PED_TYPE_GANG_JAMAICAN },

                { 869501081, ePedType.PED_TYPE_GANG_AFRICAN_AMERICAN },
                { 632613980, ePedType.PED_TYPE_GANG_AFRICAN_AMERICAN },
                { 3993744036, ePedType.PED_TYPE_GANG_AFRICAN_AMERICAN },
                { 3151056432, ePedType.PED_TYPE_GANG_AFRICAN_AMERICAN },

                { 871281791, ePedType.PED_TYPE_GANG_CHINESE_JAPANESE },
                { 683712035, ePedType.PED_TYPE_GANG_CHINESE_JAPANESE },
                { 3210959519, ePedType.PED_TYPE_GANG_CHINESE_JAPANESE },
                { 4130031670, ePedType.PED_TYPE_GANG_CHINESE_JAPANESE }
            };

        private static readonly List<int> contestantVehicles = new List<int>();
        private static readonly List<int> contestantDrivers = new List<int>();
        private static readonly Dictionary<int, int> driverVehicles = new Dictionary<int, int>();
        private static readonly Dictionary<int, DateTime> spawnTimes = new Dictionary<int, DateTime>();

        private static readonly List<uint> selectedVehicles = new List<uint>();
        private static readonly List<uint> selectedDrivers = new List<uint>();
        private static readonly HashSet<int> requestedModels = new HashSet<int>();

        private static Vector3 raceTargetPosition;
        private static Vector3 raceTargetPosition2;

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            Section = section;

            const string name = "Random Events - Street Races";
            enable = settings.GetBoolean(section, name, false);

            if (!enable)
                return;

            Main.Log("script initialized...");
            ScheduleNextEvent();
        }

        public static void Tick()
        {
            if (!enable)
                return;

            NativeCamera cam = NativeCamera.GetGameCam();
            if (cam == null || !cam.IsValid)
                return;

            if (!spawning && DateTime.Now >= nextEventTime)
                BeginSpawn(cam);

            if (spawning)
            {
                if (ModelsLoaded())
                {
                    SpawnRace(cam);
                    spawning = false;
                    requestedModels.Clear();
                    ReleaseScenarioModels();
                }
            }

            HandleRacerDriving();
        }

        private static void ScheduleNextEvent()
        {
            nextEventTime = DateTime.Now.AddMinutes(3);
        }

        private static void BeginSpawn(NativeCamera cam)
        {
            ClearScenarioData();

            int count = Main.GenerateRandomNumber(2, 4);

            List<uint> vehicles = vehicleModels.ToList();
            Shuffle(vehicles);

            selectedVehicles.AddRange(vehicles.Take(count));

            uint[] drivers = GetRandomGangDrivers();

            for (int i = 0; i < count; i++)
                selectedDrivers.Add(drivers[rng.Next(drivers.Length)]);

            RequestScenarioModels();
            spawning = true;
            ScheduleNextEvent();
        }

        private static uint[] GetRandomGangDrivers()
        {
            switch (rng.Next(3))
            {
                case 0:
                    return jamaicanDrivers;
                case 1:
                    return africanDrivers;
                default:
                    return triadDrivers;
            }
        }

        private static void RequestScenarioModels()
        {
            foreach (uint model in selectedVehicles)
                RequestModel(model);

            foreach (uint model in selectedDrivers)
                RequestModel(model);
        }

        private static void RequestModel(uint model)
        {
            int id = (int)model;

            if (requestedModels.Add(id))
                REQUEST_MODEL(id);
        }

        private static bool ModelsLoaded()
        {
            foreach (uint model in selectedVehicles)
            {
                if (!HAS_MODEL_LOADED((int)model))
                    return false;
            }

            foreach (uint model in selectedDrivers)
            {
                if (!HAS_MODEL_LOADED((int)model))
                    return false;
            }

            return true;
        }

        private static void SpawnRace(NativeCamera cam)
        {
            if (selectedVehicles.Count == 0)
                return;

            int firstVehicle;
            if (!PedAndVehicleHelper.SpawnVehicleNearby(cam, selectedVehicles[0], out firstVehicle) ||
                firstVehicle == 0)
            {
                return;
            }

            SET_CAR_ON_GROUND_PROPERLY(firstVehicle);
            GET_CAR_COORDINATES(firstVehicle, out Vector3 firstPosition);
            GET_CAR_HEADING(firstVehicle, out float heading);

            List<Vector3> positions = new List<Vector3>
            {
                firstPosition
            };

            Vector3 direction = HeadingToDirection(heading);

            for (int i = 1; i < selectedVehicles.Count; i++)
            {
                Vector3 wantedPosition = firstPosition - direction * (10f * i);

                GET_NTH_CLOSEST_CAR_NODE(wantedPosition, 0, out Vector3 nodePosition);

                if (Vector3.Distance(nodePosition, firstPosition) < 5f ||
                    positions.Any(p => Vector3.Distance(nodePosition, p) < 5f))
                {
                    DeleteScenarioVehicle(firstVehicle);
                    return;
                }

                positions.Add(nodePosition);
            }

            for (int i = 0; i < selectedVehicles.Count; i++)
            {
                int vehicleHandle;

                if (i == 0)
                {
                    vehicleHandle = firstVehicle;
                }
                else
                {
                    NativeWorld.SpawnVehicle(
                        selectedVehicles[i],
                        positions[i],
                        out vehicleHandle);

                    if (vehicleHandle == 0)
                    {
                        CleanupRace();
                        return;
                    }

                    SET_CAR_HEADING(vehicleHandle, heading);
                    SET_CAR_ON_GROUND_PROPERLY(vehicleHandle);
                }

                contestantVehicles.Add(vehicleHandle);
                spawnTimes[vehicleHandle] = DateTime.Now;

                int driverHandle;
                if (!TryCreateDriverInVehicle(
                        selectedDrivers[i],
                        vehicleHandle,
                        positions[i],
                        out driverHandle))
                {
                    DeleteScenarioVehicle(vehicleHandle);
                    CleanupRace();
                    return;
                }

                contestantDrivers.Add(driverHandle);
                driverVehicles[driverHandle] = vehicleHandle;

                _TASK_CAR_DRIVE_WANDER(
                    driverHandle,
                    vehicleHandle,
                    30,
                    (int)eDrivingStyle.DRIVING_STYLE_IGNORE_STREETS);
            }

            var firstCar =
                NativeWorld.GetVehicleInstanceFromHandle(firstVehicle);

            if (firstCar == null)
            {
                CleanupRace();
                return;
            }

            raceTargetPosition = GetClosestCarNode(firstCar.Matrix.Pos.Around(300f));

            if (Vector3.Distance(firstCar.Matrix.Pos, raceTargetPosition) < 250f)
                raceTargetPosition = GetClosestCarNode(firstCar.Matrix.Pos.Around(600f));

            raceTargetPosition2 = GetClosestCarNode(firstCar.Matrix.Pos.Around(600f));
        }

        private static bool TryCreateDriverInVehicle(
            uint driverModel,
            int vehicleHandle,
            Vector3 vehiclePosition,
            out int driverHandle)
        {
            driverHandle = 0;

            int pedType = GetPedTypeForModel(driverModel);

            CREATE_CHAR(
                pedType,
                (int)driverModel,
                vehiclePosition + new Vector3(0f, 0f, 2f),
                out driverHandle,
                false);

            if (driverHandle == 0 || !DOES_CHAR_EXIST(driverHandle))
                return false;

            WARP_CHAR_INTO_CAR(driverHandle, vehicleHandle);

            if (!IsDriverInVehicle(driverHandle, vehicleHandle))
            {
                DELETE_CHAR(ref driverHandle);
                return false;
            }

            return true;
        }

        private static bool IsDriverInVehicle(int driverHandle, int vehicleHandle)
        {
            if (driverHandle == 0 || vehicleHandle == 0)
                return false;

            int currentVehicle;
            GET_CAR_CHAR_IS_USING(driverHandle, out currentVehicle);

            return currentVehicle == vehicleHandle;
        }

        private static void HandleRacerDriving()
        {
            driveTick++;

            if (driveTick % 5 != 0)
                return;

            for (int i = contestantDrivers.Count - 1; i >= 0; i--)
            {
                int driver = contestantDrivers[i];

                if (driver == 0 || !DOES_CHAR_EXIST(driver) || IS_CHAR_DEAD(driver))
                {
                    RemoveDriverAt(i);
                    continue;
                }

                int vehicleHandle;

                if (!driverVehicles.TryGetValue(driver, out vehicleHandle) ||
                    vehicleHandle == 0)
                {
                    GET_CAR_CHAR_IS_USING(driver, out vehicleHandle);

                    if (vehicleHandle == 0)
                    {
                        RemoveDriverAt(i);
                        continue;
                    }

                    driverVehicles[driver] = vehicleHandle;
                }

                if (IS_CAR_DEAD(vehicleHandle))
                {
                    RemoveDriverAt(i);
                    continue;
                }

                var ped = NativeWorld.GetPedInstanceFromHandle(driver);
                var vehicle =
                    NativeWorld.GetVehicleInstanceFromHandle(vehicleHandle);

                if (ped == null || vehicle == null)
                    continue;

                ped.GetTaskController().DriveTo(
                    vehicle,
                    raceTargetPosition,
                    30f,
                    false,
                    true);

                if (Vector3.Distance(ped.Matrix.Pos, raceTargetPosition) < 10f)
                {
                    SOUND_CAR_HORN(vehicleHandle, 5000);
                    SAY_AMBIENT_SPEECH(
                        driver,
                        "MOBILE_OUTRO",
                        true,
                        true,
                        0);

                    if (Main.GenerateRandomNumber(0, 2) == 0)
                    {
                        ped.GetTaskController().DriveTo(
                            vehicle,
                            raceTargetPosition2,
                            40f,
                            false,
                            true);
                    }
                    else
                    {
                        _TASK_CAR_DRIVE_WANDER(
                            driver,
                            vehicleHandle,
                            15,
                            (int)eDrivingStyle.DRIVING_STYLE_IGNORE_LIGHTS_AND_LANES);

                        RemoveDriverAt(i);
                    }

                    continue;
                }

                if (Vector3.Distance(ped.Matrix.Pos, raceTargetPosition2) < 10f)
                {
                    SOUND_CAR_HORN(vehicleHandle, 5000);

                    _TASK_CAR_DRIVE_WANDER(
                        driver,
                        vehicleHandle,
                        15,
                        (int)eDrivingStyle.DRIVING_STYLE_IGNORE_LIGHTS_AND_LANES);

                    RemoveDriverAt(i);
                }
            }

            for (int i = contestantVehicles.Count - 1; i >= 0; i--)
            {
                int vehicle = contestantVehicles[i];

                if (vehicle == 0 || IS_CAR_DEAD(vehicle))
                {
                    contestantVehicles.RemoveAt(i);
                    spawnTimes.Remove(vehicle);
                    continue;
                }

                DateTime spawnedAt;
                if (spawnTimes.TryGetValue(vehicle, out spawnedAt) &&
                    (DateTime.Now - spawnedAt).TotalSeconds < 2.0 &&
                    IS_CAR_UPSIDEDOWN(vehicle))
                {
                    SET_CAR_ON_GROUND_PROPERLY(vehicle);
                }
            }
        }

        private static void RemoveDriverAt(int index)
        {
            int driver = contestantDrivers[index];

            contestantDrivers.RemoveAt(index);
            driverVehicles.Remove(driver);
        }

        private static void ClearScenarioData()
        {
            contestantVehicles.Clear();
            contestantDrivers.Clear();
            driverVehicles.Clear();
            spawnTimes.Clear();

            selectedVehicles.Clear();
            selectedDrivers.Clear();
            requestedModels.Clear();
        }

        private static void CleanupRace()
        {
            for (int i = 0; i < contestantDrivers.Count; i++)
            {
                int driver = contestantDrivers[i];

                if (driver != 0 && DOES_CHAR_EXIST(driver))
                    DELETE_CHAR(ref driver);
            }

            foreach (int vehicle in contestantVehicles)
                DeleteScenarioVehicle(vehicle);

            ClearScenarioData();
        }

        private static void DeleteScenarioVehicle(int vehicleHandle)
        {
            if (vehicleHandle != 0 && !IS_CAR_DEAD(vehicleHandle))
                DELETE_CAR(ref vehicleHandle);
        }

        private static void ReleaseScenarioModels()
        {
            HashSet<int> models = new HashSet<int>();

            foreach (uint model in selectedVehicles)
                models.Add((int)model);

            foreach (uint model in selectedDrivers)
                models.Add((int)model);

            foreach (int model in models)
                MARK_MODEL_AS_NO_LONGER_NEEDED(model);
        }

        private static int GetPedTypeForModel(uint model)
        {
            ePedType type;

            if (driverPedTypes.TryGetValue(model, out type))
                return (int)type;

            return 0;
        }

        private static Vector3 GetClosestCarNode(Vector3 position)
        {
            GET_NTH_CLOSEST_CAR_NODE(position, 0, out Vector3 result);
            return result;
        }

        public static Vector3 HeadingToDirection(float heading)
        {
            float radians = heading * 0.01745329238474369f;

            return new Vector3(
                (float)-Math.Sin(radians),
                (float)Math.Cos(radians),
                0f);
        }

        public static float DirectionToHeading(Vector3 from, Vector3 to)
        {
            Vector3 direction = to - from;

            float heading =
                (float)(Math.Atan2(-direction.X, direction.Y) *
                (180.0 / Math.PI));

            if (heading < 0f)
                heading += 360f;

            return heading;
        }

        private static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);

                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
    }
}

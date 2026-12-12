using System.IO;
using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Numerics;

namespace LibertyTweaks
{
    internal class MudboggingEntry
    {
        public int Vehicle { get; set; }
        public int Driver { get; set; }
        public int Passenger { get; set; }
        public float Radius { get; set; } = 150f;
        public int Chance { get; set; } = 50;
        public int TimeOfDay1 { get; set; }
        public int TimeOfDay2 { get; set; }
        public List<Vector3> Locations { get; } = new List<Vector3>();
        public List<float> Headings { get; } = new List<float>();
    }

    internal class Mudbogging
    {
        private static bool enable;

        private static List<MudboggingEntry> entries = new List<MudboggingEntry>();
        private static HashSet<Vector3> spawnedLocations = new HashSet<Vector3>();

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            Mudbogging.Section = section;
            var name = "Random Events - Mudbogging";
            enable = settings.GetBoolean(section, $"{name}", false);

            LoadSettingsFromFile("IVSDKDotNet\\scripts\\LibertyTweaks\\RandomEvents\\Mudbogging.txt");

            if (enable)
                Main.Log("script initialized...");
        }

        private static void LoadSettingsFromFile(string filePath)
        {
            if (!File.Exists(filePath))
                return;

            entries.Clear();

            MudboggingEntry current = null;

            foreach (var line in File.ReadLines(filePath))
            {
                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith(";"))
                    continue;

                var parts = trimmed.Split(new[] { '=' }, 2);
                if (parts.Length != 2)
                    continue;

                var key = parts[0].Trim();
                var value = parts[1].Trim();

                if (key.Equals("Vehicle", StringComparison.OrdinalIgnoreCase))
                {
                    current = new MudboggingEntry();
                    entries.Add(current);
                    int.TryParse(value, out int vehicle);
                    current.Vehicle = vehicle;
                }
                else if (current != null)
                {
                    if (key.StartsWith("Location", StringComparison.OrdinalIgnoreCase))
                    {
                        var coords = value.Split(',');
                        if (coords.Length == 3 &&
                            float.TryParse(coords[0], out float x) &&
                            float.TryParse(coords[1], out float y) &&
                            float.TryParse(coords[2], out float z))
                        {
                            current.Locations.Add(new Vector3(x, y, z));
                        }
                    }
                    else if (key.StartsWith("Heading", StringComparison.OrdinalIgnoreCase))
                    {
                        if (float.TryParse(value, out float heading))
                            current.Headings.Add(heading);
                    }
                    else if (key.Equals("Driver", StringComparison.OrdinalIgnoreCase))
                    {
                        int.TryParse(value, out int driver);
                        current.Driver = driver;
                    }
                    else if (key.Equals("Passenger", StringComparison.OrdinalIgnoreCase))
                    {
                        int.TryParse(value, out int passenger);
                        current.Passenger = passenger;
                    }
                    else if (key.Equals("Radius", StringComparison.OrdinalIgnoreCase))
                    {
                        float.TryParse(value, out float radius);
                        current.Radius = radius;
                    }
                    else if (key.Equals("Chance", StringComparison.OrdinalIgnoreCase))
                    {
                        int.TryParse(value, out int chance);
                        current.Chance = chance;
                    }
                    else if (key.Equals("TimeOfDay1", StringComparison.OrdinalIgnoreCase))
                    {
                        int.TryParse(value, out int tod1);
                        current.TimeOfDay1 = tod1;
                    }
                    else if (key.Equals("TimeOfDay2", StringComparison.OrdinalIgnoreCase))
                    {
                        int.TryParse(value, out int tod2);
                        current.TimeOfDay2 = tod2;
                    }
                }
            }

            Main.Log($"Mudbogging settings loaded from file with entry count: {entries.Count}.");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (Main.Episode != (int)Episode.IV)
                return;

            if (IVTheScripts.IsPlayerOnAMission())
                return;

            var rand = new Random();

            foreach (var entry in entries)
            {
                for (int i = 0; i < entry.Locations.Count; i++)
                {
                    var position = entry.Locations[i];
                    float heading = (i < entry.Headings.Count) ? entry.Headings[i] : 0f;

                    if (Vector3.Distance(Main.PlayerPos, position) < entry.Radius)
                    {
                        if (!spawnedLocations.Contains(position))
                        {
                            if (rand.Next(0, 100) < entry.Chance)
                            {
                                SpawnPed(position, heading, entry);
                            }
                            spawnedLocations.Add(position);
                        }
                    }
                    else
                    {
                        if (Vector3.Distance(Main.PlayerPos, position) > entry.Radius * 2)
                        {
                            spawnedLocations.Remove(position);
                        }
                    }
                }
            }
        }

        private static void SpawnPed(Vector3 position, float heading, MudboggingEntry entry)
        {
            GET_TIME_OF_DAY(out int hour, out int minute);

            if (entry.TimeOfDay1 != 0 && entry.TimeOfDay2 != 0)
            {
                if (hour < entry.TimeOfDay1 || hour > entry.TimeOfDay2)
                    return;
            }

            REQUEST_MODEL(entry.Driver);
            if (!HAS_MODEL_LOADED(entry.Driver))
                return;

            REQUEST_MODEL(entry.Vehicle);
            if (!HAS_MODEL_LOADED(entry.Vehicle))
                return;

            CREATE_CHAR((int)ePedType.PED_TYPE_CIV_MALE, entry.Driver, position.X, position.Y, position.Z, out int ped, false);
            var pedInstance = NativeWorld.GetPedInstanceFromHandle(ped);

            CREATE_CAR(entry.Vehicle, pedInstance.Matrix.Pos, out int vehicleHandle, false);

            SET_CAR_HEADING(vehicleHandle, heading);
            WARP_CHAR_INTO_CAR(ped, vehicleHandle);
            _TASK_CAR_DRIVE_WANDER(ped, vehicleHandle, 25f, (int)eDrivingStyle.DRIVING_STYLE_IGNORE_STREETS);

            if (entry.Passenger != 0)
            {
                REQUEST_MODEL(entry.Passenger);
                if (!HAS_MODEL_LOADED(entry.Passenger))
                    return;

                CREATE_CHAR((int)ePedType.PED_TYPE_CIV_FEMALE, entry.Passenger, position.X, position.Y, position.Z, out int passengerPed, false);
                var passengerPedInstance = NativeWorld.GetPedInstanceFromHandle(passengerPed);

                WARP_CHAR_INTO_CAR(passengerPed, vehicleHandle);
            }

            MARK_MODEL_AS_NO_LONGER_NEEDED((int)entry.Vehicle);
        }
    }
}

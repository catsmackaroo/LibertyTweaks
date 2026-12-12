using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class MoreBlips
    {
        private static bool enableMaster;
        private static bool enableDiscoverability;
        private static bool enableHospitals;
        private static bool enablePoliceStations;
        private static bool enableFireStations;
        private static bool enableSubwayStations;
        private static bool enableTaxis;

        private static bool enableDetailedHospitalNames;
        private static bool enableDetailedPoliceNames;
        private static bool enableDetailedFireNames;
        private static bool enableDetailedSubwayNames;

        private static bool enableDeathBlips;
        private static bool enableDeathArrow;

        private static bool enableAllyBlips;
        private static bool enableAllyOverhead;
        private static bool enableAllyOverheadWithMapZoom;

        private static bool enableEnemyBlips;
        private static bool enableEnemyOverhead;
        private static bool enableEnemyOverheadWithMapZoom;

        private static readonly float taxiDetectionRadius = 150f;
        private static readonly float discoveryRadius = 150f;

        private static readonly HashSet<uint> TaxiModelHashes = new HashSet<uint>()
        {
            3338918751, // TAXI
            1208856469, // TAXI2 / Roman's Cab
            1884962369  // CABBY
        };

        public class BlipLocation
        {
            public string DebugLabel { get; set; }
            public string InGameName { get; set; }
            public Vector3 Position { get; set; }
            public BlipIcon Sprite { get; set; }
            public eBlipColor Color { get; set; }
            public float Scale { get; set; }

            public BlipLocation(string debugLabel, string inGameName, Vector3 position, BlipIcon sprite, eBlipColor color = eBlipColor.BLIP_COLOR_WHITE, float scale = 1.0f)
            {
                DebugLabel = debugLabel;
                InGameName = inGameName;
                Position = position;
                Sprite = sprite;
                Color = color;
                Scale = scale;
            }
        }

        public class TaxiBlipConfig
        {
            public string DebugLabel { get; set; }
            public string InGameName { get; set; }
            public BlipIcon Sprite { get; set; }
            public eBlipColor Color { get; set; }
            public float Scale { get; set; }

            public TaxiBlipConfig(string debugLabel, string inGameName, BlipIcon sprite, eBlipColor color, float scale)
            {
                DebugLabel = debugLabel;
                InGameName = inGameName;
                Sprite = sprite;
                Color = color;
                Scale = scale;
            }
        }

        private static readonly List<BlipLocation> HospitalLocations = new List<BlipLocation>();
        private static readonly List<BlipLocation> PoliceStationLocations = new List<BlipLocation>();
        private static readonly List<BlipLocation> FireStationLocations = new List<BlipLocation>();
        private static readonly List<BlipLocation> SubwayStationLocations = new List<BlipLocation>();
        private static TaxiBlipConfig taxiConfig = null;

        private static readonly Dictionary<BlipLocation, NativeBlip> activeStaticBlips = new Dictionary<BlipLocation, NativeBlip>();
        private static readonly Dictionary<int, NativeBlip> trackedTaxiDrivers = new Dictionary<int, NativeBlip>();

        private static readonly Dictionary<int, NativeBlip> deadPedBlips = new Dictionary<int, NativeBlip>();
        private static readonly HashSet<int> ignoredDeadPeds = new HashSet<int>();

        private static readonly HashSet<int> allies = new HashSet<int>();
        private static readonly HashSet<int> nonAllies = new HashSet<int>();
        private static readonly Dictionary<int, NativeBlip> allyBlips = new Dictionary<int, NativeBlip>();

        private static readonly HashSet<int> enemies = new HashSet<int>();
        private static readonly HashSet<int> nonEnemies = new HashSet<int>();
        private static readonly Dictionary<int, NativeBlip> enemyBlips = new Dictionary<int, NativeBlip>();

        private static readonly HashSet<string> discoveredBlips = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static bool firstFrame = true;

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            Section = section;

            var name = "More Blips";
            enableMaster = settings.GetBoolean(section, name, true);
            enableDiscoverability = settings.GetBoolean(section, $"{name} - Enable Discoverability", true);

            enableDetailedHospitalNames = settings.GetBoolean(section, $"{name} - Hospital Detailed Blip Names", false);
            enableDetailedPoliceNames = settings.GetBoolean(section, $"{name} - Police Station Detailed Blip Names", false);
            enableDetailedFireNames = settings.GetBoolean(section, $"{name} - Fire Station Detailed Blip Names", false);
            enableDetailedSubwayNames = settings.GetBoolean(section, $"{name} - Subway Station Detailed Blip Names", true);

            enableHospitals = settings.GetBoolean(section, $"{name} - Hospitals", true);
            enablePoliceStations = settings.GetBoolean(section, $"{name} - Police Stations", true);
            enableFireStations = settings.GetBoolean(section, $"{name} - Fire Stations", true);
            enableSubwayStations = settings.GetBoolean(section, $"{name} - Subway Stations", true);
            enableTaxis = settings.GetBoolean(section, $"{name} - Nearby Taxis", true);

            enableDeathBlips = settings.GetBoolean(section, $"{name} - Death Blips", false);
            enableDeathArrow = settings.GetBoolean(section, $"{name} - Death Blips - Show Arrow", false);

            enableAllyBlips = settings.GetBoolean(section, $"{name} - Ally Blips", false);
            enableAllyOverhead = settings.GetBoolean(section, $"{name} - Ally Blips - Overhead", false);
            enableAllyOverheadWithMapZoom = settings.GetBoolean(section, $"{name} - Ally Blips - Overhead with Map Zoom", false);

            enableEnemyBlips = settings.GetBoolean(section, $"{name} - Enemy Blips", false);
            enableEnemyOverhead = settings.GetBoolean(section, $"{name} - Enemy Blips - Overhead", false);
            enableEnemyOverheadWithMapZoom = settings.GetBoolean(section, $"{name} - Enemy Blips - Overhead with Map Zoom", false);

            if (enableMaster)
            {
                Main.Log("MoreBlips script initialized...");
                LoadBlipsFromFile("IVSDKDotNet/scripts/LibertyTweaks/MoreBlips/Blips.txt");

                var totalBlips = HospitalLocations.Count + PoliceStationLocations.Count + FireStationLocations.Count + SubwayStationLocations.Count;
                Main.Log("Blips loaded from file. Count: " + totalBlips);
            }
        }

        public static void IngameStartup()
        {
            if (!enableMaster)
                return;

            firstFrame = true;
        }

        private static void LoadDiscoveredBlipsFromSave()
        {
            discoveredBlips.Clear();
            string savedData = Main.GetTheSaveGame().GetValue("DiscoveredBlips");
            if (!string.IsNullOrEmpty(savedData))
            {
                string[] labels = savedData.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string label in labels)
                {
                    discoveredBlips.Add(label.Trim());
                }
                Main.Log($"Loaded {discoveredBlips.Count} discovered blip(s) from save game.");
            }
        }

        private static void SaveDiscoveredBlipsToSave()
        {
            string savedData = string.Join(";", discoveredBlips);
            Main.GetTheSaveGame().SetValue("DiscoveredBlips", savedData);
            Main.GetTheSaveGame().Save();
            Main.Log($"Saved discovered blips to save game. Saved {discoveredBlips.Count} discovered blips.");
        }

        private static void LoadBlipsFromFile(string filePath)
        {
            HospitalLocations.Clear();
            PoliceStationLocations.Clear();
            FireStationLocations.Clear();
            SubwayStationLocations.Clear();
            taxiConfig = null;

            if (!File.Exists(filePath))
            {
                Main.Log($"[MoreBlips] Config file not found at: {filePath}");
                return;
            }

            string[] lines = File.ReadAllLines(filePath);

            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith("#") || trimmed.StartsWith("//"))
                    continue;

                string[] parts = trimmed.Split('|');
                if (parts.Length < 9)
                    continue;

                try
                {
                    string category = parts[0].Trim();
                    string debugLabel = parts[1].Trim();
                    string inGameName = parts[2].Trim();

                    float x = float.Parse(parts[3].Trim(), CultureInfo.InvariantCulture);
                    float y = float.Parse(parts[4].Trim(), CultureInfo.InvariantCulture);
                    float z = float.Parse(parts[5].Trim(), CultureInfo.InvariantCulture);

                    int spriteInt = int.Parse(parts[6].Trim());
                    int colorInt = int.Parse(parts[7].Trim());
                    float scale = float.Parse(parts[8].Trim(), CultureInfo.InvariantCulture);

                    BlipIcon sprite = (BlipIcon)spriteInt;
                    eBlipColor color = (eBlipColor)colorInt;
                    Vector3 pos = new Vector3(x, y, z);

                    BlipLocation loc = new BlipLocation(debugLabel, inGameName, pos, sprite, color, scale);

                    switch (category.ToLowerInvariant())
                    {
                        case "hospital":
                            HospitalLocations.Add(loc);
                            break;
                        case "policestation":
                        case "police":
                            PoliceStationLocations.Add(loc);
                            break;
                        case "firestation":
                        case "fire":
                            FireStationLocations.Add(loc);
                            break;
                        case "subwaystation":
                        case "subway":
                            SubwayStationLocations.Add(loc);
                            break;
                        case "taxi":
                        case "cab":
                            taxiConfig = new TaxiBlipConfig(debugLabel, inGameName, sprite, color, scale);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Main.Log($"[MoreBlips] Error parsing line: {line}. Details: {ex.Message}");
                }
            }
        }

        public static void Tick()
        {
            if (!enableMaster)
            {
                ClearAllBlips();
                return;
            }

            if (firstFrame)
            {
                if (enableDiscoverability)
                {
                    LoadDiscoveredBlipsFromSave();
                }
                firstFrame = false;
            }

            if (enableDiscoverability && Main.GameSaved)
            {
                SaveDiscoveredBlipsToSave();
            }

            ProcessStaticCategory(HospitalLocations, enableHospitals, enableDetailedHospitalNames);
            ProcessStaticCategory(PoliceStationLocations, enablePoliceStations, enableDetailedPoliceNames);
            ProcessStaticCategory(FireStationLocations, enableFireStations, enableDetailedFireNames);
            ProcessStaticCategory(SubwayStationLocations, enableSubwayStations, enableDetailedSubwayNames);

            if (enableTaxis)
                ProcessTaxiBlips();
            else
                ClearTaxiBlips();

            if (enableDeathBlips)
                ProcessDeathBlips();
            else
                ClearDeathBlips();

            if (enableAllyBlips)
                ProcessAllyBlips();
            else
                ClearAllyBlips();

            if (enableEnemyBlips)
                ProcessEnemyBlips();
            else
                ClearEnemyBlips();
        }

        #region Static & Taxi Processing
        private static void ProcessStaticCategory(List<BlipLocation> locations, bool isCategoryEnabled, bool isDetailedNamesEnabled)
        {
            Vector3 playerPos = Main.PlayerPos;

            foreach (var loc in locations)
            {
                bool blipExists = activeStaticBlips.TryGetValue(loc, out NativeBlip existingBlip);

                if (!isCategoryEnabled)
                {
                    if (blipExists)
                    {
                        existingBlip?.Delete();
                        activeStaticBlips.Remove(loc);
                    }
                    continue;
                }

                if (enableDiscoverability && !discoveredBlips.Contains(loc.DebugLabel))
                {
                    if (Vector3.Distance(playerPos, loc.Position) <= discoveryRadius)
                    {
                        discoveredBlips.Add(loc.DebugLabel);
                        Main.Log($"[MoreBlips] Discovered new location: {loc.DebugLabel}");
                    }
                    else
                    {
                        if (blipExists)
                        {
                            existingBlip?.Delete();
                            activeStaticBlips.Remove(loc);
                        }
                        continue;
                    }
                }

                if (blipExists)
                {
                    if (existingBlip != null)
                        continue;

                    activeStaticBlips.Remove(loc);
                }

                NativeBlip newBlip = NativeBlip.AddBlip(loc.Position);
                newBlip.Icon = loc.Sprite;
                newBlip.Color = loc.Color;
                newBlip.Scale = loc.Scale;
                newBlip.Name = isDetailedNamesEnabled ? loc.DebugLabel : loc.InGameName;
                newBlip.Display = eBlipDisplay.BLIP_DISPLAY_MAP_ONLY;
                newBlip.ShowOnlyWhenNear = true;

                activeStaticBlips.Add(loc, newBlip);
            }
        }

        private static bool IsTaxi(int veh)
        {
            GET_CAR_MODEL(veh, out uint modelHash);
            if (TaxiModelHashes.Contains(modelHash))
                return true;

            try
            {
                var vehicle = NativeWorld.GetVehicleInstanceFromHandle(veh);
                if (vehicle != null && vehicle.Handling != null)
                {
                    string handlingName = vehicle.Handling.Name;
                    if (!string.IsNullOrEmpty(handlingName))
                    {
                        if (handlingName.IndexOf("TAXI", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            handlingName.IndexOf("CAB", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }
                    }
                }
            }
            catch
            {
            }

            return false;
        }

        private static void ProcessTaxiBlips()
        {
            Vector3 playerPos = Main.PlayerPos;
            List<int> driversToRemove = new List<int>();

            foreach (var kvp in PedAndVehicleHelper.VehHandles)
            {
                int veh = kvp.Value;

                if (!DOES_VEHICLE_EXIST(veh) || IS_CAR_DEAD(veh) || IS_CAR_ON_FIRE(veh))
                    continue;

                if (IsTaxi(veh))
                {
                    GET_DRIVER_OF_CAR(veh, out int driver);

                    if (driver != 0 && DOES_CHAR_EXIST(driver) && !IS_CHAR_DEAD(driver) && !IS_CHAR_ON_FIRE(driver))
                    {
                        GET_CHAR_COORDINATES(driver, out Vector3 driverPos);
                        float distance = Vector3.Distance(playerPos, driverPos);

                        if (distance <= taxiDetectionRadius && !trackedTaxiDrivers.ContainsKey(driver))
                        {
                            NativeBlip taxiBlip = NativeBlip.AddBlip(driver);

                            if (taxiConfig != null)
                            {
                                taxiBlip.Icon = taxiConfig.Sprite;
                                taxiBlip.Color = taxiConfig.Color;
                                taxiBlip.Scale = taxiConfig.Scale;
                            }
                            else
                            {
                                taxiBlip.Icon = BlipIcon.Misc_TaxiRank;
                                taxiBlip.Color = eBlipColor.BLIP_COLOR_YELLOW;
                                taxiBlip.Scale = 1.0f;
                                taxiBlip.Name = "Taxi";
                            }

                            taxiBlip.Display = eBlipDisplay.BLIP_DISPLAY_MAP_ONLY;
                            taxiBlip.ShowOnlyWhenNear = true;

                            trackedTaxiDrivers.Add(driver, taxiBlip);
                        }
                    }
                }
            }

            foreach (var kvp in trackedTaxiDrivers)
            {
                int driver = kvp.Key;

                if (!DOES_CHAR_EXIST(driver) || IS_CHAR_DEAD(driver) || IS_CHAR_ON_FIRE(driver) || !IS_CHAR_IN_ANY_CAR(driver))
                {
                    driversToRemove.Add(driver);
                }
                else
                {
                    GET_CHAR_COORDINATES(driver, out Vector3 driverPos);
                    if (Vector3.Distance(playerPos, driverPos) > taxiDetectionRadius + 20f)
                    {
                        driversToRemove.Add(driver);
                    }
                }
            }

            foreach (int driver in driversToRemove)
            {
                if (trackedTaxiDrivers.TryGetValue(driver, out NativeBlip blip))
                {
                    blip?.Delete();
                    trackedTaxiDrivers.Remove(driver);
                }
            }
        }
        #endregion

        #region Death Blips Processing
        private static void ProcessDeathBlips()
        {
            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                int ped = kvp.Value;

                if (IsPedProperlyDead(ped) && !deadPedBlips.ContainsKey(ped) && !ignoredDeadPeds.Contains(ped) && !IS_CHAR_IN_ANY_CAR(ped))
                {
                    NativeBlip blip = NativeBlip.AddBlip(ped);
                    ConfigureDeathBlip(blip);
                    deadPedBlips.Add(ped, blip);
                }
            }

            List<int> pedsToRemove = new List<int>();

            foreach (var kvp in deadPedBlips)
            {
                int ped = kvp.Key;
                if (!DOES_CHAR_EXIST(ped) || ignoredDeadPeds.Contains(ped))
                {
                    pedsToRemove.Add(ped);
                }
            }

            foreach (int ped in pedsToRemove)
            {
                if (deadPedBlips.TryGetValue(ped, out NativeBlip blip))
                {
                    blip?.Delete();
                    deadPedBlips.Remove(ped);
                }
            }
        }

        public static bool IsPedProperlyDead(int ped)
        {
            if (!DOES_CHAR_EXIST(ped)) return false;
            GET_CHAR_HEALTH(ped, out uint hp);
            var dead = IS_CHAR_DEAD(ped) || hp < 90;
            var onFire = IS_CHAR_ON_FIRE(ped);
            return dead && !onFire;
        }

        private static void ConfigureDeathBlip(NativeBlip blip)
        {
            blip.Color = eBlipColor.BLIP_COLOR_GREY;
            blip.Scale = 0.5f;
            blip.Transparency = 200;
            blip.ShowOnlyWhenNear = true;
            blip.Display = enableDeathArrow ? eBlipDisplay.BLIP_DISPLAY_ARROW_AND_MAP : eBlipDisplay.BLIP_DISPLAY_MAP_ONLY;
            blip.Name = "Deceased";
        }

        public static void AddIgnoredPed(int ped)
        {
            if (ignoredDeadPeds.Add(ped))
            {
                if (deadPedBlips.TryGetValue(ped, out NativeBlip blip))
                {
                    blip?.Delete();
                    deadPedBlips.Remove(ped);
                }
            }
        }

        public static List<int> GetIgnoredPeds() => new List<int>(ignoredDeadPeds);
        public static List<int> GetDeadPeds() => deadPedBlips.Keys.Where(p => !ignoredDeadPeds.Contains(p)).ToList();
        #endregion

        #region Ally Blips Processing
        private static void ProcessAllyBlips()
        {
            GET_PLAYER_GROUP(Main.PlayerIndex, out int group);

            foreach (int pedHandle in PedAndVehicleHelper.PedHandles.Values)
            {
                if (pedHandle == 0) continue;

                if (!DOES_CHAR_EXIST(pedHandle))
                {
                    allies.Remove(pedHandle);
                    nonAllies.Remove(pedHandle);
                    continue;
                }

                bool isTrackedAlly = allies.Contains(pedHandle);
                bool isAlly = IS_GROUP_MEMBER(pedHandle, group);

                if (isTrackedAlly && IS_CHAR_DEAD(pedHandle))
                {
                    RemoveAlly(pedHandle);
                    continue;
                }

                if (isTrackedAlly && !isAlly)
                {
                    RemoveAlly(pedHandle);
                    nonAllies.Add(pedHandle);
                    continue;
                }

                if (nonAllies.Contains(pedHandle))
                {
                    if (!isAlly) continue;
                    nonAllies.Remove(pedHandle);
                }

                if (isTrackedAlly) continue;

                if (isAlly && allies.Add(pedHandle))
                {
                    NativeBlip blip = NativeBlip.AddBlip(pedHandle);
                    blip.Color = eBlipColor.BLIP_COLOR_CYAN;
                    blip.Name = "Ally";
                    blip.Display = eBlipDisplay.BLIP_DISPLAY_MAP_ONLY;
                    blip.Scale = 0.5f;
                    blip.Transparency = 255;
                    blip.Priority = 0;
                    blip.ShowOnlyWhenNear = true;

                    allyBlips[pedHandle] = blip;
                }
                else
                {
                    nonAllies.Add(pedHandle);
                }
            }

            if (!enableAllyOverhead && !enableAllyOverheadWithMapZoom) return;

            GET_HUD_COLOUR((int)eHudColour.HUD_COLOUR_BLUE, out int r, out int g, out int b, out _);

            foreach (int ally in allies.ToArray())
            {
                if (enableAllyOverhead && !enableAllyOverheadWithMapZoom)
                {
                    GIVE_PED_FAKE_NETWORK_NAME(ally, "Ally", r, g, b, 100);
                }
                else if (enableAllyOverheadWithMapZoom)
                {
                    if (NativeControls.IsGameKeyPressed(0, GameKey.RadarZoom))
                        GIVE_PED_FAKE_NETWORK_NAME(ally, "Ally", r, g, b, 100);
                    else
                        REMOVE_FAKE_NETWORK_NAME_FROM_PED(ally);
                }
                else
                {
                    REMOVE_FAKE_NETWORK_NAME_FROM_PED(ally);
                }
            }
        }

        private static void RemoveAlly(int pedHandle)
        {
            if (enableAllyOverhead || enableAllyOverheadWithMapZoom)
                REMOVE_FAKE_NETWORK_NAME_FROM_PED(pedHandle);

            allies.Remove(pedHandle);
            nonAllies.Remove(pedHandle);

            if (allyBlips.TryGetValue(pedHandle, out NativeBlip blip))
            {
                blip?.Delete();
                allyBlips.Remove(pedHandle);
            }
        }
        #endregion

        #region Enemy Blips Processing
        private static void ProcessEnemyBlips()
        {
            GET_PLAYER_GROUP(Main.PlayerIndex, out int group);

            foreach (int pedHandle in PedAndVehicleHelper.PedHandles.Values)
            {
                if (pedHandle == 0) continue;

                bool isTrackedEnemy = enemies.Contains(pedHandle);

                if (isTrackedEnemy && IS_CHAR_DEAD(pedHandle))
                {
                    RemoveEnemy(pedHandle);
                    continue;
                }

                if (!DOES_CHAR_EXIST(pedHandle) || IS_CHAR_DEAD(pedHandle))
                {
                    RemoveEnemy(pedHandle);
                    continue;
                }

                IVPed ped = NativeWorld.GetPedInstanceFromHandle(pedHandle);
                if (ped == null)
                {
                    RemoveEnemy(pedHandle);
                    continue;
                }

                bool isEnemy = IS_PED_IN_COMBAT(pedHandle) && !IS_PED_FLEEING(pedHandle)
                    && !IS_CHAR_RESPONDING_TO_EVENT(pedHandle, 2) && !IS_GROUP_MEMBER(pedHandle, group);

                if (isTrackedEnemy && !isEnemy)
                {
                    RemoveEnemy(pedHandle);
                    nonEnemies.Add(pedHandle);
                    continue;
                }

                GET_CHAR_MODEL(pedHandle, out uint pedModel);
                if (PedAndVehicleHelper.AnyCop.Contains(pedModel))
                {
                    nonEnemies.Add(pedHandle);
                    continue;
                }

                if (nonEnemies.Contains(pedHandle))
                {
                    if (!isEnemy) continue;
                    nonEnemies.Remove(pedHandle);
                }

                if (enemies.Contains(pedHandle)) continue;

                if (isEnemy && enemies.Add(pedHandle))
                {
                    NativeBlip blip = NativeBlip.AddBlip(pedHandle);
                    blip.Color = eBlipColor.BLIP_COLOR_RED;
                    blip.Name = "Enemy";
                    blip.Display = eBlipDisplay.BLIP_DISPLAY_MAP_ONLY;
                    blip.Scale = 0.5f;
                    blip.Priority = 0;
                    blip.Transparency = 255;
                    blip.ShowOnlyWhenNear = true;

                    enemyBlips[pedHandle] = blip;
                }
                else
                {
                    nonEnemies.Add(pedHandle);
                }
            }

            if (!enableEnemyOverhead && !enableEnemyOverheadWithMapZoom) return;

            foreach (int enemy in enemies.ToArray())
            {
                if (!DOES_CHAR_EXIST(enemy) || IS_CHAR_DEAD(enemy))
                {
                    REMOVE_FAKE_NETWORK_NAME_FROM_PED(enemy);
                    continue;
                }

                if (enableEnemyOverhead && !enableEnemyOverheadWithMapZoom)
                {
                    GIVE_PED_FAKE_NETWORK_NAME(enemy, "Enemy", 200, 0, 0, 100);
                }
                else if (enableEnemyOverheadWithMapZoom)
                {
                    if (NativeControls.IsGameKeyPressed(0, GameKey.RadarZoom))
                        GIVE_PED_FAKE_NETWORK_NAME(enemy, "Enemy", 200, 0, 0, 100);
                    else
                        REMOVE_FAKE_NETWORK_NAME_FROM_PED(enemy);
                }
                else
                {
                    REMOVE_FAKE_NETWORK_NAME_FROM_PED(enemy);
                }
            }
        }

        private static void RemoveEnemy(int pedHandle)
        {
            if (enableEnemyOverhead || enableEnemyOverheadWithMapZoom)
                REMOVE_FAKE_NETWORK_NAME_FROM_PED(pedHandle);

            enemies.Remove(pedHandle);
            nonEnemies.Remove(pedHandle);

            if (enemyBlips.TryGetValue(pedHandle, out NativeBlip blip))
            {
                blip?.Delete();
                enemyBlips.Remove(pedHandle);
            }
        }
        #endregion

        #region Cleanup Routines
        private static void ClearTaxiBlips()
        {
            foreach (var blip in trackedTaxiDrivers.Values)
                blip?.Delete();

            trackedTaxiDrivers.Clear();
        }

        private static void ClearDeathBlips()
        {
            foreach (var blip in deadPedBlips.Values)
                blip?.Delete();

            deadPedBlips.Clear();
        }

        private static void ClearAllyBlips()
        {
            foreach (int handle in allies.ToArray())
                RemoveAlly(handle);

            allyBlips.Clear();
            allies.Clear();
            nonAllies.Clear();
        }

        private static void ClearEnemyBlips()
        {
            foreach (int handle in enemies.ToArray())
                RemoveEnemy(handle);

            enemyBlips.Clear();
            enemies.Clear();
            nonEnemies.Clear();
        }

        private static void ClearAllStaticBlips()
        {
            foreach (var blip in activeStaticBlips.Values)
                blip?.Delete();

            activeStaticBlips.Clear();
        }

        private static void ClearAllBlips()
        {
            ClearAllStaticBlips();
            ClearTaxiBlips();
            ClearDeathBlips();
            ClearAllyBlips();
            ClearEnemyBlips();
        }
        #endregion
    }
}
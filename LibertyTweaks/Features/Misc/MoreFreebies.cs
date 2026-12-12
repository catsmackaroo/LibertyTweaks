using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Linq;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Office2010.Word;
using System.Numerics;
using System.IO;

namespace LibertyTweaks
{
    internal class MoreFreebies
    {
        internal class FreebieEntry
        {
            public List<string> HandlingNames { get; set; } = new List<string>();
            public string SpecialType { get; set; } 
            public int? Weapon { get; set; }
            public int? Ammo { get; set; }
            public int? Health { get; set; }
            public int? Armor { get; set; }
            public string Message { get; set; }
            public int Chance { get; set; } = 100;
            public int? Money1 { get; set; }
            public int? Money2 { get; set; }
        }

        internal static List<FreebieEntry> LoadFreebies(string filePath)
        {
            var freebies = new List<FreebieEntry>();
            if (!File.Exists(filePath))
            {
                Main.Log($"File not found: {filePath}");
                return freebies;
            }

            FreebieEntry current = null;
            foreach (var rawLine in File.ReadAllLines(filePath))
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#"))
                    continue;

                if (line.StartsWith("Vehicle=", StringComparison.OrdinalIgnoreCase))
                {
                    if (current != null)
                        freebies.Add(current);

                    var vehicleValue = line.Substring("Vehicle=".Length).Trim();
                    var entry = new FreebieEntry();

                    var specialTypes = new[] { "AnyPolice", "AnyCar", "AnyBike", "AnyHeli", "AnyCivilianCar" };
                    if (specialTypes.Any(st => vehicleValue.Equals(st, StringComparison.OrdinalIgnoreCase)))
                    {
                        entry.SpecialType = vehicleValue;
                    }
                    else
                    {
                        entry.HandlingNames = vehicleValue
                            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(s => s.Trim())
                            .Where(s => !string.IsNullOrEmpty(s))
                            .ToList();
                    }
                    current = entry;
                }
                else if (current != null)
                {
                    if (line.StartsWith("Weapon=", StringComparison.OrdinalIgnoreCase))
                        current.Weapon = int.TryParse(line.Substring("Weapon=".Length).Trim(), out var w) ? w : (int?)null;
                    else if (line.StartsWith("Ammo=", StringComparison.OrdinalIgnoreCase))
                        current.Ammo = int.TryParse(line.Substring("Ammo=".Length).Trim(), out var a) ? a : (int?)null;
                    else if (line.StartsWith("Health=", StringComparison.OrdinalIgnoreCase))
                        current.Health = int.TryParse(line.Substring("Health=".Length).Trim(), out var h) ? h : (int?)null;
                    else if (line.StartsWith("Armor=", StringComparison.OrdinalIgnoreCase))
                        current.Armor = int.TryParse(line.Substring("Armor=".Length).Trim(), out var ar) ? ar : (int?)null;
                    else if (line.StartsWith("Message=", StringComparison.OrdinalIgnoreCase))
                        current.Message = line.Substring("Message=".Length).Trim();
                    else if (line.StartsWith("Chance=", StringComparison.OrdinalIgnoreCase))
                        current.Chance = int.TryParse(line.Substring("Chance=".Length).Trim(), out var c) ? c : 100;
                    else if (line.StartsWith("Money1=", StringComparison.OrdinalIgnoreCase))
                        current.Money1 = int.TryParse(line.Substring("Money1=".Length).Trim(), out var m1) ? m1 : (int?)null;
                    else if (line.StartsWith("Money2=", StringComparison.OrdinalIgnoreCase))
                        current.Money2 = int.TryParse(line.Substring("Money2=".Length).Trim(), out var m2) ? m2 : (int?)null;
                }
            }

            if (current != null)
                freebies.Add(current);

            return freebies;
        }

        private static bool enable;
        private static bool enableSfx;
        private static bool disableVanillaFreebies;
        public static List<FreebieEntry> Freebies { get; private set; }
        private static readonly HashSet<int> usedVehicleHandles = new HashSet<int>();
        private static readonly HashSet<int> disabledFreebiesVehicleHandles = new HashSet<int>();
        private static readonly Random rng = new Random();
        private static readonly Dictionary<int, HashSet<int>> attemptedBuffs = new Dictionary<int, HashSet<int>>();

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            MoreFreebies.Section = section;
            var name = "More Freebies";
            enable = settings.GetBoolean(section, $"{name}", false);
            enableSfx = settings.GetBoolean(section, $"{name} - Sound Effects (Health/Armor)", false);
            disableVanillaFreebies = settings.GetBoolean(section, $"{name} - Disable Vanilla Freebies", false);

            var localDir = AppDomain.CurrentDomain.BaseDirectory;
            var freebiesPath = System.IO.Path.Combine(localDir, "IVSDKDotNet", "scripts", "LibertyTweaks", "MoreFreebies", "Freebies.txt");
            Freebies = LoadFreebies(freebiesPath);

            if (enable)
            {
                Main.Log("script initialized.");
                Main.Log($"Loaded {Freebies.Count} freebie entries from {freebiesPath}.");
            }
        }

        public static void Tick()
        {
            if (!enable)
            {
                //Main.Log("MoreFreebies: Not enabled.");
                return;
            }

            if (disableVanillaFreebies)
            {
                foreach (var kvp in PedAndVehicleHelper.VehHandles)
                {
                    var car = kvp.Value;
                    var vehicle = NativeWorld.GetVehicleInstanceFromHandle(car);
                    DisableVanillaFreebies(vehicle);
                }
            }

            if (!TickChecks())
                return;

            var playerVehicle = Main.PlayerVehicle;
            if (playerVehicle == null)
                return;

            if (!IsBuffAvailable(playerVehicle))
                return;

            int vehHandle = playerVehicle.GetHandle();
            if (!attemptedBuffs.TryGetValue(vehHandle, out var attempted))
            {
                attempted = new HashSet<int>();
                attemptedBuffs[vehHandle] = attempted;
            }

            int index = 0;
            foreach (var freebie in GetFreebiesForVehicle(playerVehicle))
            {
                if (attempted.Contains(index))
                {
                    index++;
                    continue;
                }

                int roll = rng.Next(1, 101);
                if (roll <= freebie.Chance)
                {
                    Main.Log($"Freebie GRANTED (roll {roll} <= chance {freebie.Chance}).");
                    GiveFreebie(freebie);
                    MarkVehicleBuffUsed(playerVehicle);
                    break;
                }
                else
                {
                    Main.Log($"Freebie NOT granted (roll {roll} > chance {freebie.Chance}).");
                    attempted.Add(index);
                }
                index++;
            }
        }

        private static bool TickChecks()
        {
            if (!IS_PLAYER_PLAYING(Main.PlayerIndex))
            {
                return false;
            }

            if (!IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
            {
                return false;
            }

            if (!IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
            {
                return false;
            }

            return true;
        }
        private static void DisableVanillaFreebies(IVVehicle vehicle)
        {
            if (vehicle == null || !vehicle.Exists())
                return;

            if (disabledFreebiesVehicleHandles.Contains(vehicle.GetHandle()))
                return;

            SET_FREEBIES_IN_VEHICLE(vehicle.GetHandle(), false);
            disabledFreebiesVehicleHandles.Add(vehicle.GetHandle());
        }
        private static void GiveFreebie(FreebieEntry freebie)
        {
            if (freebie == null)
                return;

            var ped = Main.PlayerPed;
            if (freebie.Health.HasValue)
            {
                GET_CHAR_HEALTH(Main.PlayerHandle, out uint health);

                if (health == Main.PlayerPed.PlayerInfo.MaxHealth)
                    return;

                SET_CHAR_HEALTH(ped.GetHandle(), health + (uint)freebie.Health.Value);
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_GAME_PICKUP_HEALTH");
            }

            if (freebie.Armor.HasValue)
            {
                ADD_ARMOUR_TO_CHAR(ped.GetHandle(), freebie.Armor.Value);
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_GAME_PICKUP_BODYARMOUR");
            }

            if (freebie.Weapon.HasValue)
            {
                int weaponId = freebie.Weapon.Value;
                int ammo = freebie.Ammo ?? 0;
                if (ammo == 0)
                    ammo = 1;

                var freebieWeaponInfo = IVWeaponInfo.GetWeaponInfo((uint)weaponId);
                var freebieSlot = freebieWeaponInfo.WeaponSlot;

                var inventory = WeaponHelpers.GetWeaponInventory(true);

                bool hasSameWeapon = false;
                bool hasOtherWeaponInSlot = false;

                foreach (var invWeapon in inventory)
                {
                    var invWeaponInfo = IVWeaponInfo.GetWeaponInfo((uint)invWeapon);
                    if (invWeapon == (eWeaponType)weaponId)
                    {
                        hasSameWeapon = true;
                        break;
                    }
                    if (invWeaponInfo.WeaponSlot == freebieSlot)
                    {
                        hasOtherWeaponInSlot = true;
                    }
                }

                if (hasSameWeapon)
                {
                    GIVE_WEAPON_TO_CHAR(ped.GetHandle(), weaponId, ammo, false);
                }
                else if (!hasOtherWeaponInSlot)
                {
                    GIVE_WEAPON_TO_CHAR(ped.GetHandle(), weaponId, ammo, false);
                }
            }

            if (!string.IsNullOrEmpty(freebie.Message))
                Main.TryShowMessage(freebie.Message);

            if (freebie.Money1.HasValue && freebie.Money2.HasValue)
            {
                int min = freebie.Money1.Value;
                int max = freebie.Money2.Value;
                int amount = Main.GenerateRandomNumber(min, max);
                Main.Log($"Giving player ${amount} (range {min}-{max}).");
                Main.PlayerPed.PlayerInfo.AddMoney(amount);
            }
            else if (freebie.Money1.HasValue)
            {
                Main.Log($"Giving player ${freebie.Money1.Value}.");
                Main.PlayerPed.PlayerInfo.AddMoney(freebie.Money1.Value);
            }
        }

        private static IEnumerable<FreebieEntry> GetFreebiesForVehicle(IVVehicle vehicle)
        {
            if (vehicle == null || !vehicle.Exists())
                yield break;

            var handlingName = vehicle.Handling.Name;

            foreach (var freebie in Freebies)
            {
                if (freebie.HandlingNames != null && freebie.HandlingNames.Any() &&
                    freebie.HandlingNames.Any(hn => hn.Equals(handlingName, StringComparison.OrdinalIgnoreCase)))
                {
                    yield return freebie;
                }
                else if (!string.IsNullOrEmpty(freebie.SpecialType))
                {
                    if (freebie.SpecialType.Equals("AnyPolice", StringComparison.OrdinalIgnoreCase) && IsPoliceVehicle(vehicle))
                        yield return freebie;
                    else if (freebie.SpecialType.Equals("AnyCar", StringComparison.OrdinalIgnoreCase) && IsCar(vehicle))
                        yield return freebie;
                    else if (freebie.SpecialType.Equals("AnyBike", StringComparison.OrdinalIgnoreCase) && IsBike(vehicle))
                        yield return freebie;
                    else if (freebie.SpecialType.Equals("AnyHeli", StringComparison.OrdinalIgnoreCase) && IsHeli(vehicle))
                        yield return freebie;
                    else if (freebie.SpecialType.Equals("AnyCivilianCar", StringComparison.OrdinalIgnoreCase) && IsCivilianCar(vehicle))
                        yield return freebie;
                }
            }
        }

        private static bool IsBuffAvailable(IVVehicle vehicle)
        {
            if (vehicle == null || !vehicle.Exists())
                return false; 

            if (PersonalVehicleHandler.TrackedVehicle.GetHandle() != 0)
            {
                if (vehicle.GetHandle() == PersonalVehicleHandler.TrackedVehicle.GetHandle())
                {
                    return false;
                }
            }

            if (PersonalVehicleHandler.BasicVehicle.GetHandle() != 0)
            {
                if (vehicle.GetHandle() == PersonalVehicleHandler.BasicVehicle.GetHandle())
                {
                    return false;
                }
            }

            //if (IS_CAR_A_MISSION_CAR(vehicle.GetHandle()))
            //{
            //    return false; 
            //}

            return !usedVehicleHandles.Contains(vehicle.GetHandle());
        }

        private static void MarkVehicleBuffUsed(IVVehicle vehicle)
        {
            if (vehicle != null && vehicle.Exists())
                usedVehicleHandles.Add(vehicle.GetHandle());
        }

        private static bool IsPoliceVehicle(IVVehicle vehicle)
        {
            return IS_EMERGENCY_SERVICES_VEHICLE(vehicle.GetHandle());
        }
        private static bool IsCar(IVVehicle vehicle)
        {
            return IS_THIS_MODEL_A_CAR((uint)vehicle.ModelIndex)
                && !IS_THIS_MODEL_A_TRAIN((uint)vehicle.ModelIndex)
                && !IS_THIS_MODEL_A_HELI((uint)vehicle.ModelIndex);
        }

        private static bool IsBike(IVVehicle vehicle)
        {
            return IS_THIS_MODEL_A_BIKE((uint)vehicle.ModelIndex);
        }

        private static bool IsHeli(IVVehicle vehicle)
        {
            return IS_THIS_MODEL_A_HELI((uint)vehicle.ModelIndex);
        }

        private static bool IsCivilianCar(IVVehicle vehicle)
        {
            GET_CAR_MODEL(vehicle.GetHandle(), out uint model);
            return !IS_EMERGENCY_SERVICES_VEHICLE(vehicle.GetHandle()) && !IS_THIS_MODEL_A_BIKE(model);
        }
    }
}

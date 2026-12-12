using CCL.GTAIV;
using IVSDKDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class ImprovedCrashes
    {
        private static bool enable;
        private static bool enableDoors;
        private static bool enableDetachables;
        private static bool enableTireBursts;
        private static bool enableWheelDetach;
        private static bool enableEngineCutoff;

        private const int MinorCrashThreshold = 15;
        private const int TireBurstThreshold = 13;
        private const int WheelDetachThreshold = 10;
        private const int EngineCutOffThreshold = 10;

        private static List<int> excludedVehicleIDs;
        private static List<string> excludedVehicleModelsList;
        private static bool firstFrame = true;
        public static string section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            ImprovedCrashes.section = section;
            enable = settings.GetBoolean(section, "Improved Car Crashes", false);
            enableDoors = settings.GetBoolean(section, "Improved Car Crashes - Doors Can Open", false);
            enableDetachables = settings.GetBoolean(section, "Improved Car Crashes - General Detachables", false);
            enableTireBursts = settings.GetBoolean(section, "Improved Car Crashes - Tires Can Burst", false);
            enableWheelDetach = settings.GetBoolean(section, "Improved Car Crashes - Wheels Can Detach", false);
            enableEngineCutoff = settings.GetBoolean(section, "Improved Car Crashes - Engine Can Break", false);

            excludedVehicleModelsList = new List<string>();
            string vehicleModels = settings.GetValue(section, "Improved Car Crashes - Excluded Vehicles", "");
            if (!string.IsNullOrWhiteSpace(vehicleModels))
                excludedVehicleModelsList.AddRange(vehicleModels.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));

            if (enable)
            {
                Main.Log("script initialized...");
                Main.Log($"Doors: {enableDoors} | Detachables: {enableDetachables} | Tires: {enableTireBursts} | Wheels: {enableWheelDetach} | Engine: {enableEngineCutoff}");
                Main.Log($"Excluded vehicles: {string.Join(", ", excludedVehicleModelsList)}");
            }
        }

        private static int ConvertStringToID(string modelName)
        {
            var num = RAGE.AtStringHash(modelName);
            IVModelInfo.GetModelInfo(num, out var index);
            return index;
        }

        public static void IngameStartup()
        {
            if (!enable)
                return;

            firstFrame = true;
        }

        public static void Tick()
        {
            if (!enable) return;

            if (firstFrame)
            {
                excludedVehicleIDs = new List<int>();
                foreach (var modelName in excludedVehicleModelsList)
                    excludedVehicleIDs.Add(ConvertStringToID(modelName.Trim()));
                Main.Log("Excluded vehicles: " + string.Join(", ", excludedVehicleModelsList) + " with IDs: " + string.Join(", ", excludedVehicleIDs));

                if (excludedVehicleIDs.Contains(0))
                    Main.Log("An ID of 0 was found. Either the model can't be loaded, or an error occurred. Ensure no typos are in the .ini. The model may not have loaded if it's an episode specific one.");

                firstFrame = false;
            }

            // Get all vehicles with significant damage and their damage amount
            var damagedVehicles = PedAndVehicleHelper.GetVehiclesWithSignificantDamageWithAmount(50);

            //if (damagedVehicles.Count != 0)
            //    IVGame.ShowSubtitleMessage($"Damaged vehicles: {damagedVehicles.Count}");

            foreach (var kvp in damagedVehicles)
            {
                var vehicleIV = kvp.Key;
                int damageAmount = kvp.Value;

                if (vehicleIV == null || vehicleIV.GetHandle() == 0 || vehicleIV.InstGta == UIntPtr.Zero || vehicleIV.Matrix.Pos == Vector3.Zero)
                    continue;

                GET_CAR_MODEL(vehicleIV.GetHandle(), out uint carModel);

                if (IS_THIS_MODEL_A_BIKE(carModel))
                    continue;

                if (excludedVehicleIDs.Contains((int)carModel))
                    continue;

                HandleCarCrashes(vehicleIV, damageAmount);
            }
        }

        private static void HandleCarCrashes(IVVehicle vehicleIV, int damageAmount)
        {
            bool only2wheels = vehicleIV.WheelCount <= 2;
            uint randomPart = GenerateUniqueRandomPart(vehicleIV, only2wheels);
            
            if (vehicleIV.GetHandle() == 0 || vehicleIV.InstGta == UIntPtr.Zero || randomPart == 0)
                return;

            int crashLevel = 0;
            if (damageAmount > 400) crashLevel = 4;
            else if (damageAmount > 200) crashLevel = 3;
            else if (damageAmount > 100) crashLevel = 2;
            else if (damageAmount > 0) crashLevel = 1;

            if (crashLevel >= 2)
            {
                int rndMax = 100 - (crashLevel * 10);
                int rnd = Main.GenerateRandomNumber(0, rndMax);
                HandleMinorCrashes(rnd, vehicleIV, randomPart);
            }

            if (crashLevel >= 3 && vehicleIV.WheelCount != 0)
            {
                int rndMax = 10 - crashLevel;
                int rnd = Main.GenerateRandomNumber(0, rndMax);
                HandleHarshCrashes(rnd, vehicleIV);
            }
        }
        private static void HandleMinorCrashes(int rnd, IVVehicle vehicleIV, uint randomPart)
        {
            if (vehicleIV.GetHandle() == 0 || vehicleIV.InstGta == UIntPtr.Zero)
                return;

            if (rnd <= MinorCrashThreshold && vehicleIV.DoorCount != 0 && enableDoors)
                OpenAndBreakCarDoor(vehicleIV);
            
            if (rnd <= TireBurstThreshold && vehicleIV.WheelCount != 0 && enableTireBursts)
                DetermineTireToBurst(vehicleIV, rnd);

            if (rnd <= MinorCrashThreshold && randomPart != 0 && enableDetachables)
            {
                if (Vector3.Distance(Main.PlayerPos, vehicleIV.Matrix.Pos) > 10)
                    return;

                if (vehicleIV.InstGta != UIntPtr.Zero)
                {
                    try
                    {
                        IVPhInstGta phInst = IVPhInstGta.FromUIntPtr(vehicleIV.InstGta);
                        phInst.DetachFragmentGroup(randomPart);
                    }
                    catch (Exception ex)
                    {
                        Main.LogError($"Failed to detach fragment group {randomPart} for vehicle {vehicleIV.GetHandle()}: {ex.Message}");
                    }
                }
            }
        }
        private static void HandleHarshCrashes(int rnd, IVVehicle vehicleIV)
        {
            if (enableEngineCutoff)
                CutOffEngine(rnd, vehicleIV);

            if (Vector3.Distance(Main.PlayerPos, vehicleIV.Matrix.Pos) > 10f)
                return;

            if (enableWheelDetach)
                DetermineWheels(rnd, vehicleIV);
        }

        private static uint GenerateUniqueRandomPart(IVVehicle vehicleIV, bool only2wheels)
        {

            GET_CAR_MODEL(vehicleIV.GetHandle(), out uint model);
            if (IS_THIS_MODEL_A_BOAT(model)) return 0;

            uint randomPart = (uint)Main.GenerateRandomNumber(1, 27);
            IVVehicleWheel vehWheel1 = vehicleIV.Wheels[0];
            IVVehicleWheel vehWheel2 = vehicleIV.Wheels[1];
            ushort vehwheelgroup1 = vehWheel1.GroupID;
            ushort vehwheelgroup2 = vehWheel2.GroupID;

            if (randomPart == vehwheelgroup1 || randomPart == vehwheelgroup2)
                randomPart = (uint)Main.GenerateRandomNumber(1, 27);

            if (!only2wheels)
            {
                IVVehicleWheel vehWheel3 = vehicleIV.Wheels[2];
                IVVehicleWheel vehWheel4 = vehicleIV.Wheels[3];
                ushort vehwheelgroup3 = vehWheel3.GroupID;
                ushort vehwheelgroup4 = vehWheel4.GroupID;

                if (randomPart == vehwheelgroup3 || randomPart == vehwheelgroup4)
                    randomPart = (uint)Main.GenerateRandomNumber(1, 30);
            }

            return randomPart;
        }
        private static void OpenAndBreakCarDoor(IVVehicle vehicleIV)
        {
            uint door = (uint)Main.GenerateRandomNumber(0, (int)vehicleIV.DoorCount);
            OPEN_CAR_DOOR(vehicleIV.GetHandle(), door);
            Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(Main.GenerateRandomNumber(0, 3)), "Main", () =>
            {
                BREAK_CAR_DOOR(vehicleIV.GetHandle(), door, false);
            });
        }
        private static void DetermineTireToBurst(IVVehicle vehicleIV, int rnd)
        {
            // Get the speed vector from the vehicle
            Vector3 speedVector = Main.PlayerVehicle.GetSpeedVector(true);

            // Determine which tire to burst based on the speed vector
            if (speedVector.X > 0) // Moving to the right
            {
                if (rnd <= TireBurstThreshold && vehicleIV.WheelCount != 0 && enableTireBursts)
                {
                    BurstSpecificTire(vehicleIV, 2); // Front right tire
                }
            }
            else if (speedVector.X < 0) // Moving to the left
            {
                if (rnd <= TireBurstThreshold && vehicleIV.WheelCount != 0 && enableTireBursts)
                {
                    BurstSpecificTire(vehicleIV, 0); // Front left tire
                }
            }
            else // No significant side movement, burst a random tire
            {
                if (rnd <= TireBurstThreshold && vehicleIV.WheelCount != 0 && enableTireBursts)
                {
                    BurstSpecificTire(vehicleIV, Main.GenerateRandomNumber(0, 3));
                }
            }
        }

        private static void BurstSpecificTire(IVVehicle vehicleIV, int tireIndex)
        {
            IVVehicleWheel vehWheel = vehicleIV.Wheels[tireIndex];
            if (vehWheel != null && vehWheel.TireHealth != 0)
            {
                BURST_CAR_TYRE(vehicleIV.GetHandle(), (uint)tireIndex);
            }
        }
        private static void CutOffEngine(int rnd, IVVehicle vehicleIV)
        {
            if (rnd <= EngineCutOffThreshold)
            {
                SET_CAR_ENGINE_ON(vehicleIV.GetHandle(), false, false);
            }
        }

        private static void DetermineWheels(int rnd, IVVehicle vehicleIV)
        {
            ushort vehwheelgroup0 = vehicleIV.Wheels[0].GroupID;
            ushort vehwheelgroup1 = vehicleIV.Wheels[1].GroupID;
            ushort vehwheelgroup2 = vehicleIV.WheelCount > 2 ? vehicleIV.Wheels[2].GroupID : (ushort)0;
            ushort vehwheelgroup3 = vehicleIV.WheelCount > 2 ? vehicleIV.Wheels[3].GroupID : (ushort)0;

            var (backDeformation, frontDeformation) = GetDeformation(vehicleIV);

            ushort minGroup, maxGroup;

            if (frontDeformation)
            {
                minGroup = vehwheelgroup0;
                maxGroup = vehwheelgroup1;
            }
            else if (backDeformation)
            {
                minGroup = vehwheelgroup2;
                maxGroup = vehwheelgroup3;
            }
            else
                return;

            // Get the speed vector from the vehicle
            Vector3 speedVector = Main.PlayerVehicle.GetSpeedVector(true);

            // Determine which side to detach based on the speed vector
            if (speedVector.X > 0) // Moving to the right
            {
                if (rnd <= WheelDetachThreshold)
                    DetachWheel(vehicleIV, vehwheelgroup2, vehwheelgroup3); // Detach right wheels

                if (rnd <= WheelDetachThreshold / 2)
                    DetachWheel(vehicleIV, vehwheelgroup2, vehwheelgroup3); // Detach right wheels
            }
            else if (speedVector.X < 0) // Moving to the left
            {
                if (rnd <= WheelDetachThreshold)
                    DetachWheel(vehicleIV, vehwheelgroup0, vehwheelgroup1); // Detach left wheels

                if (rnd <= WheelDetachThreshold / 2)
                    DetachWheel(vehicleIV, vehwheelgroup0, vehwheelgroup1); // Detach left wheels
            }
            else // No significant side movement, detach based on front/back deformation
            {
                if (rnd <= WheelDetachThreshold)
                    DetachWheel(vehicleIV, minGroup, maxGroup);

                if (rnd <= WheelDetachThreshold / 2)
                    DetachWheel(vehicleIV, minGroup, maxGroup);
            }
        }

        private static void DetachWheel(IVVehicle vehicleIV, ushort minGroup, ushort maxGroup)
        {
            IVPhInstGta.FromUIntPtr(vehicleIV.InstGta).DetachFragmentGroup((uint)Main.GenerateRandomNumber(minGroup, maxGroup));
            SET_CAR_ENGINE_ON(vehicleIV.GetHandle(), false, false);
        }

        private static (bool backDeformation, bool frontDeformation) GetDeformation(IVVehicle vehicleIV)
        {
            if (vehicleIV != null)
            {
                GET_CAR_MODEL(vehicleIV.GetHandle(), out uint model);
                GET_MODEL_DIMENSIONS(model, out Vector3 min, out Vector3 max);
                GET_CAR_DEFORMATION_AT_POS(vehicleIV.GetHandle(), min, out Vector3 backdeformation);
                GET_CAR_DEFORMATION_AT_POS(vehicleIV.GetHandle(), max, out Vector3 frontdeformation);

                bool isBackDeformed = backdeformation != Vector3.Zero;
                bool isFrontDeformed = frontdeformation != Vector3.Zero;

                return (isBackDeformed, isFrontDeformed);
            }
            return (false, false);
        }       

    }
}

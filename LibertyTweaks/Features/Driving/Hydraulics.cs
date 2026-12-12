using CCL.GTAIV;
using IVSDKDotNet;
using System;
using System.Numerics;
using System.Windows.Input;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class Hydraulics
    {
        public static bool enable;
        private static bool HasHydraulicsInstalled = false;
        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            Hydraulics.section = section;
            enable = settings.GetBoolean(section, "Hydraulics", false);

            if (enable)
                Main.Log("script initialized...");
        }
        private static Vector3[] defaultWheelPositions = null;
        private static float hydraulicOffset = -0.35f;
        private static float idleOffset = -0.01f;
        private static float resetSpeed = 0.02f; 
        public static void Tick()
        {
            if (!enable || IS_PAUSE_MENU_ACTIVE()) return;

            if (!IS_CHAR_IN_ANY_CAR(Main.PlayerHandle)
                || IS_PAUSE_MENU_ACTIVE()
                || IS_CHAR_IN_ANY_BOAT(Main.PlayerHandle)
                || IS_CHAR_IN_ANY_HELI(Main.PlayerHandle))
            {
                return;
            }

            IVVehicle vehicleIV = IVVehicle.FromUIntPtr(Main.PlayerPed.GetVehicle());
            HasHydraulicsInstalled = vehicleIV.HandlingFlags.HydraulicInst ||
                (Main.PlayerVehicle.GetHandle() == PersonalVehicleHandler.TrackedVehicle.GetHandle() && !TrackedVehicle.CurrentVehicleData.IsImpounded && TrackedVehicle.CurrentVehicleData.HasHydraulics);
            if (!HasHydraulicsInstalled) return;


            if (defaultWheelPositions == null || defaultWheelPositions.Length != vehicleIV.Wheels.Length)
            {
                defaultWheelPositions = new Vector3[vehicleIV.Wheels.Length];
                for (int i = 0; i < vehicleIV.Wheels.Length; i++)
                    defaultWheelPositions[i] = vehicleIV.Wheels[i].Position;
            }

            // Numpad input mapping
            bool np8 = Keyboard.IsKeyDown(Key.NumPad8);
            bool np2 = Keyboard.IsKeyDown(Key.NumPad2);
            bool np4 = Keyboard.IsKeyDown(Key.NumPad4);
            bool np6 = Keyboard.IsKeyDown(Key.NumPad6);
            bool np5 = Keyboard.IsKeyDown(Key.NumPad5);

            // Collect all wheel indices that should be "up"
            var wheelsUp = new System.Collections.Generic.HashSet<int>();

            if (np8 && np4) wheelsUp.Add(0); // Front Left
            else if (np8 && np6) wheelsUp.Add(2); // Front Right
            else if (np2 && np4) wheelsUp.Add(1); // Rear Left
            else if (np2 && np6) wheelsUp.Add(3); // Rear Right
            else if (np8) { wheelsUp.Add(0); wheelsUp.Add(2); } // Front
            else if (np2) { wheelsUp.Add(1); wheelsUp.Add(3); } // Rear
            else if (np4) { wheelsUp.Add(0); wheelsUp.Add(1); } // Left
            else if (np6) { wheelsUp.Add(2); wheelsUp.Add(3); } // Right
            else if (np5) { wheelsUp.Add(0); wheelsUp.Add(1); wheelsUp.Add(2); wheelsUp.Add(3); } // All Up

            // Only apply hydraulics if not in air
            if (!IS_CAR_IN_AIR_PROPER(vehicleIV.GetHandle()))
            {
                for (int i = 0; i < vehicleIV.Wheels.Length; i++)
                {
                    float currentZ = vehicleIV.Wheels[i].Position.Z;
                    float targetZ = wheelsUp.Contains(i)
                        ? defaultWheelPositions[i].Z + hydraulicOffset
                        : defaultWheelPositions[i].Z + idleOffset;

                    float diffZ = targetZ - currentZ;
                    if (Math.Abs(diffZ) > resetSpeed)
                    {
                        float step = Math.Sign(diffZ) * resetSpeed;
                        if (Math.Abs(step) > Math.Abs(diffZ))
                            step = diffZ;
                        vehicleIV.Wheels[i].Position = new Vector3(
                            vehicleIV.Wheels[i].Position.X,
                            vehicleIV.Wheels[i].Position.Y,
                            currentZ + step
                        );
                    }
                    else
                    {
                        vehicleIV.Wheels[i].Position = new Vector3(
                            vehicleIV.Wheels[i].Position.X,
                            vehicleIV.Wheels[i].Position.Y,
                            targetZ
                        );
                    }
                }
            }
            else
            {
                // If in air, always reset all wheels to default (no idle offset)
                for (int i = 0; i < vehicleIV.Wheels.Length; i++)
                {
                    float currentZ = vehicleIV.Wheels[i].Position.Z;
                    float targetZ = defaultWheelPositions[i].Z;
                    float diffZ = targetZ - currentZ;
                    if (Math.Abs(diffZ) > resetSpeed)
                    {
                        float step = Math.Sign(diffZ) * resetSpeed;
                        if (Math.Abs(step) > Math.Abs(diffZ))
                            step = diffZ;
                        vehicleIV.Wheels[i].Position = new Vector3(
                            vehicleIV.Wheels[i].Position.X,
                            vehicleIV.Wheels[i].Position.Y,
                            currentZ + step
                        );
                    }
                    else
                    {
                        vehicleIV.Wheels[i].Position = new Vector3(
                            vehicleIV.Wheels[i].Position.X,
                            vehicleIV.Wheels[i].Position.Y,
                            targetZ
                        );
                    }
                }

            }
        }
    }
}

using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Numerics;
using System.Collections.Concurrent;

namespace LibertyTweaks
{
    internal class TestVehicleFlags
    {
        // Store previous flag states between ticks
        private static readonly Dictionary<string, bool> _prevFlagStates = new Dictionary<string, bool>();
        // Store previous lights state per vehicle
        private static readonly Dictionary<IntPtr, byte[]> _prevLightsStates = new Dictionary<IntPtr, byte[]>();

        public static void Tick()
        {
            if (Main.PlayerPed.IsInVehicle())
            {
                IVVehicle vehicle = Main.PlayerVehicle;

                
                if (vehicle != null && vehicle.GetHandle() != 0)
                {
                    var changedFlags = new List<string>();
                    var flagSets = new object[]
                    {
                        vehicle.VehicleFlags,
                        vehicle.VehicleFlags2,
                        vehicle.VehicleFlags3,
                        vehicle.VehicleFlags4,
                        vehicle.AutomobileFlags
                    };

                    // Flag change detection
                    foreach (var flags in flagSets)
                    {
                        if (flags == null) continue;

                        var flagProps = flags.GetType().GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

                        foreach (var prop in flagProps)
                        {
                            if (prop.PropertyType == typeof(bool) && prop.CanRead)
                            {
                                string key = flags.GetType().Name + "." + prop.Name;
                                bool currentValue = false;
                                try
                                {
                                    currentValue = (bool)prop.GetValue(flags);
                                }
                                catch { continue; }

                                bool prevValue;
                                if (_prevFlagStates.TryGetValue(key, out prevValue))
                                {
                                    if (prevValue != currentValue)
                                    {
                                        changedFlags.Add($"{prop.Name} ({(currentValue ? "ON" : "OFF")})");
                                    }
                                }
                                else if (currentValue)
                                {
                                    // If no previous value, treat as changed if it's ON
                                    changedFlags.Add($"{prop.Name} (ON)");
                                }

                                // Update the stored value
                                _prevFlagStates[key] = currentValue;
                            }
                        }
                    }

                    // Lights change detection
                    var lights = vehicle.Lights;
                    if (lights != null)
                    {
                        IntPtr vehPtr = new IntPtr(vehicle.GetUIntPtr().ToUInt32());
                        byte[] prevLights;
                        if (!_prevLightsStates.TryGetValue(vehPtr, out prevLights))
                        {
                            prevLights = new byte[lights.Length];
                            Array.Copy(lights, prevLights, lights.Length);
                            _prevLightsStates[vehPtr] = prevLights;
                        }

                        for (int i = 0; i < lights.Length; i++)
                        {
                            if (prevLights[i] != lights[i])
                            {
                                changedFlags.Add($"Light[{i}] ({lights[i]})");
                            }
                        }

                        // Update previous lights state
                        Array.Copy(lights, prevLights, lights.Length);
                    }

                    string subtitle = changedFlags.Count > 0
                        ? "Changed: " + string.Join(", ", changedFlags)
                        : "";

                    if (!string.IsNullOrEmpty(subtitle))
                        IVGame.ShowSubtitleMessage(subtitle);
                }
            }
        }
    }
}

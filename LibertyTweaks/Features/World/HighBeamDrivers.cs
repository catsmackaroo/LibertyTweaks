using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Native;
using System.Collections.Generic;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class HighBeamDrivers
    {
        private static bool _enable;
        private static int _chance;

        private static readonly HashSet<int> _notApplicable = new HashSet<int>();
        private static readonly HashSet<int> _drivers = new HashSet<int>();
        private static readonly HashSet<int> _highBeamDrivers = new HashSet<int>();

        private const int minRng = 0;
        private const int maxRng = 99;
        private const int empty = 0;

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            HighBeamDrivers.Section = section;
            var name = "High Beam Drivers";
            _enable = settings.GetBoolean(section, $"{name}", true);
            _chance = settings.GetInteger(section, $"{name} - Chance", 5);

            if (_enable)
                Main.Log("High Beam Drivers script initialized...");
        }

        public static void Tick()
        {
            if (!_enable)
                return;

            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                var ped = kvp.Value;

                CleanupSets(ped);

                if (ped == 0 || !DOES_CHAR_EXIST(ped))
                {
                    continue;
                }

                if (!IS_CHAR_IN_ANY_CAR(ped) || IS_CHAR_IN_ANY_HELI(ped) || IS_CHAR_IN_ANY_BOAT(ped))
                {
                    _notApplicable.Add(ped);
                    continue;
                }

                if (_notApplicable.Contains(ped))
                    continue;

                GET_CAR_CHAR_IS_USING(ped, out int carHandle);

                if (carHandle == 0)
                    continue;

                if (_highBeamDrivers.Contains(ped))
                {
                    ProcessHighBeams(carHandle);
                    continue;
                }

                PopulateDrivers(ped, carHandle);

                if (_drivers.Contains(ped))
                {
                    EvaluateHighBeamDriver(ped, carHandle);
                }
            }
        }

        private static void PopulateDrivers(int ped, int carHandle)
        {
            GET_DRIVER_OF_CAR(carHandle, out int driverHandle);

            if (driverHandle == empty || driverHandle != ped || ped == Main.PlayerHandle)
            {
                _notApplicable.Add(ped);
                return;
            }

            if (IS_CHAR_IN_TAXI(ped) || IS_EMERGENCY_SERVICES_VEHICLE(carHandle) || IS_PED_A_MISSION_PED(ped))
            {
                _notApplicable.Add(ped);
                return;
            }

            _drivers.Add(driverHandle);
        }

        private static void EvaluateHighBeamDriver(int ped, int carHandle)
        {
            var rng = Main.GenerateRandomNumber(minRng, maxRng);

            if (rng < _chance)
            {
                _highBeamDrivers.Add(ped);
                ProcessHighBeams(carHandle);
            }
            else
            {
                _notApplicable.Add(ped);
            }
        }

        private static void ProcessHighBeams(int carHandle)
        {
            IVVehicle veh = NativeWorld.GetVehicleInstanceFromHandle(carHandle);
            if (veh == null)
                return;

            if (veh.VehicleFlags.LightsOn)
            {
                if (!veh.VehicleFlags2.LongLight)
                {
                    veh.VehicleFlags2.LongLight = true;
                }
            }
            else
            {
                if (veh.VehicleFlags2.LongLight)
                {
                    veh.VehicleFlags2.LongLight = false;
                }
            }
        }

        public static void CleanupSets(int ped)
        {
            if (!DOES_CHAR_EXIST(ped))
            {
                _notApplicable.Remove(ped);
                _drivers.Remove(ped);
                _highBeamDrivers.Remove(ped);
            }
            else
            {
                var pPed = NativeWorld.GetPedInstanceFromHandle(ped);
                if (pPed != null && Vector3.Distance(pPed.Matrix.Pos, Main.PlayerPos) > 100f)
                {
                    _notApplicable.Remove(ped);
                    _drivers.Remove(ped);
                    _highBeamDrivers.Remove(ped);
                }
            }
        }
    }
}
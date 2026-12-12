using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System.Linq;
using CCL.GTAIV;
using System.Numerics;

namespace LibertyTweaks
{
    internal class RecklessDrivers
    {
        private static bool _enable;
        private static int _chance;
        private static HashSet<int> _notApplicable = new HashSet<int>();
        private static HashSet<int> _drivers = new HashSet<int>();
        private static HashSet<int> _recklessDrivers = new HashSet<int>();
        private static float _minSpeed = 10f;
        private static float _maxSpeed = 10f;

        private const int minRng = 0;
        private const int maxRng = 99;
        private const int empty = 0;


        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            RecklessDrivers.section = section;
            var name = "Reckless Drivers";
            _enable = settings.GetBoolean(section, $"{name}", false);
            _chance = settings.GetInteger(section, $"{name} - Chance", 2);
            _minSpeed = settings.GetFloat(section, $"{name} - Min Speed", 10f);
            _maxSpeed = settings.GetFloat(section, $"{name} - Max Speed", 30f);

            if (_enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!_enable)
                return;

            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                var ped = kvp.Value;

                CleanupSets(ped);

                if (!IS_CHAR_IN_ANY_CAR(ped))
                    _notApplicable.Add(ped);

                if (IS_CHAR_IN_ANY_HELI(ped))
                    _notApplicable.Add(ped);

                if (IS_CHAR_IN_ANY_BOAT(ped))
                    _notApplicable.Add(ped);

                if (_notApplicable.Contains(ped))
                    continue;

                if (_recklessDrivers.Contains(ped))
                {
                    //var pPed = NativeWorld.GetPedInstanceFromHandle(ped);
                    //NativeCheckpoint.DrawCheckpoint(pPed.Matrix.Pos, 5f, System.Drawing.Color.Red);
                    // dunno if this works?
                    SET_CHAR_WANTED_BY_POLICE(ped, true);
                    continue;
                }

                GET_CAR_CHAR_IS_USING(ped, out int car);
                PopulateDrivers(ped, car);

                if (_drivers.Contains(ped))
                {
                    HandleShitDrivers(ped, car);
                }
            }

            //IVGame.ShowSubtitleMessage($"Populated nonapplicable: {_notApplicable.Count}, drivers: {_drivers.Count}, reckless: {_recklessDrivers.Count}");
        }

        public static void PopulateDrivers(int ped, int car)
        {
            GET_DRIVER_OF_CAR(car, out int driverHandle);

            if (IS_CHAR_IN_TAXI(ped))
            {
                _notApplicable.Add(ped);
                return;
            }

            if (IS_EMERGENCY_SERVICES_VEHICLE(car))
            {
                _notApplicable.Add(ped);
                return;
            }

            if (driverHandle == empty)
            {
                _notApplicable.Add(ped);
                return;
            }

            if (IS_PED_A_MISSION_PED(ped))
            {
                _notApplicable.Add(ped);
                return;
            }

            _drivers.Add(driverHandle);
        }

        public static void HandleShitDrivers(int ped, int car)
        {
            var _rng = Main.GenerateRandomNumber(minRng, maxRng);

            if (_rng < _chance)
            {
                var speed = Main.GenerateRandomNumberFloat(_minSpeed, _maxSpeed);
                //var drivingStyle = Main.GenerateRandomNumber((int)eDrivingStyle.DRIVING_STYLE_IGNORE_LIGHTS_AND_LANES, (int)eDrivingStyle.DRIVING_STYLE_IGNORE_LIGHTS);
                SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(ped, true);
                _TASK_CAR_DRIVE_WANDER(ped, car, speed, (int)eDrivingStyle.DRIVING_STYLE_IGNORE_STREETS);
                SET_CHAR_WANTED_BY_POLICE(ped, true);
                _recklessDrivers.Add(ped);
                //Main.Log($"Added reckless driver! With speed {speed} & style {(eDrivingStyle)drivingStyle}");
            }
            else
            {
                _notApplicable.Add(ped);    
            }
        }

        public static void CleanupSets(int ped)
        {
            if (!DOES_CHAR_EXIST(ped))
            {
                if (_notApplicable.Contains(ped))
                    _notApplicable.Remove(ped);

                if (_drivers.Contains(ped))
                    _drivers.Remove(ped);

                if (_recklessDrivers.Contains(ped))
                    _recklessDrivers.Remove(ped);
            }
            else
            {
                var pPed = NativeWorld.GetPedInstanceFromHandle(ped);
                if (Vector3.Distance(pPed.Matrix.Pos, Main.PlayerPos) > 100f)
                {
                    if (_notApplicable.Contains(ped))
                        _notApplicable.Remove(ped);
                    if (_drivers.Contains(ped))
                        _drivers.Remove(ped);
                    if (_recklessDrivers.Contains(ped))
                        _recklessDrivers.Remove(ped);

                }
            }
        }
    }
}

using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Native;
using System;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    public static class VehiclesDegrade
    {
        public static bool Enable = true;

        private static float _baseWearRate = 0.00005f;
        private static float _rpmMultiplier = 1.0f;
        private static float _powerMultiplier = 1.0f;
        private static float _speedMultiplier = 1.15f;

        private static bool _engineUpgradeAddsWear = true;
        private static float _engineUpgradeWearMultiplier = 1.25f;

        private static bool _warn800;
        private static bool _warn600;
        private static bool _warn400;

        private static DateTime _lastUpdate = DateTime.Now;

        public static void Init(SettingsFile settings, string section)
        {
            const string name = "Vehicles Degrade Overtime";

            Enable = settings.GetBoolean(
                section,
                $"{name}",
                false);

            _baseWearRate = settings.GetFloat(
                section,
                $"{name} - Base Wear Rate",
                0.00005f);

            _rpmMultiplier = settings.GetFloat(
                section,
                $"{name} - RPM Multiplier",
                1.0f);

            _powerMultiplier = settings.GetFloat(
                section,
                $"{name} - Power Multiplier",
                1.0f);

            _speedMultiplier = settings.GetFloat(
                section,
                $"{name} - High Speed Multiplier",
                1.15f);

            _engineUpgradeAddsWear = settings.GetBoolean(
                section,
                $"{name} - Engine Upgrade Adds Wear",
                true);

            _engineUpgradeWearMultiplier = settings.GetFloat(
                section,
                $"{name} - Engine Upgrade Multiplier",
                1.25f);

            if (Enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!Enable)
                return;

            if (Main.PlayerVehicle == null)
                return;

            if (PNSOverhaul.CustomsMenuOpened)
                return;

            if (!IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                return;

            if (!Main.PlayerVehicle.IsDriver(Main.PlayerPed))
                return;

            if (!Main.PlayerVehicle.VehicleFlags.EngineOn)
                return;

            ProcessWear();
        }

        private static void ProcessWear()
        {
            int vehHandle = Main.PlayerVehicle.GetHandle();

            if (!DOES_VEHICLE_EXIST(vehHandle))
                return;

            GET_CAR_MODEL(vehHandle, out uint model);

            if (IS_THIS_MODEL_A_HELI(model) ||
                IS_THIS_MODEL_A_BOAT(model))
            {
                return;
            }

            float engineHealth = GET_ENGINE_HEALTH(vehHandle);

            if (engineHealth <= 50f)
                return;

            double elapsedSeconds =
                (DateTime.Now - _lastUpdate).TotalSeconds;

            _lastUpdate = DateTime.Now;

            if (elapsedSeconds <= 0d)
                return;

            if (elapsedSeconds > 1d)
                elapsedSeconds = 1d;

            float rpm = Main.PlayerVehicle.EngineRPM;

            if (rpm < 0f)
                rpm = 0f;

            float rpmFactor =
                (rpm * rpm) * _rpmMultiplier;

            float driveForce = 0.30f;

            try
            {
                driveForce =
                    Main.PlayerVehicle.Handling.DragMult;

                if (driveForce < 0.10f)
                    driveForce = 0.10f;
            }
            catch
            {
                driveForce = 0.30f;
            }

            float powerFactor =
                (driveForce / 0.30f) * _powerMultiplier;

            float wear =
                _baseWearRate *
                rpmFactor *
                powerFactor;

            GET_CAR_SPEED(
                vehHandle,
                out float speed);

            if (speed > 40f)
                wear *= _speedMultiplier;

            if (_engineUpgradeAddsWear)
            {
                try
                {
                    if (TrackedVehicle.CurrentVehicleData != null &&
                        TrackedVehicle.CurrentVehicleData.HasBetterEngine)
                    {
                        wear *= _engineUpgradeWearMultiplier;
                    }
                }
                catch
                {
                }
            }

            wear *= (float)elapsedSeconds * 60f;

            float newHealth =
                Math.Max(
                    50f,
                    engineHealth - wear);

            SET_ENGINE_HEALTH(
                vehHandle,
                newHealth);

            if (newHealth > 850f)
            {
                _warn800 = false;
                _warn600 = false;
                _warn400 = false;
            }
        }

    }
}
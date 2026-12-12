using CCL.GTAIV;
using IVSDKDotNet;
using System;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

// Credits: catsmackaroo

namespace LibertyTweaks
{
    internal class CameraTiltAndRotation
    {
        private static bool enable;

        private const float maxCarSpeed = 40f;

        private const float tiltIntensityFactor = 0.3f;
        private static float tiltMultiplier = 0f;
        private static float tiltCustomMultiplier;
        private static float tiltAmount;
        private static float targetTilt;
        private const float maxTiltClamp = 4f;
        private static float lastTiltAmount = 0f;

        private const float rotationIntensityFactor = 0.3f;
        private static float steeringCustomMultiplier;
        private static float rotationAmount;
        private static float targetRotation;
        private const float maxRotationClamp = 1.5f;
        private static float lastRotationAmount = 0f;

        private static float pitchAmount;
        private static float targetPitch;
        private static float maxPitchClamp = 10f;
        private static float maxPitchHardCap = 15f;
        private static float minPitchClamp = -10f;
        private static float minPitchHardCap = -12f;

        private static float pitchCustomMultiplier;

        private static NativeCamera cam;
        private static Vector3 speedVector;

        // smoothing shit
        private static float lerpSpeed = 0.1f;
        private static float lastRawTilt = 0f;
        private static float lastRawRotation = 0f;
        private static float lastPitchAmount = 0f;
        private static int lastVehicleHandle = 0;

        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            CameraTiltAndRotation.section = section;
            var name = "Vehicle Tilt & Rotation";
            enable = settings.GetBoolean(section, name, false);
            tiltCustomMultiplier = settings.GetFloat(section, $"{name} - Tilt Multiplier", 1.0f);
            steeringCustomMultiplier = settings.GetFloat(section, $"{name} - Steering Multiplier", 1.0f);
            pitchCustomMultiplier = settings.GetFloat(section, $"{name} - Pitch Multiplier", 1.0f);
            lerpSpeed = settings.GetFloat(section, $"{name} - Smoothing Speed", 0.1f);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable) return;
            if (!InitialChecks()) return;

            int currentVehicleHandle = Main.PlayerVehicle?.GetHandle() ?? 0;
            if (currentVehicleHandle != lastVehicleHandle)
            {
                ResetSmoothing();
                lastVehicleHandle = currentVehicleHandle;
            }

            if (WeaponHelpers.IsTryingToDriveBy() || !Main.PlayerPed.IsInVehicle())
            {
                // Reset target values when not in a vehicle
                targetTilt = 0f;
                targetRotation = 0f;
                targetPitch = 0f;

                // Smoothly transition to default state
                ApplyCameraPitch(cam);
                ApplyCameraRollTilt(cam);
                ApplyCameraRotation(cam);

                // Reset last values to ensure proper smoothing
                lastPitchAmount = 0f;
                lastTiltAmount = 0f;
                lastRotationAmount = 0f;

                return;
            }

            if (Main.PlayerVehicle == null || !Main.PlayerVehicle.Exists())
                return;

            int veh = Main.PlayerVehicle.GetHandle();
            if (veh == 0 || !DOES_VEHICLE_EXIST(veh))
                return;

            // Only determine values when in a vehicle
            DeterminePitchAmount();
            DetermineRotateAmount();
            DetermineTiltAmount();

            ApplyCameraRollTilt(cam);
            ApplyCameraRotation(cam);
            ApplyCameraPitch(cam);
        }

        private static bool InitialChecks()
        {
            if (IS_SCREEN_FADED_OUT()) return false;    
            if (IS_PAUSE_MENU_ACTIVE()) return false;
            if (IS_SCREEN_FADING_IN()) return false;

            cam = NativeCamera.GetGameCam();
            if (Main.PlayerPed == null || cam == null) return false;

            speedVector = Main.PlayerVehicle.GetSpeedVector(true);
            return true;
        }
        private static void ResetSmoothing()
        {
            lastTiltAmount = 0f;
            lastRotationAmount = 0f;
            lastPitchAmount = 0f;

            tiltAmount = 0f;
            rotationAmount = 0f;
            pitchAmount = 0f;
        }

        private static void DetermineTiltAmount()
        {
            if (IS_CHAR_IN_ANY_HELI(Main.PlayerHandle))
                tiltMultiplier = 1.2f;
            else if (IS_CHAR_ON_ANY_BIKE(Main.PlayerHandle))
                tiltMultiplier = 2f;
            else
                tiltMultiplier = 1.8f;

            GET_CAR_ROLL(Main.PlayerVehicle.GetHandle(), out float roll);

            float clampedRoll = CommonHelpers.Clamp(roll, -maxTiltClamp, maxTiltClamp);
            clampedRoll = -clampedRoll;

            float forwardSpeed = speedVector.Y;
            if (forwardSpeed < 0)
                forwardSpeed *= 0.25f;

            float speedFactor = Math.Min(forwardSpeed / maxCarSpeed, 1f);

            targetTilt = clampedRoll * speedFactor * tiltIntensityFactor;
            targetTilt *= tiltCustomMultiplier;

            lastRawTilt = SmoothValue(lastRawTilt, targetTilt, lerpSpeed);

            float headingDifference = VehicleHelpers.GetCameraCarMisalignment(Main.PlayerVehicle.GetHandle(), cam);
            float scale = (float)Math.Cos(headingDifference * Math.PI / 180.0f);
            tiltAmount = lastRawTilt * scale;

            tiltAmount = SmoothValue(lastTiltAmount, tiltAmount, lerpSpeed);
            lastTiltAmount = tiltAmount;
        }

        private static void DetermineRotateAmount()
        {
            GET_CAR_HEADING(Main.PlayerVehicle.GetHandle(), out float heading);
            heading = -heading;

            var steer = Main.PlayerVehicle.SteerActual;

            float clampedRotation = CommonHelpers.Clamp(heading, -maxRotationClamp, maxRotationClamp);
            clampedRotation = -clampedRotation;

            float sideSpeed = speedVector.X;
            float forwardSpeed = speedVector.Y;
            float speedFactor = Math.Min(forwardSpeed / maxCarSpeed, 1f);

            float steerScale = Math.Min(Math.Abs(steer) / 0.6f, 1f) * speedFactor;
            steer *= steerScale;
            steer *= 5f;

            if (forwardSpeed < 0)
                forwardSpeed *= 0.25f;

            targetRotation = clampedRotation * (sideSpeed / maxCarSpeed) * rotationIntensityFactor
                + steer;

            if (IS_CHAR_IN_ANY_HELI(Main.PlayerHandle))
                targetRotation *= 0.5f;

            targetRotation *= steeringCustomMultiplier;

            lastRawRotation = SmoothValue(lastRawRotation, targetRotation, lerpSpeed);

            float headingDifference = VehicleHelpers.GetCameraCarMisalignment(Main.PlayerVehicle.GetHandle(), cam);
            float scale = (float)Math.Cos(headingDifference * Math.PI / 180.0f);
            rotationAmount = lastRawRotation * scale;

            rotationAmount = SmoothValue(lastRotationAmount, rotationAmount, lerpSpeed);
            lastRotationAmount = rotationAmount;
        }

        private static void DeterminePitchAmount()
        {
            GET_CAR_ROLL(Main.PlayerVehicle.GetHandle(), out float roll);

            float rollAbs = Math.Abs(roll);
            float rollScalingFactor = Math.Max(0.0f, 1.0f - (rollAbs / 30.0f));

            GET_CAR_PITCH(Main.PlayerVehicle.GetHandle(), out float pitch);
            pitch *= pitchCustomMultiplier;

            targetPitch = pitch * rollScalingFactor;

            if (targetPitch >= maxPitchClamp)
                targetPitch -= 0.1f;
            if (targetPitch <= minPitchClamp)
                targetPitch += 0.1f;
            if (targetPitch >= maxPitchHardCap)
                targetPitch = maxPitchHardCap;
            if (targetPitch <= minPitchHardCap)
                targetPitch = minPitchHardCap;

            pitchAmount = SmoothValue(lastPitchAmount, targetPitch, lerpSpeed);
            lastPitchAmount = pitchAmount;
        }

        private static void ApplyCameraPitch(NativeCamera cam)
        {
            pitchAmount = SmoothValue(pitchAmount, targetPitch, lerpSpeed);

            cam.Rotation = new Vector3(
                cam.Rotation.X + pitchAmount,
                cam.Rotation.Y,
                cam.Rotation.Z
            );

            lastPitchAmount = pitchAmount;
        }

        private static void ApplyCameraRollTilt(NativeCamera cam)
        {
            tiltAmount = SmoothValue(lastTiltAmount, targetTilt, lerpSpeed);

            cam.Rotation = new Vector3(
                cam.Rotation.X,
                cam.Rotation.Y + tiltAmount * tiltMultiplier,
                cam.Rotation.Z
            );

            lastTiltAmount = tiltAmount;
        }

        private static void ApplyCameraRotation(NativeCamera cam)
        {
            // Smooth rotation amount even when not in a vehicle
            rotationAmount = SmoothValue(lastRotationAmount, targetRotation, lerpSpeed);

            cam.Rotation = new Vector3(
                cam.Rotation.X,
                cam.Rotation.Y,
                cam.Rotation.Z + rotationAmount
            );

            lastRotationAmount = rotationAmount;
        }

        private static float SmoothValue(float current, float target, float smoothingSpeed)
        {
            return CommonHelpers.SmoothStep(current, target, smoothingSpeed);
        }
    }
}

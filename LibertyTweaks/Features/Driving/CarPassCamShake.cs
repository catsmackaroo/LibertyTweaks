using CCL.GTAIV;
using IVSDKDotNet;
using System;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class CarPassCamShake
    {
        private static bool enable;
        private static float shakeMultiplier;
        private static readonly Random random = new Random();
        private static Vector3 lastShakeOffset = Vector3.Zero;
        private static float currentShakeIntensity = 0f;
        private static float lastRoll = 0f;

        private const float MaxCarSpeed = 40f;
        private const float BaseShakeFactor = 2f;
        private const float MaxShakeIntensity = 2f;
        private const float DistanceFactorSpeed = 2f;
        private static float speed = 0.01f;
        private const float MaxRollAngle = 1f;
        private static float tiltMultiplier = 5f;
        public static string section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            CarPassCamShake.section = section;

            enable = settings.GetBoolean(section, "Car Pass Shake", true);
            speed = settings.GetFloat(section, "Car Pass Shake - Speed", 0.01f);
            shakeMultiplier = settings.GetFloat(section, "Car Pass Shake - Shake Multiplier", 1.0f);
            tiltMultiplier = settings.GetFloat(section, "Car Pass Shake - Tilt Multiplier", 5.0f);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable || IS_PAUSE_MENU_ACTIVE()) return;

            if (!InitialChecks()) return;

            NativeCamera cam = NativeCamera.GetGameCam();
            if (Main.PlayerPed == null || cam == null) return;

            if (!IS_CHAR_IN_ANY_CAR(Main.PlayerHandle)) return;

            GET_CAR_CHAR_IS_USING(Main.PlayerHandle, out int vehicle);
            IVVehicle vehicleIV = IVVehicle.FromUIntPtr(Main.PlayerPed.GetVehicle());

            if (TryGetClosestPassedCar(out int passedVehHandle, out float passedDistance, out Vector3 passedCarPos))
            {
                HandleCarCamShake(vehicle, vehicleIV, cam, passedDistance, passedCarPos);
            }
            else
            {
                ApplyCameraShake(0f, cam, speed, 0f);
            }
        }

        private static bool InitialChecks()
        {
            if (IS_SCREEN_FADED_OUT()) return false;
            if (IS_PAUSE_MENU_ACTIVE()|| !IS_PLAYER_PLAYING(Main.PlayerIndex)) return false;
            return true;
        }
        private static bool TryGetClosestPassedCar(out int closestVehHandle, out float closestDistance, out Vector3 closestCarPos)
        {
            closestVehHandle = 0;
            closestDistance = float.MaxValue;
            closestCarPos = Vector3.Zero;
            bool found = false;

            foreach (var kvp in PedAndVehicleHelper.VehHandles)
            {
                int vehHandle = kvp.Value;
                if (vehHandle == 0) continue;

                if (Main.PlayerVehicle != null && vehHandle == Main.PlayerVehicle.GetHandle()) continue;

                var vehicle = NativeWorld.GetVehicleInstanceFromHandle(vehHandle);
                if (vehicle == null || !vehicle.Exists() || vehicle.Matrix.Pos == new Vector3(0f, 0f, 0f)) continue;

                float distance = Vector3.Distance(Main.PlayerPos, vehicle.Matrix.Pos);

                if (distance < 5 && distance < closestDistance)
                {
                    closestVehHandle = vehHandle;
                    closestDistance = distance;
                    closestCarPos = vehicle.Matrix.Pos;
                    found = true;
                }
            }

            return found;
        }

        private static void HandleCarCamShake(int vehicle, IVVehicle vehicleIV, NativeCamera cam, float passedDistance, Vector3 passedCarPos)
        {
            if (vehicle != 0 && vehicleIV != null && vehicleIV.Exists())
            {
                GET_CAR_SPEED(vehicle, out float speed);
                float rev = vehicleIV.EngineRevs;
                float driveForce = vehicleIV.Handling.DriveForce;

                float speedIntensity = CalculateSpeedIntensity(speed, passedDistance);

                float combinedIntensity = speedIntensity * driveForce * 4f;
                combinedIntensity = Math.Min(combinedIntensity, MaxShakeIntensity);

                combinedIntensity *= shakeMultiplier;

                Vector3 playerPos = Main.PlayerPos;
                Vector3 playerForward = vehicleIV.Matrix.GetForward();
                Vector3 playerRight = vehicleIV.Matrix.Right;

                Vector3 toCar = Vector3.Normalize(passedCarPos - playerPos);

                float sideDot = Vector3.Dot(playerRight, toCar);
                float rollDirection = Math.Sign(sideDot);

                float rollAmount = rollDirection * combinedIntensity * MaxRollAngle * tiltMultiplier;

                ApplyCameraShake(combinedIntensity, cam, CarPassCamShake.speed, rollAmount);
            }
        }

        private static float CalculateSpeedIntensity(float speed, float distance)
        {
            float speedIntensity = BaseShakeFactor * (speed / MaxCarSpeed);
            speedIntensity = Math.Min(speedIntensity, 1f);

            float distanceScale = 1f - Math.Min(distance / 5f, 1f);
            return speedIntensity * distanceScale * DistanceFactorSpeed;
        }

        public static void ApplyCameraShake(float targetIntensity, NativeCamera cam, float lerpFactor, float targetRoll)
        {
            currentShakeIntensity = currentShakeIntensity + (targetIntensity - currentShakeIntensity) * lerpFactor;

            Vector3 targetShakeOffset = new Vector3(
                (float)(random.NextDouble() * 2 - 1) * currentShakeIntensity,
                (float)(random.NextDouble() * 2 - 1) * currentShakeIntensity,
                (float)(random.NextDouble() * 2 - 1) * currentShakeIntensity
            );

            lastShakeOffset = CommonHelpers.SmoothStepVector3(lastShakeOffset, targetShakeOffset, lerpFactor);
            cam.Position += lastShakeOffset;

            lastRoll = lastRoll + (targetRoll - lastRoll) * lerpFactor;

            var rot = cam.Rotation;
            rot.Y += lastRoll;
            cam.Rotation = rot;
        }
    }
}

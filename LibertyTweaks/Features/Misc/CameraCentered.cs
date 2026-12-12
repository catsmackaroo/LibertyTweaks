using CCL.GTAIV;
using IVSDKDotNet;
using System;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class CameraCentering
    {
        private static bool enableCars;
        private static bool enableOnFoot;
        private static bool scaleWithMisalignment;
        private static bool disableVehCenterInCombat;
        private static bool disableOnFootCenterInCombat;
        private static bool disableOnFootCenterWithGun;
        private static bool disableOnFootCenterWithThrowable;
        private static bool disableOnFootCenterWithMelee;
        private static bool disableOnFootCenterOnAim;

        private static float speed;
        private static float controllerSpeed;
        private static float currentSpeed;
        private static float defaultSpeed = speed;

        private static Vector3 smoothDifference = Vector3.Zero; 

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            Section = section;
            enableCars = settings.GetBoolean(section, "Camera Centering In Cars", false);
            enableOnFoot = settings.GetBoolean(section, "Camera Centering On Foot", false);
            speed = settings.GetFloat(section, "Camera Centering - Speed", 0.2f);
            controllerSpeed = settings.GetFloat(section, "Camera Centering - Controller Speed", 0.025f);
            defaultSpeed = speed; 
            scaleWithMisalignment = settings.GetBoolean(section, "Camera Centering - Scale With Misalignment", false);
            disableVehCenterInCombat = settings.GetBoolean(section, "Camera Centering - Disable In Combat (Cars)", false);
            disableOnFootCenterInCombat = settings.GetBoolean(section, "Camera Centering - Disable In Combat (On Foot)", false);
            disableOnFootCenterWithGun = settings.GetBoolean(section, "Camera Centering - Disable With Gun (On Foot)", false);
            disableOnFootCenterWithThrowable = settings.GetBoolean(section, "Camera Centering - Disable With Throwable (On Foot)", false);
            disableOnFootCenterWithMelee = settings.GetBoolean(section, "Camera Centering - Disable With Melee (On Foot)", false);
            disableOnFootCenterOnAim = settings.GetBoolean(section, "Camera Centering - Disable While Aiming (On Foot)", false);
            currentSpeed = speed;

            if (enableOnFoot)
                Main.Log("script initialized... (On Foot)");

            if (enableCars)
                Main.Log("script initialized... (In Cars)");
        }

        public static void Tick()
        {
            if (!enableOnFoot && !enableCars) return;
            if (!InitialChecks()) return;

            var playerPed = Main.PlayerPed;
            if (playerPed == null) return;

            var playerHandle = playerPed.GetHandle();
            if (playerHandle == 0) return;

            var cam = NativeCamera.GetGameCam();
            if (cam == null || cam.Handle == 0) return;

            bool inVehicle = Main.IsPlayerInCarProper && !IS_CHAR_IN_ANY_BOAT(playerHandle) && !IS_CHAR_ON_ANY_BIKE(playerHandle);

            Vector3 targetDifference = Vector3.Zero;

            if (inVehicle)
            {
                if (Main.PlayerVehicle != null && Main.PlayerVehicle.GetHandle() != 0 && Main.PlayerVehicle.Matrix != null)
                    targetDifference = CalculateVehCameraTarget(cam);

                float smoothingSpeed = currentSpeed;
                smoothDifference = CommonHelpers.SmoothStepVector3(smoothDifference, targetDifference, smoothingSpeed);

                if (smoothDifference.Length() != 0f)
                {
                    cam.Position += smoothDifference;
                }

            }
            else if (!IS_CHAR_IN_ANY_BOAT(playerHandle) && !IS_CHAR_ON_ANY_BIKE(playerHandle))
            {
                if (enableOnFoot)
                {
                    targetDifference = CalculateOnFootCameraTarget(cam);
                }
                else
                {
                    targetDifference = Vector3.Zero;
                }

                float smoothingSpeed = currentSpeed;
                smoothDifference = CommonHelpers.SmoothStepVector3(smoothDifference, targetDifference, smoothingSpeed);

                if (smoothDifference.Length() != 0f)
                {
                    cam.Position += smoothDifference;
                }
            }

        }

        private static bool InitialChecks()
        {
            if (IS_SCREEN_FADED_OUT()) return false;
            if (IS_PAUSE_MENU_ACTIVE()|| !IS_PLAYER_PLAYING(Main.PlayerIndex)) return false;
            return true;
        }
        private static Vector3 CalculateVehCameraTarget(NativeCamera cam)
        {
            if (!enableCars) return Vector3.Zero;
            if (Main.PlayerVehicle == null || Main.PlayerVehicle.GetHandle() == 0 || Main.PlayerVehicle.Matrix == null) return Vector3.Zero;

            Vector3 vehiclePosition = Main.PlayerVehicle.Matrix.Pos;
            Vector3 vehicleRight = Main.PlayerVehicle.Matrix.Right;
            Vector3 cameraPosition = cam.Position;

            Vector3 desiredCameraPosition = vehiclePosition + vehicleRight * 3.0f;
            Vector3 difference = desiredCameraPosition - cameraPosition;

            float targetSpeed;
            if (WeaponHelpers.IsTryingToDriveBy() || NativeControls.IsGameKeyPressed(0, GameKey.LookBehind))
            {
                targetSpeed = 0.05f;
                difference = Vector3.Zero;
            }
            else
            {
                if (IS_USING_CONTROLLER())
                {
                    targetSpeed = controllerSpeed;
                }
                else
                {
                    targetSpeed = speed;
                }
            }

            currentSpeed += (targetSpeed - currentSpeed) * 0.15f;

            if (disableVehCenterInCombat && PlayerHelper.IsPlayerInOrNearCombat())
                difference = Vector3.Zero;

            float headingDifference = VehicleHelpers.GetCameraCarMisalignment(Main.PlayerVehicle.GetHandle(), cam);
            float scale = scaleWithMisalignment
                ? 1.0f - Math.Min(Math.Abs(headingDifference), 180f) / 180.0f
                : 1.0f - 1.9f * Math.Min(Math.Abs(headingDifference), 180f) / 180.0f;
            difference *= scale;

            float distance = Vector3.Distance(cam.Position, Main.PlayerPos);
            if (distance < 3.5f)
                difference = Vector3.Zero;

            if (difference.Length() != 0f)
            {
                Vector3 toPlayer = Vector3.Normalize(vehiclePosition - cameraPosition);
                float moveTowardPlayer = Vector3.Dot(difference * 0.18f, toPlayer);

                Vector3 move = difference * 0.18f;

                if (moveTowardPlayer > 0)
                {
                    Vector3 towardComponent = toPlayer * moveTowardPlayer;
                    move -= towardComponent;
                }
                else if (moveTowardPlayer < 0)
                {
                    Vector3 awayComponent = -toPlayer * moveTowardPlayer;
                    move += awayComponent;
                }

                move.Z = 0;
                return move;
            }
            return Vector3.Zero;
        }

        private static Vector3 CalculateOnFootCameraTarget(NativeCamera cam)
        {
            if (!enableOnFoot) return Vector3.Zero;

            if (Main.PlayerPed == null || Main.PlayerHandle == 0 || Main.PlayerPed.Matrix == null || Main.PlayerPed.Matrix.Pos == Vector3.Zero)
                return Vector3.Zero;

            speed = defaultSpeed / 2;
            Vector3 playerPosition = Main.PlayerPed.Matrix.Pos;
            Vector3 playerRight = Main.PlayerPed.Matrix.Right;
            Vector3 cameraPosition = cam.Position;

            Vector3 desiredCameraPosition = playerPosition + playerRight * 1.5f;
            Vector3 difference = desiredCameraPosition - cameraPosition;

            float targetSpeed;
            if (NativeControls.MouseInput != Vector2.Zero)
                targetSpeed = defaultSpeed; 
            else if (IS_USING_CONTROLLER())
                targetSpeed = controllerSpeed;
            else
                targetSpeed = defaultSpeed;

            currentSpeed += (targetSpeed - currentSpeed) * 0.15f;

            float headingDifference = PlayerHelper.GetCameraCharMisalignment(cam);
            float scale = scaleWithMisalignment
                ? 1.0f - Math.Min(Math.Abs(headingDifference), 180f) / 180.0f
                : 1.0f - 1.9f * Math.Min(Math.Abs(headingDifference), 180f) / 180.0f;
            difference *= scale;

            if (MiscHelpers.IsCutscene() || IS_CHAR_DEAD(Main.PlayerHandle))
                difference = Vector3.Zero;

            if (disableOnFootCenterInCombat && PlayerHelper.IsPlayerInOrNearCombat())
                difference = Vector3.Zero;

            uint state = IVPhoneInfo.ThePhoneInfo.State;
            if (disableOnFootCenterOnAim && state == 1000 && (WeaponHelpers.IsPlayerAiming()
                || NativeControls.IsGameKeyPressed(0, GameKey.Aim)
                || NativeControls.IsGameKeyPressed(0, GameKey.Attack)
                || PlayerHelper.IsAimKeyPressedOnController()))
            {
                difference = Vector3.Zero;
            }

            if (disableOnFootCenterWithGun && WeaponHelpers.IsHoldingGun())
                difference = Vector3.Zero;

            if (disableOnFootCenterWithThrowable && WeaponHelpers.GetCurrentWeaponInfo().WeaponFlags.Thrown)
                difference = Vector3.Zero;

            if (disableOnFootCenterWithMelee && WeaponHelpers.GetCurrentWeaponInfo().WeaponSlot == 1)
                difference = Vector3.Zero;

            if (difference.Length() != 0f)
            {
                Vector3 toPlayer = Vector3.Normalize(playerPosition - cameraPosition);
                float moveTowardPlayer = Vector3.Dot(difference * -0.14f, toPlayer);

                Vector3 move = difference * -0.14f;
                move.Z = 0;

                if (moveTowardPlayer > 0)
                {
                    Vector3 towardComponent = toPlayer * moveTowardPlayer;
                    move -= towardComponent;
                }
                else if (moveTowardPlayer < 0)
                {
                    Vector3 awayComponent = -toPlayer * moveTowardPlayer;
                    move += awayComponent;
                }

                move.Z = 0;
                return move;
            }
            return Vector3.Zero;
        }
    }
}

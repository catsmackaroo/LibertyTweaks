using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System;
using CCL.GTAIV;
using System.Numerics;

namespace LibertyTweaks
{
    internal class CircleCrosshair
    {
        public static bool enable;
        private static bool _accurateFirstPersonCrosshair = false;
        private static int customColorR = 255;
        private static int customColorB = 255;
        private static int customColorG = 255;
        public static float customSizeW = 0.003f;
        public static float customSizeWShadow = 0.003f;
        public static float customSizeH = 0.005f;
        public static float customSizeHShadow = 0.005f;

        public static float positionX = 0.50f;
        public static float positionY = 0.50f;
        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            CircleCrosshair.Section = section;
            string name = "Circle Crosshair";
            enable = settings.GetBoolean(section, name, false);
            _accurateFirstPersonCrosshair = settings.GetBoolean(section, $"{name} - Accurate First Person", false);
            customColorR = settings.GetInteger(section, $"{name} - Custom Color Red", 255);
            customColorG = settings.GetInteger(section, $"{name} - Custom Color Green", 255);
            customColorB = settings.GetInteger(section, $"{name} - Custom Color Blue", 255);
            customSizeW = settings.GetFloat(section, $"{name} - Custom Size Width", 0.003f);
            customSizeWShadow = settings.GetFloat(section, $"{name} - Custom Size Width Shadow", 0.003f);
            customSizeH = settings.GetFloat(section, $"{name} - Custom Size Height", 0.005f);
            customSizeHShadow = settings.GetFloat(section, $"{name} - Custom Size Height Shadow", 0.005f);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (!InitialChecks())
                return;

            if (!FirstPerson.enable || FirstPerson.fpCam == null|| !FirstPerson.fpCam.IsActive)
            {
                positionX = 0.50f;
                positionY = 0.50f;
            }

            bool isAimingWithSniper = WeaponHelpers.GetCurrentWeaponInfo().WeaponFlags.FirstPerson == true && (NativeControls.IsGameKeyPressed(0, GameKey.Aim) || PlayerHelper.IsAimKeyPressedOnController());

            bool isPlayerAiming = WeaponHelpers.IsPlayerAiming();

            bool isTryingToAimInCar = (NativeControls.IsGameKeyPressed(0, GameKey.Aim) && !IS_USING_CONTROLLER())
                || PlayerHelper.IsAimKeyPressedOnController()
                || (NativeControls.IsGameKeyPressed(0, GameKey.Attack) && !IS_USING_CONTROLLER());

            bool isPlayerTryingToAim = isPlayerAiming || isTryingToAimInCar;

            if (isPlayerTryingToAim && IVMenuManager.HudOn && !isAimingWithSniper)
            {
                var texture = GET_TEXTURE_FROM_STREAMED_TXD("hud", "gallery_button_base");
                var alpha = 255;
                var black = 0;

                if (_accurateFirstPersonCrosshair && FirstPerson.enable && FirstPerson.fpCam != null && FirstPerson.fpCam.IsActive && !Main.PlayerPed.IsInVehicle())
                {
                    var fpCamPos = FirstPerson.fpCam.Position;
                    var fpCamRot = FirstPerson.fpCam.Rotation;
                    Vector3 fpCamForward = GetForwardVectorFromRotation(fpCamRot);

                    Vector3 startPos = fpCamPos + (fpCamForward * 0.5f);
                    Vector3 targetPos = fpCamPos + (fpCamForward * 100.0f);

                    MiscHelpers.GetLineOfSightPositionFromVector3(
                        startPos,
                        targetPos,
                        100.0f,
                        Main.PlayerPed.GetUIntPtr(),
                        out Vector3 hitPos,
                        false, eLineOfSightFlags.PEDS_COLLISION | eLineOfSightFlags.PEDS_BOUNDING_BOX
                    );

                    NativeCamera fpCam = FirstPerson.fpCam;

                    Vector3 dirToHit = Vector3.Normalize(hitPos - fpCamPos);

                    float targetPitch = (float)(Math.Asin(dirToHit.Z) * (180.0 / Math.PI));
                    float targetHeading = (float)(Math.Atan2(-dirToHit.X, dirToHit.Y) * (180.0 / Math.PI));

                    float deltaHeading = NormalizeAngle(targetHeading - fpCamRot.Z);
                    float deltaPitch = NormalizeAngle(targetPitch - fpCamRot.X);

                    GET_SCREEN_RESOLUTION(out int screenWidth, out int screenHeight);
                    float aspectRatio = (float)screenWidth / (float)screenHeight;

                    float fovYRad = (float)(fpCam.FOV * (Math.PI / 180.0));
                    float fovXRad = 2.0f * (float)Math.Atan(Math.Tan(fovYRad / 2.0f) * aspectRatio);

                    positionX = 0.5f - (float)(Math.Tan(deltaHeading * (Math.PI / 180.0)) / Math.Tan(fovXRad / 2.0f)) * 0.5f;
                    positionY = 0.5f - (float)(Math.Tan(deltaPitch * (Math.PI / 180.0)) / Math.Tan(fovYRad / 2.0f)) * 0.5f;
                }
                else
                {
                    positionX = 0.50f;
                    positionY = 0.50f;
                    var positionYInCar = 0.46f;
                    var positionXOnBike = 0.53f;
                    var posXOnBikeTLaD = 0.53f;
                    var posYBikeTLaD = 0.515f;

                    if (IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                        positionY = positionYInCar;

                    if (IS_CHAR_ON_ANY_BIKE(Main.PlayerHandle))
                    {
                        if (Main.Episode != (int)Episode.TLaD)
                        {
                            positionX = positionXOnBike;
                        }
                        else
                        {
                            positionX = posXOnBikeTLaD;
                            positionY = posYBikeTLaD;
                        }
                    }
                }

                DRAW_SPRITE((uint)texture, positionX, positionY, customSizeWShadow, customSizeHShadow, 0.0f, black, black, black, alpha);
                DRAW_SPRITE((uint)texture, positionX, positionY, customSizeW, customSizeH, 0.0f, customColorR, customColorG, customColorB, alpha);
            }
        }

        private static float NormalizeAngle(float angle)
        {
            while (angle > 180.0f) angle -= 360.0f;
            while (angle < -180.0f) angle += 360.0f;
            return angle;
        }

        private static Vector3 GetForwardVectorFromRotation(Vector3 rotationDegrees)
        {
            float pitchRad = (float)(rotationDegrees.X * (Math.PI / 180.0f));
            float headingRad = (float)(rotationDegrees.Z * (Math.PI / 180.0f));

            float cosPitch = (float)Math.Cos(pitchRad);

            return new Vector3(
                (float)(-Math.Sin(headingRad) * cosPitch),
                 (float)(Math.Cos(headingRad) * cosPitch),
                 (float)Math.Sin(pitchRad)
            );
        }

        private static bool InitialChecks()
        {
            if (IS_PLAYER_TARGETTING_ANYTHING(Main.PlayerIndex))
                return false;
            if (IS_CHAR_DEAD(Main.PlayerHandle))
                return false;
            if (!IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
                return false;
            if (!IS_PLAYER_PLAYING(Main.PlayerIndex))
                return false;
            if (IS_CHAR_IN_ANY_HELI(Main.PlayerHandle))
                return false;

            if (Main.PlayerPed.PlayerInfo.CanDoDriveby == 0)
                return false;

            if (!WeaponHelpers.IsHoldingGun())
                return false;

            return true;
        }
    }
}
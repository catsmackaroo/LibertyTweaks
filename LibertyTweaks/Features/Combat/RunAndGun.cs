using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System;
using System.Numerics; // Needed for Vector3
using CCL.GTAIV;

namespace LibertyTweaks
{
    internal class RunAndGun
    {
        private static bool enable;
        private static bool adjustedSpeed = false;
        private static float currentCameraDistance = 1.25f; 
        private static float customTargetDistance = 1.25f; 

        private static float _runAndGunSpeed = 1.2f; 
        private static float _lerpSpeed = 0.1f; 
        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            RunAndGun.section = section;
            var name = "Run and Gun";
            enable = settings.GetBoolean(section, name, false);
            customTargetDistance = settings.GetFloat(section, $"{name} - Distance", 1.25f);
            _runAndGunSpeed = settings.GetFloat(section, $"{name} - Run Speed", 1.2f);
            _lerpSpeed = settings.GetFloat(section, $"{name} - Camera Speed", 0.1f);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            bool isAimingWithSniper = WeaponHelpers.GetCurrentWeaponInfo().WeaponFlags.FirstPerson == true &&
                (NativeControls.IsGameKeyPressed(0, GameKey.Aim) || PlayerHelper.IsAimKeyPressedOnController());

            bool shouldOffset =
                WeaponHelpers.IsHoldingGun()
                && !IS_PLAYER_TARGETTING_ANYTHING(Main.PlayerIndex)
                && !IS_PED_RAGDOLL(Main.PlayerHandle)
                && !isAimingWithSniper
                && (NativeControls.IsGameKeyPressed(0, GameKey.Attack) || IS_CONTROL_PRESSED(0, 84))
                && !NativeControls.IsGameKeyPressed(0, GameKey.Aim)
                && !NativeControls.IsControllerButtonPressed(0, ControllerButton.BUTTON_TRIGGER_LEFT);

            var cam = NativeCamera.GetGameCam();
            if (cam == null || cam.Handle == 0 || Main.PlayerPed == null || Main.PlayerPed.Matrix == null)
                return;

            if (shouldOffset && adjustedSpeed == false)
            {
                SET_CHAR_MOVE_ANIM_SPEED_MULTIPLIER(Main.PlayerHandle, _runAndGunSpeed);
                adjustedSpeed = true;
            }
            else if (!shouldOffset && adjustedSpeed == true)
            {
                SET_CHAR_MOVE_ANIM_SPEED_MULTIPLIER(Main.PlayerHandle, 1.0f);
                adjustedSpeed = false;
            }

            if (IS_INTERIOR_SCENE())
                return;

            var targetCameraDistance = shouldOffset ? customTargetDistance : 0.0f;
            currentCameraDistance = CommonHelpers.SmoothStep(currentCameraDistance, targetCameraDistance, _lerpSpeed);

            float pitch = (float)(Math.PI / 180.0) * cam.Rotation.X;
            float yaw   = (float)(Math.PI / 180.0) * cam.Rotation.Z;

            Vector3 camForward = new Vector3(
                (float)(-Math.Sin(yaw) * Math.Cos(pitch)),
                (float)( Math.Cos(yaw) * Math.Cos(pitch)),
                (float)( Math.Sin(pitch))
            );
            camForward = Vector3.Normalize(camForward);

            float camPitchAbs = Math.Abs(cam.Rotation.X); 

            float maxPitch = 10f; 
            float pitchScale = 1f;
            if (camPitchAbs > maxPitch)
                pitchScale = Math.Max(0f, 1f - ((camPitchAbs - maxPitch) / (40f - maxPitch)));

            pitchScale = Math.Max(0f, Math.Min(1f, pitchScale));

            Vector3 targetOffset = -camForward * currentCameraDistance * pitchScale;

            if (targetOffset == Vector3.Zero)
                return;

            if (Main.PlayerPed.IsInVehicle())
                targetOffset = Vector3.Zero;

            cam.Position += targetOffset;
            //IVGame.ShowSubtitleMessage(shouldOffset.ToString());
        }
    }
}

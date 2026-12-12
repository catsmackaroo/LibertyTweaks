using CCL.GTAIV;
using DocumentFormat.OpenXml.Wordprocessing;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Windows.Diagnostics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class FirstPerson
    {
        public static bool enable;

        private static bool _attached = false;
        public static bool FirstPersonEnabled = false;
        public static bool _firstPersonDrivebying = false;
        public static bool _firstPersonRagdolling = false;
        public static bool _firstPersonGettingUp = false;
        public static bool _firstPersonCarPitch = false;
        public static bool _firstPersonCover = true;
        public static bool _firstPersonAngle = false;
        public static float _firstPersonAngleAmount = 0.15f;
        public static bool _moreFirstPersonDrivingMovement = false;

        public static NativeCamera fpCam;
        private static bool firstFrame = true;

        private static readonly List<int> componentsToHide = new List<int>
        {
            0, 9, 10, 7, 8
        };

        private static bool unhidComponents = false;
        public static string Section { get; private set; }

        private static long lastCameraKeyTapTime = 0;
        private static readonly int doubleTapThresholdMs = 300;
        private static bool lastCameraKeyState = false;
        private static bool awaitingSecondTap = false;

        private static bool _fadeInActive = false;
        private static DateTime _fadeInStartTime;
        private const uint _fadeInDuration = 250;

        public static void Init(SettingsFile settings, string section)
        {
            FirstPerson.Section = section;
            enable = settings.GetBoolean(section, "First Person", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void IngameStartup()
        {
            if (!enable)
                return;

            ResetCamera();
        }

        public static void ResetCamera()
        {
            if (fpCam != null)
            {
                if (_attached && Main.PlayerPed != null)
                {
                    fpCam.Unattach();
                }

                if (fpCam.IsActive)
                {
                    fpCam.Deactivate();
                }

                fpCam.Delete();
                fpCam = null;
            }

            _attached = false;
            firstFrame = true;
        }

        public static void Tick()
        {
            if (!enable || IS_PAUSE_MENU_ACTIVE()) return;

            //var cam = MiscHelpers.FindCamByType(eCamType.CAM_FOLLOW_PED);
            //var camPos = MiscHelpers.GetCamMatrix(eCamType.CAM_FOLLOW_PED).GetPosition();
            //var playerPos = Main.PlayerPos;
            //var distance = Vector3.Distance(camPos, playerPos);

            HandleFirstPersonToggleInput();
            DrawFadeIn();

            if (!ShouldFirstPersonBeEnabled() || !FirstPersonEnabled)
            {
                if (fpCam != null)
                {
                    ResetCamera();
                }

                if (!unhidComponents)
                {
                    HandlePlayerComponents(true, 350.0f);
                    unhidComponents = true;
                }
                return;
            }

            NativeCamera gameCam = NativeCamera.GetGameCam();
            if (Main.PlayerPed == null || gameCam == null || gameCam.Handle == 0)
            {
                ResetCamera();
                return;
            }

            var matrix = Main.PlayerPed.Matrix;
            if (matrix == null)
            {
                ResetCamera();
                return;
            }

            if (firstFrame || fpCam == null)
            {
                fpCam = NativeCamera.Create();
                fpCam.Deactivate();
                firstFrame = false;
            }

            if (fpCam != null && !fpCam.IsActive)
            {
                fpCam.Activate();
            }

            if (!_attached && fpCam != null)
            {
                fpCam.AttachToPed(Main.PlayerHandle);
                fpCam.AttachOffsetIsRelative = true;
                _attached = true;
            }

            UpdateCameraAttachOffset();

            Vector3 baseRotation = gameCam.Rotation;
            float calculatedPitchOffset = 0f;
            float calculatedRollOffset = 0f;
            float calculatedYawOffset = 0f;

            if (Main.IsPlayerInCarProper)
            {
                if (_moreFirstPersonDrivingMovement)
                {
                    GET_CAR_ROLL(Main.PlayerVehicle.GetHandle(), out float carRoll);
                    GET_CAR_PITCH(Main.PlayerVehicle.GetHandle(), out float carPitch);
                    GET_CAR_HEADING(Main.PlayerVehicle.GetHandle(), out float carHeading);

                    float clampedRoll = CommonHelpers.Clamp(-carRoll, -4f, 4f);
                    float forwardSpeed = Main.PlayerVehicle.GetSpeedVector(true).Y;
                    if (forwardSpeed < 0) forwardSpeed *= 0.25f;
                    float speedFactor = Math.Min(forwardSpeed / 40f, 1f);
                    calculatedRollOffset = clampedRoll * speedFactor * 0.3f;

                    float clampedRotation = CommonHelpers.Clamp(-carHeading, -1.5f, 1.5f);
                    float sideSpeed = Main.PlayerVehicle.GetSpeedVector(true).X;
                    calculatedYawOffset = clampedRotation * (sideSpeed / 40f) * 0.3f;

                    calculatedPitchOffset = CommonHelpers.Clamp(carPitch, -12f, 15f) * 0.1f;
                }

                calculatedPitchOffset += 2f;
                calculatedYawOffset -= 0.75f;
            }
            else
            {
                if (_firstPersonAngle && !WeaponHelpers.IsPlayerAiming() && !Main.PlayerPed.IsInVehicle())
                {
                    GET_PED_BONE_POSITION(Main.PlayerHandle, (uint)eBone.BONE_HD_FACE_FOREHEAD, Vector3.Zero, out Vector3 foreheadPos);
                    GET_PED_BONE_POSITION(Main.PlayerHandle, (uint)eBone.BONE_SPINE, Vector3.Zero, out Vector3 spinePos);
                    Vector3 upVector = Vector3.Normalize(foreheadPos - spinePos);
                    float pitchRadians = (float)Math.Asin(upVector.Z);
                    float pitchDegrees = pitchRadians * (180f / (float)Math.PI);
                    float pitchDelta = pitchDegrees - 77f;
                    calculatedPitchOffset += pitchDelta * _firstPersonAngleAmount;
                }
            }

            Vector3 defaultGoalRotation = new Vector3(
                 baseRotation.X + calculatedPitchOffset,
                 baseRotation.Y + calculatedRollOffset,
                 baseRotation.Z + calculatedYawOffset
            );

            Vector3 camPosition = fpCam.Position;
            bool isTargeting = HandleFistFighting(camPosition, out Vector3 targetWorldRotation);

            GET_FRAME_TIME(out float frameTime);
            float lerpFactor = Math.Min(1.0f, TARGET_TRACKING_SPEED * frameTime);

            if (isTargeting)
            {
                float interpolatedPitch = fpCam.Rotation.X + (targetWorldRotation.X - fpCam.Rotation.X) * lerpFactor;
                float interpolatedYaw = AngleLerp(fpCam.Rotation.Z, targetWorldRotation.Z, lerpFactor);

                fpCam.Rotation = new Vector3(interpolatedPitch, baseRotation.Y, interpolatedYaw);
            }
            else
            {
                float interpolatedPitch = fpCam.Rotation.X + (defaultGoalRotation.X - fpCam.Rotation.X) * lerpFactor;
                float interpolatedYaw = AngleLerp(fpCam.Rotation.Z, defaultGoalRotation.Z, lerpFactor);

                fpCam.Rotation = new Vector3(interpolatedPitch, defaultGoalRotation.Y, interpolatedYaw);
            }

            SetPlayerCamAlignment(fpCam);

            if (Main.PlayerPed.IsInVehicle())
                HandlePlayerComponents(false, 250f);
            else
                HandlePlayerComponents(false, 0.0f);

            SetFPCam();

            unhidComponents = false;
        }

        private static readonly List<eCamType> eCams = new List<eCamType>
{
    eCamType.CAM_AIM_WEAPON,
    eCamType.CAM_FOLLOW_VEHICLE,
    eCamType.CAM_FOLLOW_PED,
    eCamType.CAM_AIM_WEAPON_VEH,
    eCamType.CAM_WEAPON_AIMING
};

        public static void SetFPCam()
        {
            if (fpCam == null) return;

            IVPool camPool = IVPools.GetCameraPool();
            for (int i = 0; i < camPool.Count; i++)
            {
                UIntPtr ptr = camPool.Get(i);

                if (ptr != UIntPtr.Zero)
                {
                    IVCam cam = IVCam.FromUIntPtr(ptr);

                    if (cam != null)
                    {
                        foreach (eCamType camType in eCams)
                        {
                            IVCam targetCam = cam.GetCamOfType((int)camType, 0);

                            if (targetCam != null)
                            {
                                Vector3 camPos = fpCam.Position;
                                Vector3 camForward = fpCam.Direction;

                                Vector3 worldUp = new Vector3(0f, 0f, 1f);
                                Vector3 camRight = Vector3.Normalize(Vector3.Cross(camForward, worldUp));
                                Vector3 camUp = Vector3.Normalize(Vector3.Cross(camRight, camForward));

                                IVMatrix mat = targetCam.Matrix;
                                mat.SetPosition(camPos);
                                mat.SetRight(camRight);
                                mat.SetForward(camForward);
                                mat.SetUp(camUp);
                                targetCam.Matrix = mat;

                                break;
                            }
                        }
                    }
                }
            }
        }
        private static float AngleLerp(float start, float target, float amount)
        {
            float diff = target - start;

            while (diff > 180f) diff -= 360f;
            while (diff < -180f) diff += 360f;

            return start + diff * amount;
        }

        private const float TARGET_TRACKING_SPEED = 12.0f;

        private static bool HandleFistFighting(Vector3 camPos, out Vector3 targetWorldRotation)
        {
            targetWorldRotation = Vector3.Zero;
            int targettedPed = 0;

            foreach (var kp in PedAndVehicleHelper.PedHandles)
            {
                var ped = kp.Value;
                if (ped == 0 || !DOES_CHAR_EXIST(ped)) continue;

                if (IS_PLAYER_TARGETTING_CHAR(Main.PlayerIndex, ped))
                {
                    targettedPed = ped;
                    break;
                }
            }

            if (targettedPed != 0)
            {
                GET_CHAR_COORDINATES(targettedPed, out float pX, out float pY, out float pZ);
                Vector3 targetPos = new Vector3(pX, pY, pZ + 0.5f);

                Vector3 dir = targetPos - camPos;
                float distanceHorizontal = (float)Math.Sqrt(dir.X * dir.X + dir.Y * dir.Y);

                if (distanceHorizontal > 0.001f)
                {
                    float pitch = (float)(Math.Atan2(dir.Z, distanceHorizontal) * (180.0 / Math.PI));
                    float yaw = (float)(Math.Atan2(-dir.X, dir.Y) * (180.0 / Math.PI));

                    targetWorldRotation = new Vector3(pitch, 0f, yaw);
                    return true;
                }
            }

            return false;
        }

        private static void UpdateCameraAttachOffset()
        {
            if (fpCam == null || Main.PlayerPed == null) return;

            GET_PED_BONE_POSITION(Main.PlayerHandle, (uint)eBone.BONE_HD_FACE_FOREHEAD, Vector3.Zero, out Vector3 headWorldPos);

            Vector3 playerPos = Main.PlayerPed.Matrix.Pos;
            Vector3 right = Main.PlayerPed.Matrix.GetRight();
            Vector3 forward = Main.PlayerPed.Matrix.GetForward();
            Vector3 up = Main.PlayerPed.Matrix.GetUp();

            Vector3 diff = headWorldPos - playerPos;

            float localX = Vector3.Dot(diff, right);
            float localY = Vector3.Dot(diff, forward);
            float localZ = Vector3.Dot(diff, up);

            fpCam.AttachOffsetIsRelative = true;
            fpCam.Offset = new Vector3(localX, localY, localZ);
        }

        private static void HandleFirstPersonToggleInput()
        {
            bool pressedCameraKey = NativeControls.IsGameKeyPressed(0, (GameKey)120) || NativeControls.IsControllerButtonPressed(0, ControllerButton.BUTTON_BACK);

            if (pressedCameraKey && !lastCameraKeyState)
            {
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                if (awaitingSecondTap && (now - lastCameraKeyTapTime <= doubleTapThresholdMs))
                {
                    FirstPersonEnabled = !FirstPersonEnabled;
                    StartFadeIn();
                    awaitingSecondTap = false;
                    lastCameraKeyTapTime = 0;
                }
                else
                {
                    awaitingSecondTap = true;
                    lastCameraKeyTapTime = now;
                }
            }

            if (awaitingSecondTap && (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - lastCameraKeyTapTime > doubleTapThresholdMs))
            {
                awaitingSecondTap = false;
                lastCameraKeyTapTime = 0;
            }
            lastCameraKeyState = pressedCameraKey;
        }

        private static void SetPlayerCamAlignment(NativeCamera cam)
        {
            if (Main.IsPlayerInCarProper)
            {
                int subMode;
                if (IS_CHAR_IN_ANY_HELI(Main.PlayerHandle))
                    subMode = 4;
                else
                    subMode = 1;

                SET_FOLLOW_VEHICLE_CAM_SUBMODE(subMode);
                SET_CAM_MOTION_BLUR(cam.Handle, 0);
                IVMenuManager.SetSetting(eSettings.SETTING_DEFINITION, 0);
                SET_PTFX_CAM_INSIDE_VEHICLE(true);
            }
            else if (Main.IsPlayerOnTrain)
            {
                SET_FOLLOW_VEHICLE_CAM_SUBMODE(1);
                SET_PTFX_CAM_INSIDE_VEHICLE(true);
            }
            else
            {
                GET_CHAR_HEADING(Main.PlayerHandle, out float charheading);
                float camHeading = cam.Rotation.Z;

                charheading = NormalizeHeading(charheading);
                camHeading = NormalizeHeading(camHeading);

                float headingDifference = camHeading - charheading;

                if (headingDifference > 180.0f)
                    headingDifference -= 360.0f;
                if (headingDifference < -180.0f)
                    headingDifference += 360.0f;

                if (Math.Abs(headingDifference) > 90.0f)
                {
                    if (!IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                    {
                        float lerpStep = 0.1f;
                        float newHeading = charheading + headingDifference * lerpStep;
                        newHeading = NormalizeHeading(newHeading);
                        SET_CHAR_HEADING(Main.PlayerHandle, newHeading);
                    }
                }
            }
        }

        private static void HandlePlayerComponents(bool set, float phoneSet)
        {
            foreach (var component in componentsToHide)
            {
                SET_DRAW_PLAYER_COMPONENT(component, set);
            }

            SET_MOBILE_PHONE_SCALE(phoneSet);
        }

        private static float NormalizeHeading(float heading)
        {
            heading %= 360.0f;
            if (heading < 0) heading += 360.0f;
            return heading;
        }

        private static bool ShouldFirstPersonBeEnabled()
        {
            if (MiscHelpers.IsCutscene()) return false;
            if (IS_CHAR_DEAD(Main.PlayerHandle)) return false;
            if (!_firstPersonRagdolling && IS_PED_RAGDOLL(Main.PlayerHandle)) return false;
            if (IS_PLAYER_CONTROL_ON(Main.PlayerIndex) == false) return false;
            if (IS_PLAYER_PLAYING(Main.PlayerIndex) == false) return false;
            if (FirstPersonEnabled == false) return false;
            if (IVWeaponInfo.GetWeaponInfo((uint)WeaponHelpers.GetCurrentWeaponType()).WeaponFlags.FirstPerson == true
                && WeaponHelpers.IsPlayerAiming())
                return false;
            if (!_firstPersonCover && IS_PED_IN_COVER(Main.PlayerHandle))
                return false;
            if (!_firstPersonGettingUp && IS_CHAR_GETTING_UP(Main.PlayerHandle)) return false;
            if (Main.PlayerPed.IsInVehicle())
            {
                if (!_firstPersonDrivebying && WeaponHelpers.IsTryingToDriveBy())
                    return false;

                GET_CAR_PITCH(Main.PlayerVehicle.GetHandle(), out float carPitch);

                if (!_firstPersonCarPitch && !IS_CHAR_IN_ANY_HELI(Main.PlayerHandle))
                {
                    if (carPitch < -25.0f || carPitch > 25.0f)
                        return false;
                }
            }

            if (PNSOverhaul.cam.IsActive)
                return false;

            return true;
        }

        public static void StartFadeIn()
        {
            _fadeInActive = true;
            _fadeInStartTime = DateTime.UtcNow;
        }

        public static void DrawFadeIn()
        {
            if (!_fadeInActive) return;

            double elapsed = (DateTime.UtcNow - _fadeInStartTime).TotalMilliseconds;
            if (elapsed < _fadeInDuration)
            {
                int alpha = 255 - (int)(255 * (elapsed / _fadeInDuration));
                if (alpha < 0) alpha = 0;
                DRAW_RECT(0.5f, 0.5f, 1, 1, 0, 0, 0, alpha);
            }
            else
            {
                _fadeInActive = false;
            }
        }
    }
}
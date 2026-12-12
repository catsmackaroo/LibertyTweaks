using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Numerics;

namespace LibertyTweaks
{
    internal class ShakeWhenBulletsAreNear
    {
        private static bool enable;
        private static float shakeIntensity;
        private static float shakeLerpFactor;
        private static readonly Random random = new Random();
        private static Vector3 lastShakeOffset = Vector3.Zero;
        private static float currentIntensity = 0f;

        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            ShakeWhenBulletsAreNear.section = section;
            var name = "Shake Near Bullets";
            enable = settings.GetBoolean(section, $"{name}", false);
            shakeIntensity = settings.GetFloat(section, $"{name} - Intensity", 2f);
            shakeLerpFactor = settings.GetFloat(section, $"{name} - Smoothness", 0.05f);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (!InitialChecks())
                return;

            NativeCamera cam = NativeCamera.GetGameCam();
            if (Main.PlayerPed == null || cam == null)
                return;

            bool bulletNear = IsBulletNearPlayer();

            if (!bulletNear && currentIntensity <= 0.01f)
            {
                lastShakeOffset = Vector3.Zero;
                return;
            }

            float targetIntensity = bulletNear ? shakeIntensity : 0f;
            currentIntensity = CommonHelpers.SmoothStep(currentIntensity, targetIntensity, 0.1f);

            if (currentIntensity > 0.01f)
            {
                ApplyCameraShake(currentIntensity, cam, shakeLerpFactor);
            }
            else
            {
                lastShakeOffset = Vector3.Lerp(lastShakeOffset, Vector3.Zero, shakeLerpFactor);
                cam.Position += lastShakeOffset;
            }
        }
        private static bool InitialChecks()
        {
            if (IS_SCREEN_FADED_OUT()) return false;
            if (IS_PAUSE_MENU_ACTIVE()|| !IS_PLAYER_PLAYING(Main.PlayerIndex)) return false;
            if (!IS_CHAR_ON_SCREEN(Main.PlayerHandle)) return false;
            return true;
        }

        private static bool IsBulletNearPlayer()
        {
            if (!IS_CHAR_SHOOTING(Main.PlayerHandle) && IS_BULLET_IN_AREA(Main.PlayerPos, 2f, false))
            {
                return true;
            }
            return false;
        }

        private static void ApplyCameraShake(float intensity, NativeCamera cam, float lerpFactor)
        {
            Vector3 targetShakeOffset = new Vector3(
                (float)(random.NextDouble() * 2 - 1) * intensity,
                (float)(random.NextDouble() * 2 - 1) * intensity,
                (float)(random.NextDouble() * 2 - 1) * intensity
            );

            lastShakeOffset = CommonHelpers.SmoothStepVector3(lastShakeOffset, targetShakeOffset, lerpFactor);
            cam.Position += lastShakeOffset;
        }
    }
}

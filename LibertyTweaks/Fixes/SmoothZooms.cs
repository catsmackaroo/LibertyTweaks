using CCL.GTAIV;
using IVSDKDotNet;
using System;
using static IVSDKDotNet.Native.Natives;

// Credits: catsmackaroo

namespace LibertyTweaks
{
    internal class SmoothZooms
    {
        private static bool enable;
        private static float currentFOV;
        private static float targetFOV;
        private static float lerpSpeed = 0.35f;
        public static string section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            SmoothZooms.section = section;
            enable = settings.GetBoolean(section, "Smoother Zoom", false);
            lerpSpeed = settings.GetFloat(section, "Smoother Zoom Speed", 0.35f);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable) return;

            var cam = IVCamera.TheFinalCam;
            if (Main.PlayerPed == null || cam == null) return;
            if (Main.PlayerHandle == 0) return;

            if (!InitialChecks()) return;

            if (DynamicFOV.enable && IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
            {
                float minFOV = DynamicFOV.MinFOV;
                float maxFOV = DynamicFOV.MaxFOV;

                if (cam.FOV < minFOV || cam.FOV > maxFOV)
                {
                    return;
                }
            }

            float newFOV = cam.FOV;
            if (newFOV != targetFOV)
                targetFOV = newFOV;

            currentFOV = CommonHelpers.SmoothStep(currentFOV, targetFOV, lerpSpeed);

            if (Math.Abs(currentFOV - cam.FOV) > 0.001f)
            {
                cam.FOV = currentFOV;
            }
        }

        private static bool InitialChecks()
        {
            if (Main.PlayerPed == null || Main.PlayerHandle == 0) return false;
            if (IS_SCREEN_FADED_OUT()) return false;
            if (!IS_CHAR_ON_SCREEN(Main.PlayerHandle)) return false;
            if (IS_PAUSE_MENU_ACTIVE()) return false;
            if (IS_PLAYER_CONTROL_ON(Main.PlayerIndex) == false) return false;
            if (IS_PLAYER_PLAYING(Main.PlayerIndex) == false) return false;
            if (!IS_CHAR_ON_SCREEN(Main.PlayerHandle)) return false;
            if (MiscHelpers.IsCutscene()) return false;

            return true;
        }
    }
}

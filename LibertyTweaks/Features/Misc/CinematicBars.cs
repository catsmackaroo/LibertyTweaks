using IVSDKDotNet;
using IVSDKDotNet.Native;
using System;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal static class CinematicBars
    {
        private static bool enable;
        private static bool enableForCutscenes;

        private static float barHeight;

        private static float fadeFrames;

        private static float amount;

        public static void Init(SettingsFile settings, string section)
        {
            enable = settings.GetBoolean(section, "Cinematic Bars", false);
            enableForCutscenes = settings.GetBoolean(section, "Cinematic Bars - Cutscenes", false);
            barHeight = settings.GetFloat(section, "Cinematic Bars - Height", 0.12f);
            fadeFrames = settings.GetFloat(section, "Cinematic Bars - Fade In", 20f);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void IngameStartup()
        {
            amount = 0f;
        }

        public static void Tick()
        {
            if (!enable)
                return;

            var areEitherActive = IsCinematicActive() || (enableForCutscenes && IsCutsceneActive());

            float target = areEitherActive ? 1f : 0f;
            amount = Approach(amount, target, 1f / Math.Max(1f, fadeFrames));

            if (amount <= 0f || IS_PAUSE_MENU_ACTIVE())
                return;

            float height = barHeight * SmoothStep(amount);

            DrawBar(height * 0.5f, height);
            DrawBar(1f - height * 0.5f, height);
        }

        private static bool IsCinematicActive()
        {
            GET_CINEMATIC_CAM(out int cinematicCam);
            return cinematicCam != 0;
        }

        private static bool IsCutsceneActive()
        {
            return GET_CUTSCENE_TIME() > 0 && !HAS_CUTSCENE_FINISHED();
        }

        private static void DrawBar(float centreY, float height)
        {
            DRAW_RECT(0.5f, centreY, 1.0f, height, 0, 0, 0, 255);
        }

        private static float Approach(float current, float target, float step)
        {
            if (current < target)
                return Math.Min(current + step, target);

            return Math.Max(current - step, target);
        }

        private static float SmoothStep(float t)
        {
            return t * t * (3f - 2f * t);
        }
    }
}
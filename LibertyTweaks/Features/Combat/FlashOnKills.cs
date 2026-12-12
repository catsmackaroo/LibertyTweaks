using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Linq;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Office2010.Word;
using System.Numerics;
using DocumentFormat.OpenXml.Drawing.Diagrams;

namespace LibertyTweaks
{
    internal class FlashOnKills
    {
        private static bool enable;
        private static bool enableCross;
        private static bool enableCrossInCar;
        private static int customColorR = 255;
        private static int customColorB = 255;
        private static int customColorG = 255;
        private static int customAlpha = 75;
        private static int customAlphaHeadshots = 5;

        private static bool flashActive = false;
        private static DateTime flashStartTime;
        private static int flashInitialAlpha;
        private static int flashColorR;
        private static int flashColorG;
        private static int flashColorB;

        private static int prevKills = -1;
        private static int prevHeadshots = -1;

        private static double KillFlashDuration = 1;
        private const double FlashInDuration = 0.1; 

        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            FlashOnKills.section = section;
            var name = "Show Screen Kill Effects";
            enable = settings.GetBoolean(section, $"{name} - Flash Screen", false);
            enableCross = settings.GetBoolean(section, $"{name} - Show Icon", false);
            enableCrossInCar = settings.GetBoolean(section, $"{name} - Show Icon In Car", false);
            customColorR = settings.GetInteger(section, $"{name} - Custom Color Red", 255);
            customColorG = settings.GetInteger(section, $"{name} - Custom Color Green", 255);
            customColorB = settings.GetInteger(section, $"{name} - Custom Color Blue", 255);
            customAlpha = settings.GetInteger(section, $"{name} - Custom Color Alpha", 5);
            customAlphaHeadshots = settings.GetInteger(section, $"{name} - Custom Color Alpha Headshots", 5);
            KillFlashDuration = settings.GetDouble(section, $"{name} - Kill Flash Duration", 1.0);

            if (enable || enableCross)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable && !enableCross)
                return;

            if (Main.PlayerPed.Dead) return;

            var currentKills = GET_INT_STAT((int)eIntStatistic.STAT_PEOPLE_KILLED);
            var currentHeadshots = GET_INT_STAT((int)eIntStatistic.STAT_KILLS_BY_HEADSHOTS);

            bool killFlashTriggered = false;
            bool headshot = false;

            if (prevKills != -1 && currentKills > prevKills)
            {
                killFlashTriggered = true;
                if (currentHeadshots > prevHeadshots)
                    headshot = true;
            }

            prevKills = currentKills;
            prevHeadshots = currentHeadshots;

            if (killFlashTriggered)
            {
                flashActive = true;
                flashStartTime = DateTime.UtcNow;
                flashColorR = customColorR;
                flashColorG = customColorG;
                flashColorB = customColorB;
                flashInitialAlpha = headshot ? customAlphaHeadshots : customAlpha; 
            }


            if (flashActive)
            {
                double elapsed = (DateTime.UtcNow - flashStartTime).TotalSeconds;
                double fadeDuration = (flashColorR == customColorR && flashColorG == customColorG && flashColorB == customColorB) ? KillFlashDuration : 1.0;

                int maxAlpha = flashInitialAlpha;
                int alpha = 0;

                if (elapsed < FlashInDuration)
                {
                    alpha = (int)(maxAlpha * (elapsed / FlashInDuration));
                    if (alpha > maxAlpha) alpha = maxAlpha;
                }
                else if (elapsed < FlashInDuration + fadeDuration)
                {
                    double fadeElapsed = elapsed - FlashInDuration;
                    alpha = (int)(maxAlpha * (1.0 - (fadeElapsed / fadeDuration)));
                    if (alpha < 0) alpha = 0;
                }
                else
                {
                    flashActive = false;
                }

                if (flashActive)
                {
                    if (enable)
                        DRAW_RECT(0.50f, 0.50f, 1, 1, flashColorR, flashColorG, flashColorB, alpha);

                    if (enableCross && !IS_PLAYER_TARGETTING_ANYTHING(Main.PlayerIndex))
                    {
                        if (!enableCrossInCar && Main.IsPlayerInCarProper)
                            return;

                        var texture = GET_TEXTURE_FROM_STREAMED_TXD("hud", "gallery_button_delete");
                        var positionX = CircleCrosshair.positionX;
                        var positionY = CircleCrosshair.positionY;

                        var positionYInCar = 0.46f;
                        var positionXOnBike = 0.53f;

                        if (IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                            positionY = positionYInCar;

                        if (IS_CHAR_ON_ANY_BIKE(Main.PlayerHandle))
                            positionX = positionXOnBike;

                        DRAW_SPRITE((uint)texture, positionX, positionY, 0.005f, 0.008f, 0, 255, 0, 0, 255);
                    }
                }
            }

        }
    }
}

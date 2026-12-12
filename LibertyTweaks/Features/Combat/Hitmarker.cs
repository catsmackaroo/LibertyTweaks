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

namespace LibertyTweaks
{
    internal class Hitmarker
    {
        private static bool enable;
        private static int customColorR = 255;
        private static int customColorB = 255;
        private static int customColorG = 255;
        private static int customAlpha = 75;

        private static bool flashActive = false;
        private static DateTime flashStartTime;
        private static int flashInitialAlpha;
        private static int flashColorR;
        private static int flashColorG;
        private static int flashColorB;

        private static double KillFlashDuration = 1;
        private const double FlashInDuration = 0.1;

        private const uint shotgunSlot = 3;
        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            Hitmarker.section = section;
            var name = "Feature Name";
            name = "Hitmarkers";
            enable = settings.GetBoolean(section, $"{name}", false);
            customColorR = settings.GetInteger(section, $"{name} - Custom Color Red", 255);
            customColorG = settings.GetInteger(section, $"{name} - Custom Color Green", 255);
            customColorB = settings.GetInteger(section, $"{name} - Custom Color Blue", 255);
            customAlpha = settings.GetInteger(section, $"{name} - Custom Color Alpha", 5);
            KillFlashDuration = settings.GetDouble(section, $"{name} - Duration", 0.5);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            bool playerDidDamage = false;
            bool hitmarkerTriggered = false;

            if (PlayerHelper.HasPlayerDamagedAnyChar())
                playerDidDamage = true;

            if (playerDidDamage)
            {
                hitmarkerTriggered = true;
                playerDidDamage = false;
            }

            if (hitmarkerTriggered)
            {
                flashActive = true;
                flashStartTime = DateTime.UtcNow;
                flashColorR = customColorR;
                flashColorG = customColorG;
                flashColorB = customColorB;
                flashInitialAlpha = customAlpha;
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

                if (flashActive && !IS_PLAYER_TARGETTING_ANYTHING(Main.PlayerIndex))
                {

                    var texture = GET_TEXTURE_FROM_STREAMED_TXD("hud", "gallery_button_delete");
                    var positionY = 0.50f;
                    var positionX = 0.50f;

                    if (CircleCrosshair.enable)
                    {
                        positionY = CircleCrosshair.positionY;
                        positionX = CircleCrosshair.positionX;
                    }

                    var positionYInCar = 0.46f;
                    var positionXOnBike = 0.53f;

                    if (IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                        positionY = positionYInCar;

                    if (IS_CHAR_ON_ANY_BIKE(Main.PlayerHandle))
                        positionX = positionXOnBike;

                    DRAW_SPRITE((uint)texture, positionX, positionY, 0.005f, 0.008f, 0, 255, 0, 0, 255);
                    DRAW_SPRITE((uint)texture, positionX, positionY, 0.005f, 0.008f, 0, customColorR, customColorG, customColorB, 255);
                }
            }

        }
    }
}

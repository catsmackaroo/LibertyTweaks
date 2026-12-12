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
using System.Windows;

namespace LibertyTweaks
{
    internal class FlashOnHealthDamage
    {
        private static bool enable;
        private static bool useHUDColours;
        private static int customColorR = 255;
        private static int customColorB = 255;
        private static int customColorG = 255;
        private static int customColorRangeA1 = 75;
        private static int customColorRangeA2 = 5;

        private static bool flashActive = false;
        private static DateTime flashStartTime;
        private static int flashInitialAlpha;
        private static readonly Random random = new Random();

        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            FlashOnHealthDamage.section = section;
            enable = settings.GetBoolean(section, "Flash On Damage", true);
            useHUDColours = settings.GetBoolean(section, "Flash On Damage - Use HUD Colors", false);
            customColorR = settings.GetInteger(section, "Flash On Damage - Custom Color Red", 255);
            customColorG = settings.GetInteger(section, "Flash On Damage - Custom Color Green", 0);
            customColorB = settings.GetInteger(section, "Flash On Damage - Custom Color Blue", 0);
            customColorRangeA1 = settings.GetInteger(section, "Flash On Damage - Custom Color Alpha Range 1", 5);
            customColorRangeA2 = settings.GetInteger(section, "Flash On Damage - Custom Color Alpha Range 2", 150);

            if (enable)
                Main.Log("script initialized...");
        }
        public static void Tick()
        {
            if (!enable)
                return;

            if (Main.PlayerPed.Dead) return;

            if (flashActive)
            {
                double elapsed = (DateTime.UtcNow - flashStartTime).TotalSeconds;
                if (elapsed < 1.0)
                {
                    int alpha = (int)(flashInitialAlpha * (1.0 - elapsed));
                    if (alpha < 0) alpha = 0;

                    if (useHUDColours)
                    {
                        GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_RED, out int r, out int g, out int b, out int a);
                        DRAW_RECT(0.50f, 0.50f, 1, 1, r, g, b, alpha);
                    }
                    else
                    {
                        DRAW_RECT(0.50f, 0.50f, 1, 1, customColorR, customColorG, customColorB, alpha);
                    }
                }
                else
                {
                    flashActive = false;
                }
            }
            // Check damage status
            bool tookDamage = PlayerHelper.HasPlayerBeenDamagedHealth();

            if (tookDamage)
            {
                bool isVitalityAdjustment = false;

                if (Vitality.Enable && Vitality.LastHealthAdjustmentGameMinutes >= 0f)
                {
                    float currentGameMinutes = Vitality.GetGameTimeInMinutes();
                    float elapsedGameMinutes = currentGameMinutes - Vitality.LastHealthAdjustmentGameMinutes;

                    if (elapsedGameMinutes < 0)
                    {
                        elapsedGameMinutes += 7f * 24f * 60f;
                    }

                    isVitalityAdjustment = elapsedGameMinutes < 0.05f;
                }

                if (!isVitalityAdjustment)
                {
                    flashActive = true;
                    flashStartTime = DateTime.UtcNow;

                    int minAlpha = Math.Min(customColorRangeA1, customColorRangeA2);
                    int maxAlpha = Math.Max(customColorRangeA1, customColorRangeA2);
                    int randomAlpha = random.Next(minAlpha, maxAlpha + 1);

                    uint minHealth = 125;
                    uint maxHealth = 200;
                    GET_CHAR_HEALTH(Main.PlayerHandle, out uint health);
                    if (health > maxHealth) health = maxHealth;
                    if (health < minHealth) health = minHealth;

                    double healthFraction = (maxHealth - (double)health) / (maxHealth - minHealth);
                    if (healthFraction < 0.0) healthFraction = 0.0;
                    if (healthFraction > 1.0) healthFraction = 1.0;

                    double scale = 0.25 + 0.75 * healthFraction;

                    flashInitialAlpha = (int)(randomAlpha * scale);
                    if (flashInitialAlpha < 0) flashInitialAlpha = 0;
                }
            }
        }
    }
}

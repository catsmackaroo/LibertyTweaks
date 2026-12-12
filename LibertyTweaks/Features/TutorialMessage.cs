using CCL.GTAIV;
using DocumentFormat.OpenXml.Wordprocessing;
using IVSDKDotNet;
using IVSDKDotNet.Native;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class TutorialMessage
    {
        private static bool enable;
        private static bool tutorialActive = false;
        private const string name = "First Time Tutorial"; 
        private static Version modVersion = Assembly.GetExecutingAssembly().GetName().Version;
        private static string modVersionShort = $"{modVersion.Major}.{modVersion.Minor}";

        private static float menuAlpha = 0f;
        private static bool isFadingIn = false;
        private static bool isFadingOut = false;
        private static DateTime fadeStartTime;
        private static float fadeDuration = 0.5f; // seconds



        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            TutorialMessage.Section = section;
            enable = settings.GetBoolean(section, $"{name}", false);

            if (enable)
                Main.Log("script initialized...");
        }
        private static bool ShouldPlayerBeNotified()
        {
            if (IVTheScripts.IsPlayerOnAMission())
                return false;

            if (!IS_PLAYER_PLAYING(Main.PlayerIndex))
                return false;

            if (!IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
                return false;

            if (IS_SCREEN_FADING())
                return false;

            return true;
        }

        public static void Tick(SettingsFile settings)
        {
            if (!enable || !ShouldPlayerBeNotified())
                return;

            if (tutorialActive != true)
            {
                ActivateTutorial();
            }

            HandleFade();

            if (tutorialActive)
            {
                HandleTutorialScreen(settings);
            }
        }

        private static void HandleTutorialScreen(SettingsFile settings)
        {
            TutorialMessage.Section = Section;
            IVText.TheIVText.ReplaceTextOfTextLabel("PLACEHOLDER_1", $"~g~                                         Liberty Tweaks {modVersionShort}~w~" +
                    "~n~~n~It seems you're a first time user of this mod. Liberty Tweaks comes with tons of features, some of which you may not like." +
                    "~n~~n~Head into ~b~IVSDKDotNet>Scripts>LibertyTweaks.ini~w~ to configure." +
                    "~n~Press ~INPUT_PICKUP~ to close this menu. ~y~This screen won't show up again.");

            float textScaleX = 0.2f;
            float textScaleY = 0.4f;
            uint textFont = 0;
            uint textColorR = 255, textColorG = 255, textColorB = 255, textColorA = (uint)(255 * menuAlpha);

            float bgWidth = 0.40f;
            float bgHeight = 0.225f;
            float centerX = 0.50f;
            float centerY = 0.50f;
            float bgX = centerX - (bgWidth / 2.0f);
            float bgY = centerY - (bgHeight / 2.0f);

            // Padding for both background and text
            float paddingX = 0.01f;
            float paddingY = 0.01f;

            float wrapLeft = bgX + paddingX;
            float wrapRight = bgX + bgWidth - paddingX;

            DRAW_CURVED_WINDOW(bgX, bgY, bgWidth, bgHeight, (byte)(255 * menuAlpha));

            SET_TEXT_SCALE(textScaleX, textScaleY);
            SET_TEXT_FONT(textFont);
            SET_TEXT_COLOUR(textColorR, textColorG, textColorB, textColorA);
            SET_TEXT_DROPSHADOW(true, 0, 0, 0, textColorA);
            SET_TEXT_WRAP(wrapLeft, wrapRight);

            DISPLAY_TEXT(wrapLeft, bgY + paddingY, "PLACEHOLDER_1");

            if (NativeControls.IsGameKeyPressed(0, GameKey.Action) && !isFadingOut)
            {
                // crashes???
                //settings.SetBoolean(Section, $"{name}", false);
                //settings.Save();

                UpdateIniValue(settings.FilePath, Section, name, "false");
                Main.Log($"{name} disabled. Enable {name} in IVSDKDotNet>Scripts>LibertyTweaks.ini if you'd like to view the message again.");

                DeactivateTutorial();

            }
        }
        private static void HandleFade()
        {
            if (isFadingIn)
            {
                double elapsed = (DateTime.Now - fadeStartTime).TotalSeconds;
                menuAlpha = (float)Math.Min(1.0, elapsed / fadeDuration);
                if (menuAlpha >= 1f)
                    isFadingIn = false;
            }

            if (isFadingOut)
            {
                double elapsed = (DateTime.Now - fadeStartTime).TotalSeconds;
                menuAlpha = (float)Math.Max(0.0, 1.0 - (elapsed / fadeDuration));
                if (menuAlpha <= 0f)
                {
                    isFadingOut = false;
                    tutorialActive = false;
                    enable = false;
                }
            }
        }

        private static void ActivateTutorial()
        {
            tutorialActive = true;
            PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_MP_READY");
            isFadingIn = true;
            isFadingOut = false;
            fadeStartTime = DateTime.Now;
            menuAlpha = 0f;
        }
        private static void DeactivateTutorial()
        {
            PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_MP_UNREADY");
            isFadingOut = true;
            isFadingIn = false;
            fadeStartTime = DateTime.Now;
        }
        private static void UpdateIniValue(string filePath, string section, string key, string value)
        {
            Main.Log($"[UpdateIniValue] Attempting to update '{key}' to '{value}' in section [{section}] of '{filePath}'.");

            var lines = File.ReadAllLines(filePath).ToList();
            bool inSection = false;
            bool keyUpdated = false;

            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i].Trim();

                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    inSection = line.Equals($"[{section}]", StringComparison.OrdinalIgnoreCase);
                    if (inSection)
                        Main.Log($"[UpdateIniValue] Found section [{section}] at line {i}.");
                    continue;
                }

                if (inSection)
                {
                    int eqIdx = line.IndexOf('=');
                    if (eqIdx > 0)
                    {
                        string foundKey = line.Substring(0, eqIdx).Trim();
                        if (string.Equals(foundKey, key, StringComparison.OrdinalIgnoreCase))
                        {
                            Main.Log($"[UpdateIniValue] Found key '{key}' at line {i}. Old value: '{lines[i]}'");
                            string beforeEq = lines[i].Substring(0, lines[i].IndexOf('='));
                            lines[i] = $"{beforeEq}={value}";
                            Main.Log($"[UpdateIniValue] Updated line {i} to: '{lines[i]}'");
                            keyUpdated = true;
                            break;
                        }
                    }
                }
            }

            if (!keyUpdated)
            {
                Main.Log($"[UpdateIniValue] Key '{key}' not found in section [{section}]. No update performed.");
            }

            File.WriteAllLines(filePath, lines);
            Main.Log($"[UpdateIniValue] Finished writing changes to '{filePath}'.");
        }

    }
}

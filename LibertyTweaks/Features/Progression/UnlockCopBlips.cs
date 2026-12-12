using CCL.GTAIV;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Office2010.Word;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;
using static LibertyTweaks.TrackerServices;

namespace LibertyTweaks
{
    internal class UnlockCopBlips
    {
        public static bool enable;

        private static bool _episodeMessageLogged = false;
        private static bool firstFrame = true;
        private static bool abilityUnlocked = false;
        private static bool message1Shown = false;
        private static bool message2Shown = false;
        private static bool showMessages = false;

        private static int initialVigilanteComplete = 0;
        private static int currentVigilanteComplete = initialVigilanteComplete;
        private const int maxVigilanteComplete = 10;
        public static string Section { get; private set; }
        private static int lastCountdownShown = -1;

        public static void Init(SettingsFile settings, string section)
        {
            UnlockCopBlips.Section = section;
            var name = "Unlock Cop Blips";
            enable = settings.GetBoolean(section, $"{name}", false);

            if (enable)
                Main.Log("script initialized...");
        }
        public static void IngameStartup()
        {
            firstFrame = true;
        }
        public static void Tick()
        {
            if (!enable)
                return;

            if (Main.Episode != (uint)Episode.IV)
            {
                if (!_episodeMessageLogged)
                {
                    Main.Log("Unlock Cop Blips is only available in GTA IV. Disabling feature.");
                    _episodeMessageLogged = true;
                }
                return;
            }

            if (firstFrame)
                FirstFrameChecks();
            
            HandleTextReplacement();

            currentVigilanteComplete = VigilanteLevelsComplete();

            if (currentVigilanteComplete > initialVigilanteComplete)
            {
                showMessages = true;
            }

            if (showMessages)
                HandleMessages();


            int completed = GET_INT_STAT((int)eIntStatistic.STAT_MOST_WANTED_COMPLETED) - GET_INT_STAT((int)eIntStatistic.STAT_VIGILANTE_LEVELS_DONE);

            if (completed == 10 && !abilityUnlocked)
            {
                ShowCompletedMessage();
            }
            HandleBlips();
            Save();
        }

        private static bool _textRomReplaced = false;
        private static bool _textWantedReplaced = false;
        private static void HandleTextReplacement()
        {
            if (!Main.GxtEntries)
                return;

            bool isRomanTutorial = IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("VL2_28") ||
                                           IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("VL2_29") ||
                                           IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("VL2_10");

            if (isRomanTutorial && !_textRomReplaced)
            {
                IVText.TheIVText.ReplaceTextOfTextLabel("VL2_29", "The area the cops search in is represented by the flashing zone on the Radar.");
                _textRomReplaced = true;
            }

            bool isWantedTutorial =        IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("WANTED1") ||
                                           IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("WANTED2") ||
                                           IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("WANTED3") ||
                                           IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("WANTED4") ||
                                           IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("WANTED5");

            if (isWantedTutorial && !_textWantedReplaced)
            {
                IVText.TheIVText.ReplaceTextOfTextLabel("WANTED2", "The area cops search is shown by the flashing red and blue zone.");
                _textWantedReplaced = true;
            }
        }
        private static int VigilanteLevelsComplete()
        {
            return GET_INT_STAT((int)eIntStatistic.STAT_MOST_WANTED_COMPLETED);
        }

        private static void FirstFrameChecks()
        {
            initialVigilanteComplete = VigilanteLevelsComplete();
            currentVigilanteComplete = initialVigilanteComplete;
            Main.Log($"Initial Vigilante Levels Complete: {initialVigilanteComplete}");

            Load();
            firstFrame = false;
        }

        public static void Load()
        {
            message1Shown = Main.GetTheSaveGame().GetBoolean($"VigilanteMessage1Shown", false);
            message2Shown = Main.GetTheSaveGame().GetBoolean($"VigilanteMessage2Shown", false);
            abilityUnlocked = Main.GetTheSaveGame().GetBoolean($"CopBlipsAbilityUnlocked", false);
            Main.Log($"Loaded Vigilante Messages: Message1Shown={message1Shown}, Message2Shown={message2Shown}");
            Main.Log($"Amount of missions complete: {currentVigilanteComplete}");
            Main.Log($"Ability Unlocked: {abilityUnlocked}");
        }

        public static void Save()
        {
            if (Main.GameSaved)
            {
                Main.GetTheSaveGame().SetBoolean($"VigilanteMessage1Shown", message1Shown);
                Main.GetTheSaveGame().SetBoolean($"VigilanteMessage2Shown", message2Shown);
                Main.GetTheSaveGame().SetBoolean($"CopBlipsAbilityUnlocked", abilityUnlocked);
                Main.Log($"Saved Vigilante Messages: Message1Shown={message1Shown}, Message2Shown={message2Shown}");
                Main.Log($"Amount of missions complete: {currentVigilanteComplete}");
                Main.Log($"Ability Unlocked: {abilityUnlocked}");
            }
        }

        private static void HandleBlips()
        {
            NativeBlip.SetPoliceRadarBlips(abilityUnlocked);
        }
        private static bool ShouldMessageShow()
        {
            if (IS_HELP_MESSAGE_BEING_DISPLAYED()
                || IS_AUTO_SAVE_IN_PROGRESS()
                || IS_PAUSE_MENU_ACTIVE()
                || !IS_PLAYER_CONTROL_ON(Main.PlayerIndex)
                || !IS_PLAYER_PLAYING(Main.PlayerIndex))
            {
                return false;
            }

            return true;
        }

        private static void HandleMessages()
        {
            if (!ShouldMessageShow())
                return;

            if (currentVigilanteComplete == maxVigilanteComplete)
            {
                if (!message2Shown)
                {
                    ShowCompletedMessage();
                }
            }
            else
            {
                if (!message1Shown)
                {
                    Main.TryShowMessage("You have completed a most wanted mission. Keep completing them for a reward.");
                    message1Shown = true;
                    lastCountdownShown = currentVigilanteComplete;
                    showMessages = false;
                }
                else
                {
                    // Show countdown messages for missions 2 through 9
                    int missionsRemaining = maxVigilanteComplete - currentVigilanteComplete;
                    if (missionsRemaining > 0 && missionsRemaining < maxVigilanteComplete
                        && currentVigilanteComplete != lastCountdownShown)
                    {
                        IVGame.ShowSubtitleMessage($"{missionsRemaining} most wanted missions left to go");
                        lastCountdownShown = currentVigilanteComplete;
                        showMessages = false;
                    }
                }
            }
        }

        private static void ShowCompletedMessage()
        {
            Main.TryShowMessage("You can now see cops on the radar while wanted. Cops are marked by flashing red and blue icons.");
            abilityUnlocked = true;
            message2Shown = true;
            showMessages = false;
        }
    }
}

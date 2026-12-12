using System;
using System.Collections.Generic;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal static class TutorialManager
    {
        private static readonly HashSet<string> _shownTutorials = new HashSet<string>();
        private static int _globalStaggerDelayMs = 45000;
        private static int _lastTutorialTimeMs = 0;

        private static bool _isDirty = false;

        public static void Init(SettingsFile settings, string section)
        {
            _globalStaggerDelayMs = settings.GetInteger(section, "Tutorial Stagger Cooldown MS", 45000);
            _shownTutorials.Clear();
            _isDirty = false;
        }

        public static void IngameStartup()
        {
            _shownTutorials.Clear();
            _isDirty = false;
        }

        public static void Tick()
        {
            var saveGame = Main.GetTheSaveGame();
            if (saveGame == null)
                return;

            if (_isDirty)
            {
                foreach (string tutorialId in _shownTutorials)
                {
                    saveGame.SetBoolean($"Tutorial_{tutorialId}", true);
                }

                saveGame.Save();
                _isDirty = false;
            }
        }

        public static bool TryShowTutorial(string tutorialId, string message, bool requireOnFoot = true, bool allowOnMission = false)
        {
            if (IsTutorialShown(tutorialId))
                return false;

            if (!CanTutorialBeShownNow(requireOnFoot, allowOnMission))
                return false;

            int currentTimeMs = (int)GET_INT_STAT(44);
            if (_lastTutorialTimeMs > 0 && (currentTimeMs - _lastTutorialTimeMs < _globalStaggerDelayMs))
                return false;

            Main.TryShowMessage(message);

            _shownTutorials.Add(tutorialId);
            _lastTutorialTimeMs = currentTimeMs;
            _isDirty = true;

            return true;
        }

        private static bool CanTutorialBeShownNow(bool requireOnFoot, bool allowOnMission)
        {
            if (!IS_PLAYER_PLAYING(Main.PlayerIndex) || !IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
                return false;

            if (!allowOnMission && IVTheScripts.IsPlayerOnAMission())
                return false;

            if (requireOnFoot && IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                return false;

            if (IS_SCREEN_FADING() || IS_SCREEN_FADING_IN() || IS_SCREEN_FADING_OUT())
                return false;

            if (IS_PAUSE_MENU_ACTIVE() || IS_INTERIOR_SCENE())
                return false;

            if (IS_HELP_MESSAGE_BEING_DISPLAYED() || IS_MESSAGE_BEING_DISPLAYED())
                return false;

            return true;
        }

        public static bool IsTutorialShown(string tutorialId)
        {
            if (_shownTutorials.Contains(tutorialId))
                return true;

            var saveGame = Main.GetTheSaveGame();
            if (saveGame != null && saveGame.GetBoolean($"Tutorial_{tutorialId}"))
            {
                _shownTutorials.Add(tutorialId);
                return true;
            }

            return false;
        }
    }
}
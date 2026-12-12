using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System;

namespace LibertyTweaks
{
    internal class StaminaBar
    {
        private static bool _enable;

        private static bool _firstFrame = true;
        private static bool _tutorialShown;
        private static DateTime _tutorialStartTime;
        private static bool _tutorialActive;
        private const double TutorialDurationSeconds = 10.0;

        private static bool _showWhenUsingStamina;
        private static bool _showBelowPercent; 
        private static float _showBelowPercentValue = 0.5f; 
        private static bool _blinkVisible = true;
        private static DateTime _lastBlinkTime = DateTime.Now;
        private const int _blinkIntervalMs = 300;

        private static float _barAlpha = 0f;
        private static bool _isFadingIn = false;
        private static bool _isFadingOut = false;
        private static DateTime _fadeStartTime;
        private const float _fadeDuration = 0.4f;

        private static float _lastStamina = 0f;

        private static float _barWidth = 0.005f;
        private static float _barHeight = 0.12f;
        private static float _barX = 0.17f;
        private static float _barY = 0.942f;

        private static DateTime _lastHudEnableTime = DateTime.MinValue;
        private const double HudMinVisibleSeconds = 1.0;

        private static float _tutorialFlashAlpha = 1f;

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            StaminaBar.Section = section;
            var name = "Stamina Bar";
            _enable = settings.GetBoolean(section, $"{name}", false);
            _showWhenUsingStamina = settings.GetBoolean(section, $"{name} - Show When Using Stamina", false);

            _showBelowPercent = settings.GetBoolean(section, $"{name} - Show Below Percent", true);
            _showBelowPercentValue = settings.GetFloat(section, $"{name} - Show Below Percent Value", 0.5f);

            _barX = settings.GetFloat(section, $"{name} - X", 0.17f);
            _barY = settings.GetFloat(section, $"{name} - Y", 0.942f);
            _barWidth = settings.GetFloat(section, $"{name} - Width", 0.005f);
            _barHeight = settings.GetFloat(section, $"{name} - Height", 0.12f);

            if (_enable)
                Main.Log("script initialized...");

            
        }
        public static void IngameStartup()
        {
            if (!_enable)
                return;
            _firstFrame = true;
        }
        public static void Tick()
        {
            if (!_enable)
                return;

           HandleTutorialLogic();

            if (!ShouldBarShow())
            {
                StartFadeOut();
                HandleFade();
                return;
            }

            if (_tutorialActive)
                return;

            var stamina = Main.PlayerPed.PlayerInfo.Stamina;
            var staminaMax = 600f;
            if (StaminaProgression.enable)
                staminaMax = StaminaProgression.CurrentStaminaMax;
            var staminaMin = -150f;

            bool usingStamina = _showWhenUsingStamina && stamina < _lastStamina;
            if (usingStamina)
                _lastHudEnableTime = DateTime.Now;
            bool belowThreshold = _showBelowPercent && stamina < (staminaMax * _showBelowPercentValue);
            bool shouldShow = (!_showWhenUsingStamina && !_showBelowPercent) || usingStamina || belowThreshold;

            bool canFadeOut = (DateTime.Now - _lastHudEnableTime).TotalSeconds > HudMinVisibleSeconds;

            if (shouldShow)
                StartFadeIn();
            else if (canFadeOut)
                StartFadeOut();

            HandleFade();

            if (stamina < 0)
            {
                if ((DateTime.Now - _lastBlinkTime).TotalMilliseconds > _blinkIntervalMs)
                {
                    _blinkVisible = !_blinkVisible;
                    _lastBlinkTime = DateTime.Now;
                }
            }
            else
            {
                _blinkVisible = true;
                _lastBlinkTime = DateTime.Now;
            }

            if (_barAlpha > 0.01f)
                DrawStaminaBar(stamina, staminaMin, staminaMax, _blinkVisible, _barAlpha);

            _lastStamina = stamina;
        }

        private static void StartFadeIn()
        {
            if (_isFadingIn || _barAlpha >= 1f)
                return;
            _isFadingIn = true;
            _isFadingOut = false;
            _fadeStartTime = DateTime.Now;
        }

        private static void StartFadeOut()
        {
            if (_isFadingOut || _barAlpha <= 0f)
                return;
            _isFadingOut = true;
            _isFadingIn = false;
            _fadeStartTime = DateTime.Now;
        }

        private static void HandleFade()
        {
            if (_isFadingIn)
            {
                double elapsed = (DateTime.Now - _fadeStartTime).TotalSeconds;
                _barAlpha = (float)Math.Min(1.0, elapsed / _fadeDuration);
                if (_barAlpha >= 1f)
                    _isFadingIn = false;
            }
            else if (_isFadingOut)
            {
                double elapsed = (DateTime.Now - _fadeStartTime).TotalSeconds;
                _barAlpha = (float)Math.Max(0.0, 1.0 - (elapsed / _fadeDuration));
                if (_barAlpha <= 0f)
                    _isFadingOut = false;
            }
        }

        private static bool ShouldBarShow()
        {
            if (IS_SCREEN_FADING())
                return false;
            if (IS_SCREEN_FADING_OUT())
                return false;
            if (IS_SCREEN_FADING_IN())
                return false;
            if (IS_PAUSE_MENU_ACTIVE())
                return false;
            if (!IVMenuManager.HudOn)
                return false;
            if (IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                return false;
            if (IS_CHAR_DEAD(Main.PlayerHandle))
                return false;
            if (!IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
                return false;
            if (!IS_PLAYER_PLAYING(Main.PlayerIndex))
                return false;

            return true;
        }

        private static void DrawStaminaBar(float stamina, float staminaMin, float staminaMax, bool showForeground, float alpha)
        {
            // Use configurable position and size
            float barCenterX = _barX + _barWidth / 2f;
            float barCenterY = _barY - _barHeight / 2f;

            float shadowWidth = _barWidth * 1.6f;
            float shadowHeight = _barHeight * 1.05f;
            float shadowCenterX = barCenterX;
            float shadowCenterY = barCenterY;

            GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_BLACK, out int shadowR, out int shadowG, out int shadowB, out int shadowA);
            GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_MENU_GREY_DARK, out int r, out int g, out int b, out int a);
            GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_WHITE, out int fgR, out int fgG, out int fgB, out int fgA);
            GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_REDDARK, out int blinkR, out int blinkG, out int blinkB, out int blinkA);

            shadowA = (int)(shadowA * alpha);
            a = (int)(a * alpha);
            fgA = (int)(fgA * alpha);
            blinkA = (int)(blinkA * alpha);


            float staminaClamped = Math.Max(staminaMin, Math.Min(stamina, staminaMax));
            float percent = (staminaClamped - staminaMin) / (staminaMax - staminaMin);

            float fgHeight = _barHeight * percent;
            float fgCenterY = _barY - fgHeight / 2f;

            DRAW_RECT(shadowCenterX, shadowCenterY, shadowWidth, shadowHeight, shadowR, shadowG, shadowB, shadowA);

            DRAW_RECT(barCenterX, barCenterY, _barWidth, _barHeight, r, g, b, a);

            if (fgHeight > 0.001f)
            {
                if (stamina < 0)
                {
                    if (showForeground)
                        DRAW_RECT(barCenterX, fgCenterY, _barWidth, fgHeight, fgR, fgG, fgB, fgA);
                    else
                        DRAW_RECT(barCenterX, fgCenterY, _barWidth, fgHeight, blinkR, blinkG, blinkB, blinkA);
                }
                else
                {
                    DRAW_RECT(barCenterX, fgCenterY, _barWidth, fgHeight, fgR, fgG, fgB, fgA);
                }
            }
        }

        private static void HandleTutorialLogic()
        {
            if (_tutorialActive && (DateTime.Now - _tutorialStartTime).TotalSeconds > TutorialDurationSeconds)
                _tutorialActive = false;

            if (_tutorialActive)
            {
                if ((DateTime.Now - _lastBlinkTime).TotalMilliseconds > _blinkIntervalMs)
                {
                    _tutorialFlashAlpha = _tutorialFlashAlpha > 0.5f ? 0f : 1f;
                    _lastBlinkTime = DateTime.Now;
                }

                var stamina = Main.PlayerPed.PlayerInfo.Stamina;
                var staminaMax = StaminaProgression.enable ? StaminaProgression.CurrentStaminaMax : 600f;
                var staminaMin = -150f;

                DrawStaminaBar(stamina, staminaMin, staminaMax, true, _tutorialFlashAlpha);

                _lastStamina = stamina;
                return;
            }

            if (_firstFrame)
            {
                GrabIfTutorialShouldShow();
                _firstFrame = false;
            }

            if (CanTutorialBeShownNow() && !_tutorialShown)
            {
                ShowTutorial();
                _tutorialShown = true;
            }

            HandleSaving();
        }
        private static void GrabIfTutorialShouldShow()
        {
            _tutorialShown = Main.GetTheSaveGame().GetBoolean("StaminaBarTutorialShown");
        }
        private static bool CanTutorialBeShownNow()
        {
            if (IVTheScripts.IsPlayerOnAMission())
                return false;

            if (!IS_PLAYER_PLAYING(Main.PlayerIndex))
                return false;

            if (!IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
                return false;

            if (IS_SCREEN_FADING_IN())
                return false;

            if (_firstFrame)
                return false;

            if (IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                return false;
            
            if (IS_INTERIOR_SCENE())
                return false;

            if (IS_HELP_MESSAGE_BEING_DISPLAYED())
                return false;

            if (IS_MESSAGE_BEING_DISPLAYED())
                return false;

            if (Main.PlayerPed.GetSpeed() < 2)
                return false;

            if (Main.PlayerPed.PlayerInfo.Stamina > 500)
                return false;

            return true;
        }
        private static void ShowTutorial()
        {
            Main.TryShowMessage("The flashing bar indicates how much stamina you have remaining. It will flash red when your stamina is near empty.");
            _tutorialStartTime = DateTime.Now;
            _tutorialActive = true;
        }

        private static void HandleSaving()
        {
            if (Main.GameSaved)
            {
                Main.GetTheSaveGame().SetBoolean("StaminaBarTutorialShown", _tutorialShown);
            }
        }
    }
}

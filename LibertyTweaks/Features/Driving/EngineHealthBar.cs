using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Native;
using System;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    public static class EngineHealthBar
    {
        public static bool Enable = true;

        private static bool _alwaysShow = true;
        private static bool _showBelowPercent = false;
        private static float _showBelowPercentValue = 0.75f;

        private static float _alpha;
        private static bool _fadeIn;
        private static bool _fadeOut;
        private static DateTime _fadeStart;

        private const float FadeDuration = 0.4f;

        private static bool _blinkVisible = true;
        private static DateTime _lastBlinkTime = DateTime.Now;
        private const int BlinkIntervalMs = 250;

        private static bool _wasInVehicle;
        private static float _lastEngineHealth;

        public static void Init(SettingsFile settings, string section)
        {
            string name = "Engine Health Bar";

            Enable = settings.GetBoolean(section,
                $"{name}",
                false);

            _alwaysShow = settings.GetBoolean(section,
                $"{name} - Always Show",
                true);

            _showBelowPercent = settings.GetBoolean(section,
                $"{name} - Show Below Percent",
                false);

            _showBelowPercentValue = settings.GetFloat(section,
                $"{name} - Show Below Percent Value",
                0.75f);

            if (Enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!Enable)
                return;

            if (IS_PLAYER_DEAD(Main.PlayerIndex))
                return;

            if (!IVMenuManager.HudOn)
                return;

            if (Main.PlayerVehicle == null ||
                !IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
            {
                if (_wasInVehicle)
                {
                    StartFadeOut();
                    _wasInVehicle = false;
                }

                HandleFade();

                if (_alpha > 0.01f)
                    DrawBar(_lastEngineHealth);

                return;
            }

            _wasInVehicle = true;

            float engineHealth = Main.PlayerVehicle.EngineHealth;
            _lastEngineHealth = engineHealth;

            bool shouldShow = _alwaysShow;

            if (_showBelowPercent)
            {
                shouldShow |= engineHealth <
                    (1000f * _showBelowPercentValue);
            }

            if (shouldShow)
                StartFadeIn();
            else
                StartFadeOut();

            HandleFade();

            if (engineHealth < 250f)
            {
                if ((DateTime.Now - _lastBlinkTime).TotalMilliseconds > BlinkIntervalMs)
                {
                    _blinkVisible = !_blinkVisible;
                    _lastBlinkTime = DateTime.Now;
                }
            }
            else
            {
                _blinkVisible = true;
            }

            if (_alpha > 0.01f)
                DrawBar(engineHealth);
        }

        private static void DrawBar(float engineHealth)
        {
            float x;
            float y;
            float width;
            float height;

            if (!FuelSystem.EnableFuelBar)
            {
                x = FuelSystem.BarX;
                y = FuelSystem.BarY;
                width = FuelSystem.BarWidth;
                height = FuelSystem.BarHeight;
            }
            else
            {
                x = FuelSystem.BarX + 0.012f;
                y = FuelSystem.BarY;
                width = FuelSystem.BarWidth;
                height = FuelSystem.BarHeight;
            }

            float percent = Math.Max(0f,
                Math.Min(engineHealth, 1000f)) / 1000f;

            float centerX = x + (width / 2f);
            float bgCenterY = y - (height / 2f);

            float filledHeight = height * percent;
            float fillCenterY = y - (filledHeight / 2f);

            GET_HUD_COLOUR(
                (uint)eHudColour.HUD_COLOUR_BLACK,
                out int shadowR,
                out int shadowG,
                out int shadowB,
                out int shadowA);

            GET_HUD_COLOUR(
                (uint)eHudColour.HUD_COLOUR_MENU_GREY_DARK,
                out int bgR,
                out int bgG,
                out int bgB,
                out int bgA);

            int fillR;
            int fillG;
            int fillB;

            if (engineHealth <= 250f)
            {
                fillR = 220;
                fillG = 50;
                fillB = 50;
            }
            else
            {
                fillR = 0;
                fillG = 200;
                fillB = 255;
            }

            shadowA = (int)(shadowA * _alpha);
            bgA = (int)(bgA * _alpha);

            int fillA = (int)(255f * _alpha);

            DRAW_RECT(
                centerX,
                bgCenterY,
                width * 1.6f,
                height * 1.05f,
                shadowR,
                shadowG,
                shadowB,
                shadowA);

            DRAW_RECT(
                centerX,
                bgCenterY,
                width,
                height,
                bgR,
                bgG,
                bgB,
                bgA);

            if (filledHeight > 0.001f)
            {
                if (engineHealth <= 250f && !_blinkVisible)
                    return;

                DRAW_RECT(
                    centerX,
                    fillCenterY,
                    width,
                    filledHeight,
                    fillR,
                    fillG,
                    fillB,
                    fillA);
            }
        }

        private static void StartFadeIn()
        {
            if (_fadeIn || _alpha >= 1f)
                return;

            _fadeIn = true;
            _fadeOut = false;
            _fadeStart = DateTime.Now;
        }

        private static void StartFadeOut()
        {
            if (_fadeOut || _alpha <= 0f)
                return;

            _fadeOut = true;
            _fadeIn = false;
            _fadeStart = DateTime.Now;
        }

        private static void HandleFade()
        {
            double elapsed =
                (DateTime.Now - _fadeStart).TotalSeconds;

            if (_fadeIn)
            {
                _alpha = (float)Math.Min(
                    1.0,
                    elapsed / FadeDuration);

                if (_alpha >= 1f)
                    _fadeIn = false;
            }
            else if (_fadeOut)
            {
                _alpha = (float)Math.Max(
                    0.0,
                    1.0 - (elapsed / FadeDuration));

                if (_alpha <= 0f)
                    _fadeOut = false;
            }
        }
    }
}
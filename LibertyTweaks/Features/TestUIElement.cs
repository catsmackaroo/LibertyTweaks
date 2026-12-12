using CCL.GTAIV;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System;
using System.Reflection;

namespace LibertyTweaks
{
    internal class TestUIElement
    {
        private static bool _enabled = true;
        private static float _menuAlpha = 0f;
        private static bool _isFadingIn = false;
        private static bool _isFadingOut = false;
        private static DateTime _fadeStartTime;
        private static float _fadeDuration = 0.5f; // seconds

        private static Version _modVersion = Assembly.GetExecutingAssembly().GetName().Version;
        private static string _modVersionShort = $"{_modVersion.Major}.{_modVersion.Minor}";

        private static bool _jumpWasDown = false;

        private static float _uiScale = 0.5f;

        public static void SetScale(float scale)
        {
            _uiScale = Math.Max(0.1f, scale);
        }

        public static void Enable()
        {
            if (_enabled)
                return;
            _enabled = true;
            _isFadingIn = true;
            _isFadingOut = false;
            _fadeStartTime = DateTime.Now;
            _menuAlpha = 0f;
            PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_MP_READY");
        }

        public static void Disable()
        {
            if (!_enabled || _isFadingOut)
                return;
            _isFadingOut = true;
            _isFadingIn = false;
            _fadeStartTime = DateTime.Now;
            PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_MP_UNREADY");
        }

        public static void Tick()
        {
            bool jumpDown = NativeControls.IsGameKeyPressed(0, GameKey.Jump);
            if (jumpDown && !_jumpWasDown)
            {
                if (_enabled || _isFadingIn)
                    Disable();
                else
                    Enable();
            }
            _jumpWasDown = jumpDown;

            if (!_enabled && !_isFadingOut && !_isFadingIn)
                return;

            HandleFade();

            if (_menuAlpha > 0f)
            {
                DrawUI();
            }
        }

        private static void HandleFade()
        {
            if (_isFadingIn)
            {
                double elapsed = (DateTime.Now - _fadeStartTime).TotalSeconds;
                _menuAlpha = (float)Math.Min(1.0, elapsed / _fadeDuration);
                if (_menuAlpha >= 1f)
                    _isFadingIn = false;
            }

            if (_isFadingOut)
            {
                double elapsed = (DateTime.Now - _fadeStartTime).TotalSeconds;
                _menuAlpha = (float)Math.Max(0.0, 1.0 - (elapsed / _fadeDuration));
                if (_menuAlpha <= 0f)
                {
                    _isFadingOut = false;
                    _enabled = false;
                }
            }
        }

        private static void DrawUI()
        {
            float textScaleX = 0.8f * _uiScale;
            float textScaleY = 1.0f * _uiScale;
            uint textFont = 0;
            uint textColorR = 255, textColorG = 255, textColorB = 255, textColorA = (uint)(255 * _menuAlpha);

            float bgWidth = 0.40f * _uiScale;
            float bgHeight = 0.225f * _uiScale;
            float centerX = 0.50f;
            float centerY = 0.50f;
            float bgX = centerX - (bgWidth / 2.0f);
            float bgY = centerY - (bgHeight / 2.0f);

            float paddingX = 0.01f * _uiScale;
            float paddingY = 0.01f * _uiScale;

            float wrapLeft = bgX + paddingX;
            float wrapRight = bgX + bgWidth - paddingX;

            DRAW_CURVED_WINDOW(bgX, bgY, bgWidth, bgHeight, (byte)(255 * _menuAlpha));

            var texture = GET_TEXTURE_FROM_STREAMED_TXD("blips", "radar_car");
            float spriteWidth = 0.035f * _uiScale;
            float spriteHeight = 0.055f * _uiScale;
            float spriteTextGap = 0.012f * _uiScale;

            string label = $"~w~INFERNUS";
            float estimatedCharWidth = 0.012f * _uiScale;
            float estimatedTextWidth = label.Length * estimatedCharWidth;

            float groupWidth = spriteWidth + spriteTextGap + estimatedTextWidth;

            float groupStartX = centerX - (groupWidth / 2f);

            float spriteX = groupStartX + (spriteWidth / 2f);
            float spriteY = bgY + (bgHeight / 2f);

            float textX = groupStartX + spriteWidth + spriteTextGap;
            float textY = bgY + paddingY;

            DRAW_SPRITE((uint)texture, spriteX, spriteY, spriteWidth, spriteHeight, 0f, 255, 255, 255, (byte)(255 * _menuAlpha));

            SET_TEXT_SCALE(textScaleX, textScaleY);
            SET_TEXT_FONT(textFont);
            SET_TEXT_COLOUR(textColorR, textColorG, textColorB, textColorA);
            SET_TEXT_DROPSHADOW(true, 0, 0, 0, textColorA);

            IVText.TheIVText.ReplaceTextOfTextLabel("PLACEHOLDER_1", label);
            DISPLAY_TEXT(textX, textY, "PLACEHOLDER_1");
        }
    }
}

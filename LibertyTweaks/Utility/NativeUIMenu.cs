using System;
using System.Collections.Generic;
using CCL.GTAIV;
using static IVSDKDotNet.Native.Natives;
using IVSDKDotNet;
using IVSDKDotNet.Enums;

namespace LibertyTweaks
{

    // not an official nativeUI thing, just named this as it's heavily inspired by it
    internal class NativeUIMenu
    {
        public const byte OPACITY_HEADER = 255;
        public const byte OPACITY_SUBTITLE = 255;
        public const byte OPACITY_ITEM = 80;
        public const byte OPACITY_SELECTED_ITEM = 80;
        public const byte OPACITY_FOOTER = 125;
        public const byte OPACITY_DESCRIPTION = 80;

        public static bool EnableMouseInput = false; 

        private static float _mouseX = 0.5f;
        private static float _mouseY = 0.5f;
        private static bool _mouseInitialized = false;
        private static int _texPointer = 0;
        private static int _texLink = 0;
        private static bool _wasLeftPressed = false;

        public enum MenuStyle
        {
            Default,
            IV,
            TLAD,
            TBOGT,
            NativeUI
        }

        public class ColorRGBA
        {
            public byte R { get; set; }
            public byte G { get; set; }
            public byte B { get; set; }
            public byte A { get; set; }

            public ColorRGBA(byte r, byte g, byte b, byte a = 255)
            {
                R = r;
                G = g;
                B = b;
                A = a;
            }
        }

        public class ThemeColors
        {
            public ColorRGBA TitleText { get; set; }
            public ColorRGBA SubtitleText { get; set; }
            public ColorRGBA CounterText { get; set; }

            public ColorRGBA SelectedText { get; set; }
            public ColorRGBA SelectedDisabledText { get; set; }
            public ColorRGBA UnselectedText { get; set; }
            public ColorRGBA UnselectedDisabledText { get; set; }

            public ColorRGBA HeaderBackground { get; set; }
            public ColorRGBA SubtitleBackground { get; set; }
            public ColorRGBA ItemBackground { get; set; }
            public ColorRGBA SelectedItemBackground { get; set; }
            public ColorRGBA FooterBackground { get; set; }
            public ColorRGBA DescriptionBackground { get; set; }

            public ColorRGBA TitleSeparatorLine { get; set; }
            public ColorRGBA DescriptionAccentLine { get; set; }

            public bool EnableTextShadows { get; set; } = true;
            public ColorRGBA TextShadowColor { get; set; } = new ColorRGBA(0, 0, 0, 200);
        }

        public class MenuItem
        {
            public virtual string Label { get; }
            public Action OnSelect { get; }
            public Func<string> Description { get; }
            public Action OnLeft { get; }
            public Action OnRight { get; }
            public Func<string> ValueText { get; }
            public Func<bool> IsDisabled { get; }

            public MenuItem(
                string label,
                Action onSelect,
                Func<string> description = null,
                Action onLeft = null,
                Action onRight = null,
                Func<string> valueText = null,
                Func<bool> isDisabled = null)
            {
                Label = label;
                OnSelect = onSelect;
                Description = description;
                OnLeft = onLeft;
                OnRight = onRight;
                ValueText = valueText;
                IsDisabled = isDisabled;
            }
        }

        private class MenuItemWithDynamicLabel : MenuItem
        {
            private readonly Func<string> _labelFunc;

            public MenuItemWithDynamicLabel(
                Func<string> labelFunc,
                Action onSelect,
                Func<string> description = null,
                Action onLeft = null,
                Action onRight = null,
                Func<string> valueText = null,
                Func<bool> isDisabled = null)
                : base(null, onSelect, description, onLeft, onRight, valueText, isDisabled)
            {
                _labelFunc = labelFunc;
            }

            public override string Label => _labelFunc?.Invoke() ?? string.Empty;
        }

        public List<MenuItem> _items = new List<MenuItem>();
        public int _selectedIndex;
        private string _title;
        private string _subtitle;

        public MenuStyle Style { get; set; } = MenuStyle.Default;

        public string Title
        {
            get => _title;
            set => _title = value;
        }

        public string Subtitle
        {
            get => _subtitle;
            set => _subtitle = value;
        }

        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                if (_items.Count == 0)
                {
                    _selectedIndex = 0;
                    return;
                }
                _selectedIndex = Math.Max(0, Math.Min(value, _items.Count - 1));
            }
        }

        private bool _active;
        private DateTime _lastNavTime = DateTime.MinValue;
        private TimeSpan _navDelay = TimeSpan.FromMilliseconds(180);

        private static readonly Stack<NativeUIMenu> _menuStack = new Stack<NativeUIMenu>();

        public Action OnHide { get; set; }

        public NativeUIMenu(string title, string subtitle = "", MenuStyle style = MenuStyle.Default)
        {
            _title = title;
            _subtitle = subtitle;
            Style = style;
        }

        public void AddItem(
            string label,
            Action onSelect,
            Func<string> description = null,
            Action onLeft = null,
            Action onRight = null,
            Func<string> valueText = null,
            Func<bool> isDisabled = null)
        {
            _items.Add(new MenuItem(label, onSelect, description, onLeft, onRight, valueText, isDisabled));
        }

        public void AddItem(
            Func<string> label,
            Action onSelect,
            Func<string> description = null,
            Action onLeft = null,
            Action onRight = null,
            Func<string> valueText = null,
            Func<bool> isDisabled = null)
        {
            _items.Add(new MenuItemWithDynamicLabel(label, onSelect, description, onLeft, onRight, valueText, isDisabled));
        }

        public void Show()
        {
            if (_active) return;

            if (_menuStack.Count > 0 && _menuStack.Peek() != this)
                _menuStack.Peek()._active = false;

            _menuStack.Push(this);
            _active = true;
            _selectedIndex = 0;
            _lastNavTime = DateTime.UtcNow;

            if (EnableMouseInput)
            {
                InitMouseTextures();
            }
        }

        public void Hide()
        {
            if (!_active) return;

            _active = false;

            OnHide?.Invoke();
            
            CLEAR_HELP();
            SET_GAME_CAMERA_CONTROLS_ACTIVE(true);
            IVPhoneInfo.ThePhoneInfo.DisablePhone = 0;

            if (_menuStack.Count > 0 && _menuStack.Peek() == this)
                _menuStack.Pop();

            if (_menuStack.Count > 0)
            {
                var previousMenu = _menuStack.Peek();
                previousMenu._active = true;
                previousMenu._lastNavTime = DateTime.UtcNow;
            }
        }

        public void ClearItems()
        {
            _items.Clear();
            _selectedIndex = 0;
        }

        public bool IsActive => _active;

        private static void InitMouseTextures()
        {
            if (_mouseInitialized) return;

            _texPointer = GET_TEXTURE_FROM_STREAMED_TXD("hud", "mousecursorhud");
            _texLink = GET_TEXTURE_FROM_STREAMED_TXD("hud", "mousecursorhud");

            _mouseInitialized = true;
        }

        public void Tick()
        {
            if (!_active || _items.Count == 0)
                return;

            if (_selectedIndex >= _items.Count)
                _selectedIndex = 0;

            IVPhoneInfo.ThePhoneInfo.DisablePhone = 1;
            TURN_OFF_RADIOHUD_IN_LOBBY();

            if (EnableMouseInput)
                SET_GAME_CAMERA_CONTROLS_ACTIVE(false);
            else
                SET_GAME_CAMERA_CONTROLS_ACTIVE(true);

            bool isHoveredAnyItem = false;

            if (EnableMouseInput)
            {
                InitMouseTextures();
                isHoveredAnyItem = UpdateMouseInputAndHover();
            }

            if (DateTime.UtcNow - _lastNavTime > _navDelay)
            {
                if (NativeControls.IsGameKeyPressed(0, GameKey.NavUp) ||
                    (!IS_USING_CONTROLLER() && IS_CONTROL_PRESSED(0, 93)))
                {
                    _selectedIndex = (_selectedIndex - 1 + _items.Count) % _items.Count;
                    PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_MT");
                    _lastNavTime = DateTime.UtcNow;
                }
                else if (NativeControls.IsGameKeyPressed(0, GameKey.NavDown) ||
                         (!IS_USING_CONTROLLER() && IS_CONTROL_PRESSED(0, 94)))
                {
                    _selectedIndex = (_selectedIndex + 1) % _items.Count;
                    PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_MT");
                    _lastNavTime = DateTime.UtcNow;
                }
                else if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint) || PlayerHelper.IsKeyboardKeyPressedWithDelay((int)eKey.KEY_ENTER))
                {
                    ExecuteCurrentItemSelect();
                    if (!_active) return;
                }
                else if (NativeControls.IsGameKeyPressed(0, GameKey.NavBack))
                {
                    PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_BACK");
                    Hide();
                    _lastNavTime = DateTime.UtcNow;
                    return;
                }
                else if (NativeControls.IsGameKeyPressed(0, GameKey.NavLeft))
                {
                    ExecuteCurrentItemLeft();
                }
                else if (NativeControls.IsGameKeyPressed(0, GameKey.NavRight))
                {
                    ExecuteCurrentItemRight();
                }
            }

            DrawNativeUIHUD();

            if (EnableMouseInput)
            {
                DrawMouseCursor(isHoveredAnyItem);
            }
            CLEAR_HELP();

        }

        private void ExecuteCurrentItemSelect()
        {
            var currentItem = _items[_selectedIndex];
            bool isDisabled = currentItem.IsDisabled?.Invoke() ?? false;

            if (isDisabled)
            {
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_ERROR");
            }
            else
            {
                currentItem.OnSelect?.Invoke();
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_ON");
            }

            _lastNavTime = DateTime.UtcNow;
        }

        private void ExecuteCurrentItemLeft()
        {
            var currentItem = _items[_selectedIndex];
            bool isDisabled = currentItem.IsDisabled?.Invoke() ?? false;

            if (!isDisabled && currentItem.OnLeft != null)
            {
                currentItem.OnLeft.Invoke();
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_MT");
                _lastNavTime = DateTime.UtcNow;
            }
        }

        private void ExecuteCurrentItemRight()
        {
            var currentItem = _items[_selectedIndex];
            bool isDisabled = currentItem.IsDisabled?.Invoke() ?? false;

            if (!isDisabled && currentItem.OnRight != null)
            {
                currentItem.OnRight.Invoke();
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_MT");
                _lastNavTime = DateTime.UtcNow;
            }
        }

        private bool UpdateMouseInputAndHover()
        {
            GET_MOUSE_INPUT(out int dx, out int dy);

            GET_FRAME_TIME(out float frameTime);
            float sensitivity = 15.0f;

            if (dx != 0 || dy != 0)
            {
                _mouseX += ((dx / 300.0f) * frameTime) * sensitivity;
                _mouseY += ((dy / 300.0f) * frameTime) * sensitivity;

                _mouseX = Math.Max(0.01f, Math.Min(_mouseX, 0.99f));
                _mouseY = Math.Max(0.01f, Math.Min(_mouseY, 0.99f));
            }

            GET_MOUSE_WHEEL(out int wheel);
            if (wheel != 0)
            {
                if (wheel > 0)
                    _selectedIndex = (_selectedIndex - 1 + _items.Count) % _items.Count;
                else
                    _selectedIndex = (_selectedIndex + 1) % _items.Count;

                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_MT");
            }

            float menuX = 0.050f;
            float menuY = 0.050f;
            float menuWidth = 0.220f;
            float headerHeight = 0.045f;
            float subBarHeight = 0.028f;
            float itemHeight = 0.030f;
            float centerX = menuX + (menuWidth * 0.5f);

            const int maxVisibleItems = 8;
            int startIndex = Math.Max(0, _selectedIndex - (maxVisibleItems / 2));
            int endIndex = Math.Min(startIndex + maxVisibleItems, _items.Count);

            if (endIndex - startIndex < maxVisibleItems)
                startIndex = Math.Max(0, endIndex - maxVisibleItems);

            float itemOffsetY = menuY + headerHeight + subBarHeight;
            bool hoveringAny = false;

            for (int i = startIndex; i < endIndex; i++)
            {
                float currentItemY = itemOffsetY + ((i - startIndex) * itemHeight);
                float itemCenterY = currentItemY + (itemHeight * 0.5f);

                if (IsPointInBounds(_mouseX, _mouseY, centerX, itemCenterY, menuWidth, itemHeight))
                {
                    hoveringAny = true;

                    if (_selectedIndex != i)
                    {
                        _selectedIndex = i;
                        PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_MT");
                    }

                    if (IS_MOUSE_BUTTON_JUST_PRESSED(1) || (IS_MOUSE_BUTTON_PRESSED(1) && !_wasLeftPressed))
                    {
                        ExecuteCurrentItemSelect();
                    }
                    break;
                }
            }

            if (IS_MOUSE_BUTTON_JUST_PRESSED(2))
            {
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_BACK");
                Hide();
            }

            _wasLeftPressed = IS_MOUSE_BUTTON_PRESSED(1);

            return hoveringAny;
        }

        private static bool IsPointInBounds(float px, float py, float centerX, float centerY, float width, float height)
        {
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;

            return (px >= centerX - halfW && px <= centerX + halfW) &&
                   (py >= centerY - halfH && py <= centerY + halfH);
        }

        private static void DrawMouseCursor(bool isHoveringItem)
        {
            uint cursorTex = (uint)(isHoveringItem ? _texLink : _texPointer);

            if (cursorTex != 0)
            {
                DRAW_SPRITE(cursorTex, _mouseX + 0.008f, _mouseY + 0.012f, 0.022f, 0.036f, 0.0f, 255, 255, 255, 255);
            }
        }

        private ThemeColors GetThemeForStyle(MenuStyle style)
        {
            if (style == MenuStyle.Default)
            {
                switch (Main.Episode)
                {
                    case 1:
                        style = MenuStyle.TLAD;
                        break;
                    case 2:
                        style = MenuStyle.TBOGT;
                        break;
                    default:
                        style = MenuStyle.IV;
                        break;
                }
            }

            switch (style)
            {
                case MenuStyle.TLAD:
                    return new ThemeColors
                    {
                        TitleText = new ColorRGBA(210, 30, 30, 255),
                        SubtitleText = new ColorRGBA(150, 150, 150, 255),
                        CounterText = new ColorRGBA(150, 150, 150, 255),
                        SelectedText = new ColorRGBA(210, 30, 30, 255),
                        SelectedDisabledText = new ColorRGBA(120, 30, 30, 255),
                        UnselectedText = new ColorRGBA(220, 220, 220, 255),
                        UnselectedDisabledText = new ColorRGBA(110, 110, 110, 255),
                        HeaderBackground = new ColorRGBA(10, 10, 10, OPACITY_HEADER),
                        SubtitleBackground = new ColorRGBA(10, 10, 10, OPACITY_SUBTITLE),
                        ItemBackground = new ColorRGBA(0, 0, 0, OPACITY_ITEM),
                        SelectedItemBackground = new ColorRGBA(0, 0, 0, OPACITY_SELECTED_ITEM),
                        FooterBackground = new ColorRGBA(10, 10, 10, OPACITY_FOOTER),
                        DescriptionBackground = new ColorRGBA(10, 10, 10, OPACITY_DESCRIPTION),
                        TitleSeparatorLine = new ColorRGBA(210, 30, 30, 255),
                        DescriptionAccentLine = new ColorRGBA(210, 30, 30, 255),
                        EnableTextShadows = true
                    };

                case MenuStyle.TBOGT:
                    return new ThemeColors
                    {
                        TitleText = new ColorRGBA(220, 0, 120, 255),
                        SubtitleText = new ColorRGBA(0, 200, 230, 255),
                        CounterText = new ColorRGBA(0, 200, 230, 255),
                        SelectedText = new ColorRGBA(255, 255, 255, 255),
                        SelectedDisabledText = new ColorRGBA(120, 0, 70, 255),
                        UnselectedText = new ColorRGBA(220, 0, 120, 255),
                        UnselectedDisabledText = new ColorRGBA(130, 130, 130, 255),
                        HeaderBackground = new ColorRGBA(15, 10, 25, OPACITY_HEADER),
                        SubtitleBackground = new ColorRGBA(15, 10, 25, OPACITY_SUBTITLE),
                        ItemBackground = new ColorRGBA(10, 5, 15, OPACITY_ITEM),
                        SelectedItemBackground = new ColorRGBA(10, 5, 15, OPACITY_SELECTED_ITEM),
                        FooterBackground = new ColorRGBA(15, 10, 25, OPACITY_FOOTER),
                        DescriptionBackground = new ColorRGBA(15, 10, 25, OPACITY_DESCRIPTION),
                        TitleSeparatorLine = new ColorRGBA(0, 200, 230, 255),
                        DescriptionAccentLine = new ColorRGBA(0, 200, 230, 255),
                        EnableTextShadows = true
                    };

                case MenuStyle.NativeUI:
                    return new ThemeColors
                    {
                        TitleText = new ColorRGBA(255, 255, 255, 255),
                        SubtitleText = new ColorRGBA(180, 180, 180, 255),
                        CounterText = new ColorRGBA(180, 180, 180, 255),
                        SelectedText = new ColorRGBA(10, 10, 10, 255),
                        SelectedDisabledText = new ColorRGBA(140, 140, 140, 255),
                        UnselectedText = new ColorRGBA(240, 240, 240, 255),
                        UnselectedDisabledText = new ColorRGBA(110, 110, 110, 255),
                        HeaderBackground = new ColorRGBA(0, 0, 0, OPACITY_HEADER),
                        SubtitleBackground = new ColorRGBA(0, 0, 0, OPACITY_SUBTITLE),
                        ItemBackground = new ColorRGBA(0, 0, 0, OPACITY_ITEM),
                        SelectedItemBackground = new ColorRGBA(245, 245, 245, 255),
                        FooterBackground = new ColorRGBA(0, 0, 0, OPACITY_FOOTER),
                        DescriptionBackground = new ColorRGBA(0, 0, 0, OPACITY_DESCRIPTION),
                        TitleSeparatorLine = new ColorRGBA(200, 200, 200, 200),
                        DescriptionAccentLine = new ColorRGBA(255, 255, 255, 200),
                        EnableTextShadows = false
                    };

                case MenuStyle.IV:
                default:
                    return new ThemeColors
                    {
                        TitleText = new ColorRGBA(240, 160, 0, 255),
                        SubtitleText = new ColorRGBA(93, 115, 143, 255),
                        CounterText = new ColorRGBA(93, 115, 143, 255),
                        SelectedText = new ColorRGBA(240, 160, 0, 255),
                        SelectedDisabledText = new ColorRGBA(150, 100, 0, 255),
                        UnselectedText = new ColorRGBA(255, 255, 255, 255),
                        UnselectedDisabledText = new ColorRGBA(130, 130, 130, 255),
                        HeaderBackground = new ColorRGBA(0, 0, 0, OPACITY_HEADER),
                        SubtitleBackground = new ColorRGBA(0, 0, 0, OPACITY_SUBTITLE),
                        ItemBackground = new ColorRGBA(0, 0, 0, OPACITY_ITEM),
                        SelectedItemBackground = new ColorRGBA(0, 0, 0, OPACITY_SELECTED_ITEM),
                        FooterBackground = new ColorRGBA(0, 0, 0, OPACITY_FOOTER),
                        DescriptionBackground = new ColorRGBA(0, 0, 0, OPACITY_DESCRIPTION),
                        TitleSeparatorLine = new ColorRGBA(180, 180, 180, 220),
                        DescriptionAccentLine = new ColorRGBA(0, 0, 0, 255),
                        EnableTextShadows = true
                    };
            }
        }

        private void DrawNativeUIHUD()
        {
            ThemeColors theme = GetThemeForStyle(Style);

            MenuStyle effectiveStyle = Style;
            if (effectiveStyle == MenuStyle.Default)
            {
                switch (Main.Episode)
                {
                    case 1:
                        effectiveStyle = MenuStyle.TLAD;
                        break;
                    case 2:
                        effectiveStyle = MenuStyle.TBOGT;
                        break;
                    default:
                        effectiveStyle = MenuStyle.IV;
                        break;
                }
            }

            float menuX = 0.050f;
            float menuY = 0.050f;
            float menuWidth = 0.220f;
            float rightPadding = 0.008f;

            float posX = menuX;
            float posY = menuY;
            float rightBoundary = menuX + menuWidth - rightPadding;
            float centerX = menuX + (menuWidth * 0.5f);

            float headerHeight = 0.045f;
            DRAW_RECT(
                centerX,
                posY + (headerHeight * 0.5f),
                menuWidth,
                headerHeight,
                theme.HeaderBackground.R,
                theme.HeaderBackground.G,
                theme.HeaderBackground.B,
                theme.HeaderBackground.A);

            SET_TEXT_BACKGROUND(false);
            SET_TEXT_PROPORTIONAL(true);
            SET_TEXT_FONT(0);
            SET_TEXT_COLOUR(theme.TitleText.R, theme.TitleText.G, theme.TitleText.B, theme.TitleText.A);

            if (theme.EnableTextShadows)
                SET_TEXT_DROPSHADOW(true, theme.TextShadowColor.R, theme.TextShadowColor.G, theme.TextShadowColor.B, theme.TextShadowColor.A);

            SET_TEXT_SCALE(0.270f, 0.480f);
            SET_TEXT_WRAP(posX, posX + menuWidth);
            SET_TEXT_CENTRE(true);
            DISPLAY_TEXT_WITH_LITERAL_STRING(centerX, posY + 0.008f, "STRING", _title ?? "NativeUI IV");

            if (theme.TitleSeparatorLine != null)
            {
                float lineY = posY + headerHeight;
                DRAW_RECT(
                    centerX,
                    lineY,
                    menuWidth,
                    0.002f,
                    theme.TitleSeparatorLine.R,
                    theme.TitleSeparatorLine.G,
                    theme.TitleSeparatorLine.B,
                    theme.TitleSeparatorLine.A);
            }

            float subBarY = posY + headerHeight;
            float subBarHeight = 0.028f;
            DRAW_RECT(
                centerX,
                subBarY + (subBarHeight * 0.5f),
                menuWidth,
                subBarHeight,
                theme.SubtitleBackground.R,
                theme.SubtitleBackground.G,
                theme.SubtitleBackground.B,
                theme.SubtitleBackground.A);

            SET_TEXT_BACKGROUND(false);
            SET_TEXT_PROPORTIONAL(true);
            SET_TEXT_FONT(0);
            SET_TEXT_COLOUR(theme.SubtitleText.R, theme.SubtitleText.G, theme.SubtitleText.B, theme.SubtitleText.A);
            SET_TEXT_SCALE(0.170f, 0.280f);
            SET_TEXT_DROPSHADOW(false, 0, 0, 0, 0);
            SET_TEXT_EDGE(false, 0, 0, 0, 0);
            SET_TEXT_CENTRE(false);
            DISPLAY_TEXT_WITH_LITERAL_STRING(posX + rightPadding, subBarY + 0.005f, "STRING", (_subtitle ?? "").ToUpper());

            string counterText = $"{_selectedIndex + 1}/{_items.Count}";
            SET_TEXT_BACKGROUND(false);
            SET_TEXT_PROPORTIONAL(true);
            SET_TEXT_FONT(0);
            SET_TEXT_COLOUR(theme.CounterText.R, theme.CounterText.G, theme.CounterText.B, theme.CounterText.A);
            SET_TEXT_SCALE(0.170f, 0.280f);
            SET_TEXT_DROPSHADOW(false, 0, 0, 0, 0);
            SET_TEXT_EDGE(false, 0, 0, 0, 0);
            SET_TEXT_WRAP(posX, rightBoundary);
            SET_TEXT_RIGHT_JUSTIFY(true);
            DISPLAY_TEXT_WITH_LITERAL_STRING(rightBoundary, subBarY + 0.005f, "STRING", counterText);

            const int maxVisibleItems = 8;
            int startIndex = Math.Max(0, _selectedIndex - (maxVisibleItems / 2));
            int endIndex = Math.Min(startIndex + maxVisibleItems, _items.Count);

            if (endIndex - startIndex < maxVisibleItems)
                startIndex = Math.Max(0, endIndex - maxVisibleItems);

            float itemOffsetY = subBarY + subBarHeight;
            float itemHeight = 0.030f;

            for (int i = startIndex; i < endIndex; i++)
            {
                float currentItemY = itemOffsetY + ((i - startIndex) * itemHeight);
                bool isSelected = (i == _selectedIndex);
                bool isDisabled = _items[i].IsDisabled?.Invoke() ?? false;

                ColorRGBA bg = isSelected ? theme.SelectedItemBackground : theme.ItemBackground;
                DRAW_RECT(
                    centerX,
                    currentItemY + (itemHeight * 0.5f),
                    menuWidth,
                    itemHeight,
                    bg.R, bg.G, bg.B, bg.A);

                ColorRGBA textColor;
                if (isSelected)
                    textColor = isDisabled ? theme.SelectedDisabledText : theme.SelectedText;
                else
                    textColor = isDisabled ? theme.UnselectedDisabledText : theme.UnselectedText;

                SET_TEXT_BACKGROUND(false);
                SET_TEXT_PROPORTIONAL(true);
                SET_TEXT_FONT(0);
                SET_TEXT_CENTRE(false);
                SET_TEXT_COLOUR(textColor.R, textColor.G, textColor.B, textColor.A);

                if (theme.EnableTextShadows && !isDisabled)
                    SET_TEXT_DROPSHADOW(true, theme.TextShadowColor.R, theme.TextShadowColor.G, theme.TextShadowColor.B, theme.TextShadowColor.A);
                else
                    SET_TEXT_DROPSHADOW(false, 0, 0, 0, 0);

                SET_TEXT_SCALE(0.175f, 0.290f);
                DISPLAY_TEXT_WITH_LITERAL_STRING(posX + rightPadding, currentItemY + 0.005f, "STRING", _items[i].Label);

                string valueStr = _items[i].ValueText?.Invoke();
                if (!string.IsNullOrEmpty(valueStr))
                {
                    SET_TEXT_BACKGROUND(false);
                    SET_TEXT_PROPORTIONAL(true);
                    SET_TEXT_FONT(0);
                    SET_TEXT_SCALE(0.165f, 0.275f);
                    SET_TEXT_COLOUR(textColor.R, textColor.G, textColor.B, textColor.A);

                    if (theme.EnableTextShadows && !isDisabled)
                        SET_TEXT_DROPSHADOW(true, theme.TextShadowColor.R, theme.TextShadowColor.G, theme.TextShadowColor.B, theme.TextShadowColor.A);
                    else
                        SET_TEXT_DROPSHADOW(false, 0, 0, 0, 0);

                    SET_TEXT_WRAP(posX + (menuWidth * 0.4f), rightBoundary);
                    SET_TEXT_RIGHT_JUSTIFY(true);
                    DISPLAY_TEXT_WITH_LITERAL_STRING(rightBoundary, currentItemY + 0.005f, "STRING", valueStr);
                }
            }

            float footerY = itemOffsetY + ((endIndex - startIndex) * itemHeight);
            float footerHeight = 0.008f;

            DRAW_RECT(
                centerX,
                footerY + (footerHeight * 0.5f),
                menuWidth,
                footerHeight,
                theme.FooterBackground.R,
                theme.FooterBackground.G,
                theme.FooterBackground.B,
                theme.FooterBackground.A);

            if (_items.Count > maxVisibleItems)
            {
                SET_TEXT_BACKGROUND(false);
                SET_TEXT_PROPORTIONAL(true);
                SET_TEXT_FONT(0);
                SET_TEXT_COLOUR(255, 255, 255, 255);
                SET_TEXT_SCALE(0.160f, 0.240f);
                SET_TEXT_DROPSHADOW(false, 0, 0, 0, 0);
                SET_TEXT_EDGE(false, 0, 0, 0, 0);
                SET_TEXT_CENTRE(true);
            }

            var activeDesc = _items[_selectedIndex].Description?.Invoke();
            if (!string.IsNullOrEmpty(activeDesc))
            {
                float descY = footerY + footerHeight + 0.004f;

                int approxCharsPerLine = 38;
                int lineCount = Math.Max(1, (int)Math.Ceiling((double)activeDesc.Length / approxCharsPerLine));
                float descHeight = 0.020f + (lineCount * 0.020f);

                DRAW_RECT(
                    centerX,
                    descY + (descHeight * 0.5f),
                    menuWidth,
                    descHeight,
                    theme.DescriptionBackground.R,
                    theme.DescriptionBackground.G,
                    theme.DescriptionBackground.B,
                    theme.DescriptionBackground.A);

                if (theme.DescriptionAccentLine != null)
                {
                    DRAW_RECT(
                        centerX,
                        descY,
                        menuWidth,
                        0.002f,
                        theme.DescriptionAccentLine.R,
                        theme.DescriptionAccentLine.G,
                        theme.DescriptionAccentLine.B,
                        theme.DescriptionAccentLine.A);
                }

                SET_TEXT_BACKGROUND(false);
                SET_TEXT_PROPORTIONAL(true);
                SET_TEXT_FONT(0);
                SET_TEXT_COLOUR(255, 255, 255, 255);
                SET_TEXT_SCALE(0.170f, 0.260f);

                SET_TEXT_WRAP(posX + rightPadding, rightBoundary);

                if (theme.EnableTextShadows)
                    SET_TEXT_DROPSHADOW(true, theme.TextShadowColor.R, theme.TextShadowColor.G, theme.TextShadowColor.B, theme.TextShadowColor.A);

                SET_TEXT_EDGE(false, 0, 0, 0, 0);
                SET_TEXT_CENTRE(false);
                DISPLAY_TEXT_WITH_LITERAL_STRING(posX + rightPadding, descY + 0.006f, "STRING", activeDesc);
            }
        }

        public static NativeUIMenu CurrentMenu
        {
            get => _menuStack.Count > 0 ? _menuStack.Peek() : null;
        }

        public static bool IsAnyMenuOpen => _menuStack.Count > 0;
    }
}
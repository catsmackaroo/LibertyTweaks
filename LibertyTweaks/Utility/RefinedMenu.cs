using System;
using System.Collections.Generic;
using CCL.GTAIV;
using static IVSDKDotNet.Native.Natives;
using IVSDKDotNet;

namespace LibertyTweaks
{
    internal class RefinedMenu
    {
        public class MenuItem
        {
            public virtual string Label { get; }
            public Action OnSelect { get; }
            public Func<string> Description { get; }
            public Action OnLeft { get; }
            public Action OnRight { get; }

            public MenuItem(
                string label,
                Action onSelect,
                Func<string> description = null,
                Action onLeft = null,
                Action onRight = null)
            {
                Label = label;
                OnSelect = onSelect;
                Description = description;
                OnLeft = onLeft;
                OnRight = onRight;
            }
        }

        public List<MenuItem> _items = new List<MenuItem>();
        public int _selectedIndex;
        private string _title;

        public string Title
        {
            get => _title;
            set => _title = value;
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
        private TimeSpan _navDelay = TimeSpan.FromMilliseconds(200);

        private static readonly Stack<RefinedMenu> _menuStack = new Stack<RefinedMenu>();

        public Action OnHide { get; set; }

        public RefinedMenu(string title)
        {
            _title = title;
        }

        public void AddItem(
            Func<string> label,
            Action onSelect,
            Func<string> description = null,
            Action onLeft = null,
            Action onRight = null)
        {
            _items.Add(new MenuItemWithDynamicLabel(label, onSelect, description, onLeft, onRight));
        }

        private class MenuItemWithDynamicLabel : MenuItem
        {
            private readonly Func<string> _labelFunc;

            public MenuItemWithDynamicLabel(
                Func<string> labelFunc,
                Action onSelect,
                Func<string> description = null,
                Action onLeft = null,
                Action onRight = null)
                : base(null, onSelect, description, onLeft, onRight)
            {
                _labelFunc = labelFunc;
            }

            public override string Label => _labelFunc();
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
        }

        public void Hide()
        {
            if (!_active) return;

            _active = false;

            OnHide?.Invoke();

            IVPhoneInfo.ThePhoneInfo.DisablePhone = 0;
            CLEAR_HELP();
            CLEAR_PRINTS();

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

        public void Tick()
        {
            if (!_active || _items.Count == 0)
                return;

            if (_selectedIndex >= _items.Count)
                _selectedIndex = 0;

            IVPhoneInfo.ThePhoneInfo.DisablePhone = 1;
            TURN_OFF_RADIOHUD_IN_LOBBY();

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
                else if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint))
                {
                    _items[_selectedIndex].OnSelect?.Invoke();
                    PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_ON");
                    _lastNavTime = DateTime.UtcNow;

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
                    var onLeft = _items[_selectedIndex].OnLeft;
                    if (onLeft != null)
                    {
                        onLeft.Invoke();
                        PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_MT");
                        _lastNavTime = DateTime.UtcNow;
                    }
                }
                else if (NativeControls.IsGameKeyPressed(0, GameKey.NavRight))
                {
                    var onRight = _items[_selectedIndex].OnRight;
                    if (onRight != null)
                    {
                        onRight.Invoke();
                        PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_MT");
                        _lastNavTime = DateTime.UtcNow;
                    }
                }
            }

            DrawRefinedHUD();
        }

        private void DrawRefinedHUD()
        {
            float posX = 0.05f;
            float posY = 0.05f;

            string CleanText(string text)
            {
                if (string.IsNullOrEmpty(text)) return string.Empty;
                return System.Text.RegularExpressions.Regex.Replace(text, @"~.*?~", string.Empty);
            }

            int maxChars = _title != null ? CleanText(_title).Length : 0;

            foreach (var item in _items)
            {
                string cleanLabel = CleanText(item.Label);
                if (cleanLabel.Length > maxChars)
                    maxChars = cleanLabel.Length;

                string cleanDesc = CleanText(item.Description?.Invoke());
                if (cleanDesc.Length > maxChars)
                    maxChars = cleanDesc.Length;
            }

            float lineWidth = Math.Max(0.06f, Math.Min(0.25f, (maxChars * 0.0038f) + 0.02f));

            SET_TEXT_BACKGROUND(false);
            SET_TEXT_PROPORTIONAL(true);
            SET_TEXT_FONT(0); 
            GET_HUD_COLOUR(1, out int r, out int g, out int b, out int a); 
            SET_TEXT_COLOUR((uint)r, (uint)g, (uint)b, (uint)a);
            SET_TEXT_SCALE(0.284f, 0.455f);
            SET_TEXT_DROPSHADOW(true, 0, 0, 0, 200);

            DISPLAY_TEXT_WITH_LITERAL_STRING(posX + 0.010f, posY - 0.004f, "STRING", _title);

            DRAW_RECT(
                posX + (lineWidth * 0.5f),
                (posY - 0.004f) + 0.037f,
                ((lineWidth - 0.010f) - 0.010f) + (2.000f * 0.0015f),
                0.002f + (2.000f * 0.0015f),
                0, 0, 0, 128);

            DRAW_RECT(
                posX + (lineWidth * 0.5f),
                (posY - 0.004f) + 0.037f,
                (lineWidth - 0.010f) - 0.010f,
                0.002f,
                r, g, b, a);

            const int maxVisibleItems = 8;
            int startIndex = Math.Max(0, _selectedIndex - (maxVisibleItems / 2));
            int endIndex = Math.Min(startIndex + maxVisibleItems, _items.Count);

            if (endIndex - startIndex < maxVisibleItems)
                startIndex = Math.Max(0, endIndex - maxVisibleItems);

            float itemOffsetY = posY + 0.045f;
            float lineSpacing = 0.027f;

            for (int i = startIndex; i < endIndex; i++)
            {
                float currentY = itemOffsetY + ((i - startIndex) * lineSpacing);

                SET_TEXT_BACKGROUND(false);
                SET_TEXT_PROPORTIONAL(true);
                SET_TEXT_FONT(0);

                if (i == _selectedIndex)
                {
                    SET_TEXT_COLOUR(255, 255, 255, 255);
                    SET_TEXT_SCALE(0.210f, 0.335f);
                    SET_TEXT_DROPSHADOW(true, 0, 0, 0, 255);

                    DISPLAY_TEXT_WITH_LITERAL_STRING(posX + 0.010f, currentY, "STRING", _items[i].Label);
                }
                else
                {
                    SET_TEXT_COLOUR(160, 160, 160, 255);
                    SET_TEXT_SCALE(0.207f, 0.329f);
                    SET_TEXT_DROPSHADOW(false, 0, 0, 0, 0);

                    DISPLAY_TEXT_WITH_LITERAL_STRING(posX + 0.010f, currentY, "STRING", _items[i].Label);
                }
            }

            var desc = _items[_selectedIndex].Description?.Invoke();
            if (!string.IsNullOrEmpty(desc))
            {
                float descY = itemOffsetY + ((endIndex - startIndex + 1) * lineSpacing);

                SET_TEXT_BACKGROUND(false);
                SET_TEXT_PROPORTIONAL(true);
                SET_TEXT_FONT(0);
                SET_TEXT_COLOUR(200, 200, 200, 255);
                SET_TEXT_SCALE(0.180f, 0.280f);
                SET_TEXT_DROPSHADOW(true, 0, 0, 0, 255);

                DISPLAY_TEXT_WITH_LITERAL_STRING(posX + 0.010f, descY, "STRING", desc);
            }
        }
        public static RefinedMenu CurrentMenu
        {
            get => _menuStack.Count > 0 ? _menuStack.Peek() : null;
        }
    }
}
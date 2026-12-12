using System;
using System.Collections.Generic;
using CCL.GTAIV;
using static IVSDKDotNet.Native.Natives;
using IVSDKDotNet;

namespace LibertyTweaks
{
    internal class SimpleMenu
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
        private const int MaxMenuTextLength = 299;

        public string Title
        {
            get => _title;
            set => _title = value;
        }

        // Allows other scripts, such as PNSOverhaul, to know exactly
        // which item the player is currently highlighting.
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

        private static readonly Stack<SimpleMenu> _menuStack =
            new Stack<SimpleMenu>();

        public Action OnHide { get; set; }

        public SimpleMenu(string title)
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
            _items.Add(
                new MenuItemWithDynamicLabel(
                    label,
                    onSelect,
                    description,
                    onLeft,
                    onRight));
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
            if (_active)
                return;

            if (_menuStack.Count > 0 && _menuStack.Peek() != this)
                _menuStack.Peek()._active = false;

            _menuStack.Push(this);
            _active = true;
            _selectedIndex = 0;
            _lastNavTime = DateTime.UtcNow;
        }

        public void Hide()
        {
            if (!_active)
                return;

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
                    _selectedIndex =
                        (_selectedIndex - 1 + _items.Count) % _items.Count;

                    PLAY_SOUND_FRONTEND(
                        -1,
                        "FRONTEND_MENU_TOGGLE_MT");

                    _lastNavTime = DateTime.UtcNow;
                }
                else if (NativeControls.IsGameKeyPressed(0, GameKey.NavDown) ||
                         (!IS_USING_CONTROLLER() && IS_CONTROL_PRESSED(0, 94)))
                {
                    _selectedIndex =
                        (_selectedIndex + 1) % _items.Count;

                    PLAY_SOUND_FRONTEND(
                        -1,
                        "FRONTEND_MENU_TOGGLE_MT");

                    _lastNavTime = DateTime.UtcNow;
                }
                else if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint))
                {
                    _items[_selectedIndex].OnSelect?.Invoke();

                    PLAY_SOUND_FRONTEND(
                        -1,
                        "FRONTEND_MENU_TOGGLE_ON");

                    _lastNavTime = DateTime.UtcNow;

                    if (!_active)
                        return;
                }
                else if (NativeControls.IsGameKeyPressed(0, GameKey.NavBack))
                {
                    PLAY_SOUND_FRONTEND(
                        -1,
                        "FRONTEND_MENU_BACK");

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

                        PLAY_SOUND_FRONTEND(
                            -1,
                            "FRONTEND_MENU_TOGGLE_MT");

                        _lastNavTime = DateTime.UtcNow;
                    }
                }
                else if (NativeControls.IsGameKeyPressed(0, GameKey.NavRight))
                {
                    var onRight = _items[_selectedIndex].OnRight;

                    if (onRight != null)
                    {
                        onRight.Invoke();

                        PLAY_SOUND_FRONTEND(
                            -1,
                            "FRONTEND_MENU_TOGGLE_MT");

                        _lastNavTime = DateTime.UtcNow;
                    }
                }
            }

            const int maxVisibleItems = 8;

            int startIndex = Math.Max(
                0,
                _selectedIndex - (maxVisibleItems / 2));

            int endIndex = Math.Min(
                startIndex + maxVisibleItems,
                _items.Count);

            if (endIndex - startIndex < maxVisibleItems)
            {
                startIndex = Math.Max(
                    0,
                    endIndex - maxVisibleItems);
            }

            string menuText =
                $"~h~~w~{_title}~s~~m~~n~";
            //({ _selectedIndex + 1}/{ _items.Count})
            if (startIndex > 0)
                menuText += "~m~...~s~~n~";

            for (int i = startIndex; i < endIndex; i++)
            {
                if (i == _selectedIndex)
                {
                    menuText +=
                        $" ~h~~y~{_items[i].Label}~s~~n~";
                }
                else
                {
                    menuText +=
                        $"~m~{_items[i].Label}~s~~n~";
                }
            }

            if (endIndex < _items.Count)
                menuText += "~m~...~s~~n~";

            var desc =
                _items[_selectedIndex].Description?.Invoke();

            if (!string.IsNullOrEmpty(desc))
                menuText += $"~n~~w~{desc}";

            if (menuText.Length > MaxMenuTextLength)
                menuText = menuText.Substring(0, MaxMenuTextLength);

            IVText.TheIVText.ReplaceTextOfTextLabel(
                "PLACEHOLDER_1",
                menuText);

            PRINT_HELP_WITH_STRING_NO_SOUND(
                "PLACEHOLDER_1",
                "PLACEHOLDER_1");
        }

        public static SimpleMenu CurrentMenu
        {
            get
            {
                return _menuStack.Count > 0
                    ? _menuStack.Peek()
                    : null;
            }
        }
    }
}
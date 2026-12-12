using System;
using System.Collections.Generic;
using CCL.GTAIV;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;

// incomplete. made to be something similar to zolikas side activities survival menu
namespace LibertyTweaks
{
    internal class AdvancedMenu
    {
        public class MenuItem
        {
            public Func<string> Label;
            public Func<string> RightText;
            public Func<string> Description;
            public Func<bool> Enabled;
            public Action OnSelect;
            public Action OnLeft;
            public Action OnRight;

            public MenuItem(
                Func<string> label,
                Action onSelect,
                Func<string> rightText = null,
                Func<bool> enabled = null,
                Func<string> description = null,
                Action onLeft = null,
                Action onRight = null)
            {
                Label = label;
                RightText = rightText;
                Description = description;
                Enabled = enabled ?? (() => true);
                OnSelect = onSelect;
                OnLeft = onLeft;
                OnRight = onRight;
            }
        }

        private readonly List<MenuItem> _items = new List<MenuItem>();

        private readonly string _title;

        private int _selectedIndex;
        private bool _active;

        private DateTime _lastNavTime = DateTime.MinValue;
        private readonly TimeSpan _navDelay =
            TimeSpan.FromMilliseconds(180);

        private static readonly Stack<AdvancedMenu> _menuStack =
            new Stack<AdvancedMenu>();

        public AdvancedMenu(string title)
        {
            _title = title;
        }

        public bool IsActive => _active;

        public static AdvancedMenu CurrentMenu =>
            _menuStack.Count > 0 ? _menuStack.Peek() : null;

        public void AddItem(MenuItem item)
        {
            _items.Add(item);
        }

        public void ClearItems()
        {
            _items.Clear();
            _selectedIndex = 0;
        }

        public void Show()
        {
            if (_active)
                return;

            if (_menuStack.Count > 0)
                _menuStack.Peek()._active = false;

            _menuStack.Push(this);

            _active = true;
            _selectedIndex = 0;
        }

        public void Hide()
        {
            if (!_active)
                return;

            _active = false;

            if (_menuStack.Count > 0 &&
                _menuStack.Peek() == this)
            {
                _menuStack.Pop();
            }

            if (_menuStack.Count > 0)
            {
                _menuStack.Peek()._active = true;
            }
        }

        public void Tick()
        {
            if (!_active || _items.Count == 0)
                return;

            HandleNavigation();
            Draw();
        }

        private void HandleNavigation()
        {
            if (DateTime.UtcNow - _lastNavTime < _navDelay)
                return;

            if (NativeControls.IsGameKeyPressed(0, GameKey.NavUp))
            {
                _selectedIndex--;

                if (_selectedIndex < 0)
                    _selectedIndex = _items.Count - 1;

                _lastNavTime = DateTime.UtcNow;
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavDown))
            {
                _selectedIndex++;

                if (_selectedIndex >= _items.Count)
                    _selectedIndex = 0;

                _lastNavTime = DateTime.UtcNow;
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavLeft))
            {
                _items[_selectedIndex].OnLeft?.Invoke();
                _lastNavTime = DateTime.UtcNow;
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavRight))
            {
                _items[_selectedIndex].OnRight?.Invoke();
                _lastNavTime = DateTime.UtcNow;
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint))
            {
                if (_items[_selectedIndex].Enabled())
                {
                    _items[_selectedIndex].OnSelect?.Invoke();
                }

                _lastNavTime = DateTime.UtcNow;
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavBack))
            {
                Hide();
                _lastNavTime = DateTime.UtcNow;
            }
        }

        private void Draw()
        {
            float bgWidth = 0.40f;
            float bgHeight = 0.40f;

            float centerX = 0.50f;
            float centerY = 0.50f;

            float bgX = centerX - (bgWidth / 2f);
            float bgY = centerY - (bgHeight / 2f);

            DRAW_CURVED_WINDOW(
                bgX,
                bgY,
                bgWidth,
                bgHeight,
                255);

            DrawTextCentered(
                _title,
                centerX,
                bgY + 0.015f,
                255,
                255,
                255,
                255,
                50);

            float leftColumn = bgX + 0.02f;
            float rightColumn = bgX + bgWidth - 0.02f;

            float startY = bgY + 0.06f;
            float spacing = 0.045f;

            const int maxVisibleItems = 7;

            int startIndex =
                Math.Max(0, _selectedIndex - maxVisibleItems / 2);

            int endIndex =
                Math.Min(startIndex + maxVisibleItems, _items.Count);

            if (endIndex - startIndex < maxVisibleItems)
            {
                startIndex =
                    Math.Max(0, endIndex - maxVisibleItems);
            }

            for (int i = startIndex; i < endIndex; i++)
            {
                bool selected = i == _selectedIndex;
                bool enabled = _items[i].Enabled();

                int r;
                int g;
                int b;

                if (!enabled)
                {
                    r = g = b = 120;
                }
                else if (selected)
                {
                    r = 255;
                    g = 220;
                    b = 0;
                }
                else
                {
                    r = g = b = 255;
                }

                float y =
                    startY +
                    ((i - startIndex) * spacing);

                DrawTextLeft(
                    _items[i].Label(),
                    leftColumn,
                    y,
                    r,
                    g,
                    b,
                    255,
                    35);

                if (_items[i].RightText != null)
                {
                    DrawTextRight(
                        _items[i].RightText(),
                        rightColumn,
                        y,
                        r,
                        g,
                        b,
                        255,
                        35);
                }
            }

            string desc =
                _items[_selectedIndex]
                .Description?.Invoke();

            if (!string.IsNullOrEmpty(desc))
            {
                DrawTextCentered(
                    desc,
                    centerX,
                    bgY + bgHeight - 0.035f,
                    255,
                    255,
                    255,
                    255,
                    30);
            }
        }

        private void DrawTextLeft(
            string text,
            float x,
            float y,
            int r,
            int g,
            int b,
            int a,
            int size)
        {
            DISPLAY_TEXT_WITH_LITERAL_STRING(
                x,
                y,
                "STRING",
                text);
        }

        private void DrawTextRight(
            string text,
            float x,
            float y,
            int r,
            int g,
            int b,
            int a,
            int size)
        {
            DISPLAY_TEXT_WITH_LITERAL_STRING(
                x,
                y,
                "STRING",
                text);
        }

        private void DrawTextCentered(
            string text,
            float x,
            float y,
            int r,
            int g,
            int b,
            int a,
            int size)
        {
            DISPLAY_TEXT_WITH_LITERAL_STRING(
                x,
                y,
                "STRING",
                text);
        }
    }
}
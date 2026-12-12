using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class HUDMenu
    {
        private static bool enable;
        private static bool enableChangeVisuals;

        private const uint radarOn = 1;
        private const uint radarOff = 0;
        private const uint radarBlipsOnly = 2;
        private static uint originalRadarMode = radarOn;

        private static bool menuOpen = false;
        private static float menuTimer = 0f;
        private static int lastTick = 0;
        private static int lastDynamicToggleTick = 0;
        private static int lastInputChangeTick = 0;
        public static string section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            HUDMenu.section = section;
            enable = settings.GetBoolean(section, "HUD Menu", false);
            enableChangeVisuals = settings.GetBoolean(section, "HUD Menu - Change Visuals", false);

            if (enable)
            {
                Main.Log("script initialized...");
            }
            menuOpen = false;
            menuTimer = 0f;
            lastTick = Environment.TickCount;
        }
        public static void Tick()
        {
            if (!enable) return;
            
            if (IS_PED_RAGDOLL(Main.PlayerHandle) || ImprovedWardrobe.wardrobeActive)
            {
                if (menuOpen)
                    Reset();

                return;
            }

            if (NativeControls.IsGameKeyPressed(0, GameKey.Action))
            {
                if (IS_CHAR_IN_ANY_CAR(Main.PlayerHandle) && IS_USING_CONTROLLER() && WeaponHelpers.GetCurrentWeaponType() != (int)eWeaponType.WEAPON_UNARMED || IS_CHAR_IN_ANY_HELI(Main.PlayerHandle))
                {
                    return;
                }

                Process();
            }
            else 
                Reset();

            if (menuOpen)
            {
                HandleMenu();
            }
        }
        private static void HandleMenu()
        {
            if (enableChangeVisuals)
                SET_TIMECYCLE_MODIFIER("death");

            SET_TIME_SCALE(0.1f);
            BLOCK_PED_WEAPON_SWITCHING(Main.PlayerHandle, true);
            IVPhoneInfo.ThePhoneInfo.DisablePhone = 1;

            var method = !IS_USING_CONTROLLER() ? "~PAD_DPAD_" : "~INPUT_KB_";

            // Determine which feature is currently enabled
            bool isDynamic = DynamicHUD.enable && DynamicHUD.dynamicMode;
            bool isHudOn = IVMenuManager.HudOn && IVMenuManager.RadarMode == radarOn && !isDynamic;
            bool isHudOff = !IVMenuManager.HudOn && IVMenuManager.RadarMode == radarOff && !isDynamic;
            bool isBlipsOnly = IVMenuManager.HudOn && IVMenuManager.RadarMode == radarBlipsOnly && !isDynamic;
            bool isHudOnly = IVMenuManager.HudOn && IVMenuManager.RadarMode == radarOff && !isDynamic;

            // Helper for formatting
            string FormatOption(bool active, string text) => active ? $"~b~{text}~b~" : $"~w~{text}";

            string upOption = FormatOption(isHudOn, $"{method}UP~ On");
            string downOption = FormatOption(isHudOff, $"{method}DOWN~ Off");
            string leftOption = FormatOption(isBlipsOnly, $"{method}LEFT~ Blips Only");
            string rightOption = FormatOption(isHudOnly, $"{method}RIGHT~ HUD Only");

            string dynamicModeStatus = DynamicHUD.dynamicMode ? "On" : "Off";
            string dynamicOption = FormatOption(isDynamic, "Dynamic");

            var message = $"{upOption}~n~" +
                          $"{downOption}~n~" +
                          $"{leftOption}~n~" +
                          $"{rightOption}";

            if (DynamicHUD.enable)
                message += $"~n~~INPUT_SPRINT~ {dynamicOption}";

            IVText.TheIVText.ReplaceTextOfTextLabel("PLACEHOLDER_1", message);
            PRINT_HELP_WITH_STRING_NO_SOUND("PLACEHOLDER_1", "PLACEHOLDER_1");

            HandleInputs();
        }

        private static void HandleInputs()
        {
            int currentTick = Environment.TickCount;
            int inputDelayMs = 100; 

            if (currentTick - lastInputChangeTick < inputDelayMs)
                return;

            if (NativeControls.IsGameKeyPressed(0, GameKey.NavDown))
            {
                DisableHud();
                DynamicHUD.dynamicMode = false;
                SET_PLAYER_CONTROL(Main.PlayerIndex, false);
                SET_PLAYER_CONTROL(Main.PlayerIndex, true);
                lastInputChangeTick = currentTick;
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavLeft))
            {
                EnableHud();
                IVMenuManager.RadarMode = radarBlipsOnly;
                DynamicHUD.dynamicMode = false;
                SET_PLAYER_CONTROL(Main.PlayerIndex, false);
                SET_PLAYER_CONTROL(Main.PlayerIndex, true);
                lastInputChangeTick = currentTick;
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavUp))
            {
                EnableHud();
                DynamicHUD.dynamicMode = false;
                SET_PLAYER_CONTROL(Main.PlayerIndex, false);
                SET_PLAYER_CONTROL(Main.PlayerIndex, true);
                lastInputChangeTick = currentTick;
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavRight))
            {
                EnableHud();
                IVMenuManager.RadarMode = radarOff;
                DynamicHUD.dynamicMode = false;
                lastInputChangeTick = currentTick;
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint))
            {
                if (DynamicHUD.enable)
                {
                    if (currentTick - lastDynamicToggleTick >= 500)
                    {
                        DynamicHUD.dynamicMode = !DynamicHUD.dynamicMode;
                        lastDynamicToggleTick = currentTick;
                        lastInputChangeTick = currentTick;
                    }
                }
            }
        }


        public static void Process()
        {
            if (!menuOpen)
            {
                int currentTick = Environment.TickCount;
                float delta = (currentTick - lastTick) / 1000f;
                lastTick = currentTick;

                menuTimer += delta;
                if (menuTimer >= 0.5f)
                    menuOpen = true;
            }
        }
        public static void Reset()
        {
            menuTimer = 0f;
            lastTick = Environment.TickCount;

            if (menuOpen)
            {
                if (enableChangeVisuals)
                    CLEAR_TIMECYCLE_MODIFIER();

                CLEAR_HELP();
                SET_TIME_SCALE(1f);
                BLOCK_PED_WEAPON_SWITCHING(Main.PlayerHandle, false);
            }

            menuOpen = false;
        }

        private static void DisableHud()
        {
            IVMenuManager.RadarMode = radarOff;
            IVMenuManager.HudOn = false;
            IVGame.ShowSubtitleMessage("", 0);
        }

        private static void EnableHud()
        {
            IVMenuManager.RadarMode = originalRadarMode;
            IVMenuManager.HudOn = true;
        }
    }
}

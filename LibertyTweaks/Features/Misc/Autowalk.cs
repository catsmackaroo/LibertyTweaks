using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

// Script simply gives the player the ability to automatically walk straight forward without holding movement key. 
// Will eventually add ability to turn as well as toggle run instead.
// Should def add a cruise control feature as well
namespace LibertyTweaks
{
    internal class Autowalk
    {
        private static bool enable;
        private static int key = (int)eKey.KEY_J;
        private static bool _autoWalkEnabled = false;

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            Autowalk.Section = section;
            var name = "Auto-Walk";
            enable = settings.GetBoolean(section, $"{name}", false);
            key = settings.GetInteger(section, $"{name} - Toggle Key", (int)eKey.KEY_J);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (PlayerHelper.IsKeyboardKeyPressedWithDelay(key, 300))
            {
                _autoWalkEnabled = !_autoWalkEnabled;
                
                var status = _autoWalkEnabled ? "Enabled" : "Disabled";
                IVGame.ShowSubtitleMessage("Auto-Walk: " + status);
            }

            if (_autoWalkEnabled)
            {
                var coordToGo = Main.PlayerPed.Matrix.Pos + Main.PlayerPed.Matrix.GetForward() * 0.6f;

                if (NativeControls.IsGameKeyPressed(0, GameKey.MoveLeft))
                    coordToGo = Main.PlayerPed.Matrix.Pos + Main.PlayerPed.Matrix.GetRight() * -0.7f;

                if (NativeControls.IsGameKeyPressed(0, GameKey.MoveRight))
                    coordToGo = Main.PlayerPed.Matrix.Pos + Main.PlayerPed.Matrix.GetRight() * 0.7f;

                _TASK_GO_STRAIGHT_TO_COORD(Main.PlayerHandle, coordToGo.X, coordToGo.Y, coordToGo.Z, 2u, 1);
            }
        }
    }
}
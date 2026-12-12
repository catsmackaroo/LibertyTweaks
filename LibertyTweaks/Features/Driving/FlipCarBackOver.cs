using CCL.GTAIV;
using IVSDKDotNet;
using System;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class FlipCarBackOver
    {
        private static bool enable;
        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            FlipCarBackOver.section = section;
            enable = settings.GetBoolean(section, "Flip Cars Back Over", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable) return;

            if (Main.PlayerPed == null
                || !IS_CHAR_IN_ANY_CAR(Main.PlayerHandle)
                || IS_PAUSE_MENU_ACTIVE())
                return;

            if (Main.PlayerVehicle.EngineRevs == 0) return;

            GET_CAR_ROLL(Main.PlayerVehicle.GetHandle(), out float roll);
            GET_CHAR_HEIGHT_ABOVE_GROUND(Main.PlayerHandle, out float height);
            if (height > 2) return;
            if (roll < 100 && roll > -100) return;


            if (NativeControls.IsGameKeyPressed(0, GameKey.MoveLeft))
            {
                APPLY_FORCE_TO_CAR(
                    Main.PlayerVehicle.GetHandle(), 1,
                    0.03f, 0, 0.03f,
                    1.5f, 0, -0.1f,
                    1, 1, 1, 1  
                );
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.MoveRight))
            {
                APPLY_FORCE_TO_CAR(
                   Main.PlayerVehicle.GetHandle(), 1,
                   -0.03f, 0f, 0.03f,
                   -1.5f, 0, -0.1f, 
                   1, 1, 1, 1
               );
            }
        }
    }
}

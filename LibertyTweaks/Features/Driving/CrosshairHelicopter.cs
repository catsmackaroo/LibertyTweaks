using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Drawing;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class CrosshairHelicopter
    {
        private static bool enable;

        private static int customColorR = 255;
        private static int customColorG = 255;
        private static int customColorB = 255;
        private static float customSizeW = 0.003f;
        private static float customSizeWShadow = 0.005f;
        private static float customSizeH = 0.005f;
        private static float customSizeHShadow = 0.008f;

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            CrosshairHelicopter.Section = section;
            var name = "Crosshair in Helicopters";
            enable = settings.GetBoolean(section, name, false);

            customColorR = settings.GetInteger(section, $"{name} - Custom Color Red", 255);
            customColorG = settings.GetInteger(section, $"{name} - Custom Color Green", 255);
            customColorB = settings.GetInteger(section, $"{name} - Custom Color Blue", 255);
            customSizeW = settings.GetFloat(section, $"{name} - Custom Size Width", 0.003f);
            customSizeWShadow = settings.GetFloat(section, $"{name} - Custom Size Width Shadow", 0.005f);
            customSizeH = settings.GetFloat(section, $"{name} - Custom Size Height", 0.005f);
            customSizeHShadow = settings.GetFloat(section, $"{name} - Custom Size Height Shadow", 0.008f);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable || IS_PAUSE_MENU_ACTIVE() || !IVMenuManager.HudOn)
                return;

            if (!InitialChecks())
                return;

            var vehHandle = Main.PlayerVehicle.GetHandle();

            GET_OFFSET_FROM_CAR_IN_WORLD_COORDS(
                vehHandle,
                0.0f, 5.0f, 0.0f,
                out float sX, out float sY, out float sZ
            );
            var startPos = new Vector3(sX, sY, sZ);

            GET_OFFSET_FROM_CAR_IN_WORLD_COORDS(
                vehHandle,
                0.0f, 100.0f, 0.0f,
                out float tX, out float tY, out float tZ
            );
            var targetPos = new Vector3(tX, tY, tZ);

            bool isBlocked = MiscHelpers.GetLineOfSightPositionFromVector3(
                startPos,
                targetPos,
                100.0f,
                Main.PlayerVehicle.GetUIntPtr(),
                out Vector3 hitPos,
                false
            );

            GET_GAME_VIEWPORT_ID(out int viewport);
            bool visible = GET_VIEWPORT_POSITION_OF_COORD(
                hitPos.X, hitPos.Y, hitPos.Z,
                viewport,
                out float pixelX, out float pixelY
            );

            GET_SCREEN_RESOLUTION(out int screenWidth, out int screenHeight);

            float drawX = pixelX / (float)screenWidth;
            float drawY = pixelY / (float)screenHeight;

            if (NativeWorld.IsPositionVisibleOnScreen(hitPos))
            {
                var texture = GET_TEXTURE_FROM_STREAMED_TXD("hud", "gallery_button_base");

                if (texture != 0)
                {
                    int alpha = 255;
                    int black = 0;

                    DRAW_SPRITE((uint)texture, drawX, drawY, customSizeWShadow, customSizeHShadow, 0.0f, black, black, black, alpha);
                    DRAW_SPRITE((uint)texture, drawX, drawY, customSizeW, customSizeH, 0.0f, customColorR, customColorG, customColorB, alpha);
                }
            }
        }

        private static bool InitialChecks()
        {
            if (!IS_CHAR_IN_ANY_HELI(Main.PlayerHandle) || Main.PlayerVehicle.GetHandle() == 0)
                return false;
            if (IS_CHAR_DEAD(Main.PlayerHandle))
                return false;
            if (!IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
                return false;
            if (!IS_PLAYER_PLAYING(Main.PlayerIndex))
                return false;

            return true;
        }
    }
}
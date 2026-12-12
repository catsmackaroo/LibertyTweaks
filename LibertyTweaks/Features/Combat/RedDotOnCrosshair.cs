using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using CCL.GTAIV;

namespace LibertyTweaks
{
    internal class RedDotOnCrosshair
    {
        private static bool enable;
        private static bool useHUDColours;
        private static int customColorR = 255;
        private static int customColorG = 0;
        private static int customColorB = 0;
        private static int customColorA = 255;
        private static float customSizeW = 0.003f;
        private static float customSizeH = 0.003f;
        public static string section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            RedDotOnCrosshair.section = section;
            enable = settings.GetBoolean(section, "Red Dot On Crosshair", false);
            useHUDColours = settings.GetBoolean(section, "Red Dot On Crosshair - Use HUD Colors", false);
            customColorR = settings.GetInteger(section, "Red Dot On Crosshair - Custom Color Red", 255);
            customColorG = settings.GetInteger(section, "Red Dot On Crosshair - Custom Color Green", 0);
            customColorB = settings.GetInteger(section, "Red Dot On Crosshair - Custom Color Blue", 0);
            customColorA = settings.GetInteger(section, "Red Dot On Crosshair - Custom Color Alpha", 255);
            customSizeW = settings.GetFloat(section, "Red Dot On Crosshair - Custom Size Width", 0.003f);
            customSizeH = settings.GetFloat(section, "Red Dot On Crosshair - Custom Size Height", 0.003f);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            bool isAimingWithSniper = WeaponHelpers.GetCurrentWeaponInfo().WeaponFlags.FirstPerson == true
                && (NativeControls.IsGameKeyPressed(0, GameKey.Aim) || PlayerHelper.IsAimKeyPressedOnController());

            if (!IVMenuManager.HudOn
                || !IS_PLAYER_CONTROL_ON(Main.PlayerIndex)
                || !IS_PLAYER_PLAYING(Main.PlayerIndex)
                || isAimingWithSniper)
                return;

            if (!IS_PLAYER_TARGETTING_ANYTHING(Main.PlayerIndex) && PlayerHelper.IsPlayerAimingAtAnyChar())
            {
                float posX = CircleCrosshair.enable ? CircleCrosshair.positionX : 0.50f;
                float posY = CircleCrosshair.enable ? CircleCrosshair.positionY : 0.50f;

                if (!CircleCrosshair.enable)
                {
                    if (IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                        posY = 0.46f;

                    if (IS_CHAR_ON_ANY_BIKE(Main.PlayerHandle))
                    {
                        posX = 0.53f;
                        if (Main.Episode == (int)Episode.TLaD)
                            posY = 0.515f;
                    }
                }

                if (useHUDColours)
                {
                    GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_RED, out int r, out int g, out int b, out int a);
                    DRAW_RECT(posX, posY, customSizeW, customSizeH, r, g, b, customColorA);
                }
                else if (CircleCrosshair.enable)
                {
                    var texture = GET_TEXTURE_FROM_STREAMED_TXD("hud", "gallery_button_base");
                    
                    if (FirstPerson.enable && FirstPerson.fpCam !=null && FirstPerson.fpCam.IsActive)
                    {
                        DRAW_SPRITE(
                        (uint)texture, posX, posY,
                        CircleCrosshair.customSizeWShadow, CircleCrosshair.customSizeHShadow, 0,
                        0, 0, 0, customColorA);

                        DRAW_SPRITE(
                            (uint)texture, posX, posY,
                            CircleCrosshair.customSizeW, CircleCrosshair.customSizeH, 0,
                            customColorR, customColorG, customColorB, customColorA);
                    }
                    else
                    {
                        DRAW_SPRITE(
                                (uint)texture, 0.50f, 0.50f,
                                CircleCrosshair.customSizeWShadow, CircleCrosshair.customSizeHShadow, 0,
                                0, 0, 0, customColorA);
                        DRAW_SPRITE(
                            (uint)texture, 0.50f, 0.50f,
                            CircleCrosshair.customSizeW, CircleCrosshair.customSizeH, 0,
                            customColorR, customColorB, customColorG, customColorA);
                    }
                }
                else
                {
                    DRAW_RECT(posX, posY, customSizeW, customSizeH, customColorR, customColorG, customColorB, customColorA);
                }
            }
        }
    }
}
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System;
using CCL.GTAIV;

namespace LibertyTweaks
{
    internal class ShowCrosshairNoAim
    {
        private static bool enable;
        private static bool disableOnSprint;
        private static int customColorR = 255;
        private static int customColorB = 255;
        private static int customColorG = 255;
        private static int customColorA = 255;
        private static int customColorATarget = 255;
        private static float customSizeW = 0.002f;
        private static float customSizeH = 0.002f;
        private static float fadeDuration = 0.2f; // seconds
        private static float fadeElapsed = 0f;
        private static bool fading = false;
        private static int fadeStartAlpha = 255;
        private static int fadeTargetAlpha = 255;
        private static bool rectangleActive = false;
        private static DateTime lastTickTime = DateTime.Now;

        public static string section { get; private set; }

        public static bool RectangleActive
        {
            get { return rectangleActive; }
            set
            {
                if (rectangleActive != value)
                {
                    rectangleActive = value;
                    StartFade(rectangleActive);
                }
            }
        }

        public static void Init(SettingsFile settings, string section)
        {
            ShowCrosshairNoAim.section = section;
            enable = settings.GetBoolean(section, "Always Show Dot With Gun", false);
            disableOnSprint = settings.GetBoolean(section, "Always Show Dot With Gun - Disable On Sprint", false);
            customColorR = settings.GetInteger(section, "Always Show Dot With Gun - Custom Color Red", 255);
            customColorG = settings.GetInteger(section, "Always Show Dot With Gun - Custom Color Green", 255);
            customColorB = settings.GetInteger(section, "Always Show Dot With Gun - Custom Color Blue", 255);
            customColorA = settings.GetInteger(section, "Always Show Dot With Gun - Custom Color Alpha", 255);
            customColorATarget = customColorA;
            customSizeW = settings.GetFloat(section, "Always Show Dot With Gun - Custom Size Width", 0.003f);
            customSizeH = settings.GetFloat(section, "Always Show Dot With Gun - Custom Size Height", 0.003f);

            if (enable)
                Main.Log("script initialized...");
        }

        private static void StartFade(bool fadeIn)
        {
            fadeElapsed = 0f;
            fading = true;
            lastTickTime = DateTime.Now;
            fadeStartAlpha = customColorA;
            fadeTargetAlpha = fadeIn ? customColorATarget : 0;
        }

        public static void Tick()
        {
            if (!enable || IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                return;

            if (FirstPerson.enable && FirstPerson.fpCam != null && FirstPerson.fpCam.IsActive)
                return;

            DateTime now = DateTime.Now;
            float deltaTime = (float)(now - lastTickTime).TotalSeconds;
            lastTickTime = now;

            bool isAimingWithSniper = WeaponHelpers.GetCurrentWeaponInfo().WeaponFlags.FirstPerson == true && (NativeControls.IsGameKeyPressed(0, GameKey.Aim) || PlayerHelper.IsAimKeyPressedOnController());
            bool isPlayerPlayingProper = IS_PLAYER_PLAYING(Main.PlayerIndex) 
                && IS_PLAYER_CONTROL_ON(Main.PlayerIndex)
                && !IS_PED_RAGDOLL(Main.PlayerHandle)
                && !IS_PLAYER_TARGETTING_ANYTHING(Main.PlayerIndex);

            if (WeaponHelpers.IsHoldingGun() 
                && isPlayerPlayingProper
                && !isAimingWithSniper
                && IVMenuManager.HudOn == true)
            {
                if (!RectangleActive)
                    RectangleActive = true;
            }
            else
            {
                if (RectangleActive)
                    RectangleActive = false;
            }

            // disable on sprint
            if (disableOnSprint && Main.PlayerPed.GetSpeed() > 5.2)
            {
                if (RectangleActive)
                    RectangleActive = false;
            }

            if (fading)
            {
                fadeElapsed += deltaTime;
                float t = Math.Min(fadeElapsed / fadeDuration, 1f);

                customColorA = (int)(fadeStartAlpha + (fadeTargetAlpha - fadeStartAlpha) * t);

                if (t >= 1f)
                {
                    customColorA = fadeTargetAlpha;
                    fading = false;
                }
            }

            if ((rectangleActive || fading) && customColorA > 0)
            {
                if (CircleCrosshair.enable)
                {
                    var texture = GET_TEXTURE_FROM_STREAMED_TXD("hud", "gallery_button_base");
                    var positionX = CircleCrosshair.enable ? CircleCrosshair.positionX : 0.50f;
                    var positionY = CircleCrosshair.enable ? CircleCrosshair.positionY : 0.50f;
                    DRAW_SPRITE((uint)texture, positionX, positionY, CircleCrosshair.customSizeWShadow, CircleCrosshair.customSizeHShadow, 0, 0, 0, 0, customColorA);
                    DRAW_SPRITE((uint)texture, positionX, positionY, CircleCrosshair.customSizeW, CircleCrosshair.customSizeH, 0, 255, 255, 255, customColorA);
                } 
                else
                {
                    DRAW_RECT(0.50f, 0.50f, customSizeW, customSizeH, customColorR, customColorG, customColorB, customColorA);
                }
            }
        }
    }
}

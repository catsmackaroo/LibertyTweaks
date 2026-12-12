using System;
using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class ActiveReload
    {
        public static bool enableActiveReload;

        private const float HudCenterX = 0.5f;
        private const float HudCenterY = 0.5f;
        private const float BarWidth = 0.05f;   
        private const float BarHeight = 0.0096f; 
        private const float Padding = 0.002f;   

        private const float GoodZoneStart = 0.40f;
        private const float GoodZoneEnd = 0.70f;
        private const float PerfectZoneStart = 0.50f;
        private const float PerfectZoneEnd = 0.60f;

        private static bool hasAttemptedActiveReload = false;
        private static bool wasReloadKeyReleased = false;
        private static bool isBaseSpeedSet = false;

        private static int reloadAttemptResult = 0;

        private static bool isSpeedBoostActive = false;
        private static DateTime speedBoostStartTime = DateTime.MinValue;
        private const float SpeedBoostDurationSeconds = 4.0f;
        private const float InitialSpeedBoost = 1.2f;
        private static float baseMoveSpeedMultiplier = 1.0f;

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            ActiveReload.Section = section;
            enableActiveReload = settings.GetBoolean(section, "Active Reload", false);

            if (enableActiveReload)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enableActiveReload)
                return;

            HandleMovementSpeedBoost();
            HandleActiveReloadLogicAndUI();
        }

        private static void TriggerSpeedBoost()
        {
            baseMoveSpeedMultiplier = 1.0f;
            speedBoostStartTime = DateTime.UtcNow;
            isSpeedBoostActive = true;
        }

        private static void HandleMovementSpeedBoost()
        {
            if (!isSpeedBoostActive)
                return;

            float elapsed = (float)(DateTime.UtcNow - speedBoostStartTime).TotalSeconds;

            if (elapsed < SpeedBoostDurationSeconds)
            {
                float factor = elapsed / SpeedBoostDurationSeconds;
                float currentMultiplier = InitialSpeedBoost - (factor * (InitialSpeedBoost - baseMoveSpeedMultiplier));

                SET_CHAR_MOVE_ANIM_SPEED_MULTIPLIER(Main.PlayerHandle, currentMultiplier);
            }
            else
            {
                SET_CHAR_MOVE_ANIM_SPEED_MULTIPLIER(Main.PlayerHandle, baseMoveSpeedMultiplier);
                isSpeedBoostActive = false;
            }
        }

        private static void HandleActiveReloadLogicAndUI()
        {
            if (!ShouldDrawHUD())
                return;

            string animGroup = WeaponHelpers.GetReloadingAnimGroup();

            if (string.IsNullOrEmpty(animGroup))
            {
                hasAttemptedActiveReload = false;
                wasReloadKeyReleased = false;
                isBaseSpeedSet = false;
                reloadAttemptResult = 0;
                return;
            }

            var animController = Main.PlayerPed.GetAnimationController();
            bool isPlayerDucking = IS_CHAR_DUCKING(Main.PlayerHandle);

            string animName = null;
            if (isPlayerDucking && animController.IsPlaying(animGroup, "reload_crouch"))
                animName = "reload_crouch";
            else if (animController.IsPlaying(animGroup, "reload"))
                animName = "reload";
            else if (animController.IsPlaying(animGroup, "p_load"))
                animName = "p_load";

            if (string.IsNullOrEmpty(animName))
            {
                hasAttemptedActiveReload = false;
                wasReloadKeyReleased = false;
                isBaseSpeedSet = false;
                reloadAttemptResult = 0;
                return;
            }

            if (!isBaseSpeedSet)
            {
                SET_CHAR_ANIM_SPEED(Main.PlayerHandle, animGroup, animName, 0.8f);
                isBaseSpeedSet = true;
            }

            bool isReloadPressed = NativeControls.IsGameKeyPressed(0, GameKey.Reload);

            if (!wasReloadKeyReleased && !isReloadPressed)
            {
                wasReloadKeyReleased = true;
            }

            float currentTimeNormalized = animController.GetCurrentAnimationTime(animGroup, animName);
            float progress = Math.Max(0f, Math.Min(currentTimeNormalized, 1f));

            if (wasReloadKeyReleased && !hasAttemptedActiveReload && isReloadPressed)
            {
                hasAttemptedActiveReload = true;

                if (progress >= PerfectZoneStart && progress <= PerfectZoneEnd)
                {
                    // PERFECT
                    reloadAttemptResult = 3;
                    SET_CHAR_ANIM_SPEED(Main.PlayerHandle, animGroup, animName, 3.0f);
                    TriggerSpeedBoost();
                }
                else if (progress >= GoodZoneStart && progress <= GoodZoneEnd)
                {
                    // GOOD
                    reloadAttemptResult = 2;
                    SET_CHAR_ANIM_SPEED(Main.PlayerHandle, animGroup, animName, 2.0f);
                }
                else
                {
                    // FAIL LOL!!
                    reloadAttemptResult = 1;
                }
            }

            GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_BLACK, out int bgR, out int bgG, out int bgB, out int bgA);
            GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_WHITE, out int fgR, out int fgG, out int fgB, out int fgA);
            GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_GREEN, out int goodR, out int goodG, out int goodB, out int goodA);
            GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_YELLOW, out int perfR, out int perfG, out int perfB, out int perfA);
            GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_RED, out int failR, out int failG, out int failB, out int failA);

            float barY = HudCenterY + 0.05f;
            float innerMaxWidth = BarWidth - (Padding * 2f);
            float innerMaxHeight = BarHeight - (Padding * 2f);
            float leftEdgeX = HudCenterX - (innerMaxWidth / 2f);

            DRAW_RECT(HudCenterX, barY, BarWidth, BarHeight, bgR, bgG, bgB, 180);

            float goodZoneWidth = innerMaxWidth * (GoodZoneEnd - GoodZoneStart);
            float goodZoneCenterX = leftEdgeX + (innerMaxWidth * GoodZoneStart) + (goodZoneWidth / 2f);
            DRAW_RECT(goodZoneCenterX, barY, goodZoneWidth, innerMaxHeight, goodR, goodG, goodB, 130);

            float perfZoneWidth = innerMaxWidth * (PerfectZoneEnd - PerfectZoneStart);
            float perfZoneCenterX = leftEdgeX + (innerMaxWidth * PerfectZoneStart) + (perfZoneWidth / 2f);
            DRAW_RECT(perfZoneCenterX, barY, perfZoneWidth, innerMaxHeight, perfR, perfG, perfB, 225);

            float progressWidth = innerMaxWidth * progress;
            if (progressWidth > 0.0001f)
            {
                float progressCenterX = leftEdgeX + (progressWidth / 2f);

                int fillR = fgR, fillG = fgG, fillB = fgB;
                if (hasAttemptedActiveReload)
                {
                    switch (reloadAttemptResult)
                    {
                        case 1: // fail
                            fillR = failR; fillG = failG; fillB = failB;
                            break;
                        case 2: // good
                            fillR = goodR; fillG = goodG; fillB = goodB;
                            break;
                        case 3: // perfect
                            fillR = perfR; fillG = perfG; fillB = perfB;
                            break;
                    }
                }

                DRAW_RECT(progressCenterX, barY, progressWidth, innerMaxHeight, fillR, fillG, fillB, 225);
            }
        }

        private static bool ShouldDrawHUD()
        {
            if (IS_SCREEN_FADING() || IS_SCREEN_FADING_OUT() || IS_SCREEN_FADING_IN())
                return false;
            if (IS_PAUSE_MENU_ACTIVE() || !IVMenuManager.HudOn)
                return false;
            if (IS_CHAR_DEAD(Main.PlayerHandle) || !IS_PLAYER_PLAYING(Main.PlayerIndex) || !IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
                return false;

            return true;
        }
    }
}
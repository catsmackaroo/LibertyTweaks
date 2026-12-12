using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Security.Policy;
using static IVSDKDotNet.Native.Natives;

// Credits: catsmackaroo

namespace LibertyTweaks
{
    internal class CameraRestored
    {
        public static bool enable;
        private static bool disabledAmmo = false;

        private static int camera = 45;

        private const uint radarOn = 1;
        private const uint radarOff = 0;
        private const uint radarBlipsOnly = 2;

        private static uint originalRadarMode = radarOn;

        private static bool screenshotPending = false;
        private static DateTime screenshotTriggerTime;

        public static string section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            CameraRestored.section = section;
            enable = settings.GetBoolean(section, "Camera Restored", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable || Main.PlayerPed == null || !IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
                return;

            var type = WeaponHelpers.GetCurrentWeaponType();

            if (type == camera)
            {
                if (!disabledAmmo)
                {
                    disabledAmmo = true;
                }

                if (!hasSetCamera)
                    SetCamera();

                if (NativeControls.IsGameKeyPressed(0, GameKey.Aim))
                    DisableHud();
                else
                    EnableHud();

                HandleScreenshot();
            }
            else
            {
                originalRadarMode = IVMenuManager.RadarMode;
            }
        }
        private static void HandleScreenshot()
        {
            if (NativeControls.IsGameKeyPressed(0, GameKey.Attack))
            {
                if (!screenshotPending)
                {
                    ScreenshotHelper.TakeScreenshot();
                    SET_TIMECYCLE_MODIFIER("busted");
                    screenshotPending = true;
                    screenshotTriggerTime = DateTime.Now.AddMilliseconds(250);
                    NativeGame.TimeScale = 0.01f;
                }
            }

            if (screenshotPending && DateTime.Now >= screenshotTriggerTime)
            {
                NativeGame.TimeScale = 1f;
                CLEAR_TIMECYCLE_MODIFIER();
                //PLAY_SOUND_FRONTEND(-1, "FRONTEND_GAME_DROP_WEAPON");
                Main.Log("Screenshot taken");
                screenshotPending = false;
            }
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
        private static bool hasSetCamera = false;
        private static void SetCamera()
        {
            var hash = GET_HASH_KEY("cj_camera");
            WeaponHelpers.GetCurrentWeaponInfo().ModelHash = (uint)hash;
            WeaponHelpers.GetCurrentWeaponInfo().WeaponSlot = 9;
            WeaponHelpers.GetCurrentWeaponInfo().WeaponFlags.Gun = true;
            WeaponHelpers.GetCurrentWeaponInfo().WeaponFlags.FirstPerson = true;
            WeaponHelpers.GetCurrentWeaponInfo().WeaponFlags.CanAim  = true;
            WeaponHelpers.GetCurrentWeaponInfo().AnimGroup = IVWeaponInfo.GetWeaponInfo((int)eWeaponType.WEAPON_PISTOL).AnimGroup;
            WeaponHelpers.GetCurrentWeaponInfo().MeleeAnim = IVWeaponInfo.GetWeaponInfo((int)eWeaponType.WEAPON_PISTOL).MeleeAnim;
            WeaponHelpers.GetCurrentWeaponInfo().Group = IVWeaponInfo.GetWeaponInfo((int)eWeaponType.WEAPON_PISTOL).Group;
            WeaponHelpers.GetCurrentWeaponInfo().FireType= 5;
            WeaponHelpers.GetCurrentWeaponInfo().ClipSize = 1;
            WeaponHelpers.GetCurrentWeaponInfo().WeaponFlags.AnimCrouchFire = true;
            WeaponHelpers.GetCurrentWeaponInfo().DamageType= IVWeaponInfo.GetWeaponInfo((int)eWeaponType.WEAPON_PISTOL).DamageType;
            SET_CHAR_AMMO(Main.PlayerHandle, camera, 1);
            SET_AMMO_IN_CLIP(Main.PlayerHandle, camera, 1);
            GIVE_WEAPON_TO_CHAR(Main.PlayerHandle, camera, 1, true);
            if (!hasSetCamera)
            {
                hasSetCamera = true;
            }
        }
    }
}

using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Linq;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Office2010.Word;
using System.Numerics;

namespace LibertyTweaks
{
    internal class StaminaLoss
    {
        private static bool enable;

        private static float shootLoss = 5f;
        private static float twoHandShootLoss = 5f;
        private static float aimLoss = 5f;
        private static float twoHandAimLoss = 5f;
        private static float duckLoss = 5f;
        private static float climbingLoss = 5f;
        private static float swimmingLoss = 5f;

        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            StaminaLoss.section = section;
            var name = "More Stamina Loss";
            enable = settings.GetBoolean(section, $"{name}", false);
            shootLoss = settings.GetFloat(section, $"{name} - Shooting Stamina Loss", 2f);
            twoHandShootLoss = settings.GetFloat(section, $"{name} - Two-Handed Shooting Stamina Loss", 3f);
            aimLoss = settings.GetFloat(section, $"{name} - Aiming Stamina Loss", 0.35f);
            twoHandAimLoss = settings.GetFloat(section, $"{name} - Two-Handed Aiming Stamina Loss", 0.45f);
            duckLoss = settings.GetFloat(section, $"{name} - Ducking Stamina Loss", 0.5f);
            climbingLoss = settings.GetFloat(section, $"{name} - Climbing Stamina Loss", 0.5f);
            swimmingLoss = settings.GetFloat(section, $"{name} - Swimming Stamina Loss", 0.5f);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (IS_CHAR_SHOOTING(Main.PlayerHandle) && !IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
            {
                if (WeaponHelpers.IsTwoHandedGun(WeaponHelpers.GetCurrentWeaponType()))
                {
                    DecreaseStamina(twoHandShootLoss);
                }
                else
                {
                    DecreaseStamina(shootLoss);
                }
            }

            if (WeaponHelpers.IsPlayerAiming())
            {
                if (WeaponHelpers.IsTwoHandedGun(WeaponHelpers.GetCurrentWeaponType()))
                {
                    DecreaseStamina(twoHandAimLoss);
                }
                else
                {
                    DecreaseStamina(aimLoss);
                }
            }

            if (IS_CHAR_DUCKING(Main.PlayerHandle) && !IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
            {
                DecreaseStamina(duckLoss);
            }

            if (IS_PLAYER_CLIMBING(Main.PlayerIndex))
            {
                DecreaseStamina(climbingLoss);
            }

            if (IS_CHAR_SWIMMING(Main.PlayerHandle))
            {
                DecreaseStamina(swimmingLoss);
            }
        }

        public static void DecreaseStamina(float amount)
        {
            if (Main.PlayerPed?.PlayerInfo == null)
                return;

            float staminaMin = -150f;
            Main.PlayerPed.PlayerInfo.Stamina = Math.Max(
                staminaMin,
                Main.PlayerPed.PlayerInfo.Stamina - amount
            );
        }
    }
}

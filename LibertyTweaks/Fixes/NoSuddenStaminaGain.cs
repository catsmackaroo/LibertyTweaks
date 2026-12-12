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
    internal class NoSuddenStaminaGain
    {
        private static bool enable;
        private static float lastStamina = -1f;
        private static float maxAllowedGainPerTick = 55f;

        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            NoSuddenStaminaGain.section = section;
            var name = "No Sudden Stamina Gain";
            enable = settings.GetBoolean(section, $"{name}", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            float currentStamina = Main.PlayerPed.PlayerInfo.Stamina;

            if (currentStamina > 800f)
                return;

            if (lastStamina >= 0f)
            {
                float gain = currentStamina - lastStamina;
                if (gain > maxAllowedGainPerTick)
                {
                    float regulatedStamina = lastStamina + maxAllowedGainPerTick;
                    Main.PlayerPed.PlayerInfo.Stamina = regulatedStamina;
                    Main.Log($"Sudden stamina gain detected! Regulated from {currentStamina} to {regulatedStamina}");
                }
            }

            lastStamina = Main.PlayerPed.PlayerInfo.Stamina;
        }
    }
}

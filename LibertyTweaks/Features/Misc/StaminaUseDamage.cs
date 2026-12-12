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
    internal class StaminaUseDamage
    {
        private static bool enable;
        private static float lastStamina = 0f;
        private static double damageChance = 0.01;
        private static float staminaThreshold = -140f;
        private static int damageMin = 1;
        private static int damageMax = 5;

        private static DateTime lastDamageTime = DateTime.MinValue;
        private static TimeSpan damageCooldown = TimeSpan.FromSeconds(2); 

        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            StaminaUseDamage.section = section;
            var name = "Damage From Stamina Use";
            enable = settings.GetBoolean(section, $"{name}", false);
            staminaThreshold = settings.GetFloat(section, $"{name} - Stamina Use Threshold", -125f);
            damageChance = settings.GetDouble(section, $"{name} - Damage Chance", 0.01);
            damageMin = settings.GetInteger(section, $"{name} - Damage Min", 1);
            damageMax = settings.GetInteger(section, $"{name} - Damage Max", 5);
            damageCooldown = TimeSpan.FromSeconds(settings.GetInteger(section, $"{name} - Cooldown", 1));

            if (enable) 
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            float stamina = Main.PlayerPed.PlayerInfo.Stamina;
            bool isUsingStamina = stamina < lastStamina;

            if (stamina < staminaThreshold && isUsingStamina)
            {
                if (DateTime.UtcNow - lastDamageTime > damageCooldown)
                {
                    if (Main.GenerateRandomNumber(0, 100) < (int)(damageChance * 100))
                    {
                        GET_CHAR_HEALTH(Main.PlayerHandle, out uint health);

                        if (health > 10)
                        {
                            int damage = Main.GenerateRandomNumber(damageMin, damageMax);
                            uint newHealth = health > damage ? health - (uint)damage : 1;

                            SET_CHAR_HEALTH(Main.PlayerHandle, newHealth);
                            Main.Log($"Stamina overuse! Player took {damage} damage (health now {newHealth})");
                            
                        }
                    }
                    lastDamageTime = DateTime.UtcNow;
                }
            }

            lastStamina = stamina;
        }
    }
}

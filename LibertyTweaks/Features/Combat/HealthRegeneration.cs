using CCL.GTAIV;
using IVSDKDotNet;
using System;
using static IVSDKDotNet.Native.Natives;

// Credits: catsmackaroo 

namespace LibertyTweaks
{
    internal class HealthRegeneration
    {
        private static bool _enable;
        private static bool enableOutOfCombatRegen;

        private static uint combatHealthRegenTo = 126;
        private static uint outOfCombatHealthRegenTo = 150;

        private static readonly DateTime lastRegenTime = DateTime.MinValue;
        private static uint lastKnownHealth = 0;
        private static readonly object lockObject = new object();
        private static int regenHealthMinTimer;
        private static int regenHealthMaxTimer;
        private static int regenHealthMinHeal;
        private static int regenHealthMaxHeal;

        private static bool isRegenerating = false;
        private static DateTime regenStartTime = DateTime.MinValue;
        private static DateTime nextHealTick = DateTime.MinValue;

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            HealthRegeneration.Section = section;
            _enable = settings.GetBoolean(section, "Health Regeneration", false);
            enableOutOfCombatRegen = settings.GetBoolean(section, "Health Regeneration - Out of Combat Regen", false);

            combatHealthRegenTo = (uint)settings.GetInteger(section, "Health Regeneration - In Combat Regen To HP", 126);
            outOfCombatHealthRegenTo = (uint)settings.GetInteger(section, "Health Regeneration - Out of Combat Regen To HP", 150);

            regenHealthMinTimer = settings.GetInteger(section, "Health Regeneration - Regen Timer Minimum", 30);
            regenHealthMaxTimer = settings.GetInteger(section, "Health Regeneration - Regen Timer Maximum", 60);
            regenHealthMinHeal = settings.GetInteger(section, "Health Regeneration - Minimum Heal Amount Per Tick", 5);
            regenHealthMaxHeal = settings.GetInteger(section, "Health Regeneration - Maximum Heal Amount Per Tick", 10);

            if (_enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!_enable)
                return;

            GET_CHAR_HEALTH(Main.PlayerHandle, out uint playerHealth);

            if (IS_CHAR_DEAD(Main.PlayerHandle) || IS_PAUSE_MENU_ACTIVE() || playerHealth >= 200)
            {
                ResetRegen();
                return;
            }

            if (playerHealth < 100)
            {
                ResetRegen();
                return;
            }

            bool isInCombat = PlayerHelper.IsPlayerInOrNearCombat();
            uint regenCap = isInCombat ? combatHealthRegenTo : outOfCombatHealthRegenTo;

            if (playerHealth >= regenCap)
            {
                ResetRegen();
                return;
            }

            lock (lockObject)
            {
                if (playerHealth < lastKnownHealth)
                {
                    isRegenerating = false;
                    regenStartTime = DateTime.UtcNow;
                    nextHealTick = DateTime.MinValue;
                }

                if (regenStartTime == DateTime.MinValue || PlayerHelper.HasPlayerBeenDamagedHealth())
                {
                    regenStartTime = DateTime.UtcNow;
                }

                if (!isRegenerating && DateTime.UtcNow > regenStartTime.AddSeconds(Main.GenerateRandomNumber(regenHealthMinTimer, regenHealthMaxTimer)))
                {
                    isRegenerating = true;
                    nextHealTick = DateTime.UtcNow;
                }

                if (isRegenerating && DateTime.UtcNow > nextHealTick)
                {
                    if (Vitality.Enable && Vitality.CurrentVitality == 0f)
                    {
                        TutorialManager.TryShowTutorial(
                            "HealthRegenLowVitality",
                            "Your ~y~Vitality~s~ is depleted. Health regeneration has completely stopped. Eat food or sleep to restore it.",
                            requireOnFoot: false,
                            allowOnMission: true
                        );
                        ResetRegen();
                        return;
                    }

                    if (!isInCombat)
                        ShowTutorial();

                    float baseHeal = Main.GenerateRandomNumber(regenHealthMinHeal, regenHealthMaxHeal);

                    if (Vitality.Enable)
                    {
                        baseHeal *= Vitality.GetHealthRegenMultiplier();
                    }

                    uint healAmount = (uint)Math.Max(1, (int)Math.Round(baseHeal));
                    uint newHealth = Math.Min(playerHealth + healAmount, regenCap);

                    SET_CHAR_HEALTH(Main.PlayerHandle, newHealth);
                    Main.Log($"[Regen] Player health increased by {healAmount} to {newHealth}");

                    nextHealTick = DateTime.UtcNow.AddSeconds(1);
                }

                lastKnownHealth = playerHealth;
            }
        }
        private static void ResetRegen()
        {
            lock (lockObject)
            {
                isRegenerating = false;
                regenStartTime = DateTime.MinValue;
                nextHealTick = DateTime.MinValue;
            }
        }
        private static void ShowTutorial()
        {
            TutorialManager.TryShowTutorial("HealthRegen", "When your health is low enough, it slowly regenerates over time.", requireOnFoot: true, allowOnMission: true);
        }
    }
}

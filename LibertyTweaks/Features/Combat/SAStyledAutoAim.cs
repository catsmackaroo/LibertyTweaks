using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using static IVSDKDotNet.Native.Natives;
namespace LibertyTweaks
{
    internal class SAStyledAutoAim
    {
        private static bool enable;
        private static double timer;
        private static DateTime? autoAimDisableTime = null;
        private static bool wasKeyPressedLastTick = false;
        private static bool resetOnNoAim = true; 

        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            SAStyledAutoAim.section = section;
            enable = settings.GetBoolean(section, "San Andreas Styled Auto-Aim", false);
            resetOnNoAim = settings.GetBoolean(section, "San Andreas Styled Auto-Aim - Reset On No Aim Only", false);
            timer = settings.GetDouble(section, "San Andreas Styled Auto-Aim - Time", 0.5);

            if (enable)
            {
                Main.Log("script initialized...");
            }
        }

        public static void Tick()
        {
            if (!enable) return;

            bool isTargeting = IS_PLAYER_TARGETTING_ANYTHING(Main.PlayerIndex);
            bool isLookingAway = IS_CONTROL_PRESSED(0, 75);
            bool isAimingWithController = IS_CONTROL_PRESSED(0, 83); 

            if (isTargeting)
            {
                if (isLookingAway)
                {
                    if (!wasKeyPressedLastTick)
                    {
                        autoAimDisableTime = DateTime.UtcNow.AddSeconds(timer);
                    }
                    if (autoAimDisableTime.HasValue && DateTime.UtcNow >= autoAimDisableTime.Value)
                    {
                        IVMenuManager.SetSetting(IVSDKDotNet.Enums.eSettings.SETTING_AUTO_AIMING, 0);
                        autoAimDisableTime = null;
                    }
                }
                else
                {
                    autoAimDisableTime = null;
                }
            }
            else
            {
                if (!resetOnNoAim && IVMenuManager.GetSetting(IVSDKDotNet.Enums.eSettings.SETTING_AUTO_AIMING) == 0)
                {
                    IVMenuManager.SetSetting(IVSDKDotNet.Enums.eSettings.SETTING_AUTO_AIMING, 1);
                    autoAimDisableTime = null;
                }
            }

            if (resetOnNoAim && IVMenuManager.GetSetting(IVSDKDotNet.Enums.eSettings.SETTING_AUTO_AIMING) == 0)
            {
                if (!isTargeting && !isAimingWithController)
                {
                    {
                        IVMenuManager.SetSetting(IVSDKDotNet.Enums.eSettings.SETTING_AUTO_AIMING, 1);
                        autoAimDisableTime = null;
                    }
                }
            }

            wasKeyPressedLastTick = isLookingAway;
        }
    }
}



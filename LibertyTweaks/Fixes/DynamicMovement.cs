using CCL.GTAIV;
using IVSDKDotNet;
using System.Windows.Forms;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class DynamicMovement
    {
        private const int SprintCooldownTime = 30;
        private static int sprintCooldownTimer;
        public static bool enableSprintFix;
        private static bool disableInCombat;
        public static bool IsSprintEnabled { get; private set; } = true;
        public static bool IsCapsLockActive() => Control.IsKeyLocked(Keys.Capital);
        public static string section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            DynamicMovement.section = section;
            enableSprintFix = settings.GetBoolean(section, "Dynamic Sprint With Keyboard", false);
            disableInCombat = settings.GetBoolean(section, "Dynamic Sprint Disabled in Combat", false);

            if (enableSprintFix && disableInCombat)
                Main.Log("script initialized... Disabled in combat.");
            else if (enableSprintFix && !disableInCombat)
                Main.Log("script initialized... Enabled in combat.");
        }

        public static void Tick()
        {
            if (enableSprintFix && !IS_USING_CONTROLLER())
                SprintFix();

            if (IS_USING_CONTROLLER() && !IsSprintEnabled)
            {
                IsSprintEnabled = true;
                DISABLE_PLAYER_SPRINT(0, false);
            }
        }

        private static void SprintFix()
        {
            if (NETWORK_JOIN_GAME_PENDING())
                return;

            uint alwaysSprintSetting = IVMenuManager.GetSetting(IVSDKDotNet.Enums.eSettings.SETTING_ALWAYS_SPRINT);

            if (!IsCapsLockActive())
            {
                if (sprintCooldownTimer == 0)
                {
                    IsSprintEnabled = false;
                    DISABLE_PLAYER_SPRINT(0, true);
                }
                else
                {
                    sprintCooldownTimer--;
                    IsSprintEnabled = true;
                    DISABLE_PLAYER_SPRINT(0, false);
                }
            }
            else
            {
                IsSprintEnabled = true;
                DISABLE_PLAYER_SPRINT(0, false);
            }
        }

        public static void Process()
        {
            if (IS_USING_CONTROLLER())
                return;

            if (enableSprintFix)
            {
                sprintCooldownTimer = SprintCooldownTime;
            }
        }
    }
}

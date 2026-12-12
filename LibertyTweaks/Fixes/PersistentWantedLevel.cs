using CCL.GTAIV;
using IVSDKDotNet;
using System;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class PersistentWantedLevel
    {
        private static bool enable;

        private static uint cachedWantedLevel = 0;
        private static bool missionWasRunning = false;

        public static string section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            PersistentWantedLevel.section = section;
            enable = settings.GetBoolean(section, "Persistent Wanted Level", false);

            if (enable)
                Main.Log("script initialized");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            bool missionRunning = GET_MISSION_FLAG();
            if (missionRunning)
            {
                missionWasRunning = true;

                uint stars;
                STORE_WANTED_LEVEL(Main.PlayerIndex, out stars);
                cachedWantedLevel = stars;

            }
            else if (missionWasRunning)
            {
                missionWasRunning = false;

                if (cachedWantedLevel > 0)
                {
                    ALTER_WANTED_LEVEL(Main.PlayerIndex, cachedWantedLevel);
                    APPLY_WANTED_LEVEL_CHANGE_NOW(Main.PlayerIndex);

                    Main.Log($"Restored wanted level: {cachedWantedLevel}");
                }
            }
        }
    }
}
using CCL.GTAIV;
using IVSDKDotNet;
using System;
using static IVSDKDotNet.Native.Natives;

// Credits: catsmackaroo

namespace LibertyTweaks
{
    internal class NoWantedInVigilante
    {
        private static bool enable;
        private static bool alteredMax = false;
        private static uint originalMaxWantedLevel = 0;
        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            NoWantedInVigilante.section = section;
            enable = settings.GetBoolean(section, "Never Wanted in Vigilante", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            try
            {
                if (NativeGame.IsScriptRunning("vigilante") || NativeGame.IsScriptRunning("mostwanted"))
                {
                    if (!alteredMax)
                    {
                        GET_MAX_WANTED_LEVEL(out originalMaxWantedLevel);
                        alteredMax = true;
                    }

                    SET_MAX_WANTED_LEVEL(0);
                    APPLY_WANTED_LEVEL_CHANGE_NOW(Main.PlayerIndex);
                }
                else if (alteredMax)
                {
                    SET_MAX_WANTED_LEVEL(originalMaxWantedLevel);
                    APPLY_WANTED_LEVEL_CHANGE_NOW(Main.PlayerIndex);
                    alteredMax = false;
                }
            }
            catch (Exception ex)
            {
                Main.Log($"Error: {ex.Message}");
            }
        }
    }
}

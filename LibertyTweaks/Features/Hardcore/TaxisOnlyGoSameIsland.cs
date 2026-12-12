using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Native;
using System.Collections.Generic;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;


namespace LibertyTweaks
{
    internal static class TaxisOnlyGoSameIsland
    {
        private static bool enable = true;

        private static bool wasInTaxi = false;

        private static readonly Dictionary<int, uint> originalBlipDisplays = new Dictionary<int, uint>();

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            TaxisOnlyGoSameIsland.Section = section;
            enable = settings.GetBoolean(section, "Taxis Only Go Same Island", false);
        }

        public static void Tick()
        {
            if (!enable)
                return;

            bool isRomanTaxiActive = NativeGame.IsScriptRunning("roman_taxi");

            bool inTaxi = IS_CHAR_IN_TAXI(Main.PlayerHandle) || (isRomanTaxiActive && Main.PlayerVehicle.Handling.Name == "ROMAN");

            if (inTaxi)
            {
                wasInTaxi = true;
                List<int> allBlips = GetAllBlipsOnMap();

                if (!TutorialManager.IsTutorialShown("TaxisOnlyGoSameIsland"))
                {
                    TutorialManager.TryShowTutorial(
                        "TaxisOnlyGoSameIsland",
                        "Cab fares are limited to the island you are currently on.",
                        requireOnFoot: false,
                        allowOnMission: true
                    );
                }

                foreach (int blip in allBlips)
                {
                    GET_BLIP_COORDS(blip, out Vector3 blipCoord);

                    var sameIsland = MiscHelpers.IsLocationSameIsland(Main.PlayerPos, blipCoord);

                    if (!sameIsland)
                    {
                        if (!originalBlipDisplays.ContainsKey(blip))
                        {
                            var originalDisplay = GET_BLIP_INFO_ID_DISPLAY(blip);
                            originalBlipDisplays[blip] = originalDisplay;
                        }

                        CHANGE_BLIP_DISPLAY(blip, (int)eBlipDisplay.BLIP_DISPLAY_ARROW_ONLY);
                    }
                    else
                    {
                        // If it was previously modified and is now on another island, restore its original display setting
                        if (originalBlipDisplays.TryGetValue(blip, out var originalDisplay))
                        {
                            CHANGE_BLIP_DISPLAY(blip, originalDisplay);
                            originalBlipDisplays.Remove(blip);
                        }
                    }
                }
            }
            else if (wasInTaxi)
            {
                wasInTaxi = false;

                // Restore only altered blips, going back to their prior display 
                foreach (KeyValuePair<int, uint> kvp in originalBlipDisplays)
                {
                    int blip = kvp.Key;
                    var originalDisplay = kvp.Value;

                    if (DOES_BLIP_EXIST(blip))
                    {
                        CHANGE_BLIP_DISPLAY(blip, originalDisplay);
                    }
                }

                originalBlipDisplays.Clear();
            }
        }

        public static List<int> GetAllBlipsOnMap(int maxBlipType = 150)
        {
            List<int> allBlipIds = new List<int>();

            for (int type = 0; type <= maxBlipType; type++)
            {
                int blipId = GET_FIRST_BLIP_INFO_ID(type);

                while (blipId != 0)
                {
                    if (DOES_BLIP_EXIST(blipId))
                    {
                        allBlipIds.Add(blipId);
                    }

                    blipId = GET_NEXT_BLIP_INFO_ID(type);
                }
            }

            return allBlipIds;
        }
    }
}
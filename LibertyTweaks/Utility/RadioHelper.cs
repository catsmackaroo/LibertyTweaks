using IVSDKDotNet.Enums;
using IVSDKDotNet.Native;
using static IVSDKDotNet.Native.Natives;
using System;
using System.Collections.Generic;

namespace LibertyTweaks
{
    public static class RadioHelper
    {
        private static readonly Dictionary<string, string> StationNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    { "THE_VIBE", "The Vibe" },
    { "LIBERTY_ROCK", "Libery Rock Radio" },
    { "JAZZ_NATION", "Jazz Nation Radio" },
    { "BOBBY_KONDERS", "Massive B Soundsystem" },
    { "K109_THE_STUDIO", "K 109 The Studio" },
    { "WKTT", "We Know The Truth" },
    { "HARDCORE", "Liberty City Hardcore" },
    { "CLASSICAL_AMBIENT", "The Journey" },
    { "FUSION_FM", "Fusion FM" },
    { "BEAT_95", "The Beat" },
    { "DANCE_ROCK", "Radio Broker" },
    { "VLADIVOSTOK", "Vladivostok FM" },
    { "PLR", "Public Liberty Radio" },
    { "SAN_JUAN_SOUNDS", "San Juan Sounds" },
    { "DANCE_MIX", "Electro Choc" },
    { "NY_CLASSICS", "The Classics" },
    { "AFRO_BEAT", "International Funk" },
    { "BABYLON", "Tuff Gong Radio" },
    { "INDEPENDENT", "Independence FM" },
    { "INTEGRITY", "Integrity 2.0" },
    { "SELFREALIZATION", "Self Actualization" },
    { "VCFM", "Vice City FM" },
    { "RAMJAMFM", "Ram Jam FM" },
    { "OFF", "OFF" },
    { "RADIO_OFF", "OFF" }
};

        public static string GetCurrentStationName()
        {
            string rawName = GET_PLAYER_RADIO_STATION_NAME();

            if (!string.IsNullOrEmpty(rawName) && StationNames.TryGetValue(rawName, out string friendlyName))
            {
                return friendlyName;
            }

            return string.IsNullOrEmpty(rawName) ? "OFF" : rawName;
        }
    }
}
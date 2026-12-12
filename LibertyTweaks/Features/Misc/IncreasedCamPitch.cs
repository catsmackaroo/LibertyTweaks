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
using System.Security;

namespace LibertyTweaks
{
    internal class IncreasedCamPitch
    {
        private static bool enable;
        private static float desiredPitchUp = 70f;
        private static float desiredPitchDown = 80f;

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            IncreasedCamPitch.Section = section;
            var name = "Increased Cam Pitch";
            enable = settings.GetBoolean(section, $"{name}", false);
            desiredPitchDown = settings.GetFloat(section, $"{name} - Pitch Down Limit", 80f);
            desiredPitchUp = settings.GetFloat(section, $"{name} - Pitch Up Limit", 70f);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            SET_FOLLOW_PED_PITCH_LIMIT_DOWN(80);
            SET_FOLLOW_PED_PITCH_LIMIT_UP(70);
        }
    }
}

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
    internal class GenericTickPreset
    {
        private static bool enable;

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            GenericTickPreset.Section = section;
            var name = "Feature Name";
            enable = settings.GetBoolean(section, $"{name}", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

        }
    }
}

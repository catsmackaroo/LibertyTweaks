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
    internal class LowAmmoIndicator
    {
        private static bool enable;

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        { 
            LowAmmoIndicator.Section = section;
            var name = "Low Ammo Indicator Sound";
            enable = settings.GetBoolean(section, $"{name}", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (!WeaponHelpers.IsHoldingGun()) return;

            GET_AMMO_IN_CLIP(Main.PlayerHandle, WeaponHelpers.GetCurrentWeaponType(), out int ammoInClip);

            if (ammoInClip < 5 && IS_CHAR_SHOOTING(Main.PlayerHandle))
            {
                Main.TheDelayedCaller.Add(TimeSpan.FromMilliseconds(50), "Main", () =>
                {
                    var sound = Main.GenerateRandomNumber(1, 5);
                    //var sound2 = Main.GenerateRandomNumber(1, 5);
                    PLAY_SOUND_FRONTEND(-1, $"GENERAL_WEAPONS_SMACK_SOUND_{sound}");
                    //PLAY_SOUND_FRONTEND(-1, $"GENERAL_WEAPONS_SMACK_SOUND_{sound2}");
                });
            }
        }
    }
}

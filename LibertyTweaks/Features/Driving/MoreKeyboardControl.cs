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
    internal class MoreKeyboardControl
    {
        private static bool enable;
        private static bool disableInCombat;

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            MoreKeyboardControl.Section = section;
            var name = "More Keyboard Control";
            enable = settings.GetBoolean(section, $"{name}", true);
            disableInCombat = settings.GetBoolean(section, $"{name} - Disable in Combat", true);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (!Main.PlayerPed.IsInVehicle())
                return;

            if (PlayerHelper.IsPlayerInOrNearCombat() && disableInCombat)
                return;

            var amount = 1.0f;

            if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint))
                amount = 1.0f;
            else if (NativeControls.IsGameKeyPressed(0, GameKey.Crouch)) 
                amount = 0.33f;
            else 
                amount = 0.66f;

            LimitPedalsTo(amount);
        }

        private static void LimitPedalsTo(float amount = 1.0f)
        {
            Main.PlayerVehicle.GasPedal = CommonHelpers.Clamp(Main.PlayerVehicle.GasPedal, 0.0f, amount);
            Main.PlayerVehicle.BrakePedal = CommonHelpers.Clamp(Main.PlayerVehicle.BrakePedal, 0.0f, amount);
        }
    }
}

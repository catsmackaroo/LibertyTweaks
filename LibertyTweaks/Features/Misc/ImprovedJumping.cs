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
    internal class ImprovedJumping
    {
        private static bool enable;

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            ImprovedJumping.Section = section;
            var name = "Improved Jumping";
            enable = settings.GetBoolean(section, $"{name}", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;
            var animController = Main.PlayerPed.GetAnimationController();
            var isAboutToJump =
                animController.IsPlaying("jump_std", "jump_takeoff_l") ||
                animController.IsPlaying("jump_std", "jump_takeoff_r");

            if (isAboutToJump)
            {
                var velocity = Main.PlayerPed.GetVelocity();
                IVGame.ShowSubtitleMessage(velocity.ToString());
                if (velocity.Z >= 0.2)
                {
                    var desiredVelocity = velocity.Z + 0.1f;
                    Main.PlayerPed.SetVelocity(new Vector3(velocity.X, velocity.Y, desiredVelocity));
                }

            }
        }
    }
}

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
    internal class RagdollOnKO
    {
        private static bool enable = true;
        private static float randomTime = 0.75f;
        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            RagdollOnKO.Section = section;
            var name = "Ragdoll on KO";
            enable = settings.GetBoolean(section, $"{name}", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;


            foreach (var kp in PedAndVehicleHelper.PedHandles)
            {
                var ped = kp.Value;
                var pPed = NativeWorld.GetPedInstanceFromHandle(ped);

                // Randomize alternate animation chance (e.g., 70%)
                //float alternateAnimChance = 0.7f;

                // Light damage 
                //if (IsPedPlayingAnyLightDamagedVanillaAnim(ped))
                //{
                //    if (Main.GenerateRandomNumberFloat(0f, 1f) < alternateAnimChance)
                //    {
                //        SetUseAlternateLightDamagedAnim(ped);
                //        IVGame.ShowSubtitleMessage("Using alternate light damage animation for " + pPed.ToString());
                //    }
                //}
                //// Severe damage
                //else if (IsPedPlayingSevereDamageVanillaAnim(ped))
                //{
                //    if (Main.GenerateRandomNumberFloat(0f, 1f) < alternateAnimChance)
                //    {
                //        SetUseAlternateSevereDamageAnim(ped);
                //        IVGame.ShowSubtitleMessage("Using alternate severe damage animation for " + pPed.ToString());
                //    }
                //}
                //// Incapacitated
                //else if (IsPedPlayingVanillaIncapacitatedAnim(ped))
                //{
                //    if (Main.GenerateRandomNumberFloat(0f, 1f) < alternateAnimChance)
                //    {
                //        SetUseAlternateIncapacitatedAnim(ped);
                //        IVGame.ShowSubtitleMessage("Using alternate incapacitated animation for " + pPed.ToString());
                //    }
                //}

                // KO to ragdoll logic (unchanged)
                if (IsPedPlayingAnyKOAnimation(ped))
                {
                    var time = GetKOAnimTime(ped);

                    if (time < 0.45f)
                    {
                        randomTime = Main.GenerateRandomNumberFloat(0.1f, 0.95f);
                    }

                    if (time > randomTime)
                    {
                        SWITCH_PED_TO_RAGDOLL(ped, 2500, 2500, false, false, false, false);
                    }
                }
            }
        }
        private static void SetUseAlternateLightDamagedAnim(int ped)
        {
            // move@m_roman_inj
            SET_ANIM_GROUP_FOR_CHAR(ped, "move_m@roman_inj");
        }
        private static void SetUseAlternateSevereDamageAnim(int ped)
        {
            // missjimmy1
            // missray3
            _TASK_PLAY_ANIM_SECONDARY_UPPER_BODY(ped, "run", "missjimmy1", 8.00000000f, 1, 0, 0, 0, 0);
            _TASK_PLAY_ANIM_SECONDARY_UPPER_BODY(ped, "injured_walk", "missray3", 8.00000000f, 1, 0, 0, 0, 0);
        }
        private static void SetUseAlternateIncapacitatedAnim(int ped)
        {
            // missbrian_3
            // missfrancis2
            // missjimmy1

            _TASK_PLAY_ANIM_NON_INTERRUPTABLE(ped, "back_loop", "missbrian_3", 8.00000000f, 1, 0, 0, 0, 0);
            _TASK_PLAY_ANIM_NON_INTERRUPTABLE(ped, "injured_idle", "missbrian_3", 8.00000000f, 1, 0, 0, 0, 0);
            _TASK_PLAY_ANIM_NON_INTERRUPTABLE(ped, "front_loop", "missfrancis2", 8.00000000f, 1, 0, 0, 0, 0);
            _TASK_PLAY_ANIM_NON_INTERRUPTABLE(ped, "wasteda", "missjimmy1", 8.00000000f, 1, 0, 0, 0, 0);

        }
        private static bool IsPedPlayingAnyLightDamagedVanillaAnim(int ped)
        {
            var animSet = "move_injured_generic";
            foreach (var anim in new List<string> { "idle", "walk", "wstart" })
            {
                if (IS_CHAR_PLAYING_ANIM(ped, animSet, anim))
                {
                    return true;
                }
            }

            return false;
        }
        private static bool IsPedPlayingSevereDamageVanillaAnim(int ped)
        {
            var animSet = "move_injured_upper";
            foreach (var anim in new List<string> { "idle", "walk", "wstart", "run" })
            {
                if (IS_CHAR_PLAYING_ANIM(ped, animSet, anim))
                {
                    return true;
                }
            }

            animSet = "move_injured_lower";
            foreach (var anim in new List<string> { "idle", "walk", "wstart" })
            {
                if (IS_CHAR_PLAYING_ANIM(ped, animSet, anim))
                {
                    return true;
                }
            }

            return false;
        }
        private static bool IsPedPlayingVanillaIncapacitatedAnim(int ped)
        {
            var animSet = "amb@injured_side";
            foreach (var anim in new List<string> { "idle01" })
            {
                if (IS_CHAR_PLAYING_ANIM(ped, animSet, anim))
                {
                    return true;
                }
            }

            animSet = "amb@injured_front";
            foreach (var anim in new List<string> { "idle01" })
            {
                if (IS_CHAR_PLAYING_ANIM(ped, animSet, anim))
                {
                    return true;
                }
            }

            animSet = "injured";
            foreach (var anim in new List<string> { "inj_back_idle", "inj_rside_idle" })
            {
                if (IS_CHAR_PLAYING_ANIM(ped, animSet, anim))
                {
                    return true;
                }
            }
            
            
            return false;
        }

        private static bool IsPedPlayingAnyKOAnimation(int ped)
        {
            var animSet = "dam_ko";

            foreach (var anim in new List<string> { "ko_front", "ko_back", "ko_collapse", "ko_left", "ko_right" })
            {
                if (IS_CHAR_PLAYING_ANIM(ped, animSet, anim))
                {
                    return true;
                }
            }

            return false;
        }

        private static float GetKOAnimTime(int ped)
        {
            var animSet = "dam_ko";
            foreach (var anim in new List<string> { "ko_front", "ko_back", "ko_collapse", "ko_left", "ko_right" })
            {
                if (IS_CHAR_PLAYING_ANIM(ped, animSet, anim))
                {
                    GET_CHAR_ANIM_CURRENT_TIME(ped, animSet, anim, out float time);
                    return time;
                }
            }
            return 0;
        }
    }
}

using CCL.GTAIV;
using IVSDKDotNet;
using System.Collections.Generic;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal enum ActionType
    {
        None = 0,
        ProudFinger = 1,
        ProudFinger2 = 13,
        Dammit = 2,
        PissOff = 3,
        Point = 4,
        ThumbsUp = 5,
        RockOn = 6,
        Salute = 7,
        Wave = 8,
        Sorry = 9,
        Agree = 10,
        Disagree = 11,
        InspectWeapon = 12
    }

    internal static class Actions
    {
        private static readonly Dictionary<uint, (string dict, string anim)> WeaponInspectLookup =
            new Dictionary<uint, (string, string)>
            {
                { 5,  ("missgunlockup", "pistol_loop") },
                { 6,  ("missgunlockup", "pistol_loop") },
                { 8,  ("missgunlockup", "uzi_loop") },
                { 9,  ("missgunlockup", "shotgun_loop") },
                { 10, ("missgunlockup", "rifle_loop") },
                { 11, ("missgunlockup", "rifle_loop") },
                { 12, ("missgunlockup", "rpg_loop") }
            };

        private const string FallbackDict = "missgunlockup";
        private const string FallbackAnim = "rifle_loop";

        public static void Process(ActionType action)
        {
            PedAnimationController playerAnim = Main.PlayerPed.GetAnimationController();
            // CHASED - ProudFinger/PissOff
            // FIGHT - ProudFinger/PissOff
            // GENERIC_CURSE - ProudFinger/PissOff
            switch (action)
            {
                case ActionType.ProudFinger:
                    REQUEST_ANIMS("amb@argue");
                    playerAnim.Play("amb@argue", "angryman", 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                    break;

                case ActionType.ProudFinger2:
                    REQUEST_ANIMS("gestures@mp_male");
                    playerAnim.Play("gestures@mp_male", "finger", 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                    break;

                case ActionType.Dammit:
                    REQUEST_ANIMS("gestures@male");
                    playerAnim.Play("gestures@male", "goddamn", 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                    break;

                case ActionType.PissOff:
                    REQUEST_ANIMS("gestures@male");
                    playerAnim.Play("gestures@male", "piss_off", 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                    break;

                case ActionType.Point:
                    REQUEST_ANIMS("gestures@male");
                    playerAnim.Play("gestures@male", "over_there", 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                    break;

                case ActionType.ThumbsUp:
                    REQUEST_ANIMS("gestures@male");
                    playerAnim.Play("gestures@male", "positive", 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                    break;

                case ActionType.RockOn:
                    REQUEST_ANIMS("gestures@mp_male");
                    playerAnim.Play("gestures@mp_male", "rock", 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                    break;

                case ActionType.Salute:
                    REQUEST_ANIMS("gestures@mp_male");
                    playerAnim.Play("gestures@mp_male", "salute", 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                    break;

                case ActionType.Wave:
                    REQUEST_ANIMS("gestures@mp_male");
                    playerAnim.Play("gestures@mp_male", "wave", 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                    break;

                case ActionType.Sorry:
                    REQUEST_ANIMS("gestures@niko");
                    playerAnim.Play("gestures@niko", "im_sorry", 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                    break;

                case ActionType.Agree:
                    REQUEST_ANIMS("gestures@niko");
                    playerAnim.Play("gestures@niko", "agree", 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                    break;

                case ActionType.Disagree:
                    REQUEST_ANIMS("gestures@niko");
                    playerAnim.Play("gestures@niko", "negative", 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                    break;

                case ActionType.InspectWeapon:
                    {
                        IVWeaponInfo info = WeaponHelpers.GetCurrentWeaponInfo();
                        uint group = info.Group;

                        if (WeaponInspectLookup.TryGetValue(group, out var entry))
                        {
                            REQUEST_ANIMS(entry.dict);
                            playerAnim.Play(entry.dict, entry.anim, 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                        }
                        else
                        {
                            REQUEST_ANIMS(FallbackDict);
                            playerAnim.Play(FallbackDict, FallbackAnim, 1.0f, AnimationFlags.PlayInUpperBodyWithWalk);
                        }

                        break;
                    }
            }
        }
    }
}

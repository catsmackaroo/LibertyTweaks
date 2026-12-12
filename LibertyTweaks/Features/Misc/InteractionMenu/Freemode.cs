using CCL.GTAIV;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using IVSDKDotNet.Enums;

namespace LibertyTweaks
{

    internal static class Freemode
    {
        public static void Process()
        {
            IVGame.ShowSubtitleMessage($"{GET_MISSION_FLAG().ToString()} e {InteractionMenu.freemodeActive.ToString()}");
            //if (!InteractionMenu.freemodeActive && IVTheScripts.IsPlayerOnAMission())
            //{
            //    IVGame.ShowSubtitleMessage("You cannot Enable free mode while on a mission.");
            //    return;
            //}

            if (InteractionMenu.freemodeActive)
            {
                SET_MISSION_FLAG(false);
                SET_SLEEP_MODE_ACTIVE(false);
                InteractionMenu.freemodeActive = false;
            }
            else
            {
                SET_MISSION_FLAG(true);
                SET_SLEEP_MODE_ACTIVE(true);
                InteractionMenu.freemodeActive = true;
            }
        }
    }

}
 
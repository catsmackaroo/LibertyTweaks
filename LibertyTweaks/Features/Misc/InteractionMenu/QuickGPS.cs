using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Native;
using System.Collections.Generic;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

// Credits: Gillian

namespace LibertyTweaks
{
    internal static class QuickGPS
    {
        private static bool enable = true; 
        private static int lastRouteBlipId = 0;

        private static readonly List<int> eatyumyum = new List<int> { 21, 22, 57 };
        private static readonly List<int> missions = new List<int>
        {
            23, 25, 26, 27, 28, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 53, 55, 63, 64, 69, 74, 76, 77, 78, 80, 92
        };
        private static readonly List<int> entertainment = new List<int>
        {
            46, 47, 48, 49, 51, 52, 57, 66, 70, 71
        };

        public static void Init(SettingsFile settings)
        {
            enable = settings.GetBoolean("Quick GPS", "Enable", true);
        }

        /// <summary>
        /// Sets a GPS route to the closest location of the given type.
        /// </summary>
        /// <param name="index">
        /// 1: Restaurant, 2: Safehouse, 3: Weapons Shop, 4: Pay'N'Spray, 5: Internet Cafe,
        /// 6: Clothing Shop, 7: Mission, 8: Helitour, 9: Entertainment, 0: Remove Route
        /// </param>
        public static void Process(int index)
        {

            IVPed playerPed = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());
            if (playerPed == null)
                return;

            int blipId;
            string message;

            switch (index)
            {
                case 1:
                    blipId = FindClosestByTypes(eatyumyum);
                    if (blipId != 0)
                    {
                        SET_ROUTE(blipId, true);
                        lastRouteBlipId = blipId;
                        message = "Set route to closest restaurant!";
                    }
                    else
                    {
                        message = "No restaurant found!";
                    }
                    break;
                case 2:
                    blipId = FindClosestByType(29);
                    if (blipId != 0)
                    {
                        SET_ROUTE(blipId, true);
                        lastRouteBlipId = blipId;
                        message = "Set route to closest safehouse!";
                    }
                    else
                    {
                        message = "No safehouse found!";
                    }
                    break;
                case 3:
                    blipId = FindClosestByType(59);
                    if (blipId != 0)
                    {
                        SET_ROUTE(blipId, true);
                        lastRouteBlipId = blipId;
                        message = "Set route to closest weapons shop!";
                    }
                    else
                    {
                        message = "No weapons shop found!";
                    }
                    break;
                case 4:
                    blipId = FindClosestByType(75);
                    if (blipId != 0)
                    {
                        SET_ROUTE(blipId, true);
                        lastRouteBlipId = blipId;
                        message = "Set route to closest Pay'N'Spray!";
                    }
                    else
                    {
                        message = "No Pay'N'Spray found!";
                    }
                    break;
                case 5:
                    blipId = FindClosestByType(24);
                    if (blipId != 0)
                    {
                        SET_ROUTE(blipId, true);
                        lastRouteBlipId = blipId;
                        message = "Set route to closest internet cafe!";
                    }
                    else
                    {
                        message = "No internet cafe found!";
                    }
                    break;
                case 6:
                    blipId = FindClosestByType(50);
                    if (blipId != 0)
                    {
                        SET_ROUTE(blipId, true);
                        lastRouteBlipId = blipId;
                        message = "Set route to closest clothing shop!";
                    }
                    else
                    {
                        message = "No clothing shop found!";
                    }
                    break;
                case 7:
                    blipId = FindClosestByTypes(missions);
                    if (blipId != 0)
                    {
                        SET_ROUTE(blipId, true);
                        lastRouteBlipId = blipId;
                        message = "Set route to closest mission!";
                    }
                    else
                    {
                        message = "No mission found!";
                    }
                    break;
                case 8:
                    blipId = FindClosestByType(56);
                    if (blipId != 0)
                    {
                        SET_ROUTE(blipId, true);
                        lastRouteBlipId = blipId;
                        message = "Set route to the helitour!";
                    }
                    else
                    {
                        message = "No helitour found!";
                    }
                    break;
                case 9:
                    blipId = FindClosestByTypes(entertainment);
                    if (blipId != 0)
                    {
                        SET_ROUTE(blipId, true);
                        lastRouteBlipId = blipId;
                        message = "Set route to closest entertainment!";
                    }
                    else
                    {
                        message = "No entertainment found!";
                    }
                    break;
                case 0:
                    if (lastRouteBlipId != 0)
                    {
                        SET_ROUTE(lastRouteBlipId, false);
                        message = "Removed route.";
                        lastRouteBlipId = 0;
                    }
                    else
                    {
                        message = "No route to remove.";
                    }
                    break;
                default:
                    message = "Invalid GPS option.";
                    break;
            }

            if (!string.IsNullOrEmpty(message))
                IVGame.ShowSubtitleMessage(message);
        }

        public static int FindClosestByType(int type)
        {
            int closestBlipId = GET_FIRST_BLIP_INFO_ID(type);
            if (closestBlipId == 0)
                return 0;

            GET_BLIP_COORDS(closestBlipId, out Vector3 closestBlipCoord);
            GET_DISTANCE_BETWEEN_COORDS_2D(closestBlipCoord.X, closestBlipCoord.Y, Main.PlayerPos.X, Main.PlayerPos.Y, out float closestDistance);

            int blipId;

            while (true)
            {
                blipId = GET_NEXT_BLIP_INFO_ID(type);
                if (blipId == 0)
                    break;

                GET_BLIP_COORDS(blipId, out Vector3 blipCoord);
                GET_DISTANCE_BETWEEN_COORDS_2D(blipCoord.X, blipCoord.Y, Main.PlayerPos.X, Main.PlayerPos.Y, out float distance);

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestBlipId = blipId;
                }
            }
            return closestBlipId;
        }

        private static int FindClosest(params int[] blipIds)
        {
            float closestDistance = float.MaxValue;
            int closestBlipId = 0;

            foreach (int blipId in blipIds)
            {
                if (blipId == 0)
                    continue;

                GET_BLIP_COORDS(blipId, out Vector3 blipCoord);
                GET_DISTANCE_BETWEEN_COORDS_2D(blipCoord.X, blipCoord.Y, Main.PlayerPos.X, Main.PlayerPos.Y, out float distance);

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestBlipId = blipId;
                }
            }

            return closestBlipId;
        }

        private static int FindClosestByTypes(List<int> types)
        {
            List<int> closestBlipIds = new List<int>();

            foreach (int type in types)
            {
                int closestBlipId = FindClosestByType(type);
                if (closestBlipId != 0)
                    closestBlipIds.Add(closestBlipId);
            }

            if (closestBlipIds.Count == 0)
                return 0;

            return FindClosest(closestBlipIds.ToArray());
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    public static class ObjectScanner
    {
        public static List<int> GetNearbyObjectHandles(Vector3 origin, float radius, uint targetModelHash = 0)
        {
            List<int> nearbyObjects = new List<int>();
            float maxDistanceSq = radius * radius;

            IVPool objPool = IVPools.GetObjectPool();

            if (objPool == null)
                return nearbyObjects;

            for (int i = 0; i < objPool.Count; i++)
            {
                UIntPtr ptr = objPool.Get(i);
                if (ptr == UIntPtr.Zero)
                    continue;

                int objHandle = (int)objPool.GetIndex(ptr);

                if (!DOES_OBJECT_EXIST(objHandle))
                    continue;

                if (targetModelHash != 0)
                {
                    GET_OBJECT_MODEL(objHandle, out uint modelHash);
                    if (modelHash != targetModelHash)
                        continue;
                }

                GET_OBJECT_COORDINATES(objHandle, out Vector3 objPos);
                if (Vector3.DistanceSquared(origin, objPos) <= maxDistanceSq)
                {
                    nearbyObjects.Add(objHandle);
                }
            }

            return nearbyObjects;
        }

        public static bool IsPlayerNearObject(uint modelHash, float radius, out int matchedHandle)
        {
            matchedHandle = 0;
            Vector3 playerPos = Main.PlayerPos;
            List<int> matches = GetNearbyObjectHandles(playerPos, radius, modelHash);

            if (matches.Count > 0)
            {
                matchedHandle = matches[0];
                return true;
            }

            return false;
        }
    }
}
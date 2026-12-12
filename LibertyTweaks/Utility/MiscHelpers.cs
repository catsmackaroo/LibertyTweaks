using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Native;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal static class MiscHelpers
    {
        public static void FlashRadar()
        {
            int startTransparency = 255;
            int endTransparency = 0;

            float duration = Main.GenerateRandomNumberFloat(0.25f, 0.55f);
            float interval = 10f;

            float steps = duration * 1000f / interval;
            float stepAmount = 1.0f / steps;
            float elapsed = 0.0f;

            float blipSize = 150f;

            Vector2 location = Main.PlayerPed.Matrix.Pos.ToVector2();

            SizeF size = new SizeF(
                blipSize - location.X,
                blipSize - location.Y
            );

            Vector2 pos = new Vector2(
                location.X - (size.Width / 2f),
                location.Y + (size.Height / 2f)
            );

            NativeBlip b = NativeBlip.AddBlipGangTerritory(
                pos,
                size,
                Color.White
            );

            b.SetColorRGB(Color.FromArgb(
                startTransparency,
                startTransparency,
                startTransparency
            ));

            System.Timers.Timer timer = new System.Timers.Timer(interval);

            timer.Elapsed += (sender, e) =>
            {
                elapsed += stepAmount;

                int transparency = (int)CommonHelpers.SmoothStep(
                    startTransparency,
                    endTransparency,
                    elapsed
                );

                if (transparency < 0)
                    transparency = 0;

                b.SetColorRGB(Color.FromArgb(
                    transparency,
                    transparency,
                    transparency
                ));

                if (elapsed >= 1.0f)
                {
                    timer.Stop();
                    timer.Dispose();

                    b.SetColorRGB(Color.FromArgb(0, 0, 0));
                    b.Delete();
                }
            };

            timer.Start();
        }

        public enum ExtraGameKey
        {
            Unarmed = 115,
            Melee = 116,
            Handgun = 117,
            Shotgun = 118,
            SMG = 104,
            AssaultRifle = 105,
            SniperRifle = 106,
            HeavyWeapon = 107,
            Grenade = 108,
            Special = 109
        }

        public class PedComponents
        {
            public const int Torso = 1;
            public const int Legs = 2;
            public const int Feet = 5;
            public const int Head = 0;
            public const int Hair = 7;
            public const int Hands = 4;
            public const int Face = 10;
            public const int Misc = 3;
            public const int Masks = 8;
        }

        public static readonly System.Collections.Generic.Dictionary<MiscHelpers.ExtraGameKey, int> ExtraGameKeyToSlot = new System.Collections.Generic.Dictionary<MiscHelpers.ExtraGameKey, int>
        {
            { MiscHelpers.ExtraGameKey.Unarmed, 0 },
            { MiscHelpers.ExtraGameKey.Melee, 1 },
            { MiscHelpers.ExtraGameKey.Handgun, 2 },
            { MiscHelpers.ExtraGameKey.Shotgun, 3 },
            { MiscHelpers.ExtraGameKey.SMG, 4 },
            { MiscHelpers.ExtraGameKey.AssaultRifle, 5 },
            { MiscHelpers.ExtraGameKey.SniperRifle, 6 },
            { MiscHelpers.ExtraGameKey.HeavyWeapon, 7 },
            { MiscHelpers.ExtraGameKey.Grenade, 8 },
             { MiscHelpers.ExtraGameKey.Special, 0 },
        };
        public static readonly System.Collections.Generic.HashSet<int> ExcludedControlIds = new System.Collections.Generic.HashSet<int>
        {
            // IDs that are always pressed (?) and/or not useful
            0, 12, 13, 16, 17, 19, 24, 25, 26, 27, 30, 31, 33, 37, 34, 35, 36, 72, 73, 75, 88, 74, 89, 95, 96, 92, 121, 122, 123, 124, 125, 126, 127, 128, 129, 130, 131, 132, 133, 134, 135, 136, 137, 138, 139, 140,
            141, 142, 143, 144, 145, 146, 147, 148, 149, 150, 151, 152, 153, 154, 155, 156, 157, 158, 159, 160,
            161, 162, 163, 164, 165, 166, 167, 168, 169, 170, 171, 172, 173, 174, 175, 176, 177, 178, 179, 180,
            181, 182, 183, 184, 185, 186, 187, 188, 189, 190
        };
        public static void TestControlIDs()
        {
            for (int controlId = 0; controlId <= 200; controlId++)
            {
                if (IS_CONTROL_PRESSED(-1, controlId))
                {
                    if (!ExcludedControlIds.Contains(controlId))
                    {
                        IVGame.ShowSubtitleMessage($"Control pressed: {controlId}");
                    }
                }
            }
        }
        public static bool IsCutscene()
        {
            bool cutsc = HAS_CUTSCENE_FINISHED();
            return !cutsc;
        }
        public static bool AreMiscHelpMessagesDisplayed()
        {
            return IS_CHAR_IN_TAXI(Main.PlayerHandle)
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H01")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H02")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H03")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H04")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H05")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H05B")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H05C")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H05D")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H05E")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H05F")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H06")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H07")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H08")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H09")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H10")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H11")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H12")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H09B")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H10B")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("TX_H13")
                || IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("BED_TRI");
        }
        public static bool GetLineOfSightPositionFromVector3(
     System.Numerics.Vector3 source,
     System.Numerics.Vector3 targetDirection,
     float range,
     UIntPtr ignoreEntityPtr,
     out System.Numerics.Vector3 hitPosition,
     bool debug,
     eLineOfSightFlags flagsToIgnore = 0)
        {
            System.Numerics.Vector3 direction = System.Numerics.Vector3.Normalize(targetDirection - source);
            System.Numerics.Vector3 finalTargetPos = source + (direction * range);

            if (debug)
                NativeCheckpoint.DrawCheckpoint(finalTargetPos, 1.0f, System.Drawing.Color.Red);

            List<string> hitFlags = new List<string>();
            hitPosition = finalTargetPos;
            bool hasCollision = false;

            foreach (eLineOfSightFlags flag in Enum.GetValues(typeof(eLineOfSightFlags)))
            {
                if ((uint)flag == 0)
                    continue;

                if (flagsToIgnore.HasFlag(flag))
                    continue;

                bool hit = IVWorld.ProcessLineOfSight(
                    source,
                    finalTargetPos,
                    ignoreEntityPtr,
                    out IVLineOfSightResults results,
                    (uint)flag,
                    1, 1, 1, 1
                );

                if (hit)
                {
                    hasCollision = true;
                    hitFlags.Add(flag.ToString());

                    if (results.EndPosition != System.Numerics.Vector3.Zero)
                    {
                        hitPosition = results.EndPosition;

                        if (debug)
                            NativeCheckpoint.DrawCheckpoint(results.EndPosition, 0.5f, System.Drawing.Color.Blue);
                    }
                }
            }

            if (debug)
            {
                if (hasCollision)
                {
                    IVGame.ShowSubtitleMessage($"BLOCKED BY: {string.Join(", ", hitFlags)}");
                }
                else
                {
                    IVGame.ShowSubtitleMessage("Line of Sight CLEAR!");
                }
            }

            return hasCollision;
        }
        public static bool IsCinematic()
        {
            GET_CINEMATIC_CAM(out int cinematicCam);

            if (cinematicCam != 0)
                return true;

            return false;
        }
        public static bool IsExplosionNear(Vector3 pos, float radius)
        {
            int[] explosionTypes = {0,2,3,4,5,6,7,12,14};
            bool explosionNearby = explosionTypes.Any(id => IS_EXPLOSION_IN_SPHERE(id, pos, radius));

            return explosionNearby;
        }

        //private const uint SET_CHAR_MOVEMENT_ANIMS_BLOCKED_HASH = 879448039;

        //public static void SetCharMovementAnimsBlocked(
        //    int charHandle,
        //    bool blocked)
        //{
        //    IVNativeContext context = IVNativeContext.AllocateNew();

        //    try
        //    {
        //        context.Push(charHandle);
        //        context.Push(blocked);

        //        IVNativeInvoke.Invoke(
        //            SET_CHAR_MOVEMENT_ANIMS_BLOCKED_HASH,
        //            context);
        //    }
        //    finally
        //    {
        //        context.Dispose();
        //    }
        //}

        //private const uint GET_CHAR_MOVEMENT_ANIMS_BLOCKED_HASH = 287910921;

        //public static bool GetCharMovementAnimsBlocked(int charHandle)
        //{
        //    using (IVNativeContext context = IVNativeContext.AllocateNew())
        //    {
        //        context.Push(charHandle);

        //        IVNativeInvoke.Invoke(
        //            GET_CHAR_MOVEMENT_ANIMS_BLOCKED_HASH,
        //            context);

        //        context.GetResult(out bool blocked);
        //        return blocked;
        //    }
        //}
        
        public static bool CanCharSeeChar(this IVPed source, int targetPed, float sourcePedViewDistance = 50f, float sourcePedFOV = 90f)
        {
            if (source == null)
                return false;

            if (targetPed <= 0)
                return false;

            if (!source.Exists())
                return false;

            if (!DOES_CHAR_EXIST(targetPed))
                return false;

            GET_CHAR_COORDINATES(targetPed, out Vector3 targetPos);

            Vector3 sourcePos;
            float sourceHeading;
            if (source.IsInVehicle())
            {
                GET_CAR_CHAR_IS_USING(source.GetHandle(), out int sourceCar);
                IVVehicle vehicle = NativeWorld.GetVehicleInstanceFromHandle(sourceCar);

                if (vehicle == null || !vehicle.Exists())
                    return false;

                //IVPed targetPedPed = NativeWorld.GetPedInstanceFromHandle(targetPed);
                //if (targetPedPed.IsInVehicle())
                //{
                //    //return HAS_CHAR_SPOTTED_CHAR(source.GetHandle(), targetPed);
                //}
                sourcePos = vehicle.Matrix.Pos;
                sourcePos.Z += 1.0f;  
                sourceHeading = vehicle.GetHeading();
            }
            else
            {
                sourcePos = source.Matrix.Pos;
                sourcePos.Z += 0.8f;
                sourceHeading = source.GetHeading();
            }

            targetPos.Z += 0.8f;

            Vector3 toTarget = targetPos - sourcePos;

            if (toTarget.Length() > sourcePedViewDistance)
                return false;

            toTarget = Vector3.Normalize(toTarget);

            float angle = (float)Math.Acos(
                Vector3.Dot(
                    Helper.HeadingToDirection(sourceHeading),
                    toTarget));

            if (angle * (180f / Math.PI) > sourcePedFOV * 0.5f)
                return false;

            //NativeCheckpoint.DrawCheckpoint(sourcePos, 2f, Color.Blue);
            //NativeCheckpoint.DrawCheckpoint(targetPos, 2f, Color.Red);
            return !IVWorld.ProcessLineOfSight(sourcePos, targetPos, out _, 1u);
        }
        public static List<int> GetBlipsByTypes(IEnumerable<int> types)
        {
            List<int> matchedBlipIds = new List<int>();

            foreach (int type in types)
            {
                int blipId = GET_FIRST_BLIP_INFO_ID(type);

                while (blipId != 0)
                {
                    if (DOES_BLIP_EXIST(blipId))
                    {
                        matchedBlipIds.Add(blipId);
                    }

                    blipId = GET_NEXT_BLIP_INFO_ID(type);
                }
            }

            return matchedBlipIds;
        }

        public static bool IsLocationSameIsland(Vector3 source, Vector3 target)
        {
            var sourceIsland = GET_MAP_AREA_FROM_COORDS(source);
            var targetIsland = GET_MAP_AREA_FROM_COORDS(target);

            var sameIsland = sourceIsland == targetIsland;

            return sameIsland;
        }
        public static List<int> GetAllBlipsOnMap(int maxBlipType = 150)
        {
            List<int> allBlipIds = new List<int>();

            for (int type = 0; type <= maxBlipType; type++)
            {
                int blipId = GET_FIRST_BLIP_INFO_ID(type);

                while (blipId != 0)
                {
                    if (DOES_BLIP_EXIST(blipId))
                    {
                        allBlipIds.Add(blipId);
                    }

                    blipId = GET_NEXT_BLIP_INFO_ID(type);
                }
            }

            return allBlipIds;
        }

        public static bool CanCharSeeVehicle(this IVPed source, IVVehicle targetVehicle, float sourcePedViewDistance = 50f, float sourcePedFOV = 90f)
        {
            if (source == null || !source.Exists() || targetVehicle == null || !targetVehicle.Exists())
                return false;

            Vector3 sourcePos = source.Matrix.Pos;
            sourcePos.Z += 0.8f;
            float sourceHeading = source.GetHeading();

            Vector3 targetPos = targetVehicle.Matrix.Pos;
            targetPos.Z += 0.5f; 

            Vector3 toTarget = targetPos - sourcePos;

            if (toTarget.Length() > sourcePedViewDistance)
                return false;

            toTarget = Vector3.Normalize(toTarget);

            float angle = (float)Math.Acos(
                Vector3.Dot(
                    Helper.HeadingToDirection(sourceHeading),
                    toTarget));

            if (angle * (180f / (float)Math.PI) > sourcePedFOV * 0.5f)
                return false;

            return !IVWorld.ProcessLineOfSight(sourcePos, targetPos, out _, 1u);
        }

        public static bool TryGetScreenPosition(Vector3 worldPos, out Vector2 screenPos)
        {
            screenPos = Vector2.Zero;

            //GET_GAME_CAM(out int cam);

            //if (!CAM_IS_SPHERE_VISIBLE(
            //    cam,
            //    worldPos.X,
            //    worldPos.Y,
            //    worldPos.Z,
            //    1f))
            //{
            //    return false;
            //}

            GET_GAME_VIEWPORT_ID(out int viewport);

            GET_VIEWPORT_POSITION_OF_COORD(
                worldPos.X,
                worldPos.Y,
                worldPos.Z,
                viewport,
                out float pixelX,
                out float pixelY
            );

            GET_SCREEN_RESOLUTION(out int screenWidth, out int screenHeight);

            if (screenWidth <= 0 || screenHeight <= 0)
                return false;

            screenPos = new Vector2(
                pixelX / screenWidth,
                pixelY / screenHeight
            );

            return true;
        }
        public static IVCam FindCamByType(eCamType camType)
        {
            IVPool camPool = IVPools.GetCameraPool();
            for (int i = 0; i < camPool.Count; i++)
            {
                UIntPtr ptr = camPool.Get(i);
                if (ptr != UIntPtr.Zero)
                {
                    IVCam cam = IVCam.FromUIntPtr(ptr);
                    if (cam != null)
                    {
                        IVCam targetCam = cam.GetCamOfType((int)camType, 0);
                        if (targetCam != null)
                        {
                            return targetCam;
                        }
                    }
                }
            }
            return null;
        }

        public static IVMatrix GetCamMatrix(eCamType camType)
        {
            IVCam targetCam = FindCamByType(camType);
            if (targetCam != null)
            {
                return targetCam.Matrix;
            }

            return default(IVMatrix); 
        }

        public static void SetCamMatrix(eCamType camType, IVMatrix newMatrix)
        {
            IVCam targetCam = FindCamByType(camType);
            if (targetCam != null)
            {
                targetCam.Matrix = newMatrix;
            }
        }

        public static void SetCamMatrix(eCamType camType, Vector3 position, Vector3 direction)
        {
            IVCam targetCam = FindCamByType(camType);
            if (targetCam != null)
            {
                Vector3 worldUp = new Vector3(0f, 0f, 1f);
                Vector3 camRight = Vector3.Normalize(Vector3.Cross(direction, worldUp));
                Vector3 camUp = Vector3.Normalize(Vector3.Cross(camRight, direction));

                IVMatrix mat = targetCam.Matrix;
                mat.SetPosition(position);
                mat.SetRight(camRight);
                mat.SetForward(direction);
                mat.SetUp(camUp);
                targetCam.Matrix = mat;
            }
        }
    }
}

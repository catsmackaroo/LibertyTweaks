using CCL.GTAIV;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System.Numerics;
using System;
using System.Linq;
using DocumentFormat.OpenXml.Office2010.PowerPoint;

namespace LibertyTweaks
{
    internal class Impound
    {
        private static List<CoordLocation> ImpoundLocations = new List<CoordLocation>();
        private static bool shouldImpound = false;

        public static void Init()
        {
            ImpoundLocations = CoordLocationLoader.LoadFromFile(
                @"IVSDKDotNet\scripts\LibertyTweaks\PersonalVehicles\ImpoundLocations.txt",
                message => Main.Log(message));
            Main.Log($"Loaded {ImpoundLocations.Count} impound locations from file.");
        }

        public static CoordLocation GetNearestImpoundLocation(Vector3 position)
        {
            return CoordLocationLoader.GetNearestLocation(position, ImpoundLocations);
        }
        public static CoordLocation GetRandomNearbyImpoundLocation(Vector3 position, float maxDistance = 50f)
        {
            var nearby = ImpoundLocations
                .Where(loc => Vector3.Distance(position, loc.ToVector3()) <= maxDistance)
                .ToList();

            if (nearby.Count == 0)
                return null;

            var random = new Random();
            int index = random.Next(nearby.Count);
            return nearby[index];
        }

        public static void Tick()
        {
            if (PersonalVehicleHandler.TrackedVehicle.GetHandle() != 0)
            {
                if (CanCarBeImpounded())
                {
                    shouldImpound = true;
                }
                if (shouldImpound && !IS_PLAYER_BEING_ARRESTED() && !IS_PLAYER_DEAD(Main.PlayerIndex))
                {
                    CoordLocation impoundLocation = GetNearestImpoundLocation(Main.PlayerPos);
                    if (impoundLocation != null)
                    {
                        var car = PersonalVehicleHandler.TrackedVehicle.GetHandle();
                        PersonalVehicleHandler.TrackedVehicle.Teleport(impoundLocation.ToVector3(), false, true);
                        PersonalVehicleHandler.TrackedVehicle.SetHeading(impoundLocation.Heading);
                        SET_CAR_ON_GROUND_PROPERLY(car);
                        LOCK_CAR_DOORS(car, 7);
                        SET_CAR_ENGINE_ON(car, false, false);
                        CLOSE_ALL_CAR_DOORS(car);

                        FIND_STREET_NAME_AT_POSITION(impoundLocation.ToVector3().X, impoundLocation.ToVector3().Y, impoundLocation.ToVector3().Z, out uint strHash1, out uint strHash2);
                        var name = GET_STRING_FROM_HASH_KEY(strHash1);
                        Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(3), "Main", () =>
                        {
                            Main.TryShowMessage($"Your tracked vehicle has been impounded at the {name} Police Station.");
                            SET_CAR_ON_GROUND_PROPERLY(car);
                        });
                    }
                    TrackedVehicle.CurrentVehicleData.IsImpounded = true;
                    shouldImpound = false;
                }

                if (PersonalVehicleHandler.TrackedVehicle.GetHandle() != 0 && TrackedVehicle.CurrentVehicleData.IsImpounded)
                {
                    var distance = Vector3.Distance(Main.PlayerPos, PersonalVehicleHandler.TrackedVehicle.Matrix.Pos);

                    if (distance < 5)
                    {
                        if (Main.PlayerWantedLevel < 2)
                        {
                            ALTER_WANTED_LEVEL(Main.PlayerIndex, 2);
                            APPLY_WANTED_LEVEL_CHANGE_NOW(Main.PlayerIndex);
                            TrackedVehicle.CurrentVehicleData.IsImpounded = false;
                        }
                    }
                }

                if (TrackedVehicle.vehBlip != null && TrackedVehicle.vehBlip.IsValid)
                {
                    if (TrackedVehicle.CurrentVehicleData.IsImpounded)
                    {
                        TrackedVehicle.vehBlip.Color = IVSDKDotNet.Enums.eBlipColor.BLIP_COLOR_RED;
                    }
                    else
                    {
                        TrackedVehicle.vehBlip.Color = IVSDKDotNet.Enums.eBlipColor.BLIP_COLOR_WHITE;
                    }
                }
            }
        }
        private static bool CanCarBeImpounded()
        {
            if (TrackedVehicle.CurrentVehicleData.IsImpounded)
                return false;

            if (Main.HasDied && Main.PlayerWantedLevel > 0 && Vector3.Distance(Main.PlayerPos, PersonalVehicleHandler.TrackedVehicle.Matrix.Pos) < 500f)
                return true;

            if (Main.HasBeenArrested)
                return true;

            return false;
        }
    }
}

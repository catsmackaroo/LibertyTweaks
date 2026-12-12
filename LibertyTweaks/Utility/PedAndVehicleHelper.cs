using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class PedAndVehicleHelper
    {
        public static Dictionary<UIntPtr, int> PedHandles { get; private set; } = new Dictionary<UIntPtr, int>();
        public static Dictionary<UIntPtr, int> VehHandles { get; private set; } = new Dictionary<UIntPtr, int>();

        public static readonly HashSet<uint> AnyGang = new HashSet<uint>
        {
            (uint)ePedType.PED_TYPE_ALBANIAN_GANG,
            (uint)ePedType.PED_TYPE_GANG_AFRICAN_AMERICAN,
            (uint)ePedType.PED_TYPE_GANG_CHINESE_JAPANESE,
            (uint)ePedType.PED_TYPE_GANG_IRISH_GANG,
            (uint)ePedType.PED_TYPE_GANG_JAMAICAN,
            (uint)ePedType.PED_TYPE_GANG_KOREAN,
            (uint)ePedType.PED_TYPE_GANG_PUERTO_RICAN,
            (uint)ePedType.PED_TYPE_GANG_RUSSIAN_GANG
        };

        public static readonly HashSet<uint> AnyCop = new HashSet<uint>
        {
            3924571768,
            4111764146,
            2776029317,
            3290204350,
            3295460374,
            4205665177,
            2776029317
        };
        public static void GrabAllPeds()
        {
            PedHandles.Clear();

            IVPool pedPool = IVPools.GetPedPool();
            for (int i = 0; i < pedPool.Count; i++)
            {
                UIntPtr ptr = pedPool.Get(i);

                if (ptr != UIntPtr.Zero && ptr != Main.PlayerPed.GetUIntPtr())
                {
                    int pedHandle = (int)pedPool.GetIndex(ptr);
                    
                    if (DOES_CHAR_EXIST(pedHandle))
                        PedHandles[ptr] = pedHandle;
                    else if (PedHandles.ContainsKey(ptr))
                        PedHandles.Remove(ptr);
                }
            }
        }
        public static void GrabAllVehicles()
        {
            VehHandles.Clear();

            IVPool vehPool = IVPools.GetVehiclePool();
            for (int i = 0; i < vehPool.Count; i++)
            {
                UIntPtr ptr = vehPool.Get(i);

                if (ptr != UIntPtr.Zero)
                {
                    int vehHandle = (int)vehPool.GetIndex(ptr);

                    if (DOES_VEHICLE_EXIST(vehHandle))
                        VehHandles[ptr] = vehHandle;
                    else if (VehHandles.ContainsKey(ptr))
                        VehHandles.Remove(ptr);
                }
            }
        }

        public static bool IsUsingPhone(int pedHandle)
        {
            if (IS_CHAR_PLAYING_ANIM(pedHandle, "cellphone", "cellphone_in"))
                return true;

            if (IS_CHAR_PLAYING_ANIM(pedHandle, "cellphone", "cellphone_out"))
                return true;

            if (IS_CHAR_PLAYING_ANIM(pedHandle, "cellphone", "cellphone_text"))
                return true;

            if (IS_CHAR_PLAYING_ANIM(pedHandle, "cellphone", "cell_text_to_ear"))
                return true;

            return false;
        }
        public static int GetActivePedsCount(Vector3 playerPos, float radius, bool combatPedsOnly, bool includeAllies)
        {
            int count = 0;

            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                int handle = kvp.Value;

                if (!DOES_CHAR_EXIST(handle) || IS_CHAR_DEAD(handle))
                    continue;

                if (combatPedsOnly && !IS_PED_IN_COMBAT(handle))
                    continue;

                if (!includeAllies && IS_PED_IN_GROUP(handle))
                    continue;

                GET_CHAR_COORDINATES(handle, out Vector3 pedPos);
                float distance = Vector3.Distance(playerPos, pedPos);

                if (distance <= radius)
                {
                    count++;
                }
            }

            return count;
        }
        private static readonly Random rng = new Random();

        /// <summary>
        /// Spawns a vehicle near the player, outside of camera view. Then, return a vehicle handle.
        /// </summary>
        /// <returns></returns>
        public static bool SpawnVehicleNearby(NativeCamera cam, uint vehicleModel, out int vehicleHandle)
        {
            vehicleHandle = 0;
            int maxAttempts = 5;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                var range = Main.GenerateRandomNumberFloat(50f, 150f);
                Vector3 worldUp = Vector3.UnitZ;
                Vector3 behind = -cam.Direction;
                Vector3 right = Vector3.Normalize(Vector3.Cross(cam.Direction, worldUp));
                Vector3 left = -right;
                Vector3[] directions = new[] { behind, left, right };
                Vector3 chosenDirection = directions[rng.Next(directions.Length)];
                Vector3 spawnPos = cam.Position + chosenDirection * range;

                GET_CLOSEST_CAR_NODE(spawnPos.X, spawnPos.Y, spawnPos.Z, out float x, out float y, out float z);

                if (x == 0 && y == 0 && z == 0)
                    continue; // Try again

                if (!HAS_MODEL_LOADED((int)vehicleModel))
                {
                    REQUEST_MODEL((int)vehicleModel);
                    return false;
                }

                CREATE_CAR((int)vehicleModel, x, y, z, out vehicleHandle, false);
                SUPPRESS_CAR_MODEL(vehicleModel);
                return vehicleHandle != 0;
            }
            return false;
        }

        private static readonly Dictionary<int, uint> previousVehicleHealths = new Dictionary<int, uint>();

        /// <summary>B
        /// Returns a dictionary of vehicles and their damage amount if they have taken significant damage since the last check.
        /// </summary>
        public static Dictionary<IVVehicle, int> GetVehiclesWithSignificantDamageWithAmount(int damageThreshold = 50)
        {
            Dictionary<IVVehicle, int> damagedVehicles = new Dictionary<IVVehicle, int>();

            foreach (var kvp in VehHandles)
            {
                int vehHandle = kvp.Value;
                IVVehicle vehicle = NativeWorld.GetVehicleInstanceFromHandle(vehHandle);
                if (vehicle == null)
                    continue;

                GET_CAR_HEALTH(vehHandle, out uint currentHealth);

                if (previousVehicleHealths.TryGetValue(vehHandle, out uint prevHealth))
                {
                    int damage = (int)(prevHealth - currentHealth);
                    if (damage > damageThreshold)
                    {
                        damagedVehicles[vehicle] = damage;
                    }
                }

                previousVehicleHealths[vehHandle] = currentHealth;
            }

            return damagedVehicles;
        }

        private static readonly string[] animGroups = new string[]
        {
            "veh@base", "veh@bike_chopper", "veh@bike_dirt", "veh@bike_freeway", "veh@bike_scooter", "veh@bike_spt",
            "veh@boat_speed", "veh@boat_stand_big", "veh@boat_standing", "veh@bus", "veh@cabclear", "veh@busted_low",
            "veh@busted_std", "veh@busted_truck", "veh@busted", "veh@busted_open", "veh@drivebyarutig", "veh@drivebybike_chop",
            "veh@drivebybike_dirt", "veh@drivebybike_free", "veh@drivebybike_spt", "veh@drivebyboat_big", "veh@drivebyboat_snd",
            "veh@drivebyboat_speed", "veh@drivebycar_std", "veh@drivebycar", "veh@drivebyhi", "veh@drivebylow",
            "veh@drivebylow_conv", "veh@drivebytruck", "veh@drivebyvan", "veh@heli_annih", "veh@helicopter_x_h", "veh@low",
            "veh@low_conv", "veh@low_hi1_hi2", "veh@low_hi2_hi2", "veh@low_hi3_hi3", "veh@low_hi4_hi4", "veh@low_inf",
            "veh@low_jack_pistol", "veh@low_jack_rifle", "veh@low_jack_rpg", "veh@low_le1_ri1", "veh@low_le2_ri2",
            "veh@low_lu1_ri1", "veh@low_lu2_ri2", "veh@low_lo1_lo1", "veh@low_xx_lo1", "veh@std", "veh@std_conv",
            "veh@std_dfpad", "veh@std_hi1_hi1", "veh@std_jack_pistol", "veh@std_jack_pistold", "veh@std_jack_rifle",
            "veh@std_jack_rifled", "veh@std_jack_rpg", "veh@std_jack_unarmb", "veh@std_jack_unarmed", "veh@std_lo1_lo1",
            "veh@std_lo2_lo2", "veh@std_lo3_lo3", "veh@std_lo4_lo4", "veh@std_lo5_lo5", "veh@std_ri1_lo1", "veh@std_ri2_lo2",
            "veh@std_ri3_lo3", "veh@std_stand", "veh@train", "veh@truck_jack_pistol", "veh@truck_jack_rifle",
            "veh@truck_jack_rpg", "veh@truck_lo1_lo1", "veh@truck_phantom", "veh@van", "veh@van_ba1", "veh@van_fo1_fo1",
            "veh@van_fo2_fo2", "veh@van_hi1_hi1", "veh@van_jack_pistol", "veh@van_jack_rifle", "veh@van_jack_unarmed",
            "veh@van_le1_ri1", "veh@van_ri1_le1", "veh@van_ri2_le2", "veh@van_ri3_le3"
        };
        private static readonly string[] animNames = new string[]
        {
            "d_close_in_ds", "d_close_in_ps", "d_close_out_ds", "d_close_out_ds_angry", "d_close_out_ps",
            "get_out_ds", "get_out_jacked_ds", "get_out_ps", "hotwire", "jack_driver_ds", "jack_driver_ds_e",
            "jack_driver_ps", "jump_out_ds", "jump_out_ps", "shuffle_seat_ds", "shuffle_seat_ps", "die_ds", "die_horn_ds",
            "die_ps", "get_in_ds", "get_in_ps", "get_out_ds", "get_out_ps",
        };

        public static bool IsInCarProper(IVPed ped)
        {
            if (ped == null || !ped.Exists())
                return false;

            if (!IS_CHAR_IN_ANY_CAR(ped.GetHandle()))
                return false;

            if (IS_CHAR_IN_ANY_TRAIN(ped.GetHandle()))
                return false;

            int pedHandle = ped.GetHandle();
            foreach (var group in animGroups)
            {
                foreach (var name in animNames)
                {
                    if (IS_CHAR_PLAYING_ANIM(pedHandle, group, name))
                        return false;
                }
            }

            GET_CAR_CHAR_IS_USING(pedHandle, out int vehicleHandle);
            var vehicle = NativeWorld.GetVehicleInstanceFromHandle(vehicleHandle);
            if (vehicle == null || vehicle.IsDead())
                return false;

            if (vehicle.EngineRPM == 0)
                return false;

            return true;
        }
        //private static Dictionary<int, uint> previousPedVehicleHealth = new Dictionary<int, uint>();

        //public static (int pedDamageAmount, int pedDamageLevel, float pedNormalizedDamage) GetPedVehicleDamage()
        //{
        //    int totalDamageAmount = 0;
        //    int maxDamageLevel = 0;
        //    float normalizedDamage = 0f;

        //    foreach (var kvp in PedHelper.CamHandles)
        //    {
        //        int vehHandle = kvp.Value;

        //        GET_CAR_HEALTH(vehHandle, out uint currentHealth);

        //        if (!previousPedVehicleHealth.TryGetValue(vehHandle, out uint previousHealth))
        //        {
        //            previousPedVehicleHealth[vehHandle] = currentHealth;
        //            continue;
        //        }

        //        if (currentHealth < previousHealth)
        //        {
        //            int damageAmount = (int)(previousHealth - currentHealth);
        //            float vehicleNormalizedDamage = CommonHelpers.Clamp((float)damageAmount / 500f, 0f, 1f);

        //            int damageLevel = 0;
        //            if (damageAmount > 450) damageLevel = 4;
        //            else if (damageAmount > 250) damageLevel = 3;
        //            else if (damageAmount > 100) damageLevel = 2;
        //            else if (damageAmount > 0) damageLevel = 1;

        //            totalDamageAmount += damageAmount;
        //            normalizedDamage = Math.Max(normalizedDamage, vehicleNormalizedDamage);
        //            maxDamageLevel = Math.Max(maxDamageLevel, damageLevel);
        //        }

        //        previousPedVehicleHealth[vehHandle] = currentHealth;
        //    }

        //    return (totalDamageAmount, maxDamageLevel, normalizedDamage);
        //}

        //public static bool ActivePedsMeetsCombatThreshold(Vector3 playerPos, float radius, int threshold)
        //{
        //    int count = 0;

        //    foreach (var kvp in PedHelper.PedHandles)
        //    {
        //        int handle = kvp.Value;

        //        if (!DOES_CHAR_EXIST(handle) || IS_CHAR_DEAD(handle) || !IS_PED_IN_COMBAT(handle))
        //            continue;

        //        GET_CHAR_COORDINATES(handle, out Vector3 pedPos);
        //        if (Vector3.Distance(playerPos, pedPos) <= radius)
        //        {
        //            count++;
        //            // If the count meets the threshold, return true immediately
        //            if (count >= threshold)
        //                return true;
        //        }

        //        IVGame.ShowSubtitleMessage(count.ToString() + " " + Killcam.thresholdMet.ToString());
        //    }

        //    return false; 
        //}

    }
}

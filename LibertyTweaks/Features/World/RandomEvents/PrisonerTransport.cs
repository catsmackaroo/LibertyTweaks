using System.Collections.Generic;
using System.Numerics;
using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class PrisonerTransport
    {
        private static bool enable;
        private static bool successfullySpawned = false;

        private static Vector3 spawnLocation = Vector3.Zero;
        private static float spawnHeading = 0f;
        private static List<int> searchedVehicles = new List<int>();

        private static int tickCounter = 0;
        private static int _Chance = 30;

        private enum TransportState
        {
            Idle,
            PreloadingModels,
            WaitingForModels,
            Spawning
        }

        private static TransportState state = TransportState.Idle;

        private static readonly uint[] requiredModels =
        {
            //PSTOCKADE
            2394394458,
            //M_Y_SWAT
            3290204350,
            //M_Y_PRISON
            2618029516
        };

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            Section = section;
            enable = settings.GetBoolean(section, "Random Events - Prisoner Transport", false);
            _Chance = settings.GetInteger(section, "Random Events - Prisoner Transport Chance", 30);

            searchedVehicles.Clear();
            state = TransportState.Idle;

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable || successfullySpawned)
                return;

            if (IVTheScripts.IsPlayerOnAMission())
                return;

            if (Main.PlayerWantedLevel > 0)
                return;

            if (++tickCounter % 10 == 0)
                ScanForCandidateVehicle();

            switch (state)
            {
                case TransportState.PreloadingModels:
                    RequestModels();
                    state = TransportState.WaitingForModels;
                    break;

                case TransportState.WaitingForModels:
                    if (AllModelsLoaded())
                        state = TransportState.Spawning;
                    break;

                case TransportState.Spawning:
                    SpawnTransport();
                    state = TransportState.Idle;
                    break;
            }
        }

        private static void ScanForCandidateVehicle()
        {
            foreach (var kvp in PedAndVehicleHelper.VehHandles)
            {
                int carHandle = kvp.Value;

                if (carHandle == 0) continue;
                var car = NativeWorld.GetVehicleInstanceFromHandle(carHandle);

                if (!car.Exists()) continue;
                GET_DRIVER_OF_CAR(carHandle, out var driver);
                if (driver == 0)
                    continue;

                if (car == null || !car.Exists() || car.Matrix.Pos == Vector3.Zero)
                {
                    searchedVehicles.Remove(carHandle);
                    continue;
                }

                if (searchedVehicles.Contains(carHandle))
                    continue;

                if (!IS_EMERGENCY_SERVICES_VEHICLE(carHandle))
                {
                    searchedVehicles.Add(carHandle);
                    continue;
                }

                if (IS_CHAR_IN_ANY_HELI(driver))
                {
                    searchedVehicles.Add(carHandle);
                    continue;
                }

                var rng = Main.GenerateRandomNumber(0, 99);

                if (rng < _Chance)
                {
                    if (!IS_PED_A_MISSION_PED(driver))
                    {
                        GET_CAR_SPEED(carHandle, out float speed);
                        if (DOES_CHAR_EXIST(driver) && DOES_VEHICLE_EXIST(carHandle))
                        {
                            GET_CAR_COORDINATES(carHandle, out spawnLocation);
                            GET_CAR_HEADING(carHandle, out spawnHeading);
                            DELETE_CHAR(ref driver);
                            DELETE_CAR(ref carHandle);

                            state = TransportState.PreloadingModels;
                            return;
                        }
                    }
                }
                else
                {
                    searchedVehicles.Add(carHandle);
                }
            }
        }

        private static void RequestModels()
        {
            foreach (var model in requiredModels)
                REQUEST_MODEL((int)model);

            REQUEST_ANIMS("move_m@h_cuffed");
        }

        private static bool AllModelsLoaded()
        {
            foreach (var model in requiredModels)
                if (!HAS_MODEL_LOADED((int)model))
                    return false;

            return true;
        }

        private static void SpawnTransport()
        {
            if (spawnLocation == Vector3.Zero)
                return;

            NativeWorld.SpawnVehicle("PSTOCKADE", spawnLocation, out int pStockade, false);

            NativeWorld.SpawnPed("m_y_swat", spawnLocation, out int driver, false);
            NativeWorld.SpawnPed("m_y_swat", spawnLocation, out int passenger, false);
            NativeWorld.SpawnPed("m_y_prison", spawnLocation, out int prisoner1, false);
            NativeWorld.SpawnPed("m_y_prison", spawnLocation, out int prisoner2, false);

            WARP_CHAR_INTO_CAR(driver, pStockade);
            WARP_CHAR_INTO_CAR_AS_PASSENGER(passenger, pStockade, 0);
            WARP_CHAR_INTO_CAR_AS_PASSENGER(prisoner2, pStockade, 1);
            WARP_CHAR_INTO_CAR_AS_PASSENGER(prisoner1, pStockade, 2);

            _TASK_CAR_DRIVE_WANDER(driver, pStockade, 10f, (int)eDrivingStyle.DRIVING_STYLE_NORMAL);

            GIVE_WEAPON_TO_CHAR(driver, (int)eWeaponType.WEAPON_MP5, 100, true);
            GIVE_WEAPON_TO_CHAR(passenger, (int)eWeaponType.WEAPON_MP5, 100, true);

            SET_ANIM_GROUP_FOR_CHAR(prisoner1, "move_m@h_cuffed");
            SET_ANIM_GROUP_FOR_CHAR(prisoner2, "move_m@h_cuffed");

            SET_CAR_HEADING(pStockade, spawnHeading);

            //IVGame.ShowSubtitleMessage("Prisoner transport spawned!");

            successfullySpawned = true;
            spawnLocation = Vector3.Zero;
        }
    }
}

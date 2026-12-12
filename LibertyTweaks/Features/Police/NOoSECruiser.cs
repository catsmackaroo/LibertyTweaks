using System.Collections.Generic;
using System.Numerics;
using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class NOoSECruiser
    {
        private static bool enable;

        private static Vector3 spawnLocation = Vector3.Zero;
        private static float spawnHeading = 0f;
        private static List<int> searchedVehicles = new List<int>();

        private static int tickCounter = 0;
        private static int _Chance = 50;
        private static int _starsSpawnAt = 5;

        private enum CruiserState
        {
            Idle,
            PreloadingModels,
            WaitingForModels,
            Spawning
        }

        private static CruiserState state = CruiserState.Idle;

        private static readonly uint[] requiredModels =
        {
            //PSTOCKADE
            148777611,
            //M_Y_SWAT
            3290204350
        };

        private static uint POLICE = 2046537925;
        private static uint POLICE2 = 2667966721;

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            Section = section;
            enable = settings.GetBoolean(section, "NOoSE Cruisers", false);
            _Chance = settings.GetInteger(section, "NOoSE Cruisers Chance", 30);
            _starsSpawnAt = settings.GetInteger(section, "NOoSE Cruisers Wanted Level", 5);

            searchedVehicles.Clear();
            state = CruiserState.Idle;

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;
            if (IVTheScripts.IsPlayerOnAMission())  
                return;

            if (Main.PlayerWantedLevel < _starsSpawnAt) return;

            if (++tickCounter % 10 == 0)
                ScanForCandidateVehicle();

            switch (state)
            {
                case CruiserState.PreloadingModels:
                    RequestModels();
                    state = CruiserState.WaitingForModels;
                    break;

                case CruiserState.WaitingForModels:
                    if (AllModelsLoaded())
                        state = CruiserState.Spawning;
                    break;

                case CruiserState.Spawning:
                    SpawnTransport();
                    state = CruiserState.Idle;
                    break;
            }
        }

        private static void ScanForCandidateVehicle()
        {
            foreach (var kvp in PedAndVehicleHelper.VehHandles)
            {
                int carHandle = kvp.Value;

                GET_DRIVER_OF_CAR(carHandle, out var driver);
                if (driver == 0)
                    continue;

                var car = NativeWorld.GetVehicleInstanceFromHandle(carHandle);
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

                if (!IS_CAR_MODEL(carHandle, POLICE) && !IS_CAR_MODEL(carHandle, POLICE2))
                {
                    searchedVehicles.Add(carHandle);
                    continue;
                }

                if (IS_CHAR_DEAD(driver))
                {
                    searchedVehicles.Add(carHandle);
                    continue;
                }

                var rng = Main.GenerateRandomNumber(0, 99);
                if (rng < _Chance)
                {
                    searchedVehicles.Add(carHandle);
                    continue;
                }

                if (!IS_PED_A_MISSION_PED(driver))
                {
                    GET_CAR_COORDINATES(carHandle, out spawnLocation);
                    GET_CAR_HEADING(carHandle, out spawnHeading);
                    DELETE_CHAR(ref driver);
                    DELETE_CAR(ref carHandle);

                    state = CruiserState.PreloadingModels;
                    return;
                }
            }
        }

        private static void RequestModels()
        {
            foreach (var model in requiredModels)
                REQUEST_MODEL((int)model);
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

            NativeWorld.SpawnVehicle("NOOSE", spawnLocation, out int nooseCruiser, false);

            NativeWorld.SpawnPed("m_y_swat", spawnLocation, out int driver, false);
            NativeWorld.SpawnPed("m_y_swat", spawnLocation, out int passenger, false);
            NativeWorld.SpawnPed("m_y_swat", spawnLocation, out int passenger2, false);
            NativeWorld.SpawnPed("m_y_swat", spawnLocation, out int passenger3, false);

            WARP_CHAR_INTO_CAR(driver, nooseCruiser);
            WARP_CHAR_INTO_CAR_AS_PASSENGER(passenger, nooseCruiser, 0);
            WARP_CHAR_INTO_CAR_AS_PASSENGER(passenger3, nooseCruiser, 1);
            WARP_CHAR_INTO_CAR_AS_PASSENGER(passenger2, nooseCruiser, 2);

            GIVE_WEAPON_TO_CHAR(driver, (int)eWeaponType.WEAPON_MP5, 100, true);
            GIVE_WEAPON_TO_CHAR(passenger, (int)eWeaponType.WEAPON_MP5, 100, true);
            GIVE_WEAPON_TO_CHAR(passenger2, (int)eWeaponType.WEAPON_MP5, 100, true);
            GIVE_WEAPON_TO_CHAR(passenger3, (int)eWeaponType.WEAPON_MP5, 100, true);

            SET_CAR_HEADING(nooseCruiser, spawnHeading);

            //IVGame.ShowSubtitleMessage("Cruiser spawned!");

            spawnLocation = Vector3.Zero;
        }
    }
}

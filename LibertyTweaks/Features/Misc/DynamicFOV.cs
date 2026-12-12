using CCL.GTAIV;
using DocumentFormat.OpenXml.EMMA;
using IVSDKDotNet;
using IVSDKDotNet.Attributes;
using System;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    [ShowStaticFieldsInInspector]
    internal class DynamicFOV
    {
        public static bool enable;
        private static bool scaleWithAlignment;
        private static float targetFOV = 1.0f;
        private static float currentFOV = 1.0f;
        private static float lerpSpeed = 0.05f;
        private static float defaultLerpSpeed = 0.05f;
        private static float allRoundMultiplier = 1.0f;

        public static float MaxFOV { get; private set; }
        public static float MinFOV { get; private set; }
        public static float FOVInCombatOnFoot { get; private set; }
        public static float FOVInCombatInCar { get; private set; }
        public static float FOVInCombatInCarMax { get; private set; }
        public static float FOVInCombatInterior { get; private set; }
        public static float FOVOnFoot { get; private set; }
        public static float FOVOnFootDucked { get; private set; }
        public static float FOVOnFootSprinting { get; private set; }
        public static float FOVOnFootAiming { get; private set; }
        public static float FOVOnFootGunEquipped { get; private set; }
        public static float FOVOnFootWeaponSwapSlowTime { get; private set; }
        public static float FOVInCar { get; private set; }
        public static float FOVSpeedScale { get; private set; }
        public static float FOVInCarInAir { get; private set; }
        public static float FOVInCarInAirMax { get; private set; }
        public static float FOVInCarRev { get; private set; }
        public static float FOVSkidding { get; private set; }
        public static float FOVInBoat { get; private set; }
        public static float FOVInHeli { get; private set; }
        public static float FOVInterior { get; private set; }
        public static float FOVKillcam { get; private set; }
        public static float FOVBlindfire { get; private set; }
        public static float FOVCinematic { get; private set; }
        public static float FOVFirstPerson { get; private set; }
        public static bool FOVDriveBy { get; private set; }
        public static float FOVDriveByMultiplier { get; private set; }
        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            DynamicFOV.section = section;
            string section2 = "Extensive Settings";

            enable = settings.GetBoolean(section, "Dynamic Field of View", false);
            scaleWithAlignment = settings.GetBoolean(section, "Dynamic Field of View - Scale with Misalignment", true);

            allRoundMultiplier = settings.GetFloat(section2, "All Around Multiplier", 1.0f);
            MaxFOV = settings.GetFloat(section2, "Max General FOV", 1.35f);
            MinFOV = settings.GetFloat(section2, "Min General FOV", 0.95f);
            FOVSpeedScale = settings.GetFloat(section2, "Vehicle Speed FOV Scale", 175.0f);
            FOVInCombatOnFoot = settings.GetFloat(section2, "In Combat - On Foot", 1.035f);
            FOVInCombatInCar = settings.GetFloat(section2, "In Combat - In Car", 1.045f);
            FOVInCombatInCarMax = settings.GetFloat(section2, "In Combat - In Car Max", 1.40f);
            FOVInCombatInterior = settings.GetFloat(section2, "In Combat - In Interior", 1.01f);
            FOVInCar = settings.GetFloat(section2, "In Car", 1.15f);
            FOVInCarInAir = settings.GetFloat(section2, "In Car - In Air", 1.20f);
            FOVInCarInAirMax = settings.GetFloat(section2, "In Car - Air Max", 1.50f);
            FOVInCarRev = settings.GetFloat(section2, "In Car - Rev Multiplier", 0.35f);
            FOVSkidding = settings.GetFloat(section2, "In Car - Skidding", 0.95f);
            FOVInBoat = settings.GetFloat(section2, "In Boat", 1.11f);
            FOVInHeli = settings.GetFloat(section2, "In Heli", 1.0f);
            FOVInterior = settings.GetFloat(section2, "In Interior", 1.0f);
            FOVKillcam = settings.GetFloat(section2, "In Killcam", 0.9f);
            FOVBlindfire = settings.GetFloat(section2, "In Blindfire", 1.3f);
            FOVCinematic = settings.GetFloat(section2, "Cinematic Cam", 0.6f);
            FOVFirstPerson = settings.GetFloat(section2, "First Person", 0.6f);
            FOVOnFoot = settings.GetFloat(section2, "On Foot", 1.0f);
            FOVOnFootDucked = settings.GetFloat(section2, "On Foot - Ducked", 0.9f);
            FOVOnFootSprinting = settings.GetFloat(section2, "On Foot - Sprinting", 1.2f);
            FOVOnFootAiming = settings.GetFloat(section2, "On Foot - Aiming", 1.2f);
            FOVOnFootGunEquipped = settings.GetFloat(section2, "On Foot - With Gun", 1.025f);
            FOVOnFootWeaponSwapSlowTime = settings.GetFloat(section2, "On Foot - Weapon Swap Slow Time", 0.95f);
            FOVDriveByMultiplier = settings.GetFloat(section2, "Driveby Multiplier", 0.1f);
            lerpSpeed = settings.GetFloat(section2, "Speed", 0.05f);
            defaultLerpSpeed = lerpSpeed;


            if (enable)
                Main.Log($"script initialized...");
        }

        public static void Tick()
        {
            if (!enable) return;

            if (!InitialChecks()) return;

            var cam = IVCamera.TheFinalCam;
            if (Main.PlayerPed == null || cam == null) return;

            int playerPedHandle = Main.PlayerHandle;
            if (playerPedHandle == 0) return;

            ApplyDynamicFOV(playerPedHandle, cam);
        }
        private static bool InitialChecks()
        {
            if (Main.firstFrame) return false;
            if (IS_SCREEN_FADED_OUT()) return false;
            if (IS_PAUSE_MENU_ACTIVE()) return false;

            if (Main.PlayerPed == null || Main.PlayerHandle == 0) return false;

            return true;
        }
        private static bool IsDefaultFOV()
        {
            if (IS_PLAYER_CONTROL_ON(Main.PlayerIndex) == false)
                return true;

            if (IS_PLAYER_PLAYING(Main.PlayerIndex) == false)
                return true;

            if (IVWeaponInfo.GetWeaponInfo((uint)WeaponHelpers.GetCurrentWeaponType()).WeaponFlags.FirstPerson == true 
                && WeaponHelpers.IsPlayerAiming())
                return true;

            bool cutsc = HAS_CUTSCENE_FINISHED();
            if (cutsc == false)
                return true;

            return false;
        }
        private static void ApplyDynamicFOV(int playerPedHandle, IVCam cam)
        {
            if (cam == null) return;

            GET_CINEMATIC_CAM(out int cinematicCam);

            if (IsDefaultFOV())
                HandleDefaultFOV();
            else if (cinematicCam != 0)
                HandleCinematicFOV();
            else if (Killcam.enable == true && Killcam.cam.IsActive)
                HandleKillcamFOV();
            else if (Main.IsPlayerInCarProper)
                HandleVehicleFOV(playerPedHandle, PlayerHelper.IsPlayerInOrNearCombat());
            else if (IS_INTERIOR_SCENE())
                HandleInteriorFOV(PlayerHelper.IsPlayerInOrNearCombat());
            else if (IS_PLAYER_PLAYING(Main.PlayerIndex))
                HandleOnFootFOV(PlayerHelper.IsPlayerInOrNearCombat(), WeaponHelpers.GetCurrentWeaponInfo().WeaponSlot);

            if (FirstPerson.enable)
            {
                if (FirstPerson.fpCam != null && FirstPerson.fpCam.IsActive)
                    HandleFirstPersonFOV();
            }

            currentFOV = CommonHelpers.SmoothStep(currentFOV, targetFOV * allRoundMultiplier, lerpSpeed);
            cam.FOV *= currentFOV;

            //IVGame.ShowSubtitleMessage($"FOV: {cam.FOV} Target: {targetFOV}", 100);
        }
        private static void HandleVehicleFOV(int playerPedHandle, bool isInOrNearCombat)
        {
            if (IS_CHAR_IN_ANY_HELI(playerPedHandle))
            {
                targetFOV = FOVInHeli;
                return;
            }

            GET_CAR_CHAR_IS_USING(playerPedHandle, out int vehicleHandle);
            if (vehicleHandle == 0) return;
            var vehicle = NativeWorld.GetVehicleInstanceFromHandle(vehicleHandle);
            GET_CHAR_HEIGHT_ABOVE_GROUND(playerPedHandle, out float height);

            if (IS_CHAR_IN_ANY_BOAT(Main.PlayerHandle) || IS_CHAR_IN_ANY_HELI(Main.PlayerHandle))
                height = 0;

            var totalSpeed = PlayerHelper.GetTotalSpeedVehicle(vehicle);
            var rev = vehicle.EngineRevs;
            var isCarInAir = IS_CAR_IN_AIR_PROPER(vehicleHandle);
            bool isSkidding = PlayerHelper.IsPlayerSkidding();

            float baseFOV = FOVInCar;
            float combatFOV = isInOrNearCombat ? FOVInCombatInCar : baseFOV;
            float airFOV = (isCarInAir && height > 0.4f)
                ? FOVInCarInAir + (totalSpeed / 155.0f) * Math.Min(height * 0.75f, 10)
                : baseFOV;
            float skiddingFOV = isSkidding
                ? FOVSkidding + totalSpeed / 250.0f
                : baseFOV;
            float revFOV = baseFOV + rev * FOVInCarRev;
            float speedFOV = baseFOV + (totalSpeed / FOVSpeedScale);

            float combatWeight = isInOrNearCombat ? 0.4f : 0.0f;
            float airWeight = (isCarInAir && height > 0.4f) ? 0.3f : 0.0f;
            float skiddingWeight = isSkidding ? 0.2f : 0.0f;
            float revWeight = 0.1f;
            float speedWeight = 0.05f;
            float baseWeight = 1.0f - (combatWeight + airWeight + skiddingWeight + revWeight);

            targetFOV =
                (combatFOV * combatWeight) +
                (speedFOV * speedWeight) +
                (airFOV * airWeight) +
                (skiddingFOV * skiddingWeight) +
                (revFOV * revWeight) +
                (baseFOV * baseWeight);

            float maxFOV = isInOrNearCombat ? FOVInCombatInCarMax : MaxFOV;
            float minFOV = MinFOV;
            if (isCarInAir && height > 0.4f)
                maxFOV = FOVInCarInAirMax;

            targetFOV = CommonHelpers.Clamp(targetFOV, minFOV, maxFOV);

            NativeCamera cam = NativeCamera.GetGameCam();
            float distance = Vector3.Distance(cam.Position, Main.PlayerPos);

            // Drive-by tweaks
            if (WeaponHelpers.IsTryingToDriveBy() && distance > 2.5f)
            {
                targetFOV *= FOVDriveByMultiplier;
                lerpSpeed = defaultLerpSpeed;
                targetFOV = CommonHelpers.Clamp(targetFOV, minFOV, maxFOV);
            }
            else
            {
                lerpSpeed = defaultLerpSpeed;
            }

            // Hood cam tweaks
            if (distance < 3.5f)
            {
                targetFOV *= 0.9F;
                lerpSpeed = defaultLerpSpeed * 2f;
            }
            else
            {
                lerpSpeed = defaultLerpSpeed;
            }


            // Reduce FOV when car & cam aren't aligned enough
            if (scaleWithAlignment)
            {
                float headingDifference = VehicleHelpers.GetCameraCarMisalignment(vehicleHandle, cam);
                if (headingDifference > 120.0f)
                    targetFOV *= 0.9f;
            }

            if (IS_CHAR_IN_ANY_BOAT(Main.PlayerHandle))
                targetFOV *= FOVInBoat;
        }

        private static void HandleInteriorFOV(bool isInOrNearCombat)
        {
            targetFOV = isInOrNearCombat ? FOVInCombatInterior : FOVInterior;
        }
        private static void HandleCinematicFOV()
        {
            targetFOV = FOVCinematic;
        }
        private static void HandleFirstPersonFOV()
        {
            targetFOV = FOVFirstPerson;
        }
        private static void HandleKillcamFOV()
        {
            targetFOV = FOVKillcam;
        }
        private static void HandleDefaultFOV()
        {
            targetFOV = 1.0f;
        }

        private static void HandleOnFootFOV(bool isInOrNearCombat, uint currentWeapSlot)
        {
            try
            {
                if (!InitialChecks()) return;

                lerpSpeed = defaultLerpSpeed;
                float speed = 0.0f;
                float multiplier = 1.0f;    

                float baseFOV = FOVOnFoot;

                // Sprinting  
                speed = Main.PlayerPed.GetSpeed();
                if (speed > 0.0f)
                {
                    float t = Math.Min(speed / 7.0f, 1.0f);
                    float sprintMultiplier = 1.0f + (FOVOnFootSprinting / baseFOV - 1.0f) * t;
                    multiplier *= sprintMultiplier;
                }

                // Ducked
                if (IS_CHAR_DUCKING(Main.PlayerHandle))
                    multiplier *= (FOVOnFootDucked / baseFOV);

                // Aiming
                if (WeaponHelpers.IsPlayerAiming())
                    multiplier *= (FOVOnFootAiming / baseFOV);

                // Combat 
                if (isInOrNearCombat)
                    multiplier *= (FOVInCombatOnFoot / baseFOV);

                // Weapon swap slow time 
                if (WeaponSwapSlowTime.isRunning && WeaponSwapSlowTime.enableFOVChange)
                    multiplier *= (FOVOnFootWeaponSwapSlowTime / baseFOV);

                // Gun equipped
                if (WeaponHelpers.IsHoldingGun())
                    multiplier *= (FOVOnFootGunEquipped / baseFOV);


                targetFOV = baseFOV * multiplier;
                targetFOV = CommonHelpers.Clamp(targetFOV, MinFOV, MaxFOV);
            }
            catch (Exception ex)
            {
                Main.LogError($"Error in HandleOnFootFOV: {ex.Message}");
                return;
            }
        }
    }
}

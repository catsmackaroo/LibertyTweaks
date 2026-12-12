using CCL.GTAIV;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Linq;
using static LibertyTweaks.TrackerServices;
using IVSDKDotNet.Enums;
using DocumentFormat.OpenXml.EMMA;

namespace LibertyTweaks
{
    internal class BuffServices
    {
        public static SimpleMenu buffMenu;
        public static bool buffsMenuActive = false;
        public static SimpleMenu currentMenu;
        private static SimpleMenu weaponStashMenu; 
        private static bool stashMessageShown = false;
        private static SimpleMenu performanceMenu;
        private static SimpleMenu tiresMenu;
        private static bool weaponStashMenuActive = false;
        private static DateTime lastStashMenuTime = DateTime.MinValue;
        private static readonly TimeSpan stashMenuDelay = TimeSpan.FromMilliseconds(500);

        private static bool messageShown = false;
        internal class BuffServiceLocation
        {
            public Vector3 Location { get; set; }
            public bool Spawned { get; set; }
            public bool Unlocked { get; set; }
            public NativeBlip Blip { get; set; }

            public BuffServiceLocation(Vector3 location)
            {
                Location = location;
                Spawned = false;
                Unlocked = false;
                Blip = null;
            }
        }
        public static List<BuffServiceLocation> BuffServiceLocations { get; private set; } = new List<BuffServiceLocation>();

        /// <summary>
        /// This method initializes the buff service locations from LibertyTweaks.ini, allowing users to create their own.
        /// </summary>
        /// <param name="settings"></param>
        /// <param name="section"></param>
        public static void Init()
        {
            BuffServiceLocations.Clear();

            var locations = CoordLocationLoader.LoadFromFile(
            @"IVSDKDotNet\scripts\LibertyTweaks\PersonalVehicles\BuffServiceLocations.txt",
            message => Main.Log(message));

            if (PersonalVehicleHandler.EnableBuffServiceLocations)
            {
                foreach (var loc in locations)
                    BuffServiceLocations.Add(new BuffServiceLocation(loc.ToVector3()));
            }

            Main.Log($"Loaded {BuffServiceLocations.Count} buff service locations from file.");
        }
        public static void ManageBlips()
        {
            if (!CanPlayerUseBuffService())
                return;

            foreach (var buffService in BuffServiceLocations)
            {
                var distance = Vector3.Distance(Main.PlayerPos, buffService.Location);

                if (buffService.Unlocked)
                {
                    if (distance < 90f)
                    {
                        if (!buffService.Spawned || buffService.Blip == null)
                        {
                            var blip = NativeBlip.AddBlip(buffService.Location);
                            blip.Icon = BlipIcon.Misc_Destination;
                            blip.Color = IVSDKDotNet.Enums.eBlipColor.BLIP_COLOR_WHITE;
                            blip.Scale = 0.5f;
                            blip.ShowOnlyWhenNear = true;
                            blip.Name = "Vehicle Buffs";
                            buffService.Blip = blip;
                            buffService.Spawned = true;
                        }
                    }
                    else
                    {
                        if (buffService.Spawned && buffService.Blip != null)
                        {
                            buffService.Blip.Delete();
                            buffService.Blip = null;
                            buffService.Spawned = false;
                        }
                    }
                }
            }
        }

        public static bool IsPlayerAtAnyTrackerService()
        {
            foreach (var service in TrackerServiceLocations)
            {
                var distance = Vector3.Distance(service.Location, Main.PlayerPed.Matrix.Pos);
                if (service.Unlocked && service.Spawned && distance < 10)
                    return true;
            }
            return false;
        }
        /// <summary>
        /// This method checks if the player has found the buff services. If so, they become unlocked and appear on the map.
        /// </summary>
        public static void HasFoundBuffLocation()
        {
            if (!CanPlayerUseBuffService() || !WouldBuffServiceBeAcceptedNoText())
                return;

            foreach (var buffService in BuffServiceLocations)
            {
                if (!buffService.Unlocked && Vector3.Distance(Main.PlayerPos, buffService.Location) < 50f)
                {
                    if (CanPlayerUseBuffService() && !IsPlayerAtAnyTrackerService())
                    {
                        buffService.Unlocked = true;
                        Main.Log($"Unlocked buff service '{buffService.Location}'!");
                        PlayTutorial();
                    }
                }

            }
        }

        private static void PlayTutorial()
        {
            Main.TryShowMessage("~s~You've found & unlocked a vehicle buff service. These hidden spots allow you to enhance your personal vehicle.");

            Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(8), "Main", () =>
            {
                if (Hydraulics.enable)
                    Main.TryShowMessage($"These buffs include ~w~bulletproof tires, nitrous, hydraulics, weapon stashing,~s~ and more.");
                else
                    Main.TryShowMessage($"These buffs include ~w~bulletproof tires, nitrous, weapon stashing,~s~ and more.");
            });
        }

        /// <summary>
        /// Checks if the player is at a buff service location. If so, it shows a message and allows the player to use the buff service.
        /// </summary>
        public static bool IsPlayerAtBuffService()
        {
            if (!CanPlayerUseBuffService())
                return false;

            foreach (var service in BuffServiceLocations)
            {
                var color = System.Drawing.Color.Yellow;
                if (Main.Episode == (uint)Episode.TLaD)
                    color = System.Drawing.Color.Red;
                if (Main.Episode == (uint)Episode.TBoGT)
                    color = System.Drawing.Color.Pink;

                CommonHelpers.DrawArrow(service.Location, 1f, color, 90);

                var distance = Vector3.Distance(service.Location, Main.PlayerPed.Matrix.Pos);

                if (service.Unlocked && service.Spawned && distance < 5)
                {

                    return true; // Found a valid location, return true.
                }
            }

            // If no valid location was found, reset the messageShown flag and return false.
            if (messageShown)
                messageShown = false;

            return false;
        }

        /// <summary>
        /// Enters menu.
        /// </summary>
        /// 
        public static void EnterBuffMenu()
        {
            if (buffMenu == null)
            {
                buffMenu = new SimpleMenu("Vehicle Buffs")
                {
                    OnHide = () => { currentMenu = null; buffsMenuActive = false; }
                };
            }

            buffMenu.ClearItems();
            buffMenu.AddItem(
                () => "Performance Upgrades",
                () => { buffMenu.Hide(); ShowPerformanceMenu(); },
                () => "Brakes, engine, and transmission upgrades."
            );
            buffMenu.AddItem(
                () => "Tire Upgrades",
                () => { buffMenu.Hide(); ShowTiresMenu(); },
                () => "Drift, high-grip, and bulletproof tires."
            );

            buffMenu.AddItem(
                () => "Bulletproof Chassis",
                () => TryPurchaseBuff("Bulletproof Chassis", 40000, () => TrackedVehicle.CurrentVehicleData.HasProofedChassis, v => TrackedVehicle.CurrentVehicleData.HasProofedChassis = v),
                () => TrackedVehicle.CurrentVehicleData.HasProofedChassis ? "Already installed." : "Bulletproof chassis for ~g~$40,000~s~."
            );
            if (!IS_CHAR_ON_ANY_BIKE(Main.PlayerHandle))
            {
                if (Hydraulics.enable)
                {
                    buffMenu.AddItem(
                        () => "Hydraulics",
                        () => TryPurchaseBuff("Hydraulics", 8000, () => TrackedVehicle.CurrentVehicleData.HasHydraulics, v => TrackedVehicle.CurrentVehicleData.HasHydraulics = v),
                        () => TrackedVehicle.CurrentVehicleData.HasHydraulics ? "Already installed." : "Hydraulics for ~g~$8,000~s~.~n~Use NUMPAD keys to activate."
                    );
                }
                buffMenu.AddItem(
                    () => "Weapon Stash",
                    () => TryPurchaseBuff("Weapon Stash", 15000, () => TrackedVehicle.CurrentVehicleData.HasWeaponStash, v => TrackedVehicle.CurrentVehicleData.HasWeaponStash = v),
                    () => TrackedVehicle.CurrentVehicleData.HasWeaponStash ? "Already installed." : "Weapon stash for ~g~$15,000~s~.~n~Allows you to store your guns & armor."
                );
                buffMenu.AddItem(
                    () => "Nitrous",
                    () => TryPurchaseBuff("Nitrous", 10000, () => TrackedVehicle.CurrentVehicleData.HasNitrous, v => TrackedVehicle.CurrentVehicleData.HasNitrous = v),
                    () => TrackedVehicle.CurrentVehicleData.HasNitrous ? "Already installed." : "Nitrous ~g~$10,000~s~.~n~Press ~INPUT_PICKUP~ & ~INPUT_SPRINT~ to activate."
                );
                buffMenu.AddItem(
                    () => "Racing Harness",
                    () => TryPurchaseBuff("Racing Harness", 5000, () => TrackedVehicle.CurrentVehicleData.HasRacingHarness, v => TrackedVehicle.CurrentVehicleData.HasRacingHarness = v),
                    () => TrackedVehicle.CurrentVehicleData.HasRacingHarness ? "Already installed." : "Racing harness for ~g~$5,000~s~.~n~Ensures you won't fly through your windshield."
                );
            }
            buffMenu.AddItem(
            () => "~r~Exit~s~",
            () => { buffMenu.Hide(); currentMenu = null; buffsMenuActive = false; }
            );

            buffMenu.Show();
            currentMenu = buffMenu;
            buffsMenuActive = true;
        }
        private static void ShowPerformanceMenu()
        {
            if (performanceMenu == null)
            {
                performanceMenu = new SimpleMenu("Performance Upgrades")
                {
                    OnHide = () => { currentMenu = null; }
                };
            }
            performanceMenu.ClearItems();

            performanceMenu.AddItem(
                () => "Improved Brakes",
                () => TryPurchaseBuff("Improved Brakes", 5000, () => TrackedVehicle.CurrentVehicleData.HasBetterBrakes, v => TrackedVehicle.CurrentVehicleData.HasBetterBrakes = v),
                () => TrackedVehicle.CurrentVehicleData.HasBetterBrakes ? "Already installed." : "Improved braking for ~g~$5,000~s~.~n~Increases braking force."
            );
            performanceMenu.AddItem(
                () => "Improved Engine",
                () => TryPurchaseBuff("Improved Engine", 5000, () => TrackedVehicle.CurrentVehicleData.HasBetterEngine, v => TrackedVehicle.CurrentVehicleData.HasBetterEngine = v),
                () => TrackedVehicle.CurrentVehicleData.HasBetterEngine ? "Already installed." : "Improved engine for ~g~$5,000~s~.~n~Increases acceleration."
            );
            performanceMenu.AddItem(
                () => "Improved Transmission",
                () => TryPurchaseBuff("Improved Transmission", 5000, () => TrackedVehicle.CurrentVehicleData.HasBetterTransmission, v => TrackedVehicle.CurrentVehicleData.HasBetterTransmission = v),
                () => TrackedVehicle.CurrentVehicleData.HasBetterTransmission ? "Already installed." : "Improved transmission for ~g~$5,000~s~.~n~Gear shifts occur earlier, optimized for performance."
            );
            performanceMenu.AddItem(() => "~r~Back~s~", () => { performanceMenu.Hide(); ShowMainMenuFromSub(); });
            performanceMenu.Show();
            currentMenu = performanceMenu;
        }

        private static void ShowTiresMenu()
        {
            if (tiresMenu == null)
            {
                tiresMenu = new SimpleMenu("Tire Upgrades")
                {
                    OnHide = () => { currentMenu = null; }
                };
            }
            tiresMenu.ClearItems();

            if (!TrackedVehicle.CurrentVehicleData.HasHighGripTires)
            {
                tiresMenu.AddItem(
                    () => "Drift Tires",
                    () =>
                    {
                        TryPurchaseBuff("Drift Tires", 5000, () => TrackedVehicle.CurrentVehicleData.HasDriftTires, v => TrackedVehicle.CurrentVehicleData.HasDriftTires = v);
                        ShowTiresMenu();
                    },
                    () => TrackedVehicle.CurrentVehicleData.HasDriftTires ? "Already installed." : "Drifting tires for ~g~$5,000~s~.~n~Reduces traction heavily."
                );
            }
            if (!TrackedVehicle.CurrentVehicleData.HasDriftTires && !TrackedVehicle.CurrentVehicleData.HasHighGripTires)
            {
                tiresMenu.AddItem(
                    () => "High-Grip Tires",
                    () =>
                    {
                        TryPurchaseBuff("High-Grip Tires", 5000, () => TrackedVehicle.CurrentVehicleData.HasHighGripTires, v => TrackedVehicle.CurrentVehicleData.HasHighGripTires = v);
                        ShowTiresMenu();
                    },
                        () => TrackedVehicle.CurrentVehicleData.HasHighGripTires ? "Already installed." : "High grip tires for ~g~$5,000~s~.~n~Increases traction heavily."
                );
            }
            tiresMenu.AddItem(
                () => "Bulletproof Tires",
                () => TryPurchaseBuff("Bulletproof Tires", 15000, () => TrackedVehicle.CurrentVehicleData.HasBulletproofTires, v => TrackedVehicle.CurrentVehicleData.HasBulletproofTires = v),
                () => TrackedVehicle.CurrentVehicleData.HasBulletproofTires ? "Already installed." : "Bulletproof tires for ~g~$15,000~s~."
            );
            tiresMenu.AddItem(() => "~r~Back~s~", () => { tiresMenu.Hide(); ShowMainMenuFromSub(); });
            tiresMenu.Show();
            currentMenu = tiresMenu;
        }
        private static void ShowMainMenuFromSub()
        {
            EnterBuffMenu();
        }

        /// <summary>
        /// Attempts to purchase a buff for the vehicle. 
        /// </summary>
        /// <param name="buffName"></param>
        /// <param name="price"></param>
        /// <param name="hasBuff"></param>
        private static void TryPurchaseBuff(string buffName, int price, Func<bool> getBuff, Action<bool> setBuff)
        {
            if (getBuff())
            {
                Main.TryShowMessage($"You already have {buffName.ToLower()}.");
                return;
            }
            if (Main.PlayerPed.PlayerInfo.GetMoney() < price)
            {
                Main.TryShowMessage($"Not enough money for {buffName}.");
                return;
            }

            Main.PlayerPed.PlayerInfo.RemoveMoney(price);
            setBuff(true);
            Main.TryShowMessage($"{buffName} installed!");
            PlaySFX();
        }
        /// <summary>
        /// Handles the usage of buffs.
        /// </summary>
        /// 

        private static bool hasSetHarness = false;
        private static DateTime nitroActiveUntil = DateTime.MinValue;
        private static DateTime lastNitroEngineDamageTime = DateTime.MinValue;
        private static readonly TimeSpan nitroEngineDamageInterval = TimeSpan.FromMilliseconds(200);
        private const int nitroEngineDamageAmount = 1;
        private static float originalDriveForce = 0;
        private static bool appliedTraction = false;
        private static float originalTractionMin = 0;
        private static float originalTractionMax = 0;
        private static bool appliedBrakes = false;
        private static float originalBrakeForce = 0;
        private static float originalBrakeForceRear = 0;
        private static float originalBrakeForceFront = 0;
        private static bool appliedEngine = false;
        private static float originalEngine = 0;
        private static bool appliedTransmission = false;
        private static float originalTransmission = 0;
        private static float originalTransmission2 = 0;
        private static float originalTransmission3 = 0;
        private static float originalTransmission4 = 0;
        private static float originalTransmission5 = 0;
        private static float originalTransmission6 = 0;
        private static bool wasNitroActive = false;
        private static readonly TimeSpan nitroDuration = TimeSpan.FromSeconds(10);
        private static DateTime lastNitroSoundTime = DateTime.MinValue;
        private static readonly TimeSpan nitroSoundCooldown = TimeSpan.FromSeconds(11);
        public static void HandleBuffs()
        {
            if (PersonalVehicleHandler.TrackedVehicle.GetHandle() != 0)
            {
                var car = PersonalVehicleHandler.TrackedVehicle.GetHandle();
                // nitro : 
                //Main.PlayerVehicle.VehicleFlags4.Nitro = true;

                // --- Bulletproof Tires System ---
                if (TrackedVehicle.CurrentVehicleData.HasBulletproofTires)
                {
                    FIX_CAR_TYRE(car, 0);
                    FIX_CAR_TYRE(car, 1);
                    FIX_CAR_TYRE(car, 2);
                    FIX_CAR_TYRE(car, 3);
                }
                //SET_CAN_BURST_CAR_TYRES(PersonalVehicleHandler.trackerVehicle.GetHandle(), false);

                // --- Drift Tires ---
                if (TrackedVehicle.CurrentVehicleData.HasDriftTires)
                {
                    if (IS_CHAR_IN_CAR(Main.PlayerHandle, car))
                    {
                        if (!appliedTraction)
                        {
                            originalTractionMin = PersonalVehicleHandler.TrackedVehicle.Handling.TractionCurveMin;
                            originalTractionMax = PersonalVehicleHandler.TrackedVehicle.Handling.TractionCurveMax;
                            appliedTraction = true;
                        }

                        PersonalVehicleHandler.TrackedVehicle.Handling.TractionCurveMax = 0.9f;
                        PersonalVehicleHandler.TrackedVehicle.Handling.TractionCurveMin = 0.6f;
                    }
                    else
                    {
                        if (appliedTraction)
                        {
                            PersonalVehicleHandler.TrackedVehicle.Handling.TractionCurveMax = originalTractionMax;
                            PersonalVehicleHandler.TrackedVehicle.Handling.TractionCurveMin = originalTractionMin;
                            appliedTraction = false;
                        }
                    }
                }

                // --- High Grip Tires ---
                if (TrackedVehicle.CurrentVehicleData.HasHighGripTires)
                {
                    if (IS_CHAR_IN_CAR(Main.PlayerHandle, car))
                    {
                        if (!appliedTraction)
                        {
                            originalTractionMin = PersonalVehicleHandler.TrackedVehicle.Handling.TractionCurveMin;
                            originalTractionMax = PersonalVehicleHandler.TrackedVehicle.Handling.TractionCurveMax;
                            appliedTraction = true;
                        }
                        PersonalVehicleHandler.TrackedVehicle.Handling.TractionCurveMax = originalTractionMax * 1.15f;
                        PersonalVehicleHandler.TrackedVehicle.Handling.TractionCurveMin = originalTractionMin * 1.05f;
                    }
                    else
                    {
                        if (appliedTraction)
                        {
                            PersonalVehicleHandler.TrackedVehicle.Handling.TractionCurveMax = originalTractionMax;
                            PersonalVehicleHandler.TrackedVehicle.Handling.TractionCurveMin = originalTractionMin;
                            appliedTraction = false;
                        }
                    }
                }

                // --- Bulletproof Chassis ---
                if (TrackedVehicle.CurrentVehicleData.HasProofedChassis)
                {
                    PersonalVehicleHandler.TrackedVehicle.PhysicalFlags.BulletProof = true;
                    PersonalVehicleHandler.TrackedVehicle.PhysicalFlags.FireProof = true;
                }

                // --- Racing Harness ---
                if (TrackedVehicle.CurrentVehicleData.HasRacingHarness)
                {
                    if (IS_CHAR_IN_CAR(Main.PlayerHandle, car))
                    {
                        SET_CHAR_WILL_FLY_THROUGH_WINDSCREEN(Main.PlayerHandle, false);
                        hasSetHarness = true;
                    }
                    else
                    {
                        if (hasSetHarness)
                        {
                            hasSetHarness = false;
                            SET_CHAR_WILL_FLY_THROUGH_WINDSCREEN(Main.PlayerHandle, true);
                        }
                    }
                }

                // --- Improved Brakes ---.
                if (TrackedVehicle.CurrentVehicleData.HasBetterBrakes)
                {
                    if (IS_CHAR_IN_CAR(Main.PlayerHandle, car))
                    {
                        if (!appliedBrakes)
                        {
                            originalBrakeForce = PersonalVehicleHandler.TrackedVehicle.Handling.BrakeForce;
                            originalBrakeForceRear = PersonalVehicleHandler.TrackedVehicle.Handling.BrakeForceR;
                            originalBrakeForceFront = PersonalVehicleHandler.TrackedVehicle.Handling.BrakeForceF;
                            appliedBrakes = true;
                        }

                        PersonalVehicleHandler.TrackedVehicle.Handling.BrakeForce = originalBrakeForce * 1.5f;
                        PersonalVehicleHandler.TrackedVehicle.Handling.BrakeForceR = originalBrakeForceRear * 1.5f;
                        PersonalVehicleHandler.TrackedVehicle.Handling.BrakeForceF = originalBrakeForceFront * 1.5f;
                    }
                    else
                    {
                        if (appliedBrakes)
                        {
                            PersonalVehicleHandler.TrackedVehicle.Handling.BrakeForce = originalBrakeForce;
                            PersonalVehicleHandler.TrackedVehicle.Handling.BrakeForceR = originalBrakeForceRear;
                            PersonalVehicleHandler.TrackedVehicle.Handling.BrakeForceF = originalBrakeForceFront;
                            appliedBrakes = false;
                        }
                    }
                }

                // --- Improved Engine ---.
                if (TrackedVehicle.CurrentVehicleData.HasBetterEngine)
                {
                    if (IS_CHAR_IN_CAR(Main.PlayerHandle, car))
                    {
                        if (!appliedEngine)
                        {
                            originalEngine = PersonalVehicleHandler.TrackedVehicle.Handling.DriveForce;
                            appliedEngine = true;
                        }

                        PersonalVehicleHandler.TrackedVehicle.Handling.DriveForce = originalEngine * 1.15f;
                    }
                    else
                    {
                        if (appliedEngine)
                        {
                            PersonalVehicleHandler.TrackedVehicle.Handling.DriveForce = originalEngine;
                            appliedEngine = false;
                        }
                    }
                }

                // --- Improved Transmission ---
                if (TrackedVehicle.CurrentVehicleData.HasBetterTransmission)
                {
                    if (IS_CHAR_IN_CAR(Main.PlayerHandle, car))
                    {
                        if (!appliedTransmission)
                        {
                            originalTransmission = PersonalVehicleHandler.TrackedVehicle.Handling.V_gear1;
                            originalTransmission2 = PersonalVehicleHandler.TrackedVehicle.Handling.V_gear2;
                            originalTransmission3 = PersonalVehicleHandler.TrackedVehicle.Handling.V_gear3;
                            originalTransmission4 = PersonalVehicleHandler.TrackedVehicle.Handling.V_gear4;
                            originalTransmission5 = PersonalVehicleHandler.TrackedVehicle.Handling.V_gear5;
                            originalTransmission6 = PersonalVehicleHandler.TrackedVehicle.Handling.V_gear6;
                            appliedTransmission = true;
                        }
                        PersonalVehicleHandler.TrackedVehicle.Handling.V_gear1 = originalTransmission * 1.1f;
                        PersonalVehicleHandler.TrackedVehicle.Handling.V_gear2 = originalTransmission2 * 1.1f;
                        PersonalVehicleHandler.TrackedVehicle.Handling.V_gear3 = originalTransmission3 * 1.1f;
                        PersonalVehicleHandler.TrackedVehicle.Handling.V_gear4 = originalTransmission4 * 1.07f;
                        PersonalVehicleHandler.TrackedVehicle.Handling.V_gear5 = originalTransmission5 * 1.05f;
                        PersonalVehicleHandler.TrackedVehicle.Handling.V_gear6 = originalTransmission6 * 1.05f;
                    }
                    else
                    {
                        if (appliedTransmission)
                        {
                            PersonalVehicleHandler.TrackedVehicle.Handling.V_gear1 = originalTransmission;
                            PersonalVehicleHandler.TrackedVehicle.Handling.V_gear2 = originalTransmission2;
                            PersonalVehicleHandler.TrackedVehicle.Handling.V_gear3 = originalTransmission3;
                            PersonalVehicleHandler.TrackedVehicle.Handling.V_gear4 = originalTransmission4;
                            PersonalVehicleHandler.TrackedVehicle.Handling.V_gear5 = originalTransmission5;
                            PersonalVehicleHandler.TrackedVehicle.Handling.V_gear6 = originalTransmission6;
                            appliedTransmission = false;
                        }
                    }
                }

                // --- Nitro Boost System ---
                if (TrackedVehicle.CurrentVehicleData.HasNitrous 
                    && IS_CHAR_IN_CAR(Main.PlayerHandle, PersonalVehicleHandler.TrackedVehicle.GetHandle())
                    && PersonalVehicleHandler.TrackedVehicle.VehicleFlags.EngineOn)
                {
                    // Only allow activation if cooldown has expired
                    bool canActivateNitro = (DateTime.UtcNow - lastNitroSoundTime) > nitroSoundCooldown;

                    // If Sprint is pressed and cooldown expired, activate nitro
                    if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint) && NativeControls.IsGameKeyPressed(0, GameKey.Action) && canActivateNitro)
                    {
                        // Play all sounds and camera effects on activation
                        PLAY_SOUND_FROM_VEHICLE(-1, "RADIO_DROWN_DIE_SPARK", PersonalVehicleHandler.TrackedVehicle.GetHandle());
                        PLAY_SOUND_FROM_VEHICLE(-1, "FIRE_START", PersonalVehicleHandler.TrackedVehicle.GetHandle());
                        PLAY_SOUND_FROM_VEHICLE(-1, "FIRE_START_CLOSE_ENV", PersonalVehicleHandler.TrackedVehicle.GetHandle());
                        PLAY_SOUND_FROM_VEHICLE(-1, "FIRE_START_WIND_ENV", PersonalVehicleHandler.TrackedVehicle.GetHandle());
                        PLAY_SOUND_FROM_VEHICLE(-1, "GENERAL_EXPLOSIONS_START", PersonalVehicleHandler.TrackedVehicle.GetHandle());
                        PLAY_SOUND_FROM_VEHICLE(-1, "FIRE_TICK", PersonalVehicleHandler.TrackedVehicle.GetHandle());

                        PersonalVehicleHandler.TrackedVehicle.EngineRPM = 1f;
                        //NativeCamera cam = NativeCamera.GetGameCam();
                        //cam.Shake(CameraShakeType.TRACK_UP_DOWN, CameraShakeBehaviour.CONSTANT_PLUS_FADE_IN_OUT, 500,
                        //    Main.GenerateRandomNumberFloat(-0.005f, 0.005f), 0.015f, 1);
                        //cam.Shake(CameraShakeType.TRACK_LEFT_RIGHT, CameraShakeBehaviour.CONSTANT_PLUS_FADE_IN_OUT, 500,
                        //    Main.GenerateRandomNumberFloat(-0.005f, 0.005f), 0.015f, 1);

                        nitroActiveUntil = DateTime.UtcNow + nitroDuration;
                        lastNitroSoundTime = DateTime.UtcNow; // Start cooldown
                    }
                    // Nitro is active if timer is in the future
                    bool nitroActive = DateTime.UtcNow < nitroActiveUntil;

                    if (nitroActive)
                    {
                        if (originalDriveForce == 0f && PersonalVehicleHandler.TrackedVehicle.Handling.DriveForce != 1)
                            originalDriveForce = PersonalVehicleHandler.TrackedVehicle.Handling.DriveForce;

                        if (PersonalVehicleHandler.TrackedVehicle.EngineRPM < 0.7)
                            PersonalVehicleHandler.TrackedVehicle.EngineRPM = 0.7f;

                        if (PersonalVehicleHandler.TrackedVehicle.GasPedal < 0.1f)
                            PersonalVehicleHandler.TrackedVehicle.GasPedal += Main.GenerateRandomNumberFloat(0.1f, 0.2f);

                        bool isMoving;
                        if (IS_USING_CONTROLLER())
                            isMoving = NativeControls.IsGameKeyPressed(0, GameKey.Attack);
                        else
                            isMoving = NativeControls.IsGameKeyPressed(0, GameKey.MoveForward);

                        // Nitrous is actually active/being used
                        if (isMoving)
                        {
                            PersonalVehicleHandler.TrackedVehicle.EngineRPM += Main.GenerateRandomNumberFloat(0.01f, 0.1f);
                            PersonalVehicleHandler.TrackedVehicle.VehicleFlags4.Nitro = nitroActive;
                            PersonalVehicleHandler.TrackedVehicle.Handling.DriveForce = originalDriveForce * 2;

                            var cam = NativeCamera.GetGameCam();
                            // Random SFX/camera shake during nitro
                            var rndSfx = Main.GenerateRandomNumber(0, 2);
                            if (rndSfx == 1)
                                PLAY_SOUND_FROM_VEHICLE(-1, "FIRE_START", PersonalVehicleHandler.TrackedVehicle.GetHandle());
                            else if (rndSfx == 2)
                                PLAY_SOUND_FROM_VEHICLE(-1, "VEH_TYRE_BURST_MT_ENV2_RTO", PersonalVehicleHandler.TrackedVehicle.GetHandle());
                            else if (rndSfx == 0)
                                //PLAY_SOUND_FROM_VEHICLE(-1, "EX_POPS_rand_wrapper", PersonalVehicleHandler.trackerVehicle.GetHandle());

                                cam.Shake(CameraShakeType.TRACK_UP_DOWN, CameraShakeBehaviour.CONSTANT_PLUS_FADE_IN_OUT, 1500,
                                    Main.GenerateRandomNumberFloat(-0.05f, 0.05f), 0.25f, 1);
                            cam.Shake(CameraShakeType.TRACK_LEFT_RIGHT, CameraShakeBehaviour.CONSTANT_PLUS_FADE_IN_OUT, 1500,
                                Main.GenerateRandomNumberFloat(-0.05f, 0.05f), 0.25f, 1);
                            //if (PersonalVehicleHandler.trackerVehicle.EngineRPM < 0.85 || PersonalVehicleHandler.trackerVehicle.EngineRPM < 0.9f
                            //    || PersonalVehicleHandler.trackerVehicle.CurrentGear == PersonalVehicleHandler.trackerVehicle.Handling.DriveGears)
                            //{

                            //}
                            PersonalVehicleHandler.TrackedVehicle.ApplyForceRelative(new Vector3(0, 0.025f, -0.025f));
                            PersonalVehicleHandler.TrackedVehicle.EngineRPM += Main.GenerateRandomNumberFloat(0.01f, 0.2f);
                            PersonalVehicleHandler.TrackedVehicle.VehicleFlags2.AlwaysCreateSkids = true;

                            if (DateTime.UtcNow - lastNitroEngineDamageTime > nitroEngineDamageInterval)
                            {
                                var currentHealth = PersonalVehicleHandler.TrackedVehicle.EngineHealth;
                                if (currentHealth > 0)
                                {
                                    var newHealth = Math.Max(0, currentHealth - nitroEngineDamageAmount);
                                    PersonalVehicleHandler.TrackedVehicle.EngineHealth = newHealth;
                                    lastNitroEngineDamageTime = DateTime.UtcNow;
                                }
                            }
                        }
                        else
                        {
                            if (PersonalVehicleHandler.TrackedVehicle.Handling.DriveForce == 1)
                                PersonalVehicleHandler.TrackedVehicle.Handling.DriveForce = originalDriveForce;

                            PersonalVehicleHandler.TrackedVehicle.VehicleFlags4.Nitro = false;
                        }
                    }
                    else
                    {
                        if (wasNitroActive)
                        {
                            PersonalVehicleHandler.TrackedVehicle.VehicleFlags2.AlwaysCreateSkids = false;
                            wasNitroActive = false;
                        }
                        PersonalVehicleHandler.TrackedVehicle.VehicleFlags4.Nitro = false;

                        if (PersonalVehicleHandler.TrackedVehicle.Handling.DriveForce == 1)
                            PersonalVehicleHandler.TrackedVehicle.Handling.DriveForce = originalDriveForce;
                    }
                    wasNitroActive = nitroActive;
                }

                // --- Weapon Stash System ---
                if (TrackedVehicle.CurrentVehicleData.HasWeaponStash)
                {
                    if (weaponStashMenuActive && weaponStashMenu != null && weaponStashMenu.IsActive)
                    {
                        int currentWeapon = WeaponHelpers.GetCurrentWeaponType();
                        var currentWeaponEnum = (eWeaponType)currentWeapon;
                        int stashCount = TrackedVehicle.CurrentVehicleData.WeaponStash.Count;

                        // Refresh menu if weapon or stash count changed
                        if (lastWeaponInMenu != currentWeaponEnum || lastStashCount != stashCount)
                        {
                            ShowWeaponStashMenu();
                            lastWeaponInMenu = currentWeaponEnum;
                            lastStashCount = stashCount;
                        }

                        weaponStashMenu.Tick();
                    }

                    var playerPos = Main.PlayerPed.Matrix.Pos;
                    var veh = PersonalVehicleHandler.TrackedVehicle;
                    var vehPos = veh.Matrix.Pos;
                    var vehForward = veh.Matrix.GetForward();
                    var trunkPos = vehPos + vehForward * -2.5f;

                    float distToTrunk = Vector3.Distance(playerPos, trunkPos);

                    if (!IS_CHAR_IN_ANY_CAR(Main.PlayerHandle) && distToTrunk < 2.0f)
                    {
                        if (weaponStashMenu != null && !weaponStashMenu.IsActive)
                            CONTROL_CAR_DOOR(PersonalVehicleHandler.TrackedVehicle.GetHandle(), 5, 1, 0f);

                        if (!stashMessageShown)
                        {
                            stashMessageShown = true;
                            IVGame.ShowSubtitleMessageEx("Press ~INPUT_PICKUP~ to access weapon stash.", 1);
                        }

                        if (NativeControls.IsGameKeyPressed(0, GameKey.Action) && DateTime.UtcNow - lastStashMenuTime > stashMenuDelay)
                        {
                            lastStashMenuTime = DateTime.UtcNow;
                            OPEN_CAR_DOOR(PersonalVehicleHandler.TrackedVehicle.GetHandle(), 5);
                            ShowWeaponStashMenu();
                        }
                        else
                        {
                            if (!weaponStashMenuActive)
                            {
                                SHUT_CAR_DOOR(PersonalVehicleHandler.TrackedVehicle.GetHandle(), 5);
                            }
                        }
                    }
                    else
                    {
                        if (weaponStashMenu != null && weaponStashMenu.IsActive)
                        {
                            weaponStashMenu.Hide();
                            weaponStashMenuActive = false;
                            SHUT_CAR_DOOR(PersonalVehicleHandler.TrackedVehicle.GetHandle(), 5);
                            lastWeaponInMenu = null;
                            lastStashCount = -1;
                        }

                        if (stashMessageShown)
                        {
                            stashMessageShown = false;
                        }
                    }
                }
            }
        }

        private static string GetWeaponDisplayName(eWeaponType weapon)
        {
            if (WeaponHelpers.WeaponDisplayNames.TryGetValue(weapon, out var name))
                return name;
            return weapon.ToString();
        }

        public static bool AddWeaponToStash(eWeaponType weapon, int ammo)
        {
            if (!TrackedVehicle.CurrentVehicleData.WeaponStash.ContainsKey(weapon))
            {
                TrackedVehicle.CurrentVehicleData.WeaponStash[weapon] = ammo;
                return true;
            }
            return false;
        }

        public static bool RemoveWeaponFromStash(eWeaponType weapon)
        {
            return TrackedVehicle.CurrentVehicleData.WeaponStash.Remove(weapon);
        }
        private static eWeaponType? lastWeaponInMenu = null;
        private static int lastStashCount = -1;
        private static int stashWeaponIndex = 0;
        private static int storeWeaponIndex = 0;
        private static void ShowWeaponStashMenu()
        {
            if (weaponStashMenu == null)
            {
                weaponStashMenu = new SimpleMenu("Weapon Stash")
                {
                    OnHide = () => weaponStashMenuActive = false
                };
            }

            // Save current selection
            int prevSelected = weaponStashMenu._selectedIndex;

            weaponStashMenu.ClearItems();

            var playerInventory = WeaponHelpers.GetWeaponInventory(false);

            var eligibleStoreWeapons = playerInventory
                .Where(w =>
                {
                    var info = IVWeaponInfo.GetWeaponInfo((uint)w);
                    if (info == null) return false;
                    if (w == (int)eWeaponType.WEAPON_UNARMED) return false;
                    if (TrackedVehicle.CurrentVehicleData.WeaponStash.ContainsKey((eWeaponType)w)) return false;
                    if (info.WeaponSlot == 9 || info.WeaponSlot == 1 || info.WeaponSlot == 10) return false;
                    return true;
                })
                .Select(w => (eWeaponType)w)
                .ToList();

            if (storeWeaponIndex >= eligibleStoreWeapons.Count)
                storeWeaponIndex = 0;
            if (storeWeaponIndex < 0 && eligibleStoreWeapons.Count > 0)
                storeWeaponIndex = eligibleStoreWeapons.Count - 1;

            var stashWeapons = TrackedVehicle.CurrentVehicleData.WeaponStash.Keys.ToList();
            if (stashWeapons.Count > 0)
            {
                if (stashWeaponIndex >= stashWeapons.Count)
                    stashWeaponIndex = 0;
                if (stashWeaponIndex < 0)
                    stashWeaponIndex = stashWeapons.Count - 1;

                var selectedWeapon = stashWeapons[stashWeaponIndex];
                var ammo = TrackedVehicle.CurrentVehicleData.WeaponStash[selectedWeapon];
                var weaponName = GetWeaponDisplayName(selectedWeapon);

                weaponStashMenu.AddItem(
                    () => $"Take < {weaponName} > ({ammo} ammo)",
                    () =>
                    {
                        // Get slot of the weapon being taken
                        var selectedWeaponInfo = IVWeaponInfo.GetWeaponInfo((uint)selectedWeapon);
                        int selectedSlot = selectedWeaponInfo != null ? (int)selectedWeaponInfo.WeaponSlot : -1;

                        // Find player's weapon in the same slot (excluding the one being taken)
                        var playerInventoryList = WeaponHelpers.GetWeaponInventory(false);
                        eWeaponType? playerWeaponInSlot = null;
                        int playerWeaponAmmo = 0;
                        foreach (var w in playerInventoryList)
                        {
                            if ((eWeaponType)w == selectedWeapon) continue;
                            var info = IVWeaponInfo.GetWeaponInfo((uint)w);
                            if (info != null && (int)info.WeaponSlot == selectedSlot)
                            {
                                playerWeaponInSlot = (eWeaponType)w;
                                GET_AMMO_IN_CHAR_WEAPON(Main.PlayerHandle, (int)w, out playerWeaponAmmo);
                                break;
                            }
                        }

                        // If playa has weapon in the same slot, swap
                        if (playerWeaponInSlot.HasValue)
                        {
                            // Remove player's weapon from inventory and add to stash
                            REMOVE_WEAPON_FROM_CHAR(Main.PlayerHandle, (int)playerWeaponInSlot.Value);
                            AddWeaponToStash(playerWeaponInSlot.Value, playerWeaponAmmo);

                            // Give stashed weapon to player
                            GIVE_WEAPON_TO_CHAR(Main.PlayerHandle, (int)selectedWeapon, ammo, false);
                            RemoveWeaponFromStash(selectedWeapon);

                            IVGame.ShowSubtitleMessage(
                                $"Swapped {GetWeaponDisplayName(playerWeaponInSlot.Value)} (now in stash) for {weaponName} ({ammo} ammo)."
                            );
                        }
                        else
                        {
                            // No swap needed, just give weapon
                            GIVE_WEAPON_TO_CHAR(Main.PlayerHandle, (int)selectedWeapon, ammo, false);
                            RemoveWeaponFromStash(selectedWeapon);
                            IVGame.ShowSubtitleMessage($"Took {weaponName} ({ammo} ammo) from stash.");
                        }

                        if (stashWeaponIndex >= TrackedVehicle.CurrentVehicleData.WeaponStash.Count)
                            stashWeaponIndex = 0;
                        ShowWeaponStashMenu();
                    },
                    () => $"Use left/right to select weapon. Take {weaponName} with {ammo} ammo from the trunk.",
                    () =>
                    {
                        stashWeaponIndex = (stashWeaponIndex - 1 + stashWeapons.Count) % stashWeapons.Count;
                        ShowWeaponStashMenu();
                    },
                    () =>
                    {
                        stashWeaponIndex = (stashWeaponIndex + 1) % stashWeapons.Count;
                        ShowWeaponStashMenu();
                    }
                );
            }


            // Store weapon in stash (now similar to take)
            if (eligibleStoreWeapons.Count > 0)
            {
                var storeWeapon = eligibleStoreWeapons[storeWeaponIndex];
                var weaponName = GetWeaponDisplayName(storeWeapon);
                GET_AMMO_IN_CHAR_WEAPON(Main.PlayerHandle, (int)storeWeapon, out int currentAmmo);

                weaponStashMenu.AddItem(
                    () => $"Store < {weaponName} > ({currentAmmo} ammo)",
                    () =>
                    {
                        if (AddWeaponToStash(storeWeapon, currentAmmo))
                        {
                            REMOVE_WEAPON_FROM_CHAR(Main.PlayerHandle, (int)storeWeapon);
                            IVGame.ShowSubtitleMessage($"Stored {weaponName} ({currentAmmo} ammo) in stash.");
                        }
                        else
                        {
                            IVGame.ShowSubtitleMessage("Weapon already in stash.");
                        }
                        ShowWeaponStashMenu();
                    },
                    () => $"Use left/right to select weapon. Store {weaponName} and its ammo in the trunk.",
                    () =>
                    {
                        storeWeaponIndex = (storeWeaponIndex - 1 + eligibleStoreWeapons.Count) % eligibleStoreWeapons.Count;
                        // Equip the weapon for preview
                        GIVE_WEAPON_TO_CHAR(Main.PlayerHandle, (int)eligibleStoreWeapons[storeWeaponIndex], 1, true);
                        ADD_AMMO_TO_CHAR(Main.PlayerHandle, (int)eligibleStoreWeapons[storeWeaponIndex], -1);
                        SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, (int)eligibleStoreWeapons[storeWeaponIndex], true);
                        ShowWeaponStashMenu();
                    },
                    () =>
                    {
                        storeWeaponIndex = (storeWeaponIndex + 1) % eligibleStoreWeapons.Count;
                        // Equip the weapon for preview
                        GIVE_WEAPON_TO_CHAR(Main.PlayerHandle, (int)eligibleStoreWeapons[storeWeaponIndex], 1, true);
                        ADD_AMMO_TO_CHAR(Main.PlayerHandle, (int)eligibleStoreWeapons[storeWeaponIndex], -1);
                        SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, (int)eligibleStoreWeapons[storeWeaponIndex], true);
                        ShowWeaponStashMenu();
                    }
                );

                // Equip the weapon for preview when menu is first shown
                int currentWeapon = WeaponHelpers.GetCurrentWeaponType();
                if (currentWeapon != (int)storeWeapon)
                {
                    GIVE_WEAPON_TO_CHAR(Main.PlayerHandle, (int)storeWeapon, 1, true);
                    ADD_AMMO_TO_CHAR(Main.PlayerHandle, (int)storeWeapon, -1);
                    SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, (int)storeWeapon, true);
                }
            }

            // Armor logic (unchanged)
            const int MaxStashArmor = 500;
            GET_CHAR_ARMOUR(Main.PlayerHandle, out uint currentArmor);

            if (TrackedVehicle.CurrentVehicleData.StashedArmor > 0 && currentArmor < 100)
            {
                int needed = 100 - (int)currentArmor;
                int toGive = Math.Min(needed, TrackedVehicle.CurrentVehicleData.StashedArmor);
                if (toGive > 0)
                {
                    weaponStashMenu.AddItem(
                        () => $"Take Armor (Stash: {TrackedVehicle.CurrentVehicleData.StashedArmor}/{MaxStashArmor})",
                        () =>
                        {
                            Main.PlayerPed.AddArmourToChar(toGive);
                            TrackedVehicle.CurrentVehicleData.StashedArmor -= toGive;
                            IVGame.ShowSubtitleMessage($"Took {toGive} armor from stash. (Remaining Stash: {TrackedVehicle.CurrentVehicleData.StashedArmor})");
                            ShowWeaponStashMenu();
                        },
                        () => $"Take {toGive} armor."
                    );
                }
            }

            if (currentArmor > 0 && TrackedVehicle.CurrentVehicleData.StashedArmor < MaxStashArmor)
            {
                int canStoreArmor = Math.Min((int)currentArmor, MaxStashArmor - TrackedVehicle.CurrentVehicleData.StashedArmor);
                if (canStoreArmor > 0)
                {
                    weaponStashMenu.AddItem(
                        () => $"Store Armor ({canStoreArmor} - Stash: {TrackedVehicle.CurrentVehicleData.StashedArmor}/{MaxStashArmor})",
                        () =>
                        {
                            TrackedVehicle.CurrentVehicleData.StashedArmor += canStoreArmor;
                            Main.PlayerPed.AddArmourToChar(-100);
                            IVGame.ShowSubtitleMessage($"Stored {canStoreArmor} armor in stash.");
                            ShowWeaponStashMenu();
                        },
                        () => $"Store your armor in the trunk (Stash: {TrackedVehicle.CurrentVehicleData.StashedArmor})."
                    );
                }
            }

            weaponStashMenu.AddItem(() => "~r~Exit~s~", () => weaponStashMenu.Hide());
            weaponStashMenu.Show();

            // Restore previous selection, clamp to valid range
            if (weaponStashMenu._items.Count > 0)
                weaponStashMenu._selectedIndex = Math.Max(0, Math.Min(prevSelected, weaponStashMenu._items.Count - 1));

            weaponStashMenuActive = true;
        }

        /// <summary>
        /// Determines whether the buff service would be denied based on vehicle state & player circumstance.
        /// </summary>
        public static bool WouldBuffServiceBeAccepted()
        {
            if (Main.PlayerWantedLevel > 0)
            {
                ShowMessageOnce("You cannot use the buff service while ~r~wanted~s~.");
                return false;
            }
            if (Main.PlayerVehicle.GetHealth() < 600)
            {
                ShowMessageOnce("Your vehicle is ~r~too damaged~s~ to be buffed.");
                return false;
            }
            if (IVTheScripts.IsPlayerOnAMission())
            {
                ShowMessageOnce("You cannot use the buff service while ~r~on a mission~s~.");
                return false;
            }

            ShowMessageOnce($"Press ~INPUT_VEH_HORN~ to enter the vehicle buff's menu.");
            return true;
        }

        /// <summary>
        /// Determines whether the buff service would be denied based on vehicle state & player circumstance.
        /// Does not show text.
        /// </summary>
        public static bool WouldBuffServiceBeAcceptedNoText()
        {
            if (Main.PlayerWantedLevel > 0)
            {
                return false;
            }
            if (Main.PlayerVehicle.GetHealth() < 600)
            {
                return false;
            }
            if (IVTheScripts.IsPlayerOnAMission())
            {
                return false;
            }
            if (Main.PlayerPed.PlayerInfo.GetMoney() < 5000)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Determine if the player can actually use the buff service based off circumstance.
        /// </summary>
        private static bool CanPlayerUseBuffService()
        {
            return IS_PLAYER_PLAYING(Main.PlayerIndex) &&
                   IS_CHAR_IN_ANY_CAR(Main.PlayerHandle) &&
                   Main.PlayerVehicle.GetHandle() == PersonalVehicleHandler.TrackedVehicle.GetHandle() &&
                   !IS_CAR_DEAD(Main.PlayerVehicle.GetHandle()) &&
                   !IVTheScripts.IsPlayerOnAMission();
            // Add any additional checks for buffed vehicles if needed
        }

        /// <summary>
        /// Plays sound effects for setting the buff.
        /// </summary>
        public static void PlaySFX()
        {
            PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_MP_READY");
        }

        /// <summary>
        /// Sets the world events for the buff service. This includes time of day and removing money from the player.
        /// </summary>
        public static void SetWorldEvents()
        {
            GET_TIME_OF_DAY(out int beforeTime, out int beforeTimeMinute);
            uint afterTime = (uint)(beforeTime + 3);
            uint afterTimeMinute = (uint)(beforeTimeMinute + 30);
            SET_TIME_OF_DAY(afterTime, afterTimeMinute);
            SKIP_RADIO_FORWARD();

            Main.PlayerPed.PlayerInfo.RemoveMoney(DeterminePrice());
        }

        public static int DeterminePrice()
        {
            var price = Main.PlayerVehicle.Handling.MonetaryValue / 4;
            price = (uint)CommonHelpers.Clamp(price, 1000, 50000);

            var finalPrice = Math.Ceiling((double)price);

            return (int)finalPrice;
        }

        private static void ShowMessageOnce(string message)
        {
            if (!messageShown)
            {
                IVGame.ShowSubtitleMessage(message, 5000);
                messageShown = true;
            }
        }

        /// <summary>
        /// This method saves the buff service locations to the LibertyTweaks.save file.
        /// </summary>
        public static void Save()
        {
            if (Main.GameSaved)
            {
                for (int i = 0; i < BuffServiceLocations.Count; i++)
                {
                    var buffService = BuffServiceLocations[i];
                    Main.GetTheSaveGame().SetBoolean($"BuffServiceUnlocked{i}", buffService.Unlocked);
                }

                Main.GetTheSaveGame().Save();
                Main.Log("Buff service locations saved successfully.");
            }
        }

        /// <summary>
        /// This method loads the buff service locations from the LibertyTweaks.save file, upon game load.
        /// </summary>
        public static void Load()
        {
            for (int i = 0; i < BuffServiceLocations.Count; i++)
            {
                var buffService = BuffServiceLocations[i];
                buffService.Unlocked = Main.GetTheSaveGame().GetBoolean($"BuffServiceUnlocked{i}", false);
            }
        }

    }
}

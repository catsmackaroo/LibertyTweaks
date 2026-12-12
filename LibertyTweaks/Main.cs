using CCL.GTAIV;
using IVSDKDotNet;
using System;
using System.Numerics;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    public class Main : Script
    {
        #region Variables
        private static readonly Random rnd = new Random();
        public static bool VerboseLogging;
        public static bool AllowReplaceFiles;
        public static bool GxtEntries;
        public static bool LocalLibertyTweaksData;
        public static string LibertyTweaksDataLocation;
        public DateTime timer;
        private static CustomIVSave saveGame;
        public static DelayedCalling TheDelayedCaller;
        public static bool firstFrame = true;
        private static readonly Queue<string> messageQueue = new Queue<string>();

        private double lastFixedTickTime = 0;
        private const double fixedTickInterval = 0.5;

        public static IVPed PlayerPed { get; private set; }
        public static int PlayerHandle { get; private set; } = 0;
        public static IVVehicle PlayerVehicle { get; private set; }
        public static int PlayerIndex { get; private set; }
        public static int CarCrashLevel { get; set; }
        public static float CarCrashDamageNormalized { get; private set; }
        public static int PlayerWantedLevel { get; private set; }
        public static float PlayerHealth { get; set; }
        public static Vector3 PlayerPos { get; private set; }
        public static uint Episode { get; private set; }
        public static bool GameSaved { get; private set; }
        public static bool HasBeatenMission { get; private set; }
        public static bool HasDied { get; private set; }
        public static bool HasMissionFailed { get; private set; }
        public static bool HasBeenArrested { get; private set; }
        public static bool IsPlayerInCarProper { get; private set; }
        public static bool IsPlayerOnTrain { get; private set; }
        public static bool IsExplosionNearPlayer { get; private set; }

        private static int _lastMissionsCompleted = 0;
        private static int _lastTotalDeaths = 0;
        private static int _lastTotalFailedMissions = 0;
        private static int _lastTotalArrests = 0;
        #endregion

        #region Functions
        public static int GenerateRandomNumber(int x, int y)
        {
            if (y < x)
            {
                y = x;
            }
            return rnd.Next(x, y + 1);
        }
        public static float GenerateRandomNumberFloat(float x, float y)
        {
            if (y < x)
            {
                y = x;
            }
            return (float)(rnd.NextDouble() * (y - x) + x);
        }
        internal static CustomIVSave GetTheSaveGame()
        {
            return saveGame;
        }
        #endregion

        #region Constructor
        public Main()
        {
            Initialized += Main_Initialized;
            Tick += Main_Tick;
            Drawing += Main_Drawing;
            KeyDown += Main_KeyDown;
            ProcessAutomobile += Main_ProcessAutomobile;
            IngameStartup += Main_IngameStartup;
            GameLoadPriority += Main_GameLoadPriority;
            GameLoad += Main_GameLoad;
            Uninitialize += Main_Uninitialize;
            ProcessCamera += Main_ProcessCamera;
            TheDelayedCaller = new DelayedCalling();
        }

        private void Main_Uninitialize(object sender, EventArgs e)
        {
            if (TheDelayedCaller != null)
            {
                try
                {
                    TheDelayedCaller.ClearAll();
                }
                catch (Exception ex)
                {
                    LogError($"Error clearing delayed calls: {ex.Message}");
                }
                TheDelayedCaller = null;
            }

        }

        /// <summary>
        /// Loads custom files used by LibertyTweaks.
        /// </summary>
        private void Main_GameLoad(object sender, EventArgs e)
        {
            try
            {
                if (WeaponMagazines.enable)
                    WeaponMagazines.LoadFiles();

                if (OverhauledVendor.enable)
                    OverhauledVendor.LoadFiles();
            }
            catch (Exception ex)
            {
                LogError("Main_GameLoad error: " + ex.Message);
            }
        }

        private void Main_Drawing(object sender, EventArgs e)
        {
            try
            {
                NoCursorEscape.Process();
            }
            catch (Exception ex)
            {
                LogError("Main_Drawing error: " + ex.Message);
            }
        }

        /// <summary>
        /// Loads custom files used by LibertyTweaks, that take priority over vanilla files.
        /// </summary>
        private void Main_GameLoadPriority(object sender, EventArgs e)
        {
            try
            {
                ArmoredCops.LoadFiles();
            }
            catch (Exception ex)
            {
                LogError("Main_GameLoadPriority error: " + ex.Message);
            }
        }
        #endregion

        /// <summary>
        /// Grabs if feature or setting is enabled in LibertyTweaks.ini.
        /// </summary>
        private void Main_Initialized(object sender, EventArgs e)
        {
            OnlyRaiseKeyEventsWhenInGame = true;

            System.Version version = Assembly.GetExecutingAssembly().GetName().Version;
            VerboseLogging = Settings.GetBoolean("LIBERTY TWEAKS", "Verbose Logging", false);
            GxtEntries = Settings.GetBoolean("LIBERTY TWEAKS", "GXT Edits", false);
            AllowReplaceFiles = Settings.GetBoolean("LIBERTY TWEAKS", "Allow Replace Files", false);
            LocalLibertyTweaksData = Settings.GetBoolean("LIBERTY TWEAKS", "Local LibertyTweaks Data", false);
            LibertyTweaksDataLocation = Settings.GetValue("LIBERTY TWEAKS", "LibertyTweaks Data Location", "%localappdata%/Rockstar Games/GTA IV/savegames/user_ee000000deadc0de");
            saveGame = CustomIVSave.CreateOrLoadSaveGameData(this, LocalLibertyTweaksData, LibertyTweaksDataLocation);
            TutorialManager.Init(Settings, "LIBERTY TWEAKS");
            Log($"LibertyTweaks version {version} has loaded.");
            WeaponHelpers.InitAddonAnims(Settings);
            VehicleHelpers.LoadParkedCarLocations();

            var generalSection = "GENERAL";
            var pedsSection = "PEDS";
            var worldsSection = "WORLD";
            var vehiclesSection = "VEHICLES";
            var cameraSection = "CAMERA";
            var combatSection = "WEAPONS & COMBAT";
            var progressionSection = "PROGRESSION";
            var fixesSection = "FIXES";

            var hardcoreSection = "HARDCORE MODE";

            Log($"Loading Liberty Tweaks configuration...");
            Log($"Loading category [{generalSection}]...");
            LoadGeneralFeatures(Settings, generalSection);

            Log($"Loading [{pedsSection}]...");
            LoadPedsFeatures(Settings, pedsSection);

            Log($"Loading [{worldsSection}]...");
            LoadWorldFeatures(Settings, worldsSection);

            Log($"Loading [{hardcoreSection}]...");
            LoadHardcoreFeatures(Settings, hardcoreSection);

            Log($"Loading [{vehiclesSection}]...");
            LoadVehicleFeatures(Settings, vehiclesSection);

            Log($"Loading [{cameraSection}]...");
            LoadCameraFeatures(Settings, cameraSection);

            Log($"Loading [{combatSection}]...");
            LoadCombatFeatures(Settings, combatSection);

            Log($"Loading category [{progressionSection}]...");
            LoadProgressionFeatures(Settings, progressionSection);

            Log($"Loading [{fixesSection}]...");
            LoadFixes(Settings, fixesSection);
        }
        private void LoadGeneralFeatures(SettingsFile settings, string section)
        {
            QuickSave.Init(settings, section);
            AutosaveOnCollectibles.Init(settings, section);
            DialogueCombat.Init(settings, section);
            DialogueLooting.Init(settings, section);
            DialogueFalling.Init(settings, section);
            ToggleHUD.Init(settings, section);
            SkipRadioSegments.Init(settings, section);
            LoseStarsWhileUnseen.Init(settings, section);
            WarpToShore.Init(settings, section);
            ImprovedWardrobe.Init(settings, section);
            HUDMenu.Init(settings, section);
            DynamicHUD.Init(settings, section);
            TutorialMessage.Init(settings, section);
            StaminaBar.Init(settings, section);
            StaminaLoss.Init(settings, section);
            StaminaUseDamage.Init(settings, section);
            MoreFreebies.Init(settings, section);
            InteractionMenu.Init(settings, section);
            Autowalk.Init(settings, section);
            BlipLocator.Init(settings, section);
            CinematicBars.Init(settings, section);
        }
        private void LoadProgressionFeatures(SettingsFile settings, string section)
        {
            StaminaProgression.Init(settings, section);
            WeaponProgression.Init(settings, section);
            UnlockCopBlips.Init(settings, section);
        }
        private void LoadPedsFeatures(SettingsFile settings, string section)
        {
            PedsLockDoors.Init(settings, section);
            ImprovedAIAccuracyAndFirerates.Init(settings, section);
            ArmoredCops.Init(settings, section);
            ExtendedPedWeaponPool.Init(settings, section);
            RandomizedPedEuphoria.Init(settings, section);
            CopsCanRoll.Init(settings, section);
            CopsCanDuck.Init(settings, section);
            CopsSeekCoverMore.Init(settings, section);
            GangsHaveArmor.Init(settings, section);
            GangsCanRoll.Init(settings, section);
            VariedPedHealth.Init(settings, section);
            NOoSECruiser.Init(settings, section);
            Tagging.Init(settings, section);
            //PickupOverhaul.Init(settings, Section);
            //MPPed.Init(settings, Section);
            //DynamicTrafficMultiplier.Init(settings, Section);
            //LessLethalHeadshots.Init(settings, Section);
        }
        private void LoadWorldFeatures(SettingsFile settings, string section)
        {
            RecklessDrivers.Init(settings, section);
            DrunkPeds.Init(settings, section);
            Zombies.Init(settings, section);
            EmergencyServiceDispatch.Init(settings, section);
            Mudbogging.Init(settings, section);
            StreetRaces.Init(settings, section);
            UFO.Init(settings, section);
            AlarmOnExplosions.Init(settings, section);
            SearchPoliceTrunks.Init(settings, section);
            RandomPedCarColors.Init(settings, section);
            PrisonerTransport.Init(settings, section);
            OverhauledVendor.Init(settings, section);
            MoreBlips.Init(settings, section);
            HighBeamDrivers.Init(settings, section);
            //Firefights.Init(settings, Section);
        }
        private void LoadCombatFeatures(SettingsFile settings, string section)
        {
            HolsterWeapons.Init(settings, section);
            WeaponMagazines.Init(settings, section);
            SniperMovement.Init(settings, section);
            RemoveWeaponsOnDeath.Init(settings, section);
            HealthRegeneration.Init(settings, section);
            DynamicMovement.Init(settings, section);
            SniperScopeToggle.Init(settings, section);
            RealisticReload.Init(settings, section);
            ArmorPenetration.Init(settings, section);
            ShoulderSwap.Init(settings, section);
            QuickSwitching.Init(settings, section);
            SwitchWhileAiming.Init(settings, section);
            DynamicCrosshair.Init(settings, section);
            WeaponSwapSlowTime.Init(settings, section);
            ImprovedCarExplosions.Init(settings, section);
            SAStyledAutoAim.Init(settings, section);
            RedDotOnCrosshair.Init(settings, section);
            FlashOnHealthDamage.Init(settings, section);
            ShowCrosshairNoAim.Init(settings, section);
            FlashOnKills.Init(settings, section);
            Hitmarker.Init(settings, section);
            CircleCrosshair.Init(settings, section);
            ImprovedRolling.Init(settings, section);
            LethalShotgunHeadshots.Init(settings, section);
            LowAmmoIndicator.Init(settings, section);
            SwitchWeapNoReload.Init(settings, section);
            ActiveReload.Init(settings, section);
            //Flashlight.Init(settings, Section);
        }
        private void LoadVehicleFeatures(SettingsFile settings, string section)
        {
            PersonalVehicleHandler.Init(settings, section);
            VehiclesBreakOnFire.Init(settings, section);
            CarExplosionsRandomized.Init(settings, section);
            CarRollover.Init(settings, section);
            ImprovedCrashes.Init(settings, section);
            HighRPMShaking.Init(settings, section);
            PNSOverhaul.Init(settings, section);
            FlipCarBackOver.Init(settings, section);
            Hydraulics.Init(settings, section);
            SmootherPedals.Init(settings, section);
            ImprovedSirens.Init(settings, section);
            PickupsBike.Init(settings, section);
            CrosshairHelicopter.Init(settings, section);
            EngineHealthBar.Init(settings, section);
        }
        private void LoadFixes(SettingsFile settings, string section)
        {
            LessOvertaking.Init(settings, section);
            IceCreamSpeechFix.Init(settings, section);
            WheelFix.Init(settings, section);
            BrakeLights.Init(settings, section);
            ExtraHospitalSpawn.Init(settings, section);
            CopShotgunFix.Init(settings, section);
            NoCursorEscape.Init(settings, section);
            LoadingFadeIn.Init(settings, section);
            DrivebyInPolice.Init(settings, section);
            NoWantedInVigilante.Init(settings, section);
            NoShootWithPhone.Init(settings, section);
            DisableHUDOnBlindfire.Init(settings, section);
            DisableHUDOnCinematic.Init(settings, section);
            DisableCrosshairWithNoHUD.Init(settings, section);
            RunWithPhone.Init(settings, section);
            TimeSkipFix.Init(settings, section);
            SprintInInteriors.Init(settings, section);
            SmoothZooms.Init(settings, section);
            UnholsteredGunFix.Init(settings, section);
            RollInAirFix.Init(settings, section);
            DeathTimescaleFix.Init(settings, section);
            NoProofsForPeds.Init(settings, section);
            PedFallRagdollFix.Init(settings, section);
            NoSuddenStaminaGain.Init(settings, section);
            RagdollOnKO.Init(settings, section);
            LowerRancherCameraHeight.Init(settings, section);
            PersistentWantedLevel.Init(settings, section);
            //CameraRestored.Init(settings, Section);
        }
        private void LoadCameraFeatures(SettingsFile settings, string section)
        {
            DynamicFOV.Init(settings, section);
            CameraTiltAndRotation.Init(settings, section);
            CameraShake.Init(settings, section);
            CarCrashShake.Init(settings, section);
            CameraDynamicHeight.Init(settings, section);
            CarPassCamShake.Init(settings, section);
            CameraCentering.Init(Settings, section);
            Recoil.Init(settings, section);
            ShakeWhenBulletsAreNear.Init(settings, section);
            RunAndGun.Init(settings, section);
            //CameraInertia.Init(settings, Section);
            FirstPerson.Init(settings, section);
            IncreasedCamPitch.Init(settings, section);
            //CameraSway.Init(settings, Section);
        }
        private void LoadHardcoreFeatures(SettingsFile settings, string section)
        {
            //HardcorePrompt.Init(settings, Section);
            Vitality.Init(settings, section);
            FuelSystem.Init(settings, section);
            Warrant.Init(settings, section);
            PropertyCharges.Init(settings, section);
            TaxisOnlyGoSameIsland.Init(settings, section);
            VehiclesDegrade.Init(settings, section);
        }
        /// <summary>
        /// Starts on first frame in-game. Used for first frame checks, such as grabbing save specific data (e.g stats, LibertyTweaks.save.)
        /// </summary>
        private void Main_IngameStartup(object sender, EventArgs e)
        {
            firstFrame = true;
            TutorialManager.IngameStartup();
            QuickSave.IngameStartup();
            LoadingFadeIn.IngameStartup();
            WeaponMagazines.IngameStartup();
            ImprovedCrashes.IngameStartup();
            //Killcam.IngameStartup();
            PersonalVehicleHandler.IngameStartup();
            ImprovedWardrobe.IngameStartup();
            UnlockCopBlips.IngameStartup();
            StaminaBar.IngameStartup();
            Vitality.IngameStartup();
            MoreBlips.IngameStartup();
            Warrant.IngameStartup();
            PropertyCharges.IngameStartup();
            Episode = GET_CURRENT_EPISODE();

        }

        /// <summary>
        /// For features that alter cameras.
        /// </summary>
        private void Main_ProcessCamera(object sender, EventArgs e)
        {
            try
            {
                if (PlayerPed == null || PlayerHandle == 0 || IS_PAUSE_MENU_ACTIVE())
                    return;

                //if (!PlayerPed.IsInVehicle() && !IS_CHAR_ON_SCREEN(PlayerHandle))
                //    return;

                ShakeWhenBulletsAreNear.Tick();
                CarPassCamShake.Tick();
                SmoothZooms.Tick();
                CameraShake.Tick();
                CameraTiltAndRotation.Tick();
                CameraDynamicHeight.Tick();
                DynamicFOV.Tick();
                LowerRancherCameraHeight.Tick();
                CameraCentering.Tick();
                RunAndGun.Tick();
                FirstPerson.Tick();
                //MiscHelpers.SetFPCam();
                //CameraSway.Tick();
                //CameraInertia.Tick();
            }
            catch (Exception ex)
            {
                LogError("Main_ProcessCamera error: " + ex.Message);
            }
        }

        /// <summary>
        /// For features that alter IVVehicle properties.
        /// </summary>
        private void Main_ProcessAutomobile(UIntPtr vehPtr)
        {
            try
            {
                WheelFix.Process(vehPtr);
                SmootherPedals.Tick();
            }
            catch (Exception ex)
            {
                LogError("Main_ProcessAutomobile error: " + ex.Message);
            }
        }
        private void Main_Tick(object sender, EventArgs e)
        {
            try
            {
                //MiscHelpers.TestControlIDs();
                HandlePlayerStats();
            }
            catch (Exception ex)
            {
                LogError("HandlePlayerStats error: " + ex.Message);
                return;
            }

            if (PlayerHandle == 0) return;

            try
            {
                GET_GAME_TIMER(out uint gameTimer);
                gameTimer = (uint)(gameTimer / 1000.0);
                if (gameTimer - lastFixedTickTime >= fixedTickInterval)
                {
                    lastFixedTickTime = gameTimer;
                    try
                    {
                        FixedTickFeatures();
                    }
                    catch (Exception ex)
                    {
                        LogError("FixedTickFeatures error: " + ex.Message);
                    }
                }

                try
                {
                    TickFeatures();
                }
                catch (Exception ex)
                {
                    LogError("TickFeatures error: " + ex.Message);
                }

                //UnreleasedFeatures();
                try
                {
                    TheDelayedCaller?.Process();
                }
                catch (Exception ex)
                {
                    LogError("DelayedCaller.Process error: " + ex.Message);
                }
            }
            catch (Exception ex)
            {
                LogError("Main_Tick error: " + ex.Message);
            }
        }


        /// <summary>
        /// Runs LibertyTweaks features on every tick.
        /// </summary>
        private void TickFeatures()
        {
            if (PlayerPed == null || PlayerHandle == 0 || IS_PAUSE_MENU_ACTIVE())
                return;

            ProcessMessageQueue();

            WeaponMagazines.Tick();
            SniperMovement.Tick();
            DialogueCombat.Tick();
            DialogueLooting.Tick();
            ArmoredCops.Tick();
            HealthRegeneration.Tick();
            Recoil.Tick();
            RealisticReload.Tick();
            QuickSave.Tick();
            ExtendedPedWeaponPool.Tick();
            ArmorPenetration.Tick();
            RemoveWeaponsOnDeath.Tick();
            CarExplosionsRandomized.Tick();
            StaminaProgression.Tick();
            WeaponProgression.Tick();
            ToggleHUD.Tick();
            BrakeLights.Tick();
            ExtraHospitalSpawn.Tick();
            IceCreamSpeechFix.Tick();
            WheelFix.PreChecks();
            LoadingFadeIn.Tick();
            DynamicMovement.Tick();
            HolsterWeapons.Tick();
            HighRPMShaking.Tick();
            ImprovedCrashes.Tick();
            DrivebyInPolice.Tick();
            NoShootWithPhone.Tick();
            DisableHUDOnBlindfire.Tick();
            DisableCrosshairWithNoHUD.Tick();
            CameraShake.Tick();
            CarCrashShake.Tick();
            LessOvertaking.Tick();
            CarRollover.Tick();
            ShoulderSwap.Tick();
            PNSOverhaul.Tick();
            RunWithPhone.Tick();
            TimeSkipFix.Tick();
            SprintInInteriors.Tick();
            DisableHUDOnCinematic.Tick();
            CameraDynamicHeight.Tick();
            SmoothZooms.Tick();
            SniperScopeToggle.Tick();
            //PersonalVehicleOld.Tick();
            DynamicFOV.Tick();

            // 1.7
            RollInAirFix.Tick();
            RandomizedPedEuphoria.Tick();
            SwitchWhileAiming.Tick();
            ImprovedWardrobe.Tick();
            DeathTimescaleFix.Tick();
            DynamicCrosshair.Tick();
            PedFallRagdollFix.Tick();
            ImprovedCarExplosions.Tick();
            WeaponSwapSlowTime.Tick();
            HUDMenu.Tick();
            DynamicHUD.Tick();
            FlipCarBackOver.Tick();
            MoreFreebies.Tick();
            Hydraulics.Tick();
            //CameraRestored.Tick();
            QuickSwitching.Tick();
            SAStyledAutoAim.Tick();
            CarPassCamShake.Tick();
            CircleCrosshair.Tick();
            ShowCrosshairNoAim.Tick();
            RedDotOnCrosshair.Tick();
            FlashOnHealthDamage.Tick();
            RunAndGun.Tick();
            FlashOnKills.Tick();
            //LessLethalHeadshots.Tick();
            Hitmarker.Tick();
            ShakeWhenBulletsAreNear.Tick();
            TutorialMessage.Tick(Settings);
            StaminaBar.Tick();
            StaminaLoss.Tick();
            UnlockCopBlips.Tick();
            StaminaUseDamage.Tick();
            NoSuddenStaminaGain.Tick();
            ImprovedRolling.Tick();
            RagdollOnKO.Tick();
            ImprovedSirens.Tick();
            LethalShotgunHeadshots.Tick();
            SwitchWeapNoReload.Tick();
            LowAmmoIndicator.Tick();
            FirstPerson.Tick();
            CinematicBars.Tick();
            //TestVehicleFlags.Tick();
            //ImprovedDeathAnimations.Tick();
            //TestUIElement.Tick();
            //ImprovedRolling.Tick();
            //FixedShotgunReload.Tick();

            // 1.8
            RecklessDrivers.Tick();
            DrunkPeds.Tick();
            EmergencyServiceDispatch.Tick();
            Mudbogging.Tick();
            UFO.Tick();
            InteractionMenu.Tick();
            Zombies.Tick();
            StreetRaces.Tick();
            AlarmOnExplosions.Tick();
            PersistentWantedLevel.Tick();
            SearchPoliceTrunks.Tick();
            RandomPedCarColors.Tick();
            PrisonerTransport.Tick();
            NOoSECruiser.Tick();
            Warrant.Tick();
            ActiveReload.Tick();
            Vitality.Tick();
            TutorialManager.Tick();
            PickupsBike.Tick();
            //HardcorePrompt.Tick(Settings);
            CrosshairHelicopter.Tick();
            FuelSystem.Tick();
            PersonalVehicleHandler.Tick();
            OverhauledVendor.Tick();
            MoreBlips.Tick();
            IncreasedCamPitch.Tick();
            Autowalk.Tick();
            PropertyCharges.Tick();
            TaxisOnlyGoSameIsland.Tick();
            HighBeamDrivers.Tick();
            EngineHealthBar.Tick();
            VehiclesDegrade.Tick();
            BlipLocator.Tick();
            Tagging.Tick();
            //Firefights.Tick();
            //PickupOverhaul.Tick();
            //MPPed.Tick();
            //Flashlight.Tick();
            //PlayerNeeds.Tick();
        }

        /// <summary>
        /// Runs features that don't need to be ran every single tick at a fixed rate instead, for performance sake.
        /// </summary>
        private void FixedTickFeatures()
        {
            ImprovedAIAccuracyAndFirerates.Tick();
            PedsLockDoors.Tick();
            VariedPedHealth.Tick();
            AutosaveOnCollectibles.Tick();
            LoseStarsWhileUnseen.Tick();
            DialogueFalling.Tick();
            VehiclesBreakOnFire.Tick();
            CopShotgunFix.Tick();
            UnholsteredGunFix.Tick();
            NoWantedInVigilante.Tick();
            NoProofsForPeds.Tick();
            WarpToShore.Tick();
            CopsCanRoll.Tick();
            CopsCanDuck.Tick();
            CopsSeekCoverMore.Tick();
            GangsCanRoll.Tick();
            GangsHaveArmor.Tick();
        }

        /// <summary>
        /// Grabs player data to be used across all features.
        /// </summary>
        private void HandlePlayerStats()
        {
            PlayerPed = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());
            PlayerHandle = PlayerPed != null ? PlayerPed.GetHandle() : 0;
            PlayerIndex = (int)GET_PLAYER_ID();
            IsExplosionNearPlayer = MiscHelpers.IsExplosionNear(PlayerPos, 20f);

            if (PlayerPed == null || PlayerHandle == 0 || IS_PAUSE_MENU_ACTIVE())
                return;

            IsPlayerInCarProper = IS_CHAR_SITTING_IN_ANY_CAR(PlayerHandle);
            IsPlayerOnTrain = IS_CHAR_IN_ANY_TRAIN(PlayerHandle);

            PlayerPos = PlayerPed.Matrix.Pos;
            PlayerHealth = PlayerPed.Health;
            STORE_WANTED_LEVEL(PlayerIndex, out uint playerWantedLevel);
            PlayerWantedLevel = (int)playerWantedLevel;

            PedAndVehicleHelper.GrabAllPeds();
            PedAndVehicleHelper.GrabAllVehicles();

            PlayerVehicle = IS_CHAR_IN_ANY_CAR(PlayerHandle) ? IVVehicle.FromUIntPtr(PlayerPed.GetVehicle()) : null;
            var (_, damageLevel, normalizedDamage) = PlayerHelper.GetVehicleDamage();
            CarCrashLevel = damageLevel;
            CarCrashDamageNormalized = normalizedDamage;

            GameSaved = CommonHelpers.HasGameSaved();
            Episode = GET_CURRENT_EPISODE();

            int _currentMissionsCompleted = (int)GET_INT_STAT(253);
            int _currentTotalDeaths = (int)GET_INT_STAT(261);
            int _currentTotalFailedMissions = (int)GET_INT_STAT(254);
            int _currentTotalArrests = (int)GET_INT_STAT(419);
            if (firstFrame)
            {
                HasBeatenMission = false;
                HasDied = false;
                HasMissionFailed = false;
                HasBeenArrested = false;
                _lastMissionsCompleted = (int)GET_INT_STAT(253);
                _lastTotalDeaths = (int)GET_INT_STAT(261);
                _lastTotalFailedMissions = (int)GET_INT_STAT(254);
                _lastTotalArrests = (int)GET_INT_STAT(419);

                firstFrame = false;
            }
            HasBeatenMission = _currentMissionsCompleted > _lastMissionsCompleted;
            HasDied = _currentTotalDeaths > _lastTotalDeaths;
            HasMissionFailed = _currentTotalFailedMissions > _lastTotalFailedMissions;
            HasBeenArrested = _currentTotalArrests > _lastTotalArrests;
            _lastMissionsCompleted = _currentMissionsCompleted;
            _lastTotalDeaths = _currentTotalDeaths;
            _lastTotalFailedMissions = _currentTotalFailedMissions;
            _lastTotalArrests = _currentTotalArrests;
        }


        /// <summary>
        /// Checks for keyboard specific key presses.
        /// </summary>
        private void Main_KeyDown(object sender, KeyEventArgs e)
        {
            //if (e.KeyCode == CopyLocationToClipboard.key)
            //    CopyLocationToClipboard.Process();

            if (ShoulderSwap.enableCustomKeys)
            {
                if (e.KeyCode == ShoulderSwap.key)
                    ShoulderSwap.Process();
            }

            if (e.KeyCode == SkipRadioSegments.key)
                SkipRadioSegments.Process();

            if (e.KeyCode == ToggleHUD.key)
                ToggleHUD.Process();

            if (e.KeyCode == QuickSave.key)
                QuickSave.Process();

            if (e.KeyCode == HolsterWeapons.key)
                HolsterWeapons.Process();

            if (e.KeyCode == Keys.LShiftKey)
                DynamicMovement.Process();
        }

        /// <summary>
        /// Logs information related to LibertyTweaks if VerboseLogging is enabled in .ini.
        /// </summary>
        public static void Log(string message, [CallerFilePath] string filePath = "")
        {
            if (VerboseLogging == true)
            {
                var fileName = System.IO.Path.GetFileName(filePath);

                if (fileName == "Main.cs")
                    fileName = string.Empty;
                else
                    fileName = $"[{fileName}]";

                IVGame.Console.Print($"Liberty Tweaks - {fileName} {message}");
            }
        }

        /// <summary>
        /// Logs any errors specific to LibertyTweaks.
        /// </summary>
        public static void LogError(string message)
        {
            IVGame.Console.Print("Liberty Tweaks - Error: " + message);
        }
        /// <summary>
        /// Adds message to queue.
        /// </summary>
        public static void AddMessageToQueue(string message)
        {
            if (string.IsNullOrEmpty(message)) return;

            lock (messageQueue)
            {
                messageQueue.Enqueue(message);
            }
        }

        /// <summary>
        /// Shows any queued messages.
        /// </summary>
        public static void TryShowMessage(string message)
        {
            AddMessageToQueue(message);
        }

        /// <summary>
        /// Checks if help message is being displayed and displays the next queued message when able.
        /// </summary>
        private static void ProcessMessageQueue()
        {
            if (messageQueue.Count == 0) return;

            if (!IS_HELP_MESSAGE_BEING_DISPLAYED() && !NativeUIMenu.IsAnyMenuOpen)
            {
                string messageToDisplay;
                lock (messageQueue)
                {
                    messageToDisplay = messageQueue.Dequeue();
                }

                IVText.TheIVText.ReplaceTextOfTextLabel("PLACEHOLDER_1", messageToDisplay);
                ADD_NEXT_MESSAGE_TO_PREVIOUS_BRIEFS(true);
                PRINT_HELP("PLACEHOLDER_1");
            }
        }
    }
}
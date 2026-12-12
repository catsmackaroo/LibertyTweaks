using CCL.GTAIV;
using LibertyTweaks;
using IVSDKDotNet;
using System;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

// Credits: catsmackaroo

namespace LibertyTweaks
{
    internal class PersonalVehicleHandler
    {

        public static bool Enable;
        public static bool EnableShowNearOnMissions;
        public static bool EnableBasicSystem;
        public static bool EnableTrackerSystem;
        public static bool EnableTrackerServiceLocations;
        public static bool EnableVehicleBuffs;
        public static bool EnableBuffServiceLocations;
        public static bool EnableImpounds;
        public static bool FirstFrame = true;

        public static IVVehicle BasicVehicle;
        public static IVVehicle TrackedVehicle;

        public static bool ShouldDeliver = false;

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            PersonalVehicleHandler.Section = section;
            Enable = settings.GetBoolean(section, "Personal Vehicles", false);
            EnableShowNearOnMissions = settings.GetBoolean(section, "Personal Vehicles - Tracked Blip Hides On Missions", false);
            EnableBasicSystem = settings.GetBoolean(section, "Personal Vehicles - Basic Vehicles", false);
            EnableTrackerSystem = settings.GetBoolean(section, "Personal Vehicles - Tracker Service", false);
            EnableTrackerServiceLocations = settings.GetBoolean(section, "Personal Vehicles - Load Service Locations", false);
            EnableVehicleBuffs = settings.GetBoolean(section, "Personal Vehicles - Vehicle Buff Service", true);
            EnableBuffServiceLocations = settings.GetBoolean(section, "Personal Vehicles - Load Buff Service Locations", true);
            EnableImpounds = settings.GetBoolean(section, "Personal Vehicles - Impounds", true);

            if (EnableTrackerSystem)
            {
                TrackerServices.Init(settings, section);
                Impound.Init();
            }

            if (EnableVehicleBuffs)
                BuffServices.Init();

            if (Enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!Enable)
                return;

            if (FirstFrame)
                InitializeFirstFrame();

            // bugged rn
            //if (NativeControls.IsGameKeyPressed(0, GameKey.RadarZoom))
            //{
            //    ShowIcon();
            //}
            if (EnableTrackerSystem)
            {
                if (IVTheScripts.IsPlayerOnAMission() && (IS_SCREEN_FADING() || IS_SCREEN_FADED_OUT()))
                {
                    if (LibertyTweaks.TrackedVehicle.vehBlip != null)
                    {
                        LibertyTweaks.TrackedVehicle.vehBlip.Delete();
                        LibertyTweaks.TrackedVehicle.vehBlip = null;
                    }
                    return;
                }

                HandleTrackerService();
                HandleTrackedVehicles();
                Impound.Tick();

                if (TrackedVehicle != null)
                {
                    var currentData = LibertyTweaks.TrackedVehicle.CurrentVehicleData;

                    if (currentData != null && currentData.IsDestroyed)
                    {
                        return;
                    }

                    if (TrackedVehicle.Matrix.Pos == new Vector3(0, 0, 0))
                    {
                        if (LibertyTweaks.TrackedVehicle.vehBlip != null)
                        {
                            LibertyTweaks.TrackedVehicle.vehBlip.Delete();
                            LibertyTweaks.TrackedVehicle.vehBlip = null;
                        }
                        LibertyTweaks.TrackedVehicle.Load(false);
                        LibertyTweaks.TrackedVehicle.CreateBlip(TrackedVehicle, 1.0f);
                    }

                    if (Main.HasBeatenMission || Main.HasDied || Main.HasMissionFailed)
                        ShouldDeliver = true;

                    if (ShouldDeliver && !Main.PlayerPed.Dead)
                        VehicleHelpers.TeleportVehicleNearby(TrackedVehicle);
                }
            }

            if (EnableBasicSystem)
                HandleBasicVehicle();

            if (EnableVehicleBuffs)
            {
                HandleVehicleBuffService();
            }
        }
        private static void InitializeFirstFrame()
        {
            if (EnableBasicSystem)
                LibertyTweaks.BasicVehicle.Load();

            if (EnableTrackerSystem)
            {
                TrackerServices.Load();
                LibertyTweaks.TrackedVehicle.Load();
            }

            if (EnableVehicleBuffs)
                BuffServices.Load();

            FirstFrame = false;
        }

        private static void ShowIcon()
        {
            var activeData = LibertyTweaks.TrackedVehicle.CurrentVehicleData;

            if (activeData == null || activeData.VehicleInstance == null || !activeData.VehicleInstance.Exists())
                return;

            IVVehicle veh = activeData.VehicleInstance;
            int vehHandle = veh.GetHandle();

            if (vehHandle == 0)
                return;

            Vector3 vehPos = veh.Matrix.Pos;
            Vector3 targetPos = new Vector3(vehPos.X, vehPos.Y, vehPos.Z + 1.5f);

            GET_GAME_VIEWPORT_ID(out int viewport);
            bool projected = GET_VIEWPORT_POSITION_OF_COORD(
                targetPos.X,
                targetPos.Y,
                targetPos.Z,
                viewport,
                out float screenX,
                out float screenY
            );


            IVGame.ShowSubtitleMessage(projected.ToString());

            GET_SCREEN_RESOLUTION(out int width, out int height);

            bool onScreen = screenX >= 0 && screenX <= width && screenY >= 0 && screenY <= height;

            if (onScreen)
            {
                SET_TEXT_SCALE(0.5f, 0.5f);
                SET_TEXT_DROPSHADOW(true, 0, 0, 0, 255);
                SET_TEXT_COLOUR(255, 255, 255, 255);

                float drawX = screenX / (float)width;
                float drawY = screenY / (float)height;

                DISPLAY_TEXT_WITH_LITERAL_STRING(
                    drawX,
                    drawY,
                    "STRING",
                    "~BLIP_79~"
                );
            }
        }
        private static void HandleVehicleBuffService()
        {
            if (TrackedVehicle.GetHandle() != 0)
            {
                BuffServices.HasFoundBuffLocation();
                BuffServices.ManageBlips();
                BuffServices.HandleBuffs();
                BuffServices.IsPlayerAtBuffService();
                BuffServices.Save();

                if (BuffServices.IsPlayerAtBuffService() && BuffServices.WouldBuffServiceBeAccepted())
                {
                    if (NativeControls.IsGameKeyPressed(0, GameKey.SoundHorn))
                    {
                        BuffServices.EnterBuffMenu();
                    }
                }
                else
                {
                    if (BuffServices.currentMenu != null && BuffServices.currentMenu.IsActive)
                    {
                        BuffServices.currentMenu.Hide();
                    }
                }

                if (BuffServices.currentMenu != null && BuffServices.currentMenu.IsActive)
                {
                    BuffServices.currentMenu.Tick();
                }
            }
        }
        private static void HandleTrackerService()
        {
            TrackerServices.HasFoundTrackerLocation();
            TrackerServices.ManageBlips();
            TrackerServices.IsPlayerAtTrackerService();
            TrackerServices.Save();
        }
        private static void HandleTrackedVehicles()
        {
            if (TrackedVehicle == null || TrackedVehicle.GetHandle() == 0)
            {
                return;
            }
            else
            {
                LibertyTweaks.TrackedVehicle.HandleChecks();
                LibertyTweaks.TrackedVehicle.HandleBlip();
                LibertyTweaks.TrackedVehicle.Save();
            }
        }
        private static void HandleBasicVehicle()
        {
            if (TrackedVehicle != null && Main.PlayerVehicle == TrackedVehicle)
                return;

            if (CanVehicleBePersonal(false))
                LibertyTweaks.BasicVehicle.SetCurrentVehicle();

            if (BasicVehicle != null && BasicVehicle.GetHandle() != 0)
            {
                LibertyTweaks.BasicVehicle.HandleChecks();
                LibertyTweaks.BasicVehicle.HandleBlip();
                LibertyTweaks.BasicVehicle.Save();
            }
        }


        public static void IngameStartup()
        {
            FirstFrame = true;
        }

        public static bool CanVehicleBePersonal(bool ignoreBasic)
        {
            if (!IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                return false;

            if (IVTheScripts.IsPlayerOnAMission())
                return false;

            GET_DRIVER_OF_CAR(Main.PlayerVehicle.GetHandle(), out int driver);
            if (driver != Main.PlayerHandle)
                return false;

            if (Main.PlayerVehicle == null)
                return false;

            if (IS_CAR_DEAD(Main.PlayerVehicle.GetHandle()))
                return false;

            if (Main.PlayerVehicle.GetHandle() == BasicVehicle.GetHandle() && !ignoreBasic)
                return false;

            if (Main.PlayerVehicle.GetHandle() == TrackedVehicle.GetHandle())
                return false;

            return true;
        }
    }
}

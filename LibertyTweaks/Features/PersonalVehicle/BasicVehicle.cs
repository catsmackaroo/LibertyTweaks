using CCL.GTAIV;
using static IVSDKDotNet.Native.Natives;
using System;
using System.Numerics;
using IVSDKDotNet;

namespace LibertyTweaks
{
    internal class BasicVehicle
    {
        private static NativeBlip vehBlip;
        private static readonly object vehicleLock = new object(); // Lock object

        /// <summary>
        /// Sets the current vehicle as a basic personal vehicle by marking it as a mission vehicle, thus never deleting.
        /// </summary>
        public static void SetCurrentVehicle()
        {
            lock (vehicleLock)
            {
                if (Main.PlayerVehicle == null || Main.PlayerVehicle == PersonalVehicleHandler.TrackedVehicle)
                    return;

                Reset();
                PersonalVehicleHandler.BasicVehicle = Main.PlayerVehicle;
                Main.PlayerVehicle.SetAsMissionVehicle();
            }
        }

        /// <summary>
        /// Resets the basic vehicle. Sets to null & marks as no longer needed.
        /// </summary>
        public static void Reset()
        {
            lock (vehicleLock)
            {
                if (PersonalVehicleHandler.BasicVehicle != null && PersonalVehicleHandler.BasicVehicle.GetHandle() != 0)
                {
                    if (PersonalVehicleHandler.BasicVehicle.GetHandle() != PersonalVehicleHandler.TrackedVehicle.GetHandle())
                    {
                        if (PersonalVehicleHandler.BasicVehicle != null && PersonalVehicleHandler.BasicVehicle.Exists())
                        {
                            try
                            {
                                if (PersonalVehicleHandler.BasicVehicle != null && PersonalVehicleHandler.BasicVehicle.GetHandle() != 0 && PersonalVehicleHandler.BasicVehicle.Exists())
                                {
                                    try
                                    {
                                        PersonalVehicleHandler.BasicVehicle.MarkAsNoLongerNeeded();
                                        PersonalVehicleHandler.BasicVehicle = null;
                                    }
                                    catch (Exception)
                                    {
                                        Main.Log("Object exception for basic vehicle.");
                                    }
                                }
                            }
                            catch { }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Checks if the basic vehicle is dead. If so, it resets the vehicle.
        /// </summary>
        public static void HandleChecks()
        {
            lock (vehicleLock)
            {
                if (IsVehicleInvalid())
                {
                    Reset();
                    return;
                }

                try
                {
                    if (IS_CAR_DEAD(PersonalVehicleHandler.BasicVehicle.GetHandle()))
                        Reset();
                }
                catch (Exception ex)
                {
                    Main.LogError("Error: " + ex.Message);
                }
            }
        }

        private static DateTime lastBlipTick = DateTime.MinValue;
        /// <summary>
        /// Handles blip behavior for basic personal vehicles.
        /// </summary>
        public static void HandleBlip()
        {
            const int tickIntervalMs = 200;
            var now = DateTime.UtcNow;
            if ((now - lastBlipTick).TotalMilliseconds < tickIntervalMs)
                return;
            lastBlipTick = now;

            if (IsVehicleInvalid())
            {
                Reset();
                return;
            }

            bool isPlayerInCar = IS_CHAR_IN_CAR(Main.PlayerHandle, PersonalVehicleHandler.BasicVehicle.GetHandle());
            bool isCarDead = IS_CAR_DEAD(PersonalVehicleHandler.BasicVehicle.GetHandle());

            if (isPlayerInCar || isCarDead)
            {
                DeleteBlip();
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.RadarZoom))
            {
                if (vehBlip == null || !vehBlip.IsValid)
                {
                    CreateBlip();
                }
            }
            else
            {
                if (vehBlip != null && vehBlip.IsValid)
                {
                    DeleteBlip();
                }
            }
        }

        /// <summary>
        /// Handles saving of the basic vehicle. Saves to LibertyTweaks.save file.
        /// </summary>
        public static void Save()
        {
            if (!Main.GameSaved) return;

            var vehicle = PersonalVehicleHandler.BasicVehicle;

            if (vehicle == null)
            {
                Main.Log("Basic vehicle save skipped: Vehicle reference is null.");
                return;
            }

            int vehicleHandle = vehicle.GetHandle();
            if (vehicleHandle == 0 || !DOES_VEHICLE_EXIST(vehicleHandle))
            {
                Main.Log("Basic vehicle save skipped: Vehicle handle invalid or non-existent.");
                return;
            }

            var name = vehicle.Handling?.Name ?? "UNKNOWN";
            GET_CAR_MODEL(vehicleHandle, out uint modelID);

            var color1 = vehicle.PrimaryColor;
            var color2 = vehicle.SecondaryColor;
            var color3 = vehicle.TertiaryColor;
            var color4 = vehicle.QuaternaryColor;
            var engineHP = vehicle.EngineHealth;
            var petrolHP = vehicle.PetrolTankHealth;
            var heading = vehicle.GetHeading();
            var pos = vehicle.Matrix != null ? vehicle.Matrix.Pos : Vector3.Zero;
            var dirt = vehicle.DirtLevel;
            var savedInCar = IS_CHAR_IN_CAR(Main.PlayerHandle, vehicleHandle);

            bool[] extras = new bool[10];
            for (int i = 1; i < extras.Length; i++)
            {
                extras[i] = IS_VEHICLE_EXTRA_TURNED_ON(vehicleHandle, (uint)i);
            }

            var saveGame = Main.GetTheSaveGame();
            if (saveGame != null)
            {
                saveGame.SetValue("BasicVehicleName", name);
                saveGame.SetInteger("BasicVehicleModel", (int)modelID);
                saveGame.SetInteger("BasicVehicleColor1", color1);
                saveGame.SetInteger("BasicVehicleColor2", color2);
                saveGame.SetInteger("BasicVehicleColor3", color3);
                saveGame.SetInteger("BasicVehicleColor4", color4);
                saveGame.SetFloat("BasicVehicleEngineHealth", engineHP);
                saveGame.SetFloat("BasicVehiclePetrolTankHealth", petrolHP);
                saveGame.SetFloat("BasicVehicleHeading", heading);
                saveGame.SetVector3("BasicVehiclePosition", pos);
                saveGame.SetFloat("BasicVehicleDirt", dirt);
                saveGame.SetBoolean("BasicVehicleSavedInCar", savedInCar);

                for (int i = 1; i < extras.Length; i++)
                {
                    saveGame.SetBoolean($"BasicVehicleExtra{i}", extras[i]);
                }

                saveGame.Save();
                Main.Log("Basic vehicle saved successfully.");
            }
        }

        /// <summary>
        /// Loads the basic vehicle from the LibertyTweaks.save file, upon game load.
        /// </summary>
        public static void Load()
        {

            PersonalVehicleHandler.BasicVehicle = null;

            string name = Main.GetTheSaveGame().GetValue("BasicVehicleName");
            uint modelID = (uint)Main.GetTheSaveGame().GetInteger("BasicVehicleModel");
            Vector3 pos = Main.GetTheSaveGame().GetVector3("BasicVehiclePosition");
            byte color1 = (byte)Main.GetTheSaveGame().GetInteger("BasicVehicleColor1");
            byte color2 = (byte)Main.GetTheSaveGame().GetInteger("BasicVehicleColor2");
            byte color3 = (byte)Main.GetTheSaveGame().GetInteger("BasicVehicleColor3");
            byte color4 = (byte)Main.GetTheSaveGame().GetInteger("BasicVehicleColor4");
            float engineHP = Main.GetTheSaveGame().GetFloat("BasicVehicleEngineHealth");

            float petrolHP = Main.GetTheSaveGame().GetFloat("BasicVehiclePetrolTankHealth");

            float heading = Main.GetTheSaveGame().GetFloat("BasicVehicleHeading");
            float dirt = Main.GetTheSaveGame().GetFloat("BasicVehicleDirt");
            bool savedInCar = Main.GetTheSaveGame().GetBoolean("BasicVehicleSavedInCar");

            bool[] extras = new bool[10];
            for (int i = 0; i < extras.Length; i++)
            {
                extras[i] = Main.GetTheSaveGame().GetBoolean($"BasicVehicleExtra{i}");
            }

            if (!string.IsNullOrEmpty(name))
            {
                try
                {
                    int closestCar = GET_CLOSEST_CAR(pos, 20f, 0, 70);
                    if (closestCar != 0)
                    {
                        MARK_CAR_AS_NO_LONGER_NEEDED(closestCar);
                        DELETE_CAR(ref closestCar);
                    }

                    PersonalVehicleHandler.BasicVehicle = NativeWorld.SpawnVehicle(modelID, pos, out int savedVehicleHandle, true);

                    if (savedInCar)
                    {
                        _TASK_ENTER_CAR_AS_DRIVER(Main.PlayerHandle, savedVehicleHandle, 1);
                        SET_CAR_ENGINE_ON(savedVehicleHandle, true, true);
                    }

                    CHANGE_CAR_COLOUR(savedVehicleHandle, color1, color2);
                    SET_EXTRA_CAR_COLOURS(savedVehicleHandle, color3, color4);
                    SET_CAR_ON_GROUND_PROPERLY(savedVehicleHandle);
                    SET_CAR_HEADING(savedVehicleHandle, heading);

                    SET_VEHICLE_DIRT_LEVEL(savedVehicleHandle, dirt);
                    SET_HAS_BEEN_OWNED_BY_PLAYER(savedVehicleHandle, true);
                    PersonalVehicleHandler.BasicVehicle.VehicleFlags.NeedsToBeHotWired = false;

                    for (int i = 0; i < extras.Length; i++)
                    {
                        if (extras[i])
                            TURN_OFF_VEHICLE_EXTRA(savedVehicleHandle, i, false);
                        else
                            TURN_OFF_VEHICLE_EXTRA(savedVehicleHandle, i, true);
                    }

                    PersonalVehicleHandler.BasicVehicle.EngineHealth = engineHP;
                    PersonalVehicleHandler.BasicVehicle.PetrolTankHealth = petrolHP;
                }
                catch (Exception ex)
                {
                    Main.LogError("Error spawning vehicle: " + ex.Message);
                }
            }
            else
            {
                Main.Log("No basic vehicle found.");
            }
        }

        // Herlper methods for readability
        private static bool IsVehicleInvalid()
        {
            return PersonalVehicleHandler.BasicVehicle == null || PersonalVehicleHandler.BasicVehicle.GetHandle() == 0 || !PersonalVehicleHandler.BasicVehicle.Exists() || PersonalVehicleHandler.BasicVehicle.Matrix.Pos == new Vector3(0, 0, 0);
        }

        private static void DeleteBlip()
        {
            vehBlip?.Delete();
            vehBlip = null;
        }

        private static void CreateBlip()
        {
            vehBlip = PersonalVehicleHandler.BasicVehicle.AttachBlip();
            vehBlip.Icon = BlipIcon.Building_Garage;
            vehBlip.Scale = 0f;
        }
    }
}

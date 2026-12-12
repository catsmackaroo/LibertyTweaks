using CCL.GTAIV;
using IVSDKDotNet;
using System;
using System.Numerics;
using System.Windows.Forms;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class QuickSave
    {
        private static bool enable;
        private static bool location;
        private static bool quickOrSelected;
        private static bool useMenu;
        public static Keys key;

        // Controller Support
        private static uint padIndex = 0;
        private static ControllerButton controllerKey1;
        private static ControllerButton controllerKey2;
        private static DateTime lastProcessTime = DateTime.MinValue;
        private static readonly TimeSpan delay = TimeSpan.FromMilliseconds(500);

        private static Vector3 lastSavedPosition;
        private static bool firstFrame = true;

        public static string section { get; private set; }

        private static SimpleMenu quickSaveMenu;
        private static bool quickSaveMenuActive = false;

        public static void Init(SettingsFile settings, string section)
        {
            QuickSave.section = section;
            enable = settings.GetBoolean(section, "Quick-Saving", false);
            location = settings.GetBoolean(section, "Quick-Saving - Save Location", false);
            quickOrSelected = settings.GetBoolean(section, "Quick-Saving - Select Saves", false);
            useMenu = settings.GetBoolean(section, "Quick-Saving - Use Menu", false);

            key = settings.GetKey(section, "Quick-Saving - Key", Keys.F9);
            controllerKey1 = (ControllerButton)settings.GetInteger(section, "Quick-Saving - Controller Key", (int)ControllerButton.BUTTON_DPAD_DOWN);
            controllerKey2 = (ControllerButton)settings.GetInteger(section, "Quick-Saving - Controller Key 2", (int)ControllerButton.BUTTON_START);

            if (enable)
            {
                Main.Log("QuickSave initialized...");
                Main.Log($"Save Location: {location} | Select Saves: {quickOrSelected} | Use Menu: {useMenu} | Key: {key}");
            }
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (location)
            {
                if (lastSavedPosition == null)
                    return;

                if (firstFrame)
                {
                    lastSavedPosition = Main.GetTheSaveGame().GetVector3("PlayerPosition");
                    float lastSavedPlayerHeading = Main.GetTheSaveGame().GetFloat("PlayerHeading");

                    if (lastSavedPosition != Vector3.Zero)
                    {
                        if (lastSavedPlayerHeading != 0)
                        {
                            Main.PlayerPed.Teleport(lastSavedPosition, false, true);
                            SET_CHAR_HEADING(Main.PlayerHandle, lastSavedPlayerHeading);
                            CLEAR_ROOM_FOR_CHAR(Main.PlayerHandle);
                        }
                    }

                    firstFrame = false;
                }
                
                if (Main.GetTheSaveGame().IsGameSaving())
                {
                    Main.GetTheSaveGame().SetVector3("PlayerPosition", Main.PlayerPed.Matrix.Pos);
                    Main.GetTheSaveGame().SetFloat("PlayerHeading", Main.PlayerPed.GetHeading());
                    Main.GetTheSaveGame().Save();
                    Main.Log("Saved player position: " + Main.PlayerPed.Matrix.Pos);
                }
            }

            if (IS_USING_CONTROLLER())
            {
                bool bothKeysPressed =
                    NativeControls.IsControllerButtonPressed(padIndex, controllerKey1) &&
                    NativeControls.IsControllerButtonPressed(padIndex, controllerKey2);

                if (bothKeysPressed && DateTime.Now - lastProcessTime >= delay)
                {
                    Process();
                    lastProcessTime = DateTime.Now;
                }
            }

            if (quickSaveMenuActive && quickSaveMenu != null)
                quickSaveMenu.Tick();
        }

        public static void IngameStartup()
        {
            if (!enable)
                return;

            if (!location)
                return;

            firstFrame = true;
        }

        private static void ShowQuickSaveMenu()
        {
            if (quickSaveMenu == null)
            {
                quickSaveMenu = new SimpleMenu("Save Options")
                {
                    OnHide = () => quickSaveMenuActive = false
                };
            }

            quickSaveMenu.ClearItems();

            quickSaveMenu.AddItem(
                () => "Quick Save",
                () =>
                {
                    quickSaveMenu.Hide();
                    NativeGame.DoAutoSave();
                },
                () => "Instantly saves your game."
            );

            quickSaveMenu.AddItem(
                () => "Save Through Menu",
                () =>
                {
                    quickSaveMenu.Hide();
                    NativeGame.ShowSaveMenu();
                },
                () => "Opens the standard save menu."
            );

            quickSaveMenu.AddItem(
                () => "~r~Exit~s~",
                () => quickSaveMenu.Hide()
            );

            quickSaveMenu.Show();
            quickSaveMenuActive = true;
        }

        public static void Process()
        {
            if (!enable)
                return;

            float heightAboveGround = IVPedExtensions.GetHeightAboveGround(Main.PlayerPed);
            bool autoSaveStatus = GET_IS_AUTOSAVE_OFF();

            if (heightAboveGround < 2)
            {
                if (IS_PED_RAGDOLL(Main.PlayerHandle))
                    return;

                if (IVTheScripts.IsPlayerOnAMission())
                    return;

                if (useMenu)
                {
                    // Menu doesn't work in cars
                    if (IS_CHAR_IN_CAR(Main.PlayerHandle, PersonalVehicleHandler.TrackedVehicle.GetHandle()) ||
                        IS_CHAR_IN_CAR(Main.PlayerHandle, PersonalVehicleHandler.BasicVehicle.GetHandle()))
                    {
                        NativeGame.DoAutoSave();
                        return;
                    }

                    if (!quickSaveMenuActive)
                        ShowQuickSaveMenu();

                    return;
                }

                if (!quickOrSelected)
                {
                    if (autoSaveStatus == true)
                    {
                        IVGame.ShowSubtitleMessage("Auto-save is currently disabled.");
                        return;
                    }
                    else
                    {
                        NativeGame.DoAutoSave();
                    }
                }
                else
                {
                    if (IS_CHAR_IN_CAR(Main.PlayerHandle, PersonalVehicleHandler.TrackedVehicle.GetHandle()) ||
                        IS_CHAR_IN_CAR(Main.PlayerHandle, PersonalVehicleHandler.BasicVehicle.GetHandle()))
                    {
                        NativeGame.DoAutoSave();
                    }
                    else
                    {
                        NativeGame.ShowSaveMenu();
                    }
                }
            }
        }
    }
}

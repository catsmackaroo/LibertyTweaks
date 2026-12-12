using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Hooking;
using IVSDKDotNet.Native;
using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Numerics;
using System.Windows.Forms;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class InteractionMenu
    {
        public static bool Enable;
        public static int keyboardKey = (int)eKey.KEY_M;
        public static string Section { get; private set; }

        private static DateTime lastActionKeyTime = DateTime.MinValue;
        private static readonly TimeSpan doubleTapThreshold = TimeSpan.FromMilliseconds(400);
        private static bool actionKeyWasDown = false;

        public static bool freemodeActive = false;

        public static NativeUIMenu.MenuStyle CurrentStyle = NativeUIMenu.MenuStyle.Default;

        private const int Hats = 100;
        private const int Glasses = 101;
        private const int Masks = 8;

        private static NativeUIMenu interactionMenu;
        private static NativeUIMenu settingsSubMenu;
        private static NativeUIMenu quickGpsMenu;
        private static NativeUIMenu skipTimeMenu;
        private static NativeUIMenu radioMenu;
        private static NativeUIMenu quickSaveSubMenu;
        private static NativeUIMenu actionMenu;
        private static NativeUIMenu progressionMenu;
        private static NativeUIMenu hudMenu;
        private static NativeUIMenu hudTriggersMenu;
        private static NativeUIMenu radarTriggersMenu;
        private static NativeUIMenu vitalityMenu;
        private static NativeUIMenu vitalityDefectsMenu;
        private static NativeUIMenu vitalityDrainMenu;
        private static NativeUIMenu snacksMenu;
        private static NativeUIMenu personalVehiclesSubMenu;
        private static NativeUIMenu personalVehiclesManagementMenu;
        private static NativeUIMenu personalVehiclesDoorsMenu;
        private static NativeUIMenu personalVehiclesRemoteControlsMenu;
        private static NativeUIMenu accessoriesMenu;

        private static bool _startedDrinking = false;
        private static int currentDrinkObj = 0;

        private static bool hasPlayersWeaponsDisabled = false;

        public static void Init(SettingsFile settings, string section)
        {
            InteractionMenu.Section = section;
            Enable = settings.GetBoolean(section, "Interaction Menu", true);
            keyboardKey = settings.GetInteger(section, "Interaction Menu - Keyboard Key", (int)eKey.KEY_M);

            if (Enable)
                Main.Log("script initialized...");
        }

        private static bool InitialChecks()
        {
            if (!IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
                return false;

            return true;
        }

        public static void Tick()
        {
            if (!Enable) return;

            if (!InitialChecks()) return;

            if (ImprovedWardrobe.wardrobeActive || ImprovedWardrobeClothesVanStore.storeActive) { return; }

            if (IS_HELP_MESSAGE_BEING_DISPLAYED() && !IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("PLACEHOLDER_1")
                || ImprovedWardrobeClothesVanStore.storeActive || ImprovedWardrobe.wardrobeActive
                || MiscHelpers.AreMiscHelpMessagesDisplayed() || IS_MOBILE_PHONE_CALL_ONGOING()) { return; }

            bool key = IS_USING_CONTROLLER()&&NativeControls.IsGameKeyPressed(0, GameKey.Action);

            if (!IS_USING_CONTROLLER() && PlayerHelper.IsKeyboardKeyPressedWithDelay(keyboardKey, 250))
            {
                ShowMainMenu();
            }

            if (key && !actionKeyWasDown)
            {
                var now = DateTime.UtcNow;
                if ((now - lastActionKeyTime) < doubleTapThreshold)
                {
                    ShowMainMenu();
                    lastActionKeyTime = now;
                }
                else
                {
                    lastActionKeyTime = now;
                }
            }

            actionKeyWasDown = key;

            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
            {
                NativeUIMenu.CurrentMenu.Tick();

                TURN_OFF_RADIOHUD_IN_LOBBY();

                if (!hasPlayersWeaponsDisabled)
                {
                    BLOCK_PED_WEAPON_SWITCHING(Main.PlayerHandle, true);
                    hasPlayersWeaponsDisabled = true;
                }
            }
            else if (hasPlayersWeaponsDisabled)
            {
                BLOCK_PED_WEAPON_SWITCHING(Main.PlayerHandle, false);
                hasPlayersWeaponsDisabled = false;
            }

            if (radioMenu != null && radioMenu.IsActive)
            {
                UpdateRadioMenuTitle();
            }

            ThrowBottles();
        }

        public static void ShowMainMenu()
        {
            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
                return;

            if (interactionMenu == null)
            {
                interactionMenu = new NativeUIMenu("Interaction Menu", "Main Options", CurrentStyle)
                {
                    OnHide = () => { /* */ }
                };
            }

            interactionMenu.ClearItems();
            interactionMenu.Title = "Interaction Menu";
            interactionMenu.Subtitle = "Main Options";
            interactionMenu.Style = CurrentStyle;

            if (IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
            {
                interactionMenu.AddItem(
                    () => "Quick GPS",
                    () => { interactionMenu.Hide(); ShowQuickGpsMenu(); },
                    () => "Browse GPS options on the fly."
                );

                interactionMenu.AddItem(
                    () => "HUD",
                    () => { interactionMenu.Hide(); ShowHudMenu(); },
                    () => "Customize HUD and radar behavior."
                );

                if (!IVTheScripts.IsPlayerOnAMission())
                {
                    if (!PlayerHelper.IsPlayerInOrNearCombat())
                    {
                        interactionMenu.AddItem(
                            () => "Quick Save",
                            () => { interactionMenu.Hide(); DO_AUTO_SAVE(); },
                            () => "Perform a quick save."
                        );

                        interactionMenu.AddItem(
                            () => "Skip Time",
                            () => { interactionMenu.Hide(); ShowSkipTimeMenu(); },
                            () => "Passes time by 3 hours."
                        );
                    }
                }
            }
            else
            {
                interactionMenu.AddItem(
                    () => "Radio",
                    () => { interactionMenu.Hide(); ShowRadioMenu(); },
                    () => "Browse on-foot radio options."
                );

                interactionMenu.AddItem(
                    () => "HUD",
                    () => { interactionMenu.Hide(); ShowHudMenu(); },
                    () => "Customize HUD and radar behavior."
                );

                interactionMenu.AddItem(
                    () => "Actions",
                    () => { interactionMenu.Hide(); ShowPlayAnimMenu(); },
                    () => "Browse character actions to play."
                );

                interactionMenu.AddItem(
                    () => "Accessories",
                    () => { interactionMenu.Hide(); ShowAccessoriesMenu(); },
                    () => "Change hats, glasses, or masks on foot."
                );

                var desc = Vitality.Enable ? "Eat or drink purchased items to recover health, stamina and vitality." : "Eat or drink purchased items to recover health and stamina.";
                interactionMenu.AddItem(
                    () => "Snacks",
                    () => { interactionMenu.Hide(); ShowSnacksMenu(); },
                    () => desc
                );

                if (!IVTheScripts.IsPlayerOnAMission())
                {
                    if (!PlayerHelper.IsPlayerInOrNearCombat())
                    {
                        interactionMenu.AddItem(
                            () => "Skip Time",
                            () => { interactionMenu.Hide(); ShowSkipTimeMenu(); },
                            () => "Pass time by up to 12 hours."
                        );

                        interactionMenu.AddItem(
                            () => "Quick Save",
                            () => { interactionMenu.Hide(); ShowQuickSaveSubMenu(); },
                            () => "Open quick-save options."
                        );
                    }
                }
            }

            if (PersonalVehicleHandler.EnableTrackerSystem && TrackedVehicle.PersonalVehicles.Exists(v => v != null))
            {
                interactionMenu.AddItem(
                    () => "Manage Vehicles",
                    () => { interactionMenu.Hide(); ShowPersonalVehiclesMenu(); },
                    () => "Manage and request your personal vehicles."
                );
            }

            interactionMenu.AddItem(
                () => "Progression",
                () => { interactionMenu.Hide(); ShowProgressionMenu(); },
                () => "View Progression Levels."
            );

            if (Vitality.Enable)
            {
                interactionMenu.AddItem(
                    () => "Vitality",
                    () => { interactionMenu.Hide(); ShowVitalityMenu(); },
                    () => "View character vitality and status."
                );
            }

            interactionMenu.AddItem(
                () => "Settings",
                () => { interactionMenu.Hide(); ShowSettingsSubMenu(); },
                () => "Customize menu style and input settings."
            );

            interactionMenu.AddItem(
                () => "~r~Exit~s~",
                () => interactionMenu.Hide()
            );

            interactionMenu.Show();
        }

        private static void ShowSettingsSubMenu()
        {
            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
                return;

            if (settingsSubMenu == null)
            {
                settingsSubMenu = new NativeUIMenu("Settings", "Menu Customization", CurrentStyle);
            }

            settingsSubMenu.Style = CurrentStyle;
            settingsSubMenu.ClearItems();

            settingsSubMenu.AddItem(
                () => $"Mouse Input: {(NativeUIMenu.EnableMouseInput ? "~g~On" : "~r~Off")}",
                () =>
                {
                    NativeUIMenu.EnableMouseInput = !NativeUIMenu.EnableMouseInput;
                    ShowSettingsSubMenu();
                },
                () => "Toggle mouse cursor and hover navigation. Disables camera controls while active."
            );

            settingsSubMenu.AddItem(
                () => $"Menu Style: ~y~{CurrentStyle}",
                () => { },
                () => "Cycle through visual menu theme styles.",
                () =>
                {
                    int totalStyles = Enum.GetValues(typeof(NativeUIMenu.MenuStyle)).Length;
                    int currentStyle = (int)CurrentStyle;
                    int prevStyle = (currentStyle - 1 + totalStyles) % totalStyles;

                    SetAllMenuStyles((NativeUIMenu.MenuStyle)prevStyle);
                    ShowSettingsSubMenu();
                },
                () =>
                {
                    int totalStyles = Enum.GetValues(typeof(NativeUIMenu.MenuStyle)).Length;
                    int currentStyle = (int)CurrentStyle;
                    int nextStyle = (currentStyle + 1) % totalStyles;

                    SetAllMenuStyles((NativeUIMenu.MenuStyle)nextStyle);
                    ShowSettingsSubMenu();
                }
            );

            settingsSubMenu.AddItem(
                () => "~r~Back~s~",
                () => { settingsSubMenu.Hide(); ShowMainMenu(); },
                () => "Return to the main menu."
            );

            settingsSubMenu.Show();
        }

        private static void SetAllMenuStyles(NativeUIMenu.MenuStyle style)
        {
            CurrentStyle = style;

            if (interactionMenu != null) interactionMenu.Style = style;
            if (settingsSubMenu != null) settingsSubMenu.Style = style;
            if (quickGpsMenu != null) quickGpsMenu.Style = style;
            if (skipTimeMenu != null) skipTimeMenu.Style = style;
            if (radioMenu != null) radioMenu.Style = style;
            if (quickSaveSubMenu != null) quickSaveSubMenu.Style = style;
            if (actionMenu != null) actionMenu.Style = style;
            if (progressionMenu != null) progressionMenu.Style = style;
            if (hudMenu != null) hudMenu.Style = style;
            if (hudTriggersMenu != null) hudTriggersMenu.Style = style;
            if (radarTriggersMenu != null) radarTriggersMenu.Style = style;
            if (vitalityMenu != null) vitalityMenu.Style = style;
            if (vitalityDefectsMenu != null) vitalityDefectsMenu.Style = style;
            if (vitalityDrainMenu != null) vitalityDrainMenu.Style = style;
            if (snacksMenu != null) snacksMenu.Style = style;
            if (personalVehiclesSubMenu != null) personalVehiclesSubMenu.Style = style;
            if (personalVehiclesManagementMenu != null) personalVehiclesManagementMenu.Style = style;
            if (personalVehiclesDoorsMenu != null) personalVehiclesDoorsMenu.Style = style;
            if (personalVehiclesRemoteControlsMenu != null) personalVehiclesRemoteControlsMenu.Style = style;
            if (accessoriesMenu != null) accessoriesMenu.Style = style;
        }

        private static void ShowVitalityMenu()
        {
            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
                return;

            if (vitalityMenu == null)
                vitalityMenu = new NativeUIMenu("Vitality Status", "Overview", CurrentStyle);

            vitalityMenu.Style = CurrentStyle;
            vitalityMenu.ClearItems();

            float currentVit = Vitality.CurrentVitality;
            string color = currentVit > 50.0f ? "~g~" : (currentVit > 20.0f ? "~y~" : "~r~");

            vitalityMenu.AddItem(
                () => $"Current Vitality: {color}{(int)currentVit}%~s~",
                () => { },
                () => ShowVitalityStatusDetailed()
            );

            string statusText = currentVit <= 0.0f ? "~r~Exhausted" : (currentVit < 50.0f ? "~y~Fatigued" : "~g~Healthy");
            vitalityMenu.AddItem(
                () => $"Status: {statusText}",
                () => { vitalityMenu.Hide(); ShowVitalityDefectsMenu(); },
                () => "Select to view detailed list of defects & conditions."
            );

            vitalityMenu.AddItem(
                () => "Drain Factors",
                () => { vitalityMenu.Hide(); ShowVitalityDrainMenu(); },
                () => "View how sleep, food, and drink deprivation affect vitality drain."
            );

            vitalityMenu.AddItem(
                () => "~r~Back~s~",
                () => { vitalityMenu.Hide(); ShowMainMenu(); },
                () => "Return to the main menu."
            );

            vitalityMenu.Show();
        }

        private static void ShowVitalityDefectsMenu()
        {
            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
                return;

            if (vitalityDefectsMenu == null)
                vitalityDefectsMenu = new NativeUIMenu("Active Defects", "Conditions", CurrentStyle);

            vitalityDefectsMenu.Style = CurrentStyle;
            vitalityDefectsMenu.ClearItems();

            float currentVit = Vitality.CurrentVitality;

            int effectivePoolReduction = 0;
            if (currentVit < Vitality.MaxHealthPenaltyThreshold)
            {
                float dangerZoneMissingFactor = (Vitality.MaxHealthPenaltyThreshold - currentVit) / Math.Max(1.0f, Vitality.MaxHealthPenaltyThreshold);
                effectivePoolReduction = (int)(dangerZoneMissingFactor * Vitality.MaxHealthPenaltyScale * 100.0f);
            }

            string healthStatus = effectivePoolReduction > 0
                ? $"~b~~r~-{effectivePoolReduction}%~s~"
                : "~g~None~s~";

            vitalityDefectsMenu.AddItem(
                () => $"Max Health: {healthStatus}",
                () => { },
                () => effectivePoolReduction > 0
                    ? $"Maximum health reduced by {effectivePoolReduction}%."
                    : $"Your max health is currently unpenalized. You will notice the effects below {Vitality.MaxHealthPenaltyThreshold}% vitality."
            );

            float missingFactor = (100.0f - currentVit) / 100.0f;

            float extraStaminaDrain = missingFactor * Vitality.StaminaPenaltyScale * 100.0f;
            string staminaStatus = extraStaminaDrain > 0.01f ? $"~b~~r~+{extraStaminaDrain:F1}% Extra Drain" : "~g~Normal";

            vitalityDefectsMenu.AddItem(
                () => $"Stamina: {staminaStatus}",
                () => { },
                () => "Sprinting depletion rate."
            );

            float regenEfficiency = Vitality.GetHealthRegenMultiplier() * 100.0f;
            string regenStatus = regenEfficiency < 100.0f ? $"~b~~r~{regenEfficiency:F0}% Efficiency" : "~g~100% Efficiency";

            vitalityDefectsMenu.AddItem(
                () => $"Health Regen: {regenStatus}",
                () => { },
                () => regenEfficiency < 100.0f ? $"Health restoration is operating at {regenEfficiency:F0}% efficiency." : "Health restores at full speed."
            );

            vitalityDefectsMenu.AddItem(
                () => "~r~Back~s~",
                () => { vitalityDefectsMenu.Hide(); ShowVitalityMenu(); },
                () => "Return to Vitality status."
            );

            vitalityDefectsMenu.Show();
        }

        private static void ShowVitalityDrainMenu()
        {
            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
                return;

            if (vitalityDrainMenu == null)
                vitalityDrainMenu = new NativeUIMenu("Vitality Drain", "Deprivation Effects", CurrentStyle);

            vitalityDrainMenu.Style = CurrentStyle;
            vitalityDrainMenu.ClearItems();

            float sleepHours = Vitality.GetTimeSinceLastSleepHours();
            float sleepDrain = Vitality.GetSleepDrainMultiplier();
            string sleepColor = sleepHours > 24f ? "~r~" : (sleepHours > 16f ? "~y~" : "~g~");
            vitalityDrainMenu.AddItem(
                () => $"Sleep Deprivation: {sleepColor}{sleepHours:F1}h (~r~+{sleepDrain:F1}x~s~)",
                () => { },
                () => $"Time since last sleep: {sleepHours:F1} hours. Increases vitality drain rate."
            );

            float foodHours = Vitality.GetTimeSinceLastMealHours();
            float foodDrain = Vitality.GetFoodDrainMultiplier();
            string foodColor = foodHours > 12f ? "~r~" : (foodHours > 6f ? "~y~" : "~g~");
            vitalityDrainMenu.AddItem(
                () => $"Hunger: {foodColor}{foodHours:F1}h (~r~+{foodDrain:F1}x~s~)",
                () => { },
                () => $"Time since last meal: {foodHours:F1} hours. Increases vitality drain rate."
            );

            float drinkHours = Vitality.GetTimeSinceLastDrinkHours();
            float drinkDrain = Vitality.GetDrinkDrainMultiplier();
            string drinkColor = drinkHours > 8f ? "~r~" : (drinkHours > 4f ? "~y~" : "~g~");
            vitalityDrainMenu.AddItem(
                () => $"Thirst: {drinkColor}{drinkHours:F1}h (~r~+{drinkDrain:F1}x~s~)",
                () => { },
                () => $"Time since last drink: {drinkHours:F1} hours. Increases vitality drain rate."
            );

            vitalityDrainMenu.AddItem(
                () => "~r~Back~s~",
                () => { vitalityDrainMenu.Hide(); ShowVitalityMenu(); },
                () => "Return to Vitality status."
            );

            vitalityDrainMenu.Show();
        }

        private static string ShowVitalityStatusDetailed()
        {
            if (Vitality.CurrentVitality < 30.0f)
            {
                return "Your vitality is low. Consider resting or eating to recover.";
            }
            else if (Vitality.CurrentVitality < 50.0f)
            {
                return "Your vitality is moderate. Keep an eye on it.";
            }
            return "Your current physical vitality level.";
        }

        private static void ShowPersonalVehiclesMenu()
        {
            NativeUIMenu.CurrentMenu?.Hide();

            if (personalVehiclesSubMenu == null)
                personalVehiclesSubMenu = new NativeUIMenu("Personal Vehicles", "Select Vehicle", CurrentStyle);

            personalVehiclesSubMenu.Style = CurrentStyle;
            personalVehiclesSubMenu.ClearItems();

            for (int i = 0; i < TrackedVehicle.PersonalVehicles.Count; i++)
            {
                int slotIndex = i;
                PersonalVehicleData vehData = TrackedVehicle.PersonalVehicles[slotIndex];

                if (vehData == null) continue;

                string vehName = string.IsNullOrEmpty(vehData.VehicleName) ? "Unknown Vehicle" : vehData.VehicleName;
                string statusText = "";

                if (vehData.IsDestroyed)
                    statusText = "~r~[Destroyed]~s~";
                else if (vehData.IsImpounded)
                    statusText = "~y~[Impounded]~s~";
                else if (vehData.IsCurrent)
                    statusText = "~g~[Active]~s~";

                string label = $"{slotIndex + 1}: {vehName} {statusText}".Trim();

                personalVehiclesSubMenu.AddItem(
                    () => label,
                    () =>
                    {
                        personalVehiclesSubMenu.Hide();
                        ShowPersonalVehiclesManagementMenu(vehData);
                    },
                    () => "Manage this vehicle."
                );
            }

            personalVehiclesSubMenu.AddItem(
                () => "~r~Back~s~",
                () =>
                {
                    personalVehiclesSubMenu.Hide();
                    ShowMainMenu();
                },
                () => "Return to the main menu."
            );

            personalVehiclesSubMenu.Show();
        }

        private static void ShowPersonalVehiclesManagementMenu(PersonalVehicleData vehData)
        {
            if (vehData == null)
                return;

            NativeUIMenu.CurrentMenu?.Hide();

            if (personalVehiclesManagementMenu == null)
                personalVehiclesManagementMenu = new NativeUIMenu("Personal Vehicles", "Vehicle Options", CurrentStyle);

            personalVehiclesManagementMenu.Style = CurrentStyle;

            int price = (int)Math.Ceiling(vehData.CalculateTotalPrice() / 7.0f);
            int slotIndex = TrackedVehicle.PersonalVehicles.IndexOf(vehData);

            personalVehiclesManagementMenu.ClearItems();

            if (vehData.IsDestroyed)
            {
                personalVehiclesManagementMenu.AddItem(
                    () => $"~r~Claim Vehicle (${price})~s~",
                    () =>
                    {
                        if (Main.PlayerPed.PlayerInfo.GetMoney() >= price)
                        {
                            Main.PlayerPed.PlayerInfo.RemoveMoney(price);

                            if (vehData.VehicleInstance != null && vehData.VehicleInstance.Exists())
                            {
                                int oldHandle = vehData.VehicleInstance.GetHandle();
                                if (oldHandle != 0)
                                {
                                    vehData.VehicleInstance.MarkAsNoLongerNeeded();
                                    DELETE_CAR(ref oldHandle);
                                }
                            }
                            vehData.VehicleInstance = null;

                            vehData.IsDestroyed = false;
                            vehData.EngineHealth = 1000f;
                            vehData.BodyHealth = 1000f;
                            vehData.PetrolTankHealth = 1000f;

                            personalVehiclesManagementMenu.Hide();

                            if (slotIndex != -1)
                            {
                                TrackedVehicle.RequestDelivery(slotIndex);
                                IVGame.ShowSubtitleMessage("Replacement vehicle delivered nearby.");
                            }
                        }
                        else
                        {
                            IVGame.ShowSubtitleMessage("You cannot afford the insurance claim.");
                        }
                    },
                    () => "Pay an insurance fee to receive a fresh replacement vehicle."
                );
            }
            else if (vehData.IsImpounded)
            {
                personalVehiclesManagementMenu.AddItem(
                    () => "~y~Impounded~s~",
                    () =>
                    {
                        IVGame.ShowSubtitleMessage("Vehicle is impounded. Retrieve it at the impound lot.");
                    },
                    () => "This vehicle is currently held at the impound lot."
                );
            }
            else
            {
                if (vehData.IsCurrent && vehData.VehicleInstance.Exists())
                {
                    personalVehiclesManagementMenu.AddItem(
                        () => "Vehicle Doors",
                        () =>
                        {
                            if (slotIndex != -1)
                            {
                                personalVehiclesManagementMenu.Hide();
                                ShowPersonalVehiclesDoorMenu(vehData);
                            }
                        },
                        () => "Manage this vehicle's doors."
                    );

                    personalVehiclesManagementMenu.AddItem(
                        () => "Vehicle Remote Controls",
                        () =>
                        {
                            if (slotIndex != -1)
                            {
                                personalVehiclesManagementMenu.Hide();
                                ShowPersonalVehicleRemoteControlsMenu(vehData);
                            }
                        },
                        () => "Control lights & engine of the vehicle."
                    );
                }

                personalVehiclesManagementMenu.AddItem(
                    () => "Request Delivery",
                    () =>
                    {
                        if (IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                        {
                            int playerCarHandle = Main.PlayerVehicle.GetHandle();
                            bool isInPersonalVehicle = TrackedVehicle.PersonalVehicles.Exists(
                                v => v != null && v.VehicleInstance != null && v.VehicleInstance.GetHandle() == playerCarHandle
                            );

                            if (isInPersonalVehicle)
                            {
                                IVGame.ShowSubtitleMessage("You cannot request a delivery while inside a personal vehicle.");
                                return;
                            }
                        }

                        if (slotIndex != -1)
                        {
                            personalVehiclesManagementMenu.Hide();

                            TrackedVehicle.SetActiveVehicle(slotIndex);
                            TrackedVehicle.RequestDelivery(slotIndex);
                        }
                    },
                    () => "Have this vehicle delivered nearby."
                );
            }

            personalVehiclesManagementMenu.AddItem(
                () => "~r~Back~s~",
                () =>
                {
                    personalVehiclesManagementMenu.Hide();
                    ShowPersonalVehiclesMenu();
                },
                () => "Return to the personal vehicles list."
            );

            personalVehiclesManagementMenu.Show();
        }

        private enum VehicleDoor : uint
        {
            LeftFront = 0,
            RightFront = 1,
            LeftRear = 2,
            RightRear = 3,
            Hood = 4,
            Trunk = 5
        }

        private struct DoorInfo
        {
            public string Name;
            public VehicleDoor Door;

            public DoorInfo(string name, VehicleDoor door)
            {
                Name = name;
                Door = door;
            }
        }

        private static readonly DoorInfo[] AllDoors =
        {
            new DoorInfo("Left Front", VehicleDoor.LeftFront),
            new DoorInfo("Right Front", VehicleDoor.RightFront),
            new DoorInfo("Left Rear", VehicleDoor.LeftRear),
            new DoorInfo("Right Rear", VehicleDoor.RightRear),
            new DoorInfo("Hood", VehicleDoor.Hood),
            new DoorInfo("Trunk", VehicleDoor.Trunk)
        };

        private static bool IsDoorOpen(int vehicleHandle, VehicleDoor door)
        {
            GET_DOOR_ANGLE_RATIO(vehicleHandle, (uint)door, out float angle);
            return angle > 0.1f;
        }

        private static void ShowPersonalVehiclesDoorMenu(PersonalVehicleData vehData)
        {
            if (vehData == null)
                return;

            NativeUIMenu.CurrentMenu?.Hide();

            if (personalVehiclesDoorsMenu == null)
                personalVehiclesDoorsMenu = new NativeUIMenu("Vehicle Doors", "Door Controls", CurrentStyle);

            personalVehiclesDoorsMenu.Style = CurrentStyle;

            var vehicle = vehData.VehicleInstance;
            var car = vehicle.GetHandle();

            personalVehiclesDoorsMenu.ClearItems();

            var availableDoors = new List<DoorInfo>();

            foreach (var door in AllDoors)
            {
                bool isRearDoor =
                    door.Door == VehicleDoor.LeftRear ||
                    door.Door == VehicleDoor.RightRear;

                if (isRearDoor && vehicle.DoorCount <= 4)
                    continue;

                availableDoors.Add(door);
            }

            personalVehiclesDoorsMenu.AddItem(
                () => "Open All",
                () =>
                {
                    foreach (var door in availableDoors)
                    {
                        if (!IS_CAR_DOOR_DAMAGED(car, (uint)door.Door))
                        {
                            OPEN_CAR_DOOR(car, (uint)door.Door);
                        }
                    }
                },
                () => "Open all doors."
            );

            personalVehiclesDoorsMenu.AddItem(
                () => "Close All",
                () =>
                {
                    CLOSE_ALL_CAR_DOORS(car);
                },
                () => "Close all doors."
            );

            foreach (var doorInfo in availableDoors)
            {
                DoorInfo localDoor = doorInfo;

                personalVehiclesDoorsMenu.AddItem(
                    () =>
                    {
                        if (IS_CAR_DOOR_DAMAGED(car, (uint)localDoor.Door))
                            return string.Format("{0} ~r~(Damaged)", localDoor.Name);

                        return IsDoorOpen(car, localDoor.Door)
                            ? string.Format("{0} ~g~(Open)", localDoor.Name)
                            : string.Format("{0} ~r~(Closed)", localDoor.Name);
                    },
                    () =>
                    {
                        if (IS_CAR_DOOR_DAMAGED(car, (uint)localDoor.Door))
                            return;

                        if (IsDoorOpen(car, localDoor.Door))
                        {
                            SHUT_CAR_DOOR(car, (uint)localDoor.Door);
                        }
                        else
                        {
                            OPEN_CAR_DOOR(car, (uint)localDoor.Door);
                        }
                    },
                    () =>
                    {
                        if (IS_CAR_DOOR_DAMAGED(car, (uint)localDoor.Door))
                            return "This door is damaged.";

                        return IsDoorOpen(car, localDoor.Door)
                            ? string.Format("Close the {0}.", localDoor.Name.ToLower())
                            : string.Format("Open the {0}.", localDoor.Name.ToLower());
                    }
                );
            }

            personalVehiclesDoorsMenu.AddItem(
                () => "~r~Back~s~",
                () =>
                {
                    personalVehiclesDoorsMenu.Hide();
                    ShowPersonalVehiclesManagementMenu(vehData);
                },
                () => "Return to vehicle management."
            );

            personalVehiclesDoorsMenu.Show();
        }

        private static void ShowPersonalVehicleRemoteControlsMenu(PersonalVehicleData vehData)
        {
            if (vehData == null)
                return;

            NativeUIMenu.CurrentMenu?.Hide();

            if (personalVehiclesRemoteControlsMenu == null)
                personalVehiclesRemoteControlsMenu = new NativeUIMenu("Remote Controls", "Functions", CurrentStyle);

            personalVehiclesRemoteControlsMenu.Style = CurrentStyle;

            int car = vehData.VehicleInstance.GetHandle();

            personalVehiclesRemoteControlsMenu.ClearItems();

            personalVehiclesRemoteControlsMenu.AddItem(
                () => vehData.VehicleInstance.VehicleFlags.EngineOn
                    ? "Engine ~g~(On)"
                    : "Engine ~r~(Off)",
                () =>
                {
                    bool engineOn = vehData.VehicleInstance.VehicleFlags.EngineOn;

                    SET_CAR_ENGINE_ON(car, !engineOn, true);
                },
                () => vehData.VehicleInstance.VehicleFlags.EngineOn
                    ? "Turn the engine off."
                    : "Turn the engine on."
            );

            personalVehiclesRemoteControlsMenu.AddItem(
                () =>
                {
                    switch (vehData.ForcedLightMode)
                    {
                        case 1:
                            return "Lights ~r~(Off)";

                        case 2:
                            return "Lights ~g~(On)";

                        default:
                            return "Lights ~y~(Normal)";
                    }
                },
                () =>
                {
                    switch (vehData.ForcedLightMode)
                    {
                        case 0:
                            vehData.ForcedLightMode = 2;
                            break;

                        case 2:
                            vehData.ForcedLightMode = 1;
                            break;

                        default:
                            vehData.ForcedLightMode = 0;
                            break;
                    }

                    FORCE_CAR_LIGHTS(car, vehData.ForcedLightMode);
                },
                () =>
                {
                    switch (vehData.ForcedLightMode)
                    {
                        case 1:
                            return "Lights are forced off. Select to return to normal operation.";

                        case 2:
                            return "Lights are forced on. Select to force them off.";

                        default:
                            return "Lights are operating normally. Select to force them on.";
                    }
                }
            );

            personalVehiclesRemoteControlsMenu.AddItem(
                () => vehData.HazardLightsEnabled
                    ? "Hazard Lights ~g~(On)"
                    : "Hazard Lights ~r~(Off)",
                () =>
                {
                    vehData.HazardLightsEnabled = !vehData.HazardLightsEnabled;

                    SET_VEH_HAZARDLIGHTS(
                        car,
                        vehData.HazardLightsEnabled
                    );
                },
                () => vehData.HazardLightsEnabled
                    ? "Turn the hazard lights off."
                    : "Turn the hazard lights on."
            );

            personalVehiclesRemoteControlsMenu.AddItem(
                () => vehData.IndicatorLightsEnabled
                    ? "Indicator Lights ~g~(On)"
                    : "Indicator Lights ~r~(Off)",
                () =>
                {
                    vehData.IndicatorLightsEnabled = !vehData.IndicatorLightsEnabled;

                    SET_VEH_INDICATORLIGHTS(
                        car,
                        vehData.IndicatorLightsEnabled
                    );
                },
                () => vehData.IndicatorLightsEnabled
                    ? "Turn the indicator lights off."
                    : "Turn the indicator lights on."
            );

            personalVehiclesRemoteControlsMenu.AddItem(
                () => vehData.InteriorLightsEnabled
                    ? "Interior Lights ~g~(On)"
                    : "Interior Lights ~r~(Off)",
                () =>
                {
                    vehData.InteriorLightsEnabled = !vehData.InteriorLightsEnabled;

                    SET_VEH_INTERIORLIGHT(
                        car,
                        vehData.InteriorLightsEnabled
                    );
                },
                () => vehData.InteriorLightsEnabled
                    ? "Turn the interior lights off."
                    : "Turn the interior lights on."
            );

            personalVehiclesRemoteControlsMenu.AddItem(
                () => "~r~Back~s~",
                () =>
                {
                    personalVehiclesRemoteControlsMenu.Hide();
                    ShowPersonalVehiclesManagementMenu(vehData);
                },
                () => "Return to vehicle management."
            );

            personalVehiclesRemoteControlsMenu.Show();
        }

        private static int skipTimeHours = 3;
        private const int skipTimeMin = 1;
        private const int skipTimeMax = 12;

        private static void ShowSkipTimeMenu()
        {
            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
                return;

            if (skipTimeMenu == null)
            {
                skipTimeMenu = new NativeUIMenu("Pass Time", "Adjust Duration", CurrentStyle);
            }

            skipTimeMenu.Style = CurrentStyle;
            skipTimeMenu.ClearItems();

            skipTimeMenu.AddItem(
                () => $"Hours: ~y~{skipTimeHours}~s~",
                () => { },
                () => $"Choose how many hours to skip ({skipTimeMin}-{skipTimeMax}).",
                () =>
                {
                    if (skipTimeHours > skipTimeMin)
                        skipTimeHours--;
                    skipTimeMenu.Hide();
                    skipTimeMenu.Show();
                },
                () =>
                {
                    if (skipTimeHours < skipTimeMax)
                        skipTimeHours++;
                    skipTimeMenu.Hide();
                    skipTimeMenu.Show();
                }
            );

            skipTimeMenu.AddItem(
                () => "Skip Time",
                () => { skipTimeMenu.Hide(); SkipTime(skipTimeHours); },
                () => $"Skip ahead by {skipTimeHours} hour(s)."
            );

            skipTimeMenu.AddItem(() => "~r~Back~s~", () => { skipTimeMenu.Hide(); ShowMainMenu(); }, () => "Return to the main menu.");
            skipTimeMenu.Show();
        }

        private static void SkipTime(int hours)
        {
            CommonHelpers.HandleScreenFade(2000, false, () =>
            {
                CLEAR_AREA_OF_CARS(Main.PlayerPos.X, Main.PlayerPos.Y, Main.PlayerPos.Z, 100f);
                CLEAR_AREA_OF_CHARS(Main.PlayerPos.X, Main.PlayerPos.Y, Main.PlayerPos.Z, 100f);
                GET_TIME_OF_DAY(out int hour, out int minute);
                int newHour = (hour + hours) % 24;
                SET_TIME_OF_DAY((uint)newHour, (uint)minute);
                SKIP_RADIO_FORWARD();
            });
        }

        private static void ToggleRadio()
        {
            if (IS_MOBILE_PHONE_RADIO_ACTIVE())
            {
                PLAY_SOUND_FRONTEND(-1, "RADIO_CLICK");
                SET_MOBILE_RADIO_ENABLED_DURING_GAMEPLAY(false);
                SET_MOBILE_PHONE_RADIO_STATE(false);
                IVGame.ShowSubtitleMessage("Mobile radio disabled.");
            }
            else
            {
                SET_MOBILE_RADIO_ENABLED_DURING_GAMEPLAY(true);
                SET_MOBILE_PHONE_RADIO_STATE(true);
                IVGame.ShowSubtitleMessage("Mobile radio enabled.");
            }

            radioMenu.Hide();
            ShowRadioMenu();
        }

        private static void ShowHudMenu()
        {
            if (hudMenu == null)
                hudMenu = new NativeUIMenu("HUD Options", "Display Settings", CurrentStyle);

            hudMenu.Style = CurrentStyle;
            hudMenu.ClearItems();

            bool isDynamic = DynamicHUD.enable && DynamicHUD.dynamicMode;

            string hudState =
                !IVMenuManager.HudOn ? "Off" :
                IVMenuManager.RadarMode == 2 ? "Blips Only" :
                IVMenuManager.RadarMode == 0 ? "HUD Only" :
                "On";

            if (!isDynamic)
            {
                hudMenu.AddItem(
                    () => $"HUD Mode: ~y~{hudState}",
                    () =>
                    {
                        CycleHudMode();
                        ShowHudMenu();
                    },
                    () => "Change HUD display mode."
                );
            }

            if (DynamicHUD.enable)
            {
                hudMenu.AddItem(
                    () => $"Dynamic HUD: {(DynamicHUD.dynamicMode ? "~g~On" : "~r~Off")}",
                    () =>
                    {
                        DynamicHUD.dynamicMode = !DynamicHUD.dynamicMode;
                        ShowHudMenu();
                    },
                    () => "Automatically show HUD when needed."
                );

                if (DynamicHUD.dynamicMode)
                {
                    hudMenu.AddItem(
                        () => "HUD Triggers",
                        () =>
                        {
                            hudMenu.Hide();
                            ShowHudTriggersMenu();
                        },
                        () => "Configure when the HUD appears."
                    );

                    hudMenu.AddItem(
                        () => "Radar Triggers",
                        () =>
                        {
                            hudMenu.Hide();
                            ShowRadarTriggersMenu();
                        },
                        () => "Configure when the radar appears."
                    );
                }
            }

            hudMenu.AddItem(
                () => "~r~Back~s~",
                () =>
                {
                    hudMenu.Hide();
                    ShowMainMenu();
                }
            );

            hudMenu.Show();
        }

        private static void CycleHudMode()
        {
            DynamicHUD.dynamicMode = false;

            bool hudOn = IVMenuManager.HudOn;
            uint radarMode = IVMenuManager.RadarMode;

            if (hudOn && radarMode == 1)
            {
                IVMenuManager.RadarMode = 2;
                IVMenuManager.HudOn = true;
            }
            else if (hudOn && radarMode == 2)
            {
                IVMenuManager.RadarMode = 0;
                IVMenuManager.HudOn = true;
            }
            else if (hudOn && radarMode == 0)
            {
                IVMenuManager.RadarMode = 0;
                IVMenuManager.HudOn = false;
            }
            else
            {
                IVMenuManager.RadarMode = 1;
                IVMenuManager.HudOn = true;
            }
        }

        private static void ShowHudTriggersMenu()
        {
            if (hudTriggersMenu == null)
                hudTriggersMenu = new NativeUIMenu("HUD Triggers", "Visibility Conditions", CurrentStyle);

            hudTriggersMenu.Style = CurrentStyle;
            hudTriggersMenu.ClearItems();

            foreach (var option in DynamicHUD.TriggerOptions)
            {
                var local = option;

                hudTriggersMenu.AddItem(
                    () =>
                        $"{local.Label}: " +
                        (DynamicHUD.IsEnabled(
                            DynamicHUD.DynamicHudElement.Hud,
                            local.Trigger)
                            ? "~g~On"
                            : "~r~Off"),

                    () =>
                    {
                        DynamicHUD.Toggle(
                            DynamicHUD.DynamicHudElement.Hud,
                            local.Trigger);

                        ShowHudTriggersMenu();
                    },

                    () => $"Toggle HUD visibility during {local.Label.ToLower()}."
                );
            }

            hudTriggersMenu.AddItem(
                () => "~r~Back~s~",
                () =>
                {
                    hudTriggersMenu.Hide();
                    ShowHudMenu();
                });

            hudTriggersMenu.Show();
        }

        private static void ShowRadarTriggersMenu()
        {
            if (radarTriggersMenu == null)
                radarTriggersMenu = new NativeUIMenu("Radar Triggers", "Visibility Conditions", CurrentStyle);

            radarTriggersMenu.Style = CurrentStyle;
            radarTriggersMenu.ClearItems();

            foreach (var option in DynamicHUD.TriggerOptions)
            {
                var local = option;

                radarTriggersMenu.AddItem(
                    () =>
                        $"{local.Label}: " +
                        (DynamicHUD.IsEnabled(
                            DynamicHUD.DynamicHudElement.Radar,
                            local.Trigger)
                            ? "~g~On"
                            : "~r~Off"),

                    () =>
                    {
                        DynamicHUD.Toggle(
                            DynamicHUD.DynamicHudElement.Radar,
                            local.Trigger);

                        ShowRadarTriggersMenu();
                    },

                    () => $"Toggle radar visibility during {local.Label.ToLower()}."
                );
            }

            radarTriggersMenu.AddItem(
                () => "~r~Back~s~",
                () =>
                {
                    radarTriggersMenu.Hide();
                    ShowHudMenu();
                });

            radarTriggersMenu.Show();
        }

        private static void ShowQuickSaveSubMenu()
        {
            if (quickSaveSubMenu == null)
            {
                quickSaveSubMenu = new NativeUIMenu("Quick Save Options", "Save Method", CurrentStyle)
                {
                    OnHide = () => { }
                };
            }

            quickSaveSubMenu.Style = CurrentStyle;
            quickSaveSubMenu.ClearItems();

            quickSaveSubMenu.AddItem(
                () => "Quick Save",
                () =>
                {
                    quickSaveSubMenu.Hide();
                    NativeGame.DoAutoSave();
                },
                () => "Instantly saves your game."
            );

            quickSaveSubMenu.AddItem(
                () => "Save Through Menu",
                () =>
                {
                    quickSaveSubMenu.Hide();
                    NativeGame.ShowSaveMenu();
                },
                () => "Opens the standard save menu."
            );

            quickSaveSubMenu.AddItem(
                () => "~r~Back~s~",
                () =>
                {
                    quickSaveSubMenu.Hide();
                    ShowMainMenu();
                }
            );

            quickSaveSubMenu.Show();
        }

        private static void ShowRadioMenu()
        {
            if (radioMenu != null && radioMenu.IsActive)
                return;

            if (radioMenu == null)
                radioMenu = new NativeUIMenu("Radio", "On-Foot Player", CurrentStyle);

            radioMenu.Style = CurrentStyle;
            RebuildRadioMenu();
            radioMenu.Show();
        }

        private static void RebuildRadioMenu()
        {
            UpdateRadioMenuTitle();
            radioMenu.ClearItems();

            if (IS_MOBILE_PHONE_RADIO_ACTIVE())
            {
                radioMenu.AddItem(
                    () => "Disable Mobile Radio",
                    () =>
                    {
                        ToggleRadio();
                        RebuildRadioMenu();
                    },
                    () => "Disables radio while on foot."
                );

                radioMenu.AddItem(
                    () => "Next Station",
                    () =>
                    {
                        RETUNE_RADIO_UP();
                    }
                );

                radioMenu.AddItem(
                    () => "Previous Station",
                    () =>
                    {
                        RETUNE_RADIO_DOWN();
                    }
                );
            }
            else
            {
                radioMenu.AddItem(
                    () => "Enable Mobile Radio",
                    () =>
                    {
                        ToggleRadio();
                        RebuildRadioMenu();
                    },
                    () => "Enables radio while on foot."
                );
            }

            radioMenu.AddItem(
                () => "~r~Back~s~",
                () =>
                {
                    radioMenu.Hide();
                    ShowMainMenu();
                },
                () => "Return to the main menu."
            );
        }

        private static void UpdateRadioMenuTitle()
        {
            if (radioMenu == null) return;

            if (IS_MOBILE_PHONE_RADIO_ACTIVE())
            {
                string stationName = RadioHelper.GetCurrentStationName();
                radioMenu.Title = $"{stationName}";
            }
            else
            {
                radioMenu.Title = "Radio: ~R~Off~S~";
            }
        }

        private static void ShowSnacksMenu()
        {
            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
                return;

            if (snacksMenu == null)
                snacksMenu = new NativeUIMenu("Snacks & Drinks", "Inventory", CurrentStyle);

            snacksMenu.Style = CurrentStyle;
            snacksMenu.ClearItems();

            bool hasAnySnacks = false;

            foreach (var item in OverhauledVendor.VendorItems)
            {
                var localItem = item;
                int qty = SnackInventory.GetQuantity(localItem.Name);

                if (qty > 0)
                {
                    hasAnySnacks = true;

                    SnackInventory.InventoryItem inventoryItem = SnackInventory.GetItem(localItem.Name);

                    snacksMenu.AddItem(
                        () => $"{localItem.Name} ~y~x{qty}~s~",
                        () =>
                        {
                            if (inventoryItem != null && SnackInventory.ConsumeItem(inventoryItem))
                            {
                                snacksMenu.Hide();
                                ManageStatsHealthStamina(localItem);
                                PlayConsumptionAnimation(localItem);
                            }
                        },
                        () => ""
                    );
                }
            }

            if (!hasAnySnacks)
            {
                snacksMenu.AddItem(
                    () => "~m~No Snacks Available~s~",
                    () => { },
                    () => "Buy snacks from vendors."
                );
            }

            snacksMenu.AddItem(
                () => "~r~Back~s~",
                () => { snacksMenu.Hide(); ShowMainMenu(); },
                () => "Return to the main menu."
            );

            snacksMenu.Show();
        }

        private static void ManageStatsHealthStamina(OverhauledVendor.VendorItem item)
        {
            if (item.IsDrink)
                INCREMENT_INT_STAT_NO_MESSAGE((int)eIntStatistic.STAT_SODA_DRUNK, 1);
            else
                INCREMENT_INT_STAT_NO_MESSAGE((int)eIntStatistic.STAT_MEALS_EATEN, 1);

            GET_CHAR_HEALTH(Main.PlayerHandle, out uint currentHealth);
            float newHealth = currentHealth + item.HealthAmount;
            if (newHealth > 200)
                newHealth = 200;

            SET_CHAR_HEALTH(Main.PlayerHandle, (uint)newHealth);

            if (Main.PlayerPed?.PlayerInfo != null)
            {
                Main.PlayerPed.PlayerInfo.Stamina += item.StaminaAmount;
            }
        }

        private static void PlayConsumptionAnimation(OverhauledVendor.VendorItem item)
        {
            string animGroup = item.IsDrink ? "amb@kiosk" : "amb@vendor";
            string animName = item.IsDrink ? "player_drink" : "eat_hotdog";

            if (WeaponHelpers.GetCurrentWeaponType() != (int)eWeaponType.WEAPON_UNARMED)
            {
                SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, (int)eWeaponType.WEAPON_UNARMED, true);
            }
            REQUEST_ANIMS(animGroup);

            var modelHash = GET_HASH_KEY(item.ObjectModel);
            REQUEST_MODEL(modelHash);

            Main.TheDelayedCaller.Add(TimeSpan.FromMilliseconds(100), "ConsumeItem", () =>
            {
                _TASK_PLAY_ANIM_NON_INTERRUPTABLE(Main.PlayerHandle, animName, animGroup, 1.0f, 0, 0, 0, 0, -2);
                CREATE_OBJECT(modelHash, Main.PlayerPed.Matrix.Pos + new Vector3(0f, 0f, 20f), out int snackObj, true);
                ATTACH_OBJECT_TO_PED(snackObj, Main.PlayerHandle, (uint)eBone.BONE_RIGHT_HAND, 0f, 0f, 0f, 0f, 0f, 0f, 0);
                MARK_OBJECT_AS_NO_LONGER_NEEDED(snackObj);

                if (item.IsDrink)
                {
                    currentDrinkObj = snackObj;
                    _startedDrinking = true;
                }
                else
                {
                    Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(1), "CleanupSnackFood", () =>
                    {
                        if (snackObj != 0 && DOES_OBJECT_EXIST(snackObj))
                        {
                            DETACH_OBJECT(snackObj, true);
                            DELETE_OBJECT(ref snackObj);
                        }
                    });
                }
            });
        }

        private static void ThrowBottles()
        {
            if (_startedDrinking)
            {
                if (currentDrinkObj != 0 && DOES_OBJECT_EXIST(currentDrinkObj))
                {
                    if (IS_OBJECT_ATTACHED(currentDrinkObj))
                    {
                        var anim = Main.PlayerPed.GetAnimationController();
                        if (anim.IsPlaying("amb@kiosk", "player_drink"))
                        {
                            if (anim.GetCurrentAnimationTime("amb@kiosk", "player_drink") >= 0.85f)
                            {
                                DETACH_OBJECT(currentDrinkObj, true);
                                SET_OBJECT_COLLISION(currentDrinkObj, true);
                                _startedDrinking = false;
                                currentDrinkObj = 0;
                            }
                        }
                        else
                        {
                            if (currentDrinkObj != 0 && DOES_OBJECT_EXIST(currentDrinkObj))
                            {
                                DETACH_OBJECT(currentDrinkObj, true);
                                DELETE_OBJECT(ref currentDrinkObj);
                            }
                        }
                    }
                }
                else
                {
                    _startedDrinking = false;
                    currentDrinkObj = 0;
                }
            }
        }

        private static void ShowPlayAnimMenu()
        {
            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
                return;

            if (actionMenu == null)
            {
                actionMenu = new NativeUIMenu("Character Actions", "Select Action", CurrentStyle);
            }

            actionMenu.Style = CurrentStyle;
            actionMenu.ClearItems();

            actionMenu.AddItem(() => "Proud Finger", () => { Actions.Process(ActionType.ProudFinger); });
            actionMenu.AddItem(() => "Proud Finger 2", () => { Actions.Process(ActionType.ProudFinger2); });
            actionMenu.AddItem(() => "Dammit", () => { Actions.Process(ActionType.Dammit); });
            actionMenu.AddItem(() => "Piss Off", () => { Actions.Process(ActionType.PissOff); });
            actionMenu.AddItem(() => "Point", () => { Actions.Process(ActionType.Point); });
            actionMenu.AddItem(() => "Thumbs Up", () => { Actions.Process(ActionType.ThumbsUp); });
            actionMenu.AddItem(() => "Rock On", () => { Actions.Process(ActionType.RockOn); });
            actionMenu.AddItem(() => "Salute", () => { Actions.Process(ActionType.Salute); });
            actionMenu.AddItem(() => "Wave", () => { Actions.Process(ActionType.Wave); });
            actionMenu.AddItem(() => "Sorry", () => { Actions.Process(ActionType.Sorry); });
            actionMenu.AddItem(() => "Agree", () => { Actions.Process(ActionType.Agree); });
            actionMenu.AddItem(() => "Disagree", () => { Actions.Process(ActionType.Disagree); });

            if (WeaponHelpers.IsHoldingGun())
                actionMenu.AddItem(() => "Inspect Weapon", () => { Actions.Process(ActionType.InspectWeapon); });

            actionMenu.AddItem(
                () => "~r~Back~s~",
                () => { actionMenu.Hide(); ShowMainMenu(); },
                () => "Return to main menu."
            );

            actionMenu.Show();
        }

        private static void ShowProgressionMenu()
        {
            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
                return;

            if (progressionMenu == null)
            {
                progressionMenu = new NativeUIMenu("Progression", "Track Progress", CurrentStyle);
            }

            progressionMenu.Style = CurrentStyle;
            progressionMenu.ClearItems();

            if (WeaponProgression.enable)
            {
                progressionMenu.AddItem(
                    () => "Weapon Progression",
                    () => { WeaponProgressionMenu.Show(progressionMenu); },
                    () => "View your current weapon levels."
                );
            }

            if (StaminaProgression.enable)
            {
                progressionMenu.AddItem(
                    () => "Stamina Progression",
                    () => { StaminaProgressionMenu.Show(progressionMenu); },
                    () => "View your current stamina level."
                );
            }

            if (UnlockCopBlips.enable)
            {
                if (Main.Episode == (int)Episode.IV && Main.Episode != (int)(Episode.TBoGT) && Main.Episode != (int)Episode.TLaD)
                {
                    progressionMenu.AddItem(
                    () => "Vigilante Progression",
                    () => { VigilanteProgressionMenu.Show(progressionMenu); },
                    () => "View remaining vigilante missions."
                );
                }
            }

            progressionMenu.AddItem(() => "~r~Back~s~", () => { progressionMenu.Hide(); ShowMainMenu(); }, () => "Return to the main menu.");

            progressionMenu.Show();
        }

        private static void ShowQuickGpsMenu()
        {
            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
                return;

            if (quickGpsMenu == null)
            {
                quickGpsMenu = new NativeUIMenu("Quick GPS", "Set Waypoint", CurrentStyle);
            }

            quickGpsMenu.Style = CurrentStyle;
            quickGpsMenu.ClearItems();

            quickGpsMenu.AddItem(() => "Restaurant", () => { QuickGPS.Process(1); quickGpsMenu.Hide(); }, () => "Set route to closest restaurant.");
            quickGpsMenu.AddItem(() => "Safehouse", () => { QuickGPS.Process(2); quickGpsMenu.Hide(); }, () => "Set route to closest safehouse.");
            quickGpsMenu.AddItem(() => "Weapons", () => { QuickGPS.Process(3); quickGpsMenu.Hide(); }, () => "Set route to closest weapons shop.");
            quickGpsMenu.AddItem(() => "Pay 'N' Spray", () => { QuickGPS.Process(4); quickGpsMenu.Hide(); }, () => "Set route to closest Pay 'N' Spray.");
            quickGpsMenu.AddItem(() => "Internet Cafe", () => { QuickGPS.Process(5); quickGpsMenu.Hide(); }, () => "Set route to closest internet cafe.");
            quickGpsMenu.AddItem(() => "Clothing", () => { QuickGPS.Process(6); quickGpsMenu.Hide(); }, () => "Set route to closest clothing shop.");
            quickGpsMenu.AddItem(() => "Mission", () => { QuickGPS.Process(7); quickGpsMenu.Hide(); }, () => "Set route to closest mission.");
            quickGpsMenu.AddItem(() => "Helitour", () => { QuickGPS.Process(8); quickGpsMenu.Hide(); }, () => "Set route to the helitour.");
            quickGpsMenu.AddItem(() => "Entertainment", () => { QuickGPS.Process(9); quickGpsMenu.Hide(); }, () => "Set route to closest entertainment.");
            quickGpsMenu.AddItem(() => "Remove Route", () => { QuickGPS.Process(0); quickGpsMenu.Hide(); }, () => "Remove current GPS route.");
            quickGpsMenu.AddItem(() => "~r~Back~s~", () => { quickGpsMenu.Hide(); ShowMainMenu(); }, () => "Return to the main menu.");

            quickGpsMenu.Show();
        }
        private static void ShowAccessoriesMenu()
        {
            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
                return;

            if (accessoriesMenu == null)
                accessoriesMenu = new NativeUIMenu("Accessories", "Style Options", CurrentStyle);

            accessoriesMenu.Style = CurrentStyle;
            accessoriesMenu.ClearItems();

            accessoriesMenu.AddItem(
                label: () => "Hats",
                onSelect: () => { },
                description: () => "Cycle through hats. Unequips mask when equipped.",
                onLeft: () => { CycleAccessory(Hats, false); ShowAccessoriesMenu(); },
                onRight: () => { CycleAccessory(Hats, true); ShowAccessoriesMenu(); },
                valueText: () => GetAccessoryLabel(Hats)
            );

            accessoriesMenu.AddItem(
                label: () => "Glasses",
                onSelect: () => { },
                description: () => "Cycle through glasses. Unequips mask when equipped.",
                onLeft: () => { CycleAccessory(Glasses, false); ShowAccessoriesMenu(); },
                onRight: () => { CycleAccessory(Glasses, true); ShowAccessoriesMenu(); },
                valueText: () => GetAccessoryLabel(Glasses)
            );

            accessoriesMenu.AddItem(
                label: () => "Masks",
                onSelect: () => { },
                description: () => "Cycle through masks. Unequips hats and glasses when equipped.",
                onLeft: () => { CycleAccessory(Masks, false); ShowAccessoriesMenu(); },
                onRight: () => { CycleAccessory(Masks, true); ShowAccessoriesMenu(); },
                valueText: () => GetAccessoryLabel(Masks)
            );

            accessoriesMenu.AddItem(
                () => "~r~Back~s~",
                () => { accessoriesMenu.Hide(); ShowMainMenu(); },
                () => "Return to the main menu."
            );

            accessoriesMenu.Show();
        }
        private static int GetNextOwnedProp(int propType, int currentPropIdx, bool forward)
        {
            List<int> validProps = new List<int> { -1 };

            for (int p = 0; p < 10; p++)
            {
                bool owned = ImprovedWardrobe.unlockAllClothing || ImprovedWardrobeClothingTracker.PlayerOwnsClothing((uint)propType, (uint)p, 0);
                if (owned)
                {
                    validProps.Add(p);
                }
            }

            if (validProps.Count <= 1)
                return -1;

            int currentIndex = validProps.IndexOf(currentPropIdx);
            if (currentIndex == -1)
                return validProps[0];

            if (forward)
            {
                currentIndex = (currentIndex + 1) % validProps.Count;
            }
            else
            {
                currentIndex--;
                if (currentIndex < 0) currentIndex = validProps.Count - 1;
            }

            return validProps[currentIndex];
        }

        private static int GetNextOwnedMask(int currentDraw, bool forward)
        {
            uint totalDraws = GET_NUMBER_OF_CHAR_DRAWABLE_VARIATIONS(Main.PlayerHandle, Masks);
            if (totalDraws == 0) return 0;

            List<int> validMasks = new List<int>();

            for (int d = 0; d < totalDraws; d++)
            {
                if (d == 0)
                {
                    validMasks.Add(0);
                    continue;
                }

                bool owned = ImprovedWardrobe.unlockAllClothing || ImprovedWardrobeClothingTracker.PlayerOwnsClothing(Masks, (uint)d, 0);
                if (owned)
                {
                    validMasks.Add(d);
                }
            }

            if (validMasks.Count == 0)
                return 0;

            int currentIndex = validMasks.IndexOf(currentDraw);
            if (currentIndex == -1)
                return validMasks[0];

            if (forward)
            {
                currentIndex = (currentIndex + 1) % validMasks.Count;
            }
            else
            {
                currentIndex--;
                if (currentIndex < 0) currentIndex = validMasks.Count - 1;
            }

            return validMasks[currentIndex];
        }

        private static void CycleAccessory(int accessoryId, bool forward)
        {
            if (accessoryId == Hats)
            {
                SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, Masks, 0, 0);

                GET_CHAR_PROP_INDEX(Main.PlayerHandle, 0, out int propIdx);
                int nextProp = GetNextOwnedProp(0, propIdx, forward);

                if (nextProp == -1)
                    CLEAR_CHAR_PROP(Main.PlayerHandle, 0);
                else
                    SET_CHAR_PROP_INDEX(Main.PlayerHandle, 0, (uint)nextProp);
            }
            else if (accessoryId == Glasses)
            {
                SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, Masks, 0, 0);

                GET_CHAR_PROP_INDEX(Main.PlayerHandle, 1, out int propIdx);
                int nextProp = GetNextOwnedProp(1, propIdx, forward);

                if (nextProp == -1)
                    CLEAR_CHAR_PROP(Main.PlayerHandle, 1);
                else
                    SET_CHAR_PROP_INDEX(Main.PlayerHandle, 1, (uint)nextProp);
            }
            else if (accessoryId == Masks)
            {
                CLEAR_CHAR_PROP(Main.PlayerHandle, 0);
                CLEAR_CHAR_PROP(Main.PlayerHandle, 1);

                int currentDraw = (int)GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, Masks);
                int nextDraw = GetNextOwnedMask(currentDraw, forward);

                SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, Masks, (uint)nextDraw, 0);
            }
        }

        private static string GetAccessoryLabel(int accessoryId)
        {
            if (accessoryId == Hats)
            {
                GET_CHAR_PROP_INDEX(Main.PlayerHandle, 0, out int propIdx);
                return propIdx == -1 ? "None" : $"{propIdx + 1}";
            }
            else if (accessoryId == Glasses)
            {
                GET_CHAR_PROP_INDEX(Main.PlayerHandle, 1, out int propIdx);
                return propIdx == -1 ? "None" : $"{propIdx + 1}";
            }
            else if (accessoryId == Masks)
            {
                uint draw = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, Masks);
                return draw == 0 ? "None" : $"{draw}";
            }
            return "None";
        }
    }
}
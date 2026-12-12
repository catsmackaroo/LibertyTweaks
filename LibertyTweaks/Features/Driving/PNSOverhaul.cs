using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class PNSOverhaul
    {
        public static bool enable;
        public static int CarInitCost;
        public static int EngInitCost;
        public static float CarCostMult;
        public static float EngCostMult;
        public static int ColorCost;

        private static bool gotColor;

        private static int PrimColor1;
        private static int PrimColor2;
        private static int SecColor1;
        private static int SecColor2;

        private static int previewColor1;
        private static int previewColor2;
        private static int previewColor1Sec;
        private static int previewColor2Sec;

        private static int damageCost;
        private static int engineCost;
        private static uint pMoney;
        private static uint pCarHealth;
        private static float pEngineHealth;
        private static uint cHealth;
        private static float eHealth;
        private static Vector3 offset;
        public static NativeCamera cam;

        private static NativeUIMenu customsMenu;
        private static NativeUIMenu resprayMenu;
        private static NativeUIMenu colorSelectionMenu;
        private static NativeUIMenu detailedTrackerMenu;
        private static NativeUIMenu trackerSlotsMenu;
        private static NativeUIMenu upgradesMenu;
        private static NativeUIMenu performanceMenu;
        private static NativeUIMenu tiresMenu;
        private static NativeUIMenu utilityMenu;
        private static NativeUIMenu protectionMenu;

        public static bool CustomsMenuOpened;
        private static int editingColorType;
        private static int lastPreviewColorId = -1;
        private static bool closingCustomsMenu;
        private static int pVeh;
        private static int cams;
        private static bool initialCameraHeadingSet;
        private static bool interactedWithPaynSpray;
        private const int font = 7;

        public static int nitrousPrice = 10000;
        public static int racingHarnessPrice = 5000;
        public static int hydraulicsPrice = 5000;
        public static int engineUpgradePrice = 5000;
        public static int brakesUpgradePrice = 5000;
        public static int transmissionUpgradePrice = 5000;
        public static int driftTyresPrice = 3000;
        public static int highGripTyresPrice = 8000;
        public static int bulletProofTyresPrice = 15000;
        public static int bulletProofChassisPrice = 40000;
        public static int weaponStashPrice = 25000;

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            PNSOverhaul.Section = section;
            enable = settings.GetBoolean(section, "Pay 'n' Spray Overhaul", false);
            CarInitCost = settings.GetInteger(section, "Pay 'n' Spray Overhaul - Initial Deformation Cost", 100);
            EngInitCost = settings.GetInteger(section, "Pay 'n' Spray Overhaul - Initial Engine Cost", 100);
            CarCostMult = settings.GetFloat(section, "Pay 'n' Spray Overhaul - Deformation Cost Multiplier", 2.0f);
            EngCostMult = settings.GetFloat(section, "Pay 'n' Spray Overhaul - Engine Cost Multiplier", 2.0f);
            ColorCost = settings.GetInteger(section, "Pay 'n' Spray Overhaul - Color Cost", 200);

            cHealth = 1000;
            eHealth = 1000;
            editingColorType = 4;
            cams = 1;
            if (enable)
                Main.Log("script initialized...");
        }

        private static bool messageShown = false;

        public static void Tick()
        {
            if (!enable)
                return;

            if (cam == null)
            {
                cam = NativeCamera.Create();
                cam?.Deactivate();
            }

            pVeh = 0;
            if (Main.PlayerVehicle != null)
                pVeh = Main.PlayerVehicle.GetHandle();

            if (Main.PlayerVehicle != null && !Main.PlayerPed.IsInVehicle() && gotColor)
            {
                gotColor = false;
                CustomsMenuOpened = false;

                if (!IS_CHAR_VISIBLE(Main.PlayerHandle))
                    SET_CHAR_VISIBLE(Main.PlayerHandle, true);

                cam?.Deactivate();
            }

            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
            {
                NativeUIMenu.CurrentMenu.Tick();
            }

            if (CustomsMenuOpened)
            {
                UpdateCustomsCamera();

                if (IS_CHAR_VISIBLE(Main.PlayerHandle))
                    SET_CHAR_VISIBLE(Main.PlayerHandle, false);
            }
            else
            {
                if (!IS_CHAR_VISIBLE(Main.PlayerHandle))
                    SET_CHAR_VISIBLE(Main.PlayerHandle, true);
            }

            if (colorSelectionMenu != null &&
                colorSelectionMenu.IsActive &&
                CustomsMenuOpened)
            {
                UpdateColorSelectionPreview();
            }

            if (CustomsMenuOpened)
            {
                RequestFont();
                //HideHUD();
                DrawLight();
                //DisplayCash();
                if (Main.PlayerWantedLevel > 0)
                {
                    ALTER_WANTED_LEVEL(Main.PlayerIndex, 0);
                    APPLY_WANTED_LEVEL_CHANGE_NOW(Main.PlayerIndex);
                }

                if (Main.PlayerPed.GetSpeed() > 1)
                    CloseCustomsMenu();
            }

            IVGarages.NoResprays = true;
            CheckForMenuSoftlock();

            if (PLAYER_IS_INTERACTING_WITH_GARAGE() && IsNearPayNSpray()
                && Main.PlayerVehicle.GetSpeed() <= 0.25f)
            {
                if (!CanEnterPayNSpray())
                    return;

                if (!interactedWithPaynSpray &&
                    !CustomsMenuOpened &&
                    Main.PlayerVehicle != null)
                {
                    var payNSprayVisits = GET_INT_STAT(282);
                    INCREMENT_INT_STAT(282, payNSprayVisits + 1);
                    GrabColors();
                    interactedWithPaynSpray = true;
                    EnterCustoms();
                }
            }
            else
            {
                interactedWithPaynSpray = false;
            }

            if (CustomsMenuOpened)
            {
                SET_FOLLOW_VEHICLE_CAM_SUBMODE(1);
            }
        }

        private static void RequestFont()
        {
            if (!IS_FONT_LOADED(font))
                LOAD_TEXT_FONT(font);
        }

        private static void HideHUD()
        {
            DISPLAY_RADAR(false);
            DISPLAY_HUD(false);
        }

        // UGLY AAAAAAFFFFFFFFFFFF
        private static void DisplayCash()
        {
            if (IS_FONT_LOADED(font))
            {
                SET_TEXT_FONT(font);
                SET_TEXT_COLOUR(255, 255, 255, 255);
                SET_TEXT_DROPSHADOW(true, 0, 0, 0, 255);
                SET_TEXT_SCALE(0.294f, 0.466f);

                var money = Main.PlayerPed.PlayerInfo.GetMoney();

                float x = 0.929f;
                float y = 0.055f;

                DISPLAY_TEXT_WITH_LITERAL_STRING(
                    x,
                    y,
                    "STRING",
                    $"${money}"
                );
            }
        }

        private static void GrabColors()
        {
            if (gotColor)
                return;

            if (pVeh == 0)
                return;

            GET_CAR_COLOURS(pVeh, out PrimColor1, out PrimColor2);
            GET_EXTRA_CAR_COLOURS(pVeh, out SecColor1, out SecColor2);

            previewColor1 = PrimColor1;
            previewColor2 = PrimColor2;
            previewColor1Sec = SecColor1;
            previewColor2Sec = SecColor2;

            gotColor = true;
        }

        private static bool CanEnterPayNSpray()
        {
            if (Main.PlayerWantedLevel > 0)
            {
                if (PLAYER_HAS_GREYED_OUT_STARS(Main.PlayerIndex))
                    return true;

                if (PLAYER_HAS_FLASHING_STARS_ABOUT_TO_DROP(Main.PlayerIndex))
                    return true;

                if (!messageShown)
                {
                    IVGame.ShowSubtitleMessage("The police have seen you enter.");
                    messageShown = true;
                }

                return false;
            }

            if (IS_CHAR_DEAD(Main.PlayerPed.GetHandle()))
                return false;

            return true;
        }

        private static void DrawLight()
        {
            LightHelper.AddPointLight(cam.Position, System.Drawing.Color.White, 6f, 10f, true, (UIntPtr)22332222);
        }

        private static bool IsNearPayNSpray()
        {
            var blipId = QuickGPS.FindClosestByType(75);

            if (blipId == 0)
                return false;

            GET_BLIP_COORDS(blipId, out Vector3 blipCoord);
            GET_DISTANCE_BETWEEN_COORDS_2D(blipCoord.X, blipCoord.Y, Main.PlayerPos.X, Main.PlayerPos.Y, out float distance);

            if (distance < 20f)
                return true;

            return false;
        }

        private static void ShowCustomsMenu()
        {
            if (customsMenu == null)
                customsMenu = new NativeUIMenu("Liberty City Customs", "Garage Menu");

            customsMenu.ClearItems();
            customsMenu.Title = "Liberty City Customs";
            customsMenu.Subtitle = "Garage Services";

            GET_CAR_HEALTH(pVeh, out pCarHealth);
            pEngineHealth = GET_ENGINE_HEALTH(pVeh);
            pMoney = IVPlayerInfoExtensions.GetMoney(Main.PlayerPed.PlayerInfo);

            if (pCarHealth < 1000 && pCarHealth >= 0)
                cHealth = pCarHealth;
            if (pEngineHealth < 1000 && pEngineHealth >= 0)
                eHealth = pEngineHealth;
            else if (pCarHealth >= 1000 && !IS_SCREEN_FADING())
            {
                cHealth = 1000;
                eHealth = 1000;
            }

            damageCost = CalculateRepairCost(
                (int)cHealth,
                1000,
                CarInitCost,
                CarCostMult);

            engineCost = CalculateRepairCost(
                (int)eHealth,
                1000,
                EngInitCost,
                EngCostMult);

            int repairPrice = damageCost + engineCost;

            if (repairPrice > 0)
            {
                customsMenu.AddItem(
                    () => "Repair Vehicle",
                    () =>
                    {
                        if (pMoney >= (uint)repairPrice)
                        {
                            RepairVehicle(pVeh);

                            IVPlayerInfoExtensions.RemoveMoney(
                                Main.PlayerPed.PlayerInfo,
                                repairPrice);

                            IVGame.ShowSubtitleMessage("Vehicle repaired.");

                            ShowCustomsMenu();
                        }
                        else
                        {
                            IVGame.ShowSubtitleMessage($"You need ${repairPrice}.");
                        }
                    },
                    () => "Full body repair and engine service.",
                    valueText: () => $"${repairPrice}"
                );
            }
            else
            {
                customsMenu.AddItem(
                    () => "Respray",
                    () =>
                    {
                        customsMenu.Hide();
                        ShowResprayMenu();
                    },
                    () => "Browse paint customization options.",
                    valueText: () => $"${ColorCost}"
                );

                if (PersonalVehicleHandler.EnableTrackerSystem)
                {
                    customsMenu.AddItem(
                        () => "Loss/Theft Prevention",
                        () =>
                        {
                            if (!WouldTrackerServiceBeAccepted())
                                return;

                            customsMenu.Hide();
                            ShowTrackerSlotsMenu();
                        },
                        () => "Installs tracking on current vehicle."
                    );
                }

                if (PersonalVehicleHandler.EnableVehicleBuffs)
                {
                    customsMenu.AddItem(
                        () => "Vehicle Upgrades",
                        () =>
                        {
                            if (!WouldVehicleUpgradeBeAccepted())
                                return;

                            customsMenu.Hide();
                            ShowUpgradesMenu();
                        },
                        () => IsCurrentVehicleTracked()
                            ? "Purchase performance and utility upgrades."
                            : "Install Loss/Theft Prevention first."
                    );
                }
            }

            customsMenu.AddItem(
                () => "Exit",
                () => CloseCustomsMenu(),
                () => "Exit Liberty City Customs."
            );

            UpdateCustomsCamera();
            customsMenu.Show();
        }

        private static void ShowTrackerSlotsMenu()
        {
            if (TrackedVehicle.PersonalVehicles.Exists(pv => pv != null && pv.VehicleInstance != null && pv.VehicleInstance.GetHandle() == pVeh))
            {
                IVGame.ShowSubtitleMessage("This vehicle is already tracked.");
                ShowCustomsMenu();
                return;
            }

            if (trackerSlotsMenu == null)
                trackerSlotsMenu = new NativeUIMenu("Tracker Slots", "Select Slot");

            trackerSlotsMenu.ClearItems();
            trackerSlotsMenu.Title = "Tracker Slots";
            trackerSlotsMenu.Subtitle = $"Price: ${TrackerServices.DeterminePrice()}";

            for (int i = 0; i < 10; i++)
            {
                int slotIndex = i;
                string slotLabel;

                PersonalVehicleData vehData = (slotIndex < TrackedVehicle.PersonalVehicles.Count)
                    ? TrackedVehicle.PersonalVehicles[slotIndex]
                    : null;

                bool isSlotOccupied = vehData != null && vehData.ModelHash != 0 && !vehData.IsDestroyed;

                if (isSlotOccupied)
                {
                    string vehicleName = !string.IsNullOrEmpty(vehData.VehicleName) ? vehData.VehicleName : "Tracked Vehicle";
                    slotLabel = $"Slot {slotIndex + 1}";
                    string valText = vehicleName;

                    trackerSlotsMenu.AddItem(
                        slotLabel,
                        () =>
                        {
                            trackerSlotsMenu.Hide();
                            ShowDetailedTrackerMenu(slotIndex);
                        },
                        () => "Select slot to modify/overwrite.",
                        valueText: () => valText
                    );
                }
                else
                {
                    slotLabel = $"Slot {slotIndex + 1}";
                    trackerSlotsMenu.AddItem(
                        slotLabel,
                        () =>
                        {
                            trackerSlotsMenu.Hide();
                            ShowDetailedTrackerMenu(slotIndex);
                        },
                        () => "Empty slot.",
                        valueText: () => "[Empty]"
                    );
                }
            }

            trackerSlotsMenu.AddItem(
                () => "Back",
                () =>
                {
                    trackerSlotsMenu.Hide();
                    ShowCustomsMenu();
                },
                () => "Return to garage menu."
            );

            trackerSlotsMenu.Show();
        }

        private static void ShowDetailedTrackerMenu(int slotIndex)
        {
            if (detailedTrackerMenu == null)
                detailedTrackerMenu = new NativeUIMenu("Loss/Theft Prevention", "Confirm Purchase");

            detailedTrackerMenu.ClearItems();

            bool isSlotOccupied = slotIndex < TrackedVehicle.PersonalVehicles.Count &&
                                  TrackedVehicle.PersonalVehicles[slotIndex] != null &&
                                  TrackedVehicle.PersonalVehicles[slotIndex].VehicleInstance != null;

            if (isSlotOccupied)
            {
                string currentVehicleName = TrackedVehicle.PersonalVehicles[slotIndex].VehicleInstance.Handling?.Name ?? "Tracked Vehicle";
                detailedTrackerMenu.Title = "Loss/Theft Prevention";
                detailedTrackerMenu.Subtitle = $"Overwrite Slot {slotIndex + 1}?";

                detailedTrackerMenu.AddItem(
                    () => $"Overwrite {currentVehicleName}",
                    () =>
                    {
                        PurchaseTrackerService(slotIndex);
                        detailedTrackerMenu.Hide();
                        ShowCustomsMenu();
                    },
                    () => $"WARNING: Purchasing this will replace the {currentVehicleName} currently occupying this slot.",
                    valueText: () => $"${TrackerServices.DeterminePrice()}"
                );
            }
            else
            {
                detailedTrackerMenu.Title = "Loss/Theft Prevention";
                detailedTrackerMenu.Subtitle = $"Slot {slotIndex + 1}";

                detailedTrackerMenu.AddItem(
                    () => "Install Tracking",
                    () =>
                    {
                        PurchaseTrackerService(slotIndex);
                        detailedTrackerMenu.Hide();
                        ShowCustomsMenu();
                    },
                    () => "Installing a tracker binds this vehicle to this slot and adds a blip.",
                    valueText: () => $"${TrackerServices.DeterminePrice()}"
                );
            }

            detailedTrackerMenu.AddItem(
                () => "Back",
                () =>
                {
                    detailedTrackerMenu.Hide();
                    ShowTrackerSlotsMenu();
                },
                () => "Return to tracker slot list."
            );

            detailedTrackerMenu.Show();
        }

        private static void PurchaseTrackerService(int slotIndex)
        {
            if (!WouldTrackerServiceBeAcceptedNoText())
                return;

            int price = TrackerServices.DeterminePrice();

            IVPlayerInfoExtensions.RemoveMoney(
                Main.PlayerPed.PlayerInfo,
                price);

            UseTrackerService(slotIndex);

            IVGame.ShowSubtitleMessage(
                $"Tracker installed to Slot {slotIndex + 1}. Vehicle protected against loss or theft.");

            ShowCustomsMenu();
        }

        private static void UseTrackerService(int slotIndex)
        {
            TrackedVehicle.SetCurrentVehicle(slotIndex);
        }

        private static bool IsCurrentVehicleTracked()
        {
            for (int i = 0; i < TrackedVehicle.PersonalVehicles.Count; i++)
            {
                if (TrackedVehicle.PersonalVehicles[i] != null &&
                    TrackedVehicle.PersonalVehicles[i].VehicleInstance != null &&
                    TrackedVehicle.PersonalVehicles[i].VehicleInstance.GetHandle() == pVeh)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool WouldTrackerServiceBeAccepted()
        {
            //if (Main.PlayerVehicle == null)
            //    return false;

            if (IsCurrentVehicleTracked())
            {
                IVGame.ShowSubtitleMessage("You already have a tracker installed on this vehicle.");
                return false;
            }

            int price = TrackerServices.DeterminePrice();

            if (Main.PlayerPed.PlayerInfo.GetMoney() < price)
            {
                IVGame.ShowSubtitleMessage($"You need ${price} to use this tracker service.");
                return false;
            }

            if (Main.PlayerWantedLevel > 0)
            {
                IVGame.ShowSubtitleMessage("You cannot use the tracker service while wanted.");
                return false;
            }

            if (Main.PlayerVehicle.GetHealth() < 600)
            {
                IVGame.ShowSubtitleMessage("Your vehicle is too damaged to be tracked.");
                return false;
            }

            if (IVTheScripts.IsPlayerOnAMission())
            {
                IVGame.ShowSubtitleMessage("You cannot use the tracker service while on a mission.");
                return false;
            }
            return true;
        }

        private static bool WouldTrackerServiceBeAcceptedNoText()
        {
            if (Main.PlayerVehicle == null)
                return false;

            if (IsCurrentVehicleTracked())
                return false;

            if (Main.PlayerPed.PlayerInfo.GetMoney() < TrackerServices.DeterminePrice())
                return false;

            if (Main.PlayerWantedLevel > 0)
                return false;

            if (Main.PlayerVehicle.GetHealth() < 600)
                return false;

            if (IVTheScripts.IsPlayerOnAMission())
                return false;

            return true;
        }

        private static bool WouldVehicleUpgradeBeAccepted()
        {
            if (Main.PlayerVehicle == null)
                return false;

            if (!IsCurrentVehicleTracked())
            {
                IVGame.ShowSubtitleMessage("Install Loss/Theft Prevention before purchasing upgrades.");
                return false;
            }

            if (Main.PlayerWantedLevel > 0)
            {
                IVGame.ShowSubtitleMessage("You cannot purchase upgrades while wanted.");
                return false;
            }

            if (IVTheScripts.IsPlayerOnAMission())
            {
                IVGame.ShowSubtitleMessage("You cannot purchase upgrades while on a mission.");
                return false;
            }

            return true;
        }

        private static void ShowResprayMenu()
        {
            // Restores visual paint to whatever is saved/purchased when entering respray main options
            ApplySavedColorsToVehicle();

            resprayMenu = resprayMenu ?? new NativeUIMenu("Respray", "Paint Options");

            resprayMenu.ClearItems();
            resprayMenu.Title = "Respray";
            resprayMenu.Subtitle = "Select Layer";

            resprayMenu.AddItem(
                () => "Primary Color",
                () =>
                {
                    editingColorType = 4;
                    ShowColorSelectionMenu();
                },
                () => "Change the primary body color."
            );

            resprayMenu.AddItem(
                () => "Secondary Color",
                () =>
                {
                    editingColorType = 3;
                    ShowColorSelectionMenu();
                },
                () => "Change secondary body accent color."
            );

            resprayMenu.AddItem(
                () => "Pearlescent Color",
                () =>
                {
                    editingColorType = 2;
                    ShowColorSelectionMenu();
                },
                () => "Apply pearlescent coat tint."
            );

            resprayMenu.AddItem(
                () => "Tertiary Color",
                () =>
                {
                    editingColorType = 1;
                    ShowColorSelectionMenu();
                },
                () => "Change interior/extra accent color."
            );

            resprayMenu.AddItem(
                () => "Back",
                () =>
                {
                    resprayMenu.Hide();
                    ShowCustomsMenu();
                },
                () => "Return to main garage menu."
            );

            resprayMenu.Show();
        }

        private static int GetSavedColorForEditingType()
        {
            switch (editingColorType)
            {
                case 4: return PrimColor1;
                case 3: return PrimColor2;
                case 2: return SecColor1;
                case 1: return SecColor2;
                default: return -1;
            }
        }

        private static void ShowColorSelectionMenu()
        {
            if (colorSelectionMenu == null)
                colorSelectionMenu = new NativeUIMenu("Colors", "Choose Color");

            colorSelectionMenu.ClearItems();
            lastPreviewColorId = -1;

            int savedActiveColor = GetSavedColorForEditingType();

            foreach (var color in colorMap)
            {
                int colorId = color.Key;
                string baseLabel = color.Value;

                colorSelectionMenu.AddItem(
                    () =>
                    {
                        bool isSavedEquipped = (GetSavedColorForEditingType() == colorId);
                        return isSavedEquipped ? $"{baseLabel} ~BLIP_79~" : baseLabel;
                    },
                    () =>
                    {
                        PurchaseAndApplyColor(colorId);
                    },
                    () => $"Color ID: {colorId}",
                    valueText: () =>
                    {
                        bool isSavedEquipped = (GetSavedColorForEditingType() == colorId);
                        return isSavedEquipped ? "Selected" : $"${ColorCost}";
                    }
                );
            }

            colorSelectionMenu.AddItem(
                () => "Back",
                () =>
                {
                    colorSelectionMenu.Hide();
                    // Revert preview back to saved 
                    ApplySavedColorsToVehicle();
                    ShowResprayMenu();
                },
                () => "Return to respray options."
            );

            colorSelectionMenu.Show();

            if (savedActiveColor >= 0 && savedActiveColor < colorMap.Count)
                colorSelectionMenu.SelectedIndex = savedActiveColor;

            lastPreviewColorId = -1;
            UpdateColorSelectionPreview();
        }

        private static void PurchaseAndApplyColor(int colorId)
        {
            int savedCurrent = GetSavedColorForEditingType();

            if (savedCurrent == colorId)
            {
                IVGame.ShowSubtitleMessage("This color is already selected.");
                return;
            }

            uint money = IVPlayerInfoExtensions.GetMoney(Main.PlayerPed.PlayerInfo);

            if (money < (uint)ColorCost)
            {
                IVGame.ShowSubtitleMessage($"You need ${ColorCost}.");
                return;
            }

            IVPlayerInfoExtensions.RemoveMoney(Main.PlayerPed.PlayerInfo, ColorCost);

            switch (editingColorType)
            {
                case 4: PrimColor1 = colorId; break;
                case 3: PrimColor2 = colorId; break;
                case 2: SecColor1 = colorId; break;
                case 1: SecColor2 = colorId; break;
            }

            ApplySavedColorsToVehicle();
            SET_VEHICLE_DIRT_LEVEL(Main.PlayerVehicle.GetHandle(), 0);

            PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_MP_READY");
            IVGame.ShowSubtitleMessage($"Color purchased for ${ColorCost}.");

            int savedIndex = colorSelectionMenu.SelectedIndex;
            ShowColorSelectionMenu();
            colorSelectionMenu.SelectedIndex = savedIndex;
        }

        private static void UpdateColorSelectionPreview()
        {
            if (colorSelectionMenu == null || !colorSelectionMenu.IsActive)
                return;

            int selectedIndex = colorSelectionMenu.SelectedIndex;

            if (selectedIndex < 0 || selectedIndex >= colorMap.Count)
                return;

            if (lastPreviewColorId == selectedIndex)
                return;

            SetPreviewColor(selectedIndex);
        }

        private static void SetPreviewColor(int colorId)
        {
            if (!colorMap.ContainsKey(colorId))
                return;

            previewColor1 = PrimColor1;
            previewColor2 = PrimColor2;
            previewColor1Sec = SecColor1;
            previewColor2Sec = SecColor2;

            switch (editingColorType)
            {
                case 4: previewColor1 = colorId; break;
                case 3: previewColor2 = colorId; break;
                case 2: previewColor1Sec = colorId; break;
                case 1: previewColor2Sec = colorId; break;
            }

            CHANGE_CAR_COLOUR(pVeh, previewColor1, previewColor2);
            SET_EXTRA_CAR_COLOURS(pVeh, previewColor1Sec, previewColor2Sec);

            lastPreviewColorId = colorId;
        }

        private static void ApplySavedColorsToVehicle()
        {
            previewColor1 = PrimColor1;
            previewColor2 = PrimColor2;
            previewColor1Sec = SecColor1;
            previewColor2Sec = SecColor2;

            CHANGE_CAR_COLOUR(pVeh, PrimColor1, PrimColor2);
            SET_EXTRA_CAR_COLOURS(pVeh, SecColor1, SecColor2);

            lastPreviewColorId = -1;
        }

        private static void CloseCustomsMenu()
        {
            if (closingCustomsMenu)
                return;

            closingCustomsMenu = true;

            customsMenu?.Hide();

            resprayMenu?.Hide();
            detailedTrackerMenu?.Hide();
            trackerSlotsMenu?.Hide();
            colorSelectionMenu?.Hide();
            upgradesMenu?.Hide();
            performanceMenu?.Hide();
            tiresMenu?.Hide();
            utilityMenu?.Hide();
            protectionMenu?.Hide();

            ApplySavedColorsToVehicle();

            if (pVeh != 0)
            {
                FREEZE_CAR_POSITION(pVeh, false);
                LOCK_CAR_DOORS(pVeh, 0);
            }

            cam?.Deactivate();

            if (!IS_CHAR_VISIBLE(Main.PlayerHandle))
                SET_CHAR_VISIBLE(Main.PlayerHandle, true);

            CustomsMenuOpened = false;
            lastPreviewColorId = -1;

            gotColor = true;

            closingCustomsMenu = false;
        }

        private static int CalculateRepairCost(
            int currentHealth,
            int maxHealth,
            int initialCost,
            float multiplier)
        {
            int damage = maxHealth - currentHealth;

            if (damage <= 0)
                return 0;

            return Math.Max(
                initialCost,
                (int)(damage * multiplier));
        }

        private static void ShowUpgradesMenu()
        {
            if (upgradesMenu == null)
                upgradesMenu = new NativeUIMenu("Vehicle Upgrades", "Category Select");

            upgradesMenu.ClearItems();

            upgradesMenu.AddItem(
                () => "Performance",
                () =>
                {
                    upgradesMenu.Hide();
                    ShowPerformanceMenu();
                },
                () => "Engine, brakes and transmission."
            );

            upgradesMenu.AddItem(
                () => "Tires",
                () =>
                {
                    upgradesMenu.Hide();
                    ShowTiresMenu();
                },
                () => "Drift, grip and bulletproof tires."
            );

            if (!IS_CHAR_ON_ANY_BIKE(Main.PlayerHandle))
            {
                upgradesMenu.AddItem(
                    () => "Utility",
                    () =>
                    {
                        upgradesMenu.Hide();
                        ShowUtilityMenu();
                    },
                    () => "Nitrous, weapon stash and hydraulics."
                );
            }

            upgradesMenu.AddItem(
                () => "Protection",
                () =>
                {
                    upgradesMenu.Hide();
                    ShowProtectionMenu();
                },
                () => "Harness and armored chassis."
            );

            upgradesMenu.AddItem(
                () => "Back",
                () =>
                {
                    upgradesMenu.Hide();
                    ShowCustomsMenu();
                },
                () => "Return to main garage menu."
            );

            upgradesMenu.Show();
        }

        private static void PurchaseUpgrade(
            string name,
            int price,
            Func<bool> hasUpgrade,
            Action<bool> installUpgrade)
        {
            if (hasUpgrade())
            {
                IVGame.ShowSubtitleMessage($"{name} already installed.");
                return;
            }

            if (Main.PlayerPed.PlayerInfo.GetMoney() < price)
            {
                IVGame.ShowSubtitleMessage($"You need ${price}.");
                return;
            }

            IVPlayerInfoExtensions.RemoveMoney(
                Main.PlayerPed.PlayerInfo,
                price);

            installUpgrade(true);

            PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_MP_READY");

            IVGame.ShowSubtitleMessage($"{name} installed.");
        }

        private static void ShowPerformanceMenu()
        {
            if (performanceMenu == null)
                performanceMenu = new NativeUIMenu("Performance", "Upgrades");

            performanceMenu.ClearItems();

            performanceMenu.AddItem(
                () => "Improved Brakes",
                () => PurchaseUpgrade(
                    "Improved Brakes",
                    brakesUpgradePrice,
                    () => TrackedVehicle.CurrentVehicleData.HasBetterBrakes,
                    v => TrackedVehicle.CurrentVehicleData.HasBetterBrakes = v),
                valueText: () => TrackedVehicle.CurrentVehicleData.HasBetterBrakes ? "Installed" : $"${brakesUpgradePrice}"
            );

            performanceMenu.AddItem(
                () => "Improved Engine",
                () => PurchaseUpgrade(
                    "Improved Engine",
                    engineUpgradePrice,
                    () => TrackedVehicle.CurrentVehicleData.HasBetterEngine,
                    v => TrackedVehicle.CurrentVehicleData.HasBetterEngine = v),
                valueText: () => TrackedVehicle.CurrentVehicleData.HasBetterEngine ? "Installed" : $"${engineUpgradePrice}"
            );

            performanceMenu.AddItem(
                () => "Improved Transmission",
                () => PurchaseUpgrade(
                    "Improved Transmission",
                    transmissionUpgradePrice,
                    () => TrackedVehicle.CurrentVehicleData.HasBetterTransmission,
                    v => TrackedVehicle.CurrentVehicleData.HasBetterTransmission = v),
                valueText: () => TrackedVehicle.CurrentVehicleData.HasBetterTransmission ? "Installed" : $"${transmissionUpgradePrice}"
            );

            performanceMenu.AddItem(
                () => "Back",
                () =>
                {
                    performanceMenu.Hide();
                    ShowUpgradesMenu();
                },
                () => "Return to upgrade categories."
            );

            performanceMenu.Show();
        }

        private static void ShowTiresMenu()
        {
            if (tiresMenu == null)
                tiresMenu = new NativeUIMenu("Tires", "Select Upgrade");

            tiresMenu.ClearItems();

            if (!IS_CHAR_ON_ANY_BIKE(Main.PlayerPed.GetHandle()))
            {
                if (!TrackedVehicle.CurrentVehicleData.HasHighGripTires)
                {
                    tiresMenu.AddItem(
                        () => "Drift Tires",
                        () =>
                        {
                            if (TrackedVehicle.CurrentVehicleData.HasHighGripTires)
                            {
                                IVGame.ShowSubtitleMessageEx("You can't purchase Drift Tires with High Grip Tires installed.");
                            }
                            else
                            {
                                PurchaseUpgrade(
                                    "Drift Tires",
                                    driftTyresPrice,
                                    () => TrackedVehicle.CurrentVehicleData.HasDriftTires,
                                    v => TrackedVehicle.CurrentVehicleData.HasDriftTires = v);
                            }
                        },
                        valueText: () => TrackedVehicle.CurrentVehicleData.HasDriftTires ? "Installed" : $"${driftTyresPrice}"
                    );
                }
            }

            if (!TrackedVehicle.CurrentVehicleData.HasDriftTires)
            {
                tiresMenu.AddItem(
                    () => "High Grip Tires",
                    () => {
                        if (TrackedVehicle.CurrentVehicleData.HasDriftTires)
                        {
                            IVGame.ShowSubtitleMessageEx("You can't purchase High Grip Tires with Drift Tires installed.");
                        }
                        else
                        {
                            PurchaseUpgrade(
                                "High Grip Tires",
                                highGripTyresPrice,
                                () => TrackedVehicle.CurrentVehicleData.HasHighGripTires,
                                v => TrackedVehicle.CurrentVehicleData.HasHighGripTires = v);
                        }
                    },
                    valueText: () => TrackedVehicle.CurrentVehicleData.HasHighGripTires ? "Installed" : $"${highGripTyresPrice}"
                );
            }

            tiresMenu.AddItem(
                () => "Bulletproof Tires",
                () => PurchaseUpgrade(
                    "Bulletproof Tires",
                    bulletProofTyresPrice,
                    () => TrackedVehicle.CurrentVehicleData.HasBulletproofTires,
                    v => TrackedVehicle.CurrentVehicleData.HasBulletproofTires = v),
                valueText: () => TrackedVehicle.CurrentVehicleData.HasBulletproofTires ? "Installed" : $"${bulletProofTyresPrice}"
            );

            tiresMenu.AddItem(
                () => "Back",
                () =>
                {
                    tiresMenu.Hide();
                    ShowUpgradesMenu();
                },
                () => "Return to upgrade categories."
            );

            tiresMenu.Show();
        }

        private static void ShowUtilityMenu()
        {
            if (utilityMenu == null)
                utilityMenu = new NativeUIMenu("Utility", "Select Upgrade");

            utilityMenu.ClearItems();

            if (Hydraulics.enable && !IS_CHAR_ON_ANY_BIKE(Main.PlayerHandle))
            {
                utilityMenu.AddItem(
                    () => "Hydraulics",
                    () => PurchaseUpgrade(
                        "Hydraulics",
                        hydraulicsPrice,
                        () => TrackedVehicle.CurrentVehicleData.HasHydraulics,
                        v => TrackedVehicle.CurrentVehicleData.HasHydraulics = v),
                    valueText: () => TrackedVehicle.CurrentVehicleData.HasHydraulics ? "Installed" : $"${hydraulicsPrice}"
                );
            }

            utilityMenu.AddItem(
                () => "Nitrous",
                () => PurchaseUpgrade(
                    "Nitrous",
                    nitrousPrice,
                    () => TrackedVehicle.CurrentVehicleData.HasNitrous,
                    v => TrackedVehicle.CurrentVehicleData.HasNitrous = v),
                () => "Press ~INPUT_SPRINT~ & ~INPUT_PICKUP~ to activate.",
                valueText: () => TrackedVehicle.CurrentVehicleData.HasNitrous ? "Installed" : $"${nitrousPrice}"
            );

            utilityMenu.AddItem(
                () => "Weapon Stash",
                () => PurchaseUpgrade(
                    "Weapon Stash",
                    weaponStashPrice,
                    () => TrackedVehicle.CurrentVehicleData.HasWeaponStash,
                    v => TrackedVehicle.CurrentVehicleData.HasWeaponStash = v),
                valueText: () => TrackedVehicle.CurrentVehicleData.HasWeaponStash ? "Installed" : $"${weaponStashPrice}"
            );

            utilityMenu.AddItem(
                () => "Back",
                () =>
                {
                    utilityMenu.Hide();
                    ShowUpgradesMenu();
                },
                () => "Return to upgrade categories."
            );

            utilityMenu.Show();
        }

        private static void ShowProtectionMenu()
        {
            if (protectionMenu == null)
                protectionMenu = new NativeUIMenu("Protection", "Select Upgrade");

            protectionMenu.ClearItems();

            var vD = TrackedVehicle.CurrentVehicleData;

            protectionMenu.AddItem(
                () => "Racing Harness",
                () => PurchaseUpgrade(
                    "Racing Harness",
                    racingHarnessPrice,
                    () => vD.HasRacingHarness,
                    v => vD.HasRacingHarness = v),
                valueText: () => vD.HasRacingHarness ? "Installed" : $"${racingHarnessPrice}"
            );

            protectionMenu.AddItem(
                () => "Bulletproof Chassis",
                () => PurchaseUpgrade(
                    "Bulletproof Chassis",
                    bulletProofChassisPrice,
                    () => vD.HasProofedChassis,
                    v => vD.HasProofedChassis = v),
                valueText: () => vD.HasProofedChassis ? "Installed" : $"${bulletProofChassisPrice}"
            );

            protectionMenu.AddItem(
                () => "Back",
                () =>
                {
                    protectionMenu.Hide();
                    ShowUpgradesMenu();
                },
                () => "Return to upgrade categories."
            );

            protectionMenu.Show();
        }

        private static void RepairVehicle(int vehicle)
        {
            SET_CAR_HEALTH(vehicle, 1000);
            SET_ENGINE_HEALTH(vehicle, 1000.0f);
            FIX_CAR(vehicle);
            SET_VEHICLE_DIRT_LEVEL(Main.PlayerVehicle.GetHandle(), 0);
        }

        private static void EnterCustoms()
        {
            GET_CAR_COLOURS(
                pVeh,
                out PrimColor1,
                out PrimColor2);

            GET_EXTRA_CAR_COLOURS(
                pVeh,
                out SecColor1,
                out SecColor2);

            previewColor1 = PrimColor1;
            previewColor2 = PrimColor2;
            previewColor1Sec = SecColor1;
            previewColor2Sec = SecColor2;

            FREEZE_CAR_POSITION(pVeh, true);
            WARP_CHAR_INTO_CAR(Main.PlayerHandle, pVeh);
            LOCK_CAR_DOORS(pVeh, 4);

            CustomsMenuOpened = true;

            ShowCustomsMenu();
        }

        private static readonly Dictionary<int, string> colorMap = new Dictionary<int, string>
        {
            { 0, "Black" }, { 1, "Black Poly" }, { 2, "Concord Blue Poly" }, { 3, "Pewter Gray Poly" },
            { 4, "Silver Stone Poly" }, { 5, "Winning Silver Poly" }, { 6, "Steel Gray Poly" }, { 7, "Shadow Silver Poly" },
            { 8, "Silver Stone Poly" }, { 9, "Porcelain Silver Poly" }, { 10, "Gray Poly" }, { 11, "Anthracite Gray Poly" },
            { 12, "Astra Silver Poly" }, { 13, "Ascot Gray" }, { 14, "Clear Crystal Blue Frost Poly" }, { 15, "Silver Poly" },
            { 16, "Dark Titanium Poly" }, { 17, "Titanium Frost Poly" }, { 18, "Police White" }, { 19, "Medium Gray Poly" },
            { 20, "Medium Gray Poly" }, { 21, "Steel Gray Poly" }, { 22, "Slate Gray" }, { 23, "Gun Metal Poly" },
            { 24, "Light Blue Grey" }, { 25, "Securicor Light Gray" }, { 26, "Arctic White" }, { 27, "Very Red" },
            { 28, "Torino Red Pearl" }, { 29, "Formula Red" }, { 30, "Blaze Red" }, { 31, "Graceful Red Mica" },
            { 32, "Garnet Red Poly" }, { 33, "Desert Red" }, { 34, "Cabernet Red Poly" }, { 35, "Turismo Red" },
            { 36, "Desert Red" }, { 37, "Currant Red Solid" }, { 38, "Bright Currant Red Poly" }, { 39, "Electric Currant Red Poly" },
            { 40, "Medium Cabernet Solid" }, { 41, "Wild Strawberry Poly" }, { 42, "Medium Red Solid" }, { 43, "Bright Red" },
            { 44, "Bright Red" }, { 45, "Medium Garnet Red Poly" }, { 46, "Brilliant Red Poly" }, { 47, "Brilliant Red Poly 2" },
            { 48, "Alabaster Solid" }, { 49, "Twilight Blue Poly" }, { 50, "Torch Red" }, { 51, "Green" },
            { 52, "Deep Jewel Green" }, { 53, "Agate Green" }, { 54, "Petrol Blue Green Poly" }, { 55, "Hoods" },
            { 56, "Green" }, { 57, "Dark Green Poly" }, { 58, "Rio Red" }, { 59, "Securicor Dark Green" },
            { 60, "Seafoam Poly" }, { 61, "Pastel Alabaster Solid" }, { 62, "Midnight Blue" }, { 63, "Striking Blue" },
            { 64, "Saxony Blue Poly" }, { 65, "Jasper Green Poly" }, { 66, "Mariner Blue" }, { 67, "Harbor Blue Poly" },
            { 68, "Diamond Blue Poly" }, { 69, "Surf Blue" }, { 70, "Nautical Blue Poly" }, { 71, "Light Crystal Blue Poly" },
            { 72, "Medium Regatta Blue Poly" }, { 73, "Spinnaker Blue Solid" }, { 74, "Ultra Blue Poly" }, { 75, "Bright Blue Poly" },
            { 76, "Nassau Blue Poly" }, { 77, "Medium Sapphire Blue Poly" }, { 78, "Steel Blue Poly" }, { 79, "Light Sapphire Blue Poly" },
            { 80, "Malachite Poly" }, { 81, "Medium Maui Blue Poly" }, { 82, "Bright Blue Poly" }, { 83, "Bright Blue Poly" },
            { 84, "Blue" }, { 85, "Dark Sapphire Blue Poly" }, { 86, "Light Sapphire Blue Poly" }, { 87, "Medium Sapphire Blue Firemist" },
            { 88, "Twilight Blue Poly" }, { 89, "Taxi Yellow" }, { 90, "Race Yellow Solid" }, { 91, "Pastel Alabaster" },
            { 92, "Oxford White Solid" }, { 93, "Flax" }, { 94, "Medium Flax" }, { 95, "Pueblo Beige" },
            { 96, "Light Ivory" }, { 97, "Smoke Silver Poly" }, { 98, "Bisque Frost Poly" }, { 99, "Classic Red" },
            { 100, "Vermilion Solid" }, { 101, "Vermillion Solid" }, { 102, "Biston Brown Poly" }, { 103, "Light Beechwood Poly" },
            { 104, "Dark Beechwood Poly" }, { 105, "Dark Sable Poly" }, { 106, "Medium Beechwood Poly" }, { 107, "Woodrose Poly" },
            { 108, "Sandalwood Frost Poly" }, { 109, "Medium Sandalwood Poly" }, { 110, "Copper Beige" }, { 111, "Warm Grey Mica" },
            { 112, "White" }, { 113, "Frost White" }, { 114, "Honey Beige Poly" }, { 115, "Seafoam Poly" },
            { 116, "Light Titanium Poly" }, { 117, "Light Champagne Poly" }, { 118, "Arctic Pearl" }, { 119, "Light Driftwood Poly" },
            { 120, "White Diamond Pearl" }, { 121, "Antelope Beige" }, { 122, "Currant Blue Poly" }, { 123, "Crystal Blue Poly" },
            { 124, "Temple Curtain Purple" }, { 125, "Cherry Red" }, { 126, "Securicor Dark Green" }, { 127, "Taxi Yellow" },
            { 128, "Police Car Blue" }, { 129, "Mellow Burgundy" }, { 130, "Desert Taupe Poly" }, { 131, "Lammy Orange" },
            { 132, "Lammy Yellow" }, { 133, "Very White" }
        };

        private static void UpdateCustomsCamera()
        {
            if (cam == null || pVeh == 0)
                return;

            cam.PointAtVehicle(pVeh);
            cam.Activate();

            switch (cams)
            {
                case 1:
                    GET_OFFSET_FROM_CAR_IN_WORLD_COORDS(
                        pVeh,
                        new Vector3(0, 2.5f, 2.5f),
                        out offset);
                    break;
                case 2:
                    GET_OFFSET_FROM_CAR_IN_WORLD_COORDS(
                        pVeh,
                        new Vector3(2.5f, 0f, 2.5f),
                        out offset);
                    offset += new Vector3(0, 0, -1.55f);
                    break;
                case 3:
                    GET_OFFSET_FROM_CAR_IN_WORLD_COORDS(
                        pVeh,
                        new Vector3(-2.5f, 0f, 2.5f),
                        out offset);
                    break;
                case 4:
                    GET_OFFSET_FROM_CAR_IN_WORLD_COORDS(
                        pVeh,
                        new Vector3(0, -2.5f, 2.5f),
                        out offset);
                    break;
            }

            var gameCam = NativeCamera.GetGameCam();

            if (gameCam != null)
            {
                if (!initialCameraHeadingSet)
                {
                    GET_CAR_HEADING(pVeh, out float vehicleHeading);

                    float cameraHeading = vehicleHeading + 20.0f;

                    if (cameraHeading >= 360.0f)
                        cameraHeading -= 360.0f;

                    if (cameraHeading < 0.0f)
                        cameraHeading += 360.0f;

                    SET_GAME_CAM_HEADING(cameraHeading);

                    initialCameraHeadingSet = true;
                }

                Vector3 gameCamPos = gameCam.Position;
                Vector3 gameCamRot = gameCam.Rotation;

                const float followStrength = 1f;

                cam.Position = Vector3.Lerp(
                    offset,
                    gameCamPos,
                    followStrength);

                cam.FOV = 50;
                cam.Rotation = gameCamRot;
            }
            else
            {
                cam.Position = offset;
            }
        }

        private static bool IsAnyCustomsMenuOpen()
        {
            return NativeUIMenu.IsAnyMenuOpen;
        }

        private static void CheckForMenuSoftlock()
        {
            if (!CustomsMenuOpened)
                return;

            if (IsAnyCustomsMenuOpen())
                return;

            CloseCustomsMenu();
        }
    }
}
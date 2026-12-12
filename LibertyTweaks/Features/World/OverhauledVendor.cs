using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Native;
using System;
using System.Collections.Generic;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class OverhauledVendor
    {
        public class VendorItem
        {
            public string Name { get; }
            public int Cost { get; }
            public int HealthAmount { get; }
            public string Description { get; }
            public string ObjectModel { get; }
            public bool IsDrink { get; }
            public float StaminaAmount { get; }

            public VendorItem(string name, int cost, int healthAmount, string description, string objectModel, bool isDrink, float staminaAmount)
            {
                Name = name;
                Cost = cost;
                HealthAmount = healthAmount;
                Description = description;
                ObjectModel = objectModel;
                IsDrink = isDrink;
                StaminaAmount = staminaAmount;
            }
        }

        public static readonly List<VendorItem> VendorItems = new List<VendorItem>
        {
            new VendorItem("Sprunk",        2,  2, "The essence of life in a can.", "amb_juice_bot", true, 30),
            new VendorItem("eCola",         2,  2, "Deliciously infectious soda.", "amb_can_drink_2", true, 30),
            new VendorItem("EgoChaser",     3,  3, "The energy bar that's all about YOU.", "amb_egochase", false, 35),
            new VendorItem("Meteorite Bar", 4,  4, "Dark chocolate with GOOEY core.", "amb_chocbar", false, 35),
            new VendorItem("P's & Q's",     1,  1, "The candy that kids and stoners love.", "amb_psq", false, 45)
        };

        public const int MAX_CARRY_LIMIT = 5;

        public static bool enable;
        private static readonly uint vendorObjHash = 0x9D5BD895;
        private static readonly uint vendorObjHash2 = 0x85F2CCD3;
        private static NativeUIMenu vendorMenu;
        private static bool firstFrame = true;

        private const string PromptText = "Press ~h~~INPUT_PICKUP~ to buy a soda ~n~Press ~INPUT_VEH_HORN~ to browse the shop.";
        private static bool showedSubtitle = false;

        private static NativeCamera vendorCam;
        private static readonly HashSet<uint> vendorPedModels = new HashSet<uint> { 768442188, 420915580 };

        private static readonly string purchasingAnimGroup = "amb@kiosk";
        private static readonly string purchasingAnimName = "customer_cigs";
        private static readonly string finalPayAnimGroup = "amb@vendor";
        private static readonly string finalPayAnimName = "vendor_recieve";

        private static bool isPurchasing = false;
        private static bool hasPendingPurchase = false;
        private static float purchaseAnimTimer = 0f;
        private static int purchaseStage = 0;

        private static bool warningMessageShown = false;

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            OverhauledVendor.Section = section;
            var name = "Overhauled Vendor";
            enable = settings.GetBoolean(section, $"{name}", false);
            if (enable)
                Main.Log("script initialized...");
        }

        public static void IngameStartup()
        {
            firstFrame = true;
        }

        public static void LoadFiles()
        {
            IVCDStream.AddImage("IVSDKDotNet/scripts/LibertyTweaks/Snacks/snacks.img", 1, -1);
            IVFileLoader.LoadLevel("IVSDKDotNet/scripts/LibertyTweaks/Snacks/snacks.dat", 0);
        }

        public static void Tick()
        {
            if (!enable || Main.PlayerPed == null || Main.PlayerPed.Dead)
                return;

            if (!InteractionMenu.Enable && !warningMessageShown)
            {
                Main.TryShowMessage("~g~Liberty Tweaks~s~: You have Overhauled Vendors enabled but the Interaction Menu is disabled. ~r~You will not be able to eat snacks without the Interaction Menu.");
                warningMessageShown = true;
            }

            if (firstFrame)
            {
                SnackInventory.Load();
                firstFrame = false;
            }

            if (Main.GameSaved)
                SnackInventory.Save();

            if (isPurchasing)
            {
                ProcessPurchaseAnimation();
                return;
            }

            bool menuActive = vendorMenu != null && vendorMenu.IsActive;

            if (IVText.TheIVText != null)
            {
                IVText.TheIVText.ReplaceTextOfTextLabel("sprunk_act", string.Empty);
                IVText.TheIVText.ReplaceTextOfTextLabel("classprunk_act", string.Empty);
            }
            int vendorObj;
            bool nearVendorObj = IsPlayerNearVendorObject(2.5f, out vendorObj);
            bool nearVendorPed = IsActiveVendorPedNearby(2.5f);

            bool nearVendor = nearVendorObj && nearVendorPed;

            if (menuActive)
            {
                if (!nearVendor)
                {
                    vendorMenu.Hide();
                    return;
                }

                BLOCK_PED_WEAPON_SWITCHING(Main.PlayerHandle, true);

                MaintainMenuBrowsingAnimation();
                DrawLight();
                vendorMenu.Tick();
                return;
            }

            if (nearVendor)
            {
                if (!showedSubtitle)
                {
                    Main.TryShowMessage(PromptText);
                    showedSubtitle = true;
                }

                if (NativeControls.IsGameKeyPressed(0, GameKey.SoundHorn))
                {
                    ShowVendorMenu(vendorObj);
                    CLEAR_HELP();
                }
            }
            else
            {
                if (showedSubtitle)
                {
                    showedSubtitle = false;
                }
            }

            ManageTutorial();
        }
        private static bool IsPlayerNearVendorObject(float radius, out int handle)
        {
            if (ObjectScanner.IsPlayerNearObject(vendorObjHash, radius, out handle))
                return true;

            if (ObjectScanner.IsPlayerNearObject(vendorObjHash2, radius, out handle))
                return true;

            handle = -1;
            return false;
        }
        private static NativeBlip tutBlip;
        private static void ManageTutorial()
        {
            if (TutorialManager.IsTutorialShown("VendorTutorial"))
                return;

            if (IS_HELP_MESSAGE_BEING_DISPLAYED())
                return;

            bool nearVendorObj = IsPlayerNearVendorObject(20f, out int vendorObj);
            if (nearVendorObj)
            {
                bool tutorialShown = TutorialManager.TryShowTutorial(
                    "VendorTutorial",
                    "Press ~INPUT_VEH_HORN~ near a vendor to browse their shop. Purchased snacks can be eaten at any time via the Interaction Menu."
                );

                if (tutorialShown)
                {
                    GET_OBJECT_COORDINATES(vendorObj, out Vector3 pos);

                    if (tutBlip == null)
                    {
                        tutBlip = NativeBlip.AddBlipContact(pos);
                        tutBlip.FlashBlip = true;
                        tutBlip.Scale = 0.8f;
                        tutBlip.Color = eBlipColor.BLIP_COLOR_WHITE;
                        tutBlip.ShowOnlyWhenNear = false;
                        tutBlip.Display = eBlipDisplay.BLIP_DISPLAY_MAP_ONLY;

                        Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(10), "TutBlip", () =>
                        {
                            if (tutBlip != null)
                            {
                                tutBlip.Delete();
                                tutBlip = null;
                            }
                        });
                    }
                }
            }
        }

        private static bool IsActiveVendorPedNearby(float radius)
        {
            Vector3 playerPos = Main.PlayerPos;

            if (PedAndVehicleHelper.PedHandles != null)
            {
                foreach (var kvp in PedAndVehicleHelper.PedHandles)
                {
                    var pedHandle = kvp.Value;
                    if (DOES_CHAR_EXIST(pedHandle) && !IS_CHAR_DEAD(pedHandle))
                    {
                        GET_CHAR_MODEL(pedHandle, out uint model);
                        if (vendorPedModels.Contains(model))
                        {
                            GET_CHAR_COORDINATES(pedHandle, out Vector3 pedPos);
                            if (Vector3.Distance(playerPos, pedPos) <= radius)
                            {
                                if (IS_CHAR_DEAD(pedHandle) || IS_PED_FLEEING(pedHandle) ||
                                    IS_PED_RAGDOLL(pedHandle) || Main.PlayerPed.IsInVehicle() ||
                                    IS_CHAR_GETTING_UP(pedHandle))
                                {
                                    return false;
                                }

                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        public static void ShowVendorMenu(int vendorObjHandle)
        {
            if (NativeUIMenu.CurrentMenu != null && NativeUIMenu.CurrentMenu.IsActive)
                return;

            hasPendingPurchase = false;

            if (vendorMenu == null)
            {
                vendorMenu = new NativeUIMenu("Snack Vendor", "ITEMS")
                {
                    OnHide = () =>
                    {
                        if (hasPendingPurchase)
                        {
                            StartExitPaymentAnimation();
                        }
                        else
                        {
                            ResetCameraAndControls();
                        }
                    }
                };
            }

            vendorMenu.ClearItems();
            vendorMenu.Title = "Snack Vendor";
            vendorMenu.Subtitle = "ITEMS";

            var episode = Main.Episode;

            if (episode == (int)Episode.TLaD)
                vendorMenu.Style = NativeUIMenu.MenuStyle.TLAD;
            else if (episode == (int)Episode.TBoGT)
                vendorMenu.Style = NativeUIMenu.MenuStyle.TBOGT;
            else
                vendorMenu.Style = NativeUIMenu.MenuStyle.IV;

            ActivateShopCamera(vendorObjHandle);
            //StartMenuBrowsingAnimation();

            foreach (var item in VendorItems)
            {
                VendorItem localItem = item;
                vendorMenu.AddItem(
                    () => localItem.Name,
                    () => BuyItem(localItem),
                    () => localItem.Description,
                    null,
                    null,
                    () =>
                    {
                        int currentQty = SnackInventory.GetQuantity(localItem.Name);
                        if (currentQty >= MAX_CARRY_LIMIT)
                            return "MAX";
                        return $"${localItem.Cost}";
                    },
                    () => SnackInventory.GetQuantity(localItem.Name) >= MAX_CARRY_LIMIT 
                );
            }

            vendorMenu.AddItem(
                () => "Exit",
                () => vendorMenu.Hide()
            );

            vendorMenu.Show();
        }

        private static void ActivateShopCamera(int vendorObjHandle)
        {
            if (vendorCam == null)
            {
                vendorCam = NativeCamera.Create();
                vendorCam.Activate();

                CLEAR_CHAR_TASKS_IMMEDIATELY(Main.PlayerHandle);
                SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, (int)eWeaponType.WEAPON_UNARMED, true);
                BLOCK_PED_WEAPON_SWITCHING(Main.PlayerHandle, true);

                Vector3 vendorPos;
                Vector3 camPos;

                int vendorPed = -1;

                if (PedAndVehicleHelper.PedHandles != null)
                {
                    foreach (var kvp in PedAndVehicleHelper.PedHandles)
                    {
                        int pedHandle = kvp.Value;

                        if (DOES_CHAR_EXIST(pedHandle) && !IS_CHAR_DEAD(pedHandle))
                        {
                            GET_CHAR_MODEL(pedHandle, out uint model);

                            if (vendorPedModels.Contains(model))
                            {
                                GET_CHAR_COORDINATES(pedHandle, out Vector3 pedPos);

                                if (Vector3.Distance(Main.PlayerPos, pedPos) <= 3.5f)
                                {
                                    vendorPed = pedHandle;
                                    break;
                                }
                            }
                        }
                    }
                }

                if (vendorPed != -1)
                {
                    GET_CHAR_COORDINATES(vendorPed, out vendorPos);
                    vendorPos.Z += 0.5f;

                    GET_OFFSET_FROM_CHAR_IN_WORLD_COORDS(
                        vendorPed,
                        new Vector3(-1.5f, 3.0f, 0f),
                        out camPos);
                }
                else if (DOES_OBJECT_EXIST(vendorObjHandle))
                {
                    GET_OBJECT_COORDINATES(vendorObjHandle, out vendorPos);
                    vendorPos.Z += 0.8f;

                    GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(
                        vendorObjHandle,
                        new Vector3(1.5f, -3.0f, 0f),
                        out camPos);
                }
                else
                {
                    vendorPos = Main.PlayerPos;
                    vendorPos.Z += 1.0f;

                    GET_OFFSET_FROM_CHAR_IN_WORLD_COORDS(
                        Main.PlayerHandle,
                        new Vector3(1.5f, 3.0f, 1.2f),
                        out camPos);
                }

                vendorCam.Position = camPos;
                vendorCam.PointAtCoord(vendorPos);
                vendorCam.FOV = 40;
            }
        }

        private static void ResetCameraAndControls()
        {
            if (vendorCam != null)
            {
                vendorCam.Deactivate();
                vendorCam.Delete();
                vendorCam = null;
            }

            CLEAR_CHAR_TASKS_IMMEDIATELY(Main.PlayerHandle);
            BLOCK_PED_WEAPON_SWITCHING(Main.PlayerHandle, false);
            _TASK_STAND_STILL(Main.PlayerHandle, 200);
            CLEAR_HELP();
        }

        private static void DrawLight()
        {
            if (vendorCam != null && vendorCam.IsActive)
            {
                LightHelper.AddPointLight(vendorCam.Position, System.Drawing.Color.White, 5f, 10f, true, (UIntPtr)22332222);
            }
        }

        private static void BuyItem(VendorItem item)
        {
            if (SnackInventory.GetQuantity(item.Name) >= MAX_CARRY_LIMIT)
            {
                IVGame.ShowSubtitleMessage($"You cannot carry any more {item.Name}s (Max {MAX_CARRY_LIMIT}).");
                return;
            }

            PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_MP_READY");
            var playerMoney = Main.PlayerPed.PlayerInfo.GetMoney();

            if (playerMoney >= item.Cost)
            {
                Main.PlayerPed.PlayerInfo.RemoveMoney(item.Cost);
                var spentOnVendors = 104;
                INCREMENT_INT_STAT_NO_MESSAGE(spentOnVendors, item.Cost);
                SnackInventory.AddItem(item.Name, 1);

                IVGame.ShowSubtitleMessage($"Purchased {item.Name} for ${item.Cost}.");
                hasPendingPurchase = true;
            }
            else
            {
                IVGame.ShowSubtitleMessage("You cannot afford this item.");
            }
        }

        private static float browseDirection = 1f;

        private static void MaintainMenuBrowsingAnimation()
        {
            if (!HAVE_ANIMS_LOADED(purchasingAnimGroup))
            {
                REQUEST_ANIMS(purchasingAnimGroup);
                return;
            }

            if (!IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, purchasingAnimGroup, purchasingAnimName))
            {
                _TASK_PLAY_ANIM(Main.PlayerHandle, purchasingAnimName, purchasingAnimGroup, 8.0f, 0, 0, 0, 0, -1);
                SET_CHAR_ANIM_CURRENT_TIME(Main.PlayerHandle, purchasingAnimGroup, purchasingAnimName, 0.13f);
                browseDirection = 1f;
                SET_CHAR_ANIM_SPEED(Main.PlayerHandle, purchasingAnimGroup, purchasingAnimName, browseDirection);
                return;
            }

            GET_CHAR_ANIM_CURRENT_TIME(Main.PlayerHandle, purchasingAnimGroup, purchasingAnimName, out float currentTime);

            float newDirection = browseDirection;
            if (currentTime >= 0.25f)
                newDirection = -1f;
            else if (currentTime <= 0.13f)
                newDirection = 1f;

            if (newDirection != browseDirection)
            {
                browseDirection = newDirection;
                SET_CHAR_ANIM_SPEED(Main.PlayerHandle, purchasingAnimGroup, purchasingAnimName, browseDirection);
            }
        }

        private static void StartExitPaymentAnimation()
        {
            isPurchasing = true;
            purchaseStage = 1;
            purchaseAnimTimer = 0f;

            if (HAVE_ANIMS_LOADED(finalPayAnimGroup))
            {
                _TASK_PLAY_ANIM(Main.PlayerHandle, finalPayAnimName, finalPayAnimGroup, 8.0f, 0, 0, 0, 0, -1);
            }
        }

        private static void ProcessPurchaseAnimation()
        {
            purchaseAnimTimer += NativeGame.FrameTime;

            if (purchaseStage == 1)
            {
                if (!HAVE_ANIMS_LOADED(finalPayAnimGroup))
                {
                    REQUEST_ANIMS(finalPayAnimGroup);
                    return;
                }

                if (!IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, finalPayAnimGroup, finalPayAnimName) && purchaseAnimTimer < 0.2f)
                {
                    _TASK_PLAY_ANIM(Main.PlayerHandle, finalPayAnimName, finalPayAnimGroup, 8.0f, 0, 0, 0, 0, -1);
                    return;
                }

                GET_CHAR_ANIM_CURRENT_TIME(Main.PlayerHandle, finalPayAnimGroup, finalPayAnimName, out float currentTime);

                if (currentTime >= 0.85f || !IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, finalPayAnimGroup, finalPayAnimName))
                {
                    isPurchasing = false;
                    hasPendingPurchase = false;
                    ResetCameraAndControls();
                }
            }
        }
    }
}
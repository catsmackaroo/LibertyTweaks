using CCL.GTAIV;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Numerics;
using IVSDKDotNet.Enums;

namespace LibertyTweaks
{
    internal class ImprovedWardrobeClothesVanStore
    {
        // vanilla clothing
        //torso 0 | textures max 0-2
        //torso 1 | textures max 0-2
        //torso 2 | textures max 0-2
        //torso 3 | textures max 0-2
        //torso 4 | textures max 0-2
        //torso 5 | textures max 0-2
        //torso 6 | textures max 0
        //torso 7 | textures max 0
        //torso 8 | textures max 0
        //torso 9 | textures max 0-2
        //torso 10 | textures max 0-2
        //torso 11 | textures max 0-2
        //torso 12 | textures max 0-3
        //torso 13 | textures max 0-2
        //torso 14 | textures max 0-2
        //torso 15 | textures max 0-3
        //torso 16 | textures max 0-1

        private static readonly Dictionary<uint, uint> VanillaClothingLimitsTorsoIV = new Dictionary<uint, uint>
{
    { 0, 2 }, 
    { 1, 2 }, 
    { 2, 2 },  
    { 3, 2 },  
    { 4, 2 }, 
    { 5, 2 }, 
    { 6, 0 },  
    { 7, 0 },  
    { 8, 0 },  
    { 9, 2 },  
    { 10, 2 }, 
    { 11, 2 }, 
    { 12, 3 }, 
    { 13, 2 }, 
    { 14, 2 }, 
    { 15, 3 },
    { 16, 1 } 
};
        private static readonly Dictionary<uint, uint> VanillaClothingLimitsLegsIV = new Dictionary<uint, uint>
{
    { 0, 3 },
    { 1, 0 },  
    { 2, 4 }, 
    { 3, 0 },
    { 4, 4 }, 
    { 5, 2 },  
    { 6, 2 }, 
    { 7, 3 }
};
        private static readonly Dictionary<uint, uint> VanillaClothingLimitsFeetIV = new Dictionary<uint, uint>
{
    { 0, 1 },
    { 1, 3 },
    { 2, 2 },
    { 3, 1 },
    { 4, 2 },
    { 5, 2 },
    { 6, 2 }
};

        public static readonly Dictionary<uint, uint> VanillaClothingLimitsTorsoTBoGT = new Dictionary<uint, uint>
{
    { 0, 0 },
    { 1, 0 },
    { 2, 1 },
    { 3, 1 },
    { 4, 1 }
};
        public static readonly Dictionary<uint, uint> VanillaClothingLimitsLegsTBoGT = new Dictionary<uint, uint>
{
    { 0, 0 },
    { 1, 1 }
};
        public static readonly Dictionary<uint, uint> VanillaClothingLimitsFeetTBoGT = new Dictionary<uint, uint>
{
    { 0, 0 },
    { 1, 0 }
};

        private static readonly Dictionary<uint, uint> VanillaClothingLimitsTorsoTLAD = new Dictionary<uint, uint>
{
    { 0, 1 }
};
        private static readonly Dictionary<uint, uint> VanillaClothingLimitsLegsTLAD = new Dictionary<uint, uint>
{
    { 0, 0 }
};
        private static readonly Dictionary<uint, uint> VanillaClothingLimitsFeetTLAD = new Dictionary<uint, uint>
{
    { 0, 0 }
};

        public static bool storeActive;
        public static NativeCamera cam;
        private const int MaxHatProps = 7;      // 0-6
        private const int MaxGlassesProps = 7;  // 0-6
        private const int Hats = 100;
        private const int Glasses = 101;
        private static int currentComponentIndex = 0;
        private static readonly int[] pedComponentsOrder =
        {
           PedComponents.Torso,
           PedComponents.Legs,
           PedComponents.Feet,
           PedComponents.Misc,
           PedComponents.Masks,
           Hats,
           Glasses
        };

        private static Dictionary<int, (int Drawable, int Texture)> lastKnownOwnedClothing = new Dictionary<int, (int Drawable, int Texture)>();

        private const uint RadarOn = 1;
        private const uint RadarOff = 0;
        private static uint originalRadarMode = RadarOn;
        private static bool originalHud = true;

        private static DateTime lastToggleTime = DateTime.MinValue;
        private static readonly TimeSpan toggleDelay = TimeSpan.FromMilliseconds(250);

        public static int price = 400;

        private static Dictionary<int, (int Drawable, int Texture)> previousClothing = new Dictionary<int, (int, int)>();
        private static Dictionary<uint, (uint Drawable, uint Texture)> currentSelectedClothing = new Dictionary<uint, (uint Drawable, uint Texture)>();
        public static bool hasPurchasedClothing = false;
        public static void HandleStore()
        {
            if (NativeControls.IsGameKeyPressed(0, GameKey.Action) && storeActive && CanToggleStore())
            {
                CommonHelpers.HandleScreenFade(500, true, () =>
                {
                    if (!hasPurchasedClothing)
                    {
                        RestoreLastKnownOwnedClothing();
                    }
                    ResetStore();
                });
                
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.Action) && CanToggleStore())
            {
                CommonHelpers.HandleScreenFade(500, true, () =>
                {
                    ToggleStore();
                });
            }

            if (storeActive)
            {
                ImprovedWardrobeClothingVan.vanSpawnTime = DateTime.UtcNow;
                SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, (int)eWeaponType.WEAPON_UNARMED, true);
                HandleStoreComponent();
                HandleCameraZoom();
                //HandleCameraMovement();
                HandlePlayerRotation();
            }

            DrawLight();
        }
        private static bool CanToggleStore()
        {
            if (DateTime.UtcNow - lastToggleTime >= toggleDelay)
            {
                lastToggleTime = DateTime.UtcNow;
                return true;
            }
            return false;
        }
        public static void ToggleStore()
        {
            storeActive = !storeActive;

            if (storeActive)
            {
                SaveLastKnownOwnedClothing();

                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_ON");
                DisableHUD();
                SaveCurrentClothing();
                ActivateStore();
            }
            else
            {
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_BACK");
                RestoreHUD();
                ResetStore();
            }
        }
        public static void ForceCloseStore()
        {
            if (!storeActive)
                return;

            RestoreLastKnownOwnedClothing();
            ResetStore();
        }
        private static void SaveLastKnownOwnedClothing()
        {
            lastKnownOwnedClothing.Clear();

            foreach (var component in pedComponentsOrder)
            {
                var drawable = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, component);
                var texture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, (uint)component);

                // Only save clothes that the player owns
                if (ImprovedWardrobeClothingTracker.PlayerOwnsClothing((uint)component, (uint)drawable, (uint)texture))
                {
                    lastKnownOwnedClothing[component] = ((int)drawable, (int)texture);
                }
            }
        }
        private static void DisableHUD()
        {
            IVMenuManager.RadarMode = RadarOff;
            IVMenuManager.HudOn = false;
        }
        private static void RestoreHUD()
        {
            IVMenuManager.RadarMode = originalRadarMode;
            IVMenuManager.HudOn = originalHud;
        }
        private static void ActivateStore()
        {
            if (cam == null)
            {
                cam = NativeCamera.Create();
                cam.Activate();

                SET_CHAR_HEADING(Main.PlayerHandle, ImprovedWardrobeClothingVan.selectedVanLocation.Heading - 180);
                if (ImprovedWardrobeClothingVan.purchaseLocation != Vector3.Zero)
                    Main.PlayerPed.Teleport(ImprovedWardrobeClothingVan.purchaseLocation, false, true);

                GET_OFFSET_FROM_CHAR_IN_WORLD_COORDS(Main.PlayerHandle, new Vector3(0f, 5f, 0.0f), out Vector3 offset);
                cam.Position = offset;
                cam.SetTargetPed(Main.PlayerHandle);
                cam.PointAtPed(Main.PlayerHandle);
                cam.FOV *= 0.4f;

                Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(0.5), "Main", () =>
                {
                    cam.Unpoint();
                });
            }
        }
        private static float _desiredHeading;
        private static float _rotationVelocity;
        private static float _smoothedMouseX;

        private const float RotationAcceleration = 0.75f;
        private const float MaxRotationSpeed = 120.0f;
        private const float Damping = 0.90f;
        private const float MouseSmoothing = 0.15f;
        private const float Deadzone = 1.5f;

        private static void HandlePlayerRotation()
        {
            if (!storeActive)
                return;

            _TASK_STAND_STILL(Main.PlayerHandle, 2000);

            if (NativeControls.IsGameKeyPressed(0, GameKey.Attack))
            {
                SET_GAME_CAMERA_CONTROLS_ACTIVE(false);

                float input;

                if (IS_USING_CONTROLLER())
                {
                    NativeControls.GetAnalogueStickPositions(
                        0,
                        out Vector2 controllerLeft,
                        out Vector2 controllerRight);

                    input = controllerRight.X * 15.0f;
                }
                else
                {
                    GET_MOUSE_INPUT(out int mouseX, out int mouseY);

                    input = mouseX;
                }


                float deltaTime = NativeGame.FrameTime;

                _smoothedMouseX = (_smoothedMouseX * (1.0f - MouseSmoothing))
                                + (input * MouseSmoothing);

                if (Math.Abs(_smoothedMouseX) > Deadzone)
                {
                    _rotationVelocity += _smoothedMouseX * RotationAcceleration;
                }

                _rotationVelocity = CommonHelpers.Clamp(
                    _rotationVelocity,
                    -MaxRotationSpeed,
                    MaxRotationSpeed);

                _desiredHeading += _rotationVelocity * deltaTime;

                _rotationVelocity *= Damping;

                while (_desiredHeading < 0.0f)
                    _desiredHeading += 360.0f;

                while (_desiredHeading >= 360.0f)
                    _desiredHeading -= 360.0f;

                _TASK_ACHIEVE_HEADING(Main.PlayerHandle, _desiredHeading);
            }
            else
            {
                SET_GAME_CAMERA_CONTROLS_ACTIVE(true);

                _rotationVelocity = 0.0f;
                _smoothedMouseX = 0.0f;
            }
        }
        private static void HandleCameraMovement()
        {
            if (cam != null)
            {
                var gameCam = NativeCamera.GetGameCam();
                Vector3 gameCamPos = gameCam.Position;
                Vector3 gameCamRot = gameCam.Rotation;

                const float followStrength = 1f;
                GET_OFFSET_FROM_CHAR_IN_WORLD_COORDS(Main.PlayerHandle, new Vector3(0f, 4f, 0f), out Vector3 offset);
                cam.Position = Vector3.Lerp(
                    offset,
                    gameCamPos,
                    followStrength);
                cam.Rotation = gameCamRot;
                cam.FOV = 40;
            }
        }
        private static float? originalFOV = null;
        private static DateTime zoomStartTime;
        private static bool isZoomingIn = false;
        private static readonly TimeSpan zoomDuration = TimeSpan.FromMilliseconds(300);
        private static void HandleCameraZoom()
        {
            if (cam == null || !storeActive) return;

            bool isAttackKeyPressed = NativeControls.IsGameKeyPressed(0, GameKey.Aim);

            if (isAttackKeyPressed)
            {
                if (originalFOV == null || !isZoomingIn)
                {
                    originalFOV = cam.FOV;
                    zoomStartTime = DateTime.UtcNow;
                    isZoomingIn = true;
                }

                float t = (float)(DateTime.UtcNow - zoomStartTime).TotalMilliseconds / (float)zoomDuration.TotalMilliseconds;
                t = CommonHelpers.Clamp(t, 0f, 1f);

                float targetFOV = originalFOV.Value / 1.5f;
                cam.FOV = CommonHelpers.SmoothStep(originalFOV.Value, targetFOV, t);
            }
            else
            {
                if (originalFOV != null && isZoomingIn)
                {
                    zoomStartTime = DateTime.UtcNow;
                    isZoomingIn = false;
                }

                if (originalFOV != null)
                {
                    float t = (float)(DateTime.UtcNow - zoomStartTime).TotalMilliseconds / (float)zoomDuration.TotalMilliseconds;
                    t = CommonHelpers.Clamp(t, 0f, 1f);

                    float targetFOV = originalFOV.Value;
                    cam.FOV = CommonHelpers.SmoothStep(originalFOV.Value / 1.5f, targetFOV, t);

                    if (t >= 1f)
                    {
                        originalFOV = null;
                    }
                }
            }
        }
        private static void ResetStore()
        {
            storeActive = false;

            if (cam != null)
            {
                cam.Deactivate();
                cam.Delete();
                cam = null;
            }

            if (hasPurchasedClothing)
            {
                ApplyAllPurchasedClothing();
            }
            else
            {
                ApplyCurrentSelectedClothing();
            }

            hasPurchasedClothing = false;

            CLEAR_CHAR_TASKS_IMMEDIATELY(Main.PlayerHandle);
            CLEAR_HELP();
            IVMenuManager.RadarMode = originalRadarMode;
            IVMenuManager.HudOn = originalHud;
            SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, (int)eWeaponType.WEAPON_UNARMED, true);
        }
        private static void HandleStoreComponent()
        {
            HandleComponentNavigation();

            switch (pedComponentsOrder[currentComponentIndex])
            {
                case Hats:
                    HandleHatsPurchase();
                    break;
                case Glasses:
                    HandleGlassesPurchase();
                    break;
                case PedComponents.Torso:
                    HandleTorsoPurchase();
                    break;
                case PedComponents.Legs:
                    HandleLegsPurchase();
                    break;
                case PedComponents.Feet:
                    HandleFeetPurchase();
                    break;
                case PedComponents.Misc:
                    HandleMiscPurchase();
                    break;
                case PedComponents.Masks:
                    HandleMasksPurchase();
                    break;
            }
        }
        private static void DrawLight()
        {
            if (storeActive && cam != null && cam.IsActive)
            {
                LightHelper.AddPointLight(cam.Position, System.Drawing.Color.White, 5f, 10f, true, (UIntPtr)22332222);
            }
        }
        private static void HandleComponentNavigation()
        {
            if (DateTime.UtcNow - lastNavTime < navDelay)
                return;

            if (NativeControls.IsGameKeyPressed(0, GameKey.NavUp))
            {
                lastNavTime = DateTime.UtcNow;
                currentComponentIndex = (currentComponentIndex - 1 + pedComponentsOrder.Length) % pedComponentsOrder.Length;
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_MT");
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavDown))
            {
                lastNavTime = DateTime.UtcNow;
                currentComponentIndex = (currentComponentIndex + 1) % pedComponentsOrder.Length;
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_MT");
            }
        }
        private static DateTime lastNavTime = DateTime.MinValue;
        private static readonly TimeSpan navDelay = TimeSpan.FromMilliseconds(200);
        private static void SaveCurrentClothing()
        {
            previousClothing.Clear();
            foreach (var component in pedComponentsOrder)
            {
                var drawable = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, component);
                var texture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, (uint)component);
                previousClothing[component] = ((int)drawable, (int)texture);
            }
        }
        private static void RestoreLastKnownOwnedClothing()
        {
            foreach (var component in pedComponentsOrder)
            {
                if (lastKnownOwnedClothing.TryGetValue(component, out var clothing))
                {
                    SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, (uint)component, (uint)clothing.Drawable, (uint)clothing.Texture);
                }
            }

            Main.Log("Restored last known owned clothing.");
        }
        private static bool IsVanillaClothing(int component, uint drawable, uint texture)
        {
            Dictionary<uint, uint> vanillaLimits;

            if (component == PedComponents.Torso)
            {
                if (Main.Episode == (uint)Episode.IV)
                    vanillaLimits = VanillaClothingLimitsTorsoIV;
                else if (Main.Episode == (uint)Episode.TBoGT)
                    vanillaLimits = VanillaClothingLimitsTorsoTBoGT;
                else 
                    vanillaLimits = VanillaClothingLimitsTorsoTLAD;
            }
            else if (component == PedComponents.Legs)
            {
                if (Main.Episode == (uint)Episode.IV)
                    vanillaLimits = VanillaClothingLimitsLegsIV;
                else if (Main.Episode == (uint)Episode.TBoGT)
                    vanillaLimits = VanillaClothingLimitsLegsTBoGT;
                else 
                    vanillaLimits = VanillaClothingLimitsLegsTLAD;
            }
            else if (component == PedComponents.Feet)
            {
                if (Main.Episode == (uint)Episode.IV)
                    vanillaLimits = VanillaClothingLimitsFeetIV;
                else if (Main.Episode == (uint)Episode.TBoGT)
                    vanillaLimits = VanillaClothingLimitsFeetTBoGT;
                else 
                    vanillaLimits = VanillaClothingLimitsFeetTLAD;
            }
            else
            {
                return false;
            }

            return vanillaLimits.TryGetValue(drawable, out uint maxTexture) && texture <= maxTexture;
        }
        private static void HandleTorsoPurchase()
        {
            var currentTorso = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Torso);
            var maxTorso = GET_NUMBER_OF_CHAR_DRAWABLE_VARIATIONS(Main.PlayerHandle, PedComponents.Torso);
            var currentTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Torso);
            var maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Torso, currentTorso) - 1;

            var ownedMessage = "";
            var purchaseOrWear = "~n~Press ~INPUT_SPRINT~ to purchase.";
            var isOwned = false;

            bool isVanilla;
            if (Main.Episode == (uint)Episode.IV)
            {
                isVanilla = VanillaClothingLimitsTorsoIV.TryGetValue((uint)currentTorso, out uint vanillaMaxTexture) && currentTexture <= vanillaMaxTexture;
            }
            else if (Main.Episode == (uint)Episode.TBoGT)
            {
                isVanilla = VanillaClothingLimitsTorsoTBoGT.TryGetValue((uint)currentTorso, out uint vanillaMaxTexture) && currentTexture <= vanillaMaxTexture;
            }
            else // Assume TLAD
            {
                isVanilla = VanillaClothingLimitsTorsoTLAD.TryGetValue((uint)currentTorso, out uint vanillaMaxTexture) && currentTexture <= vanillaMaxTexture;
            }

            if (ImprovedWardrobeClothingTracker.PlayerOwnsClothing(PedComponents.Torso, (uint)currentTorso, (uint)currentTexture))
            {
                isOwned = true;
                ownedMessage = "~W~ - ~g~Owned~s~";
                purchaseOrWear = "";
            }

            var message = $"Upper Body {ownedMessage}~n~Type: {currentTorso + 1}/{maxTorso}, Style: {currentTexture + 1}/{maxTexture + 1}~n~Press ~PAD_DPAD_LEFT~ or ~PAD_DPAD_RIGHT~ to browse clothing.~n~Press ~INPUT_PICKUP~ to exit.{purchaseOrWear}";
            IVText.TheIVText.ReplaceTextOfTextLabel("PLACEHOLDER_1", message);
            PRINT_HELP_FOREVER_WITH_STRING_NO_SOUND("PLACEHOLDER_1", "PLACEHOLDER_1");

            if (DateTime.UtcNow - lastNavTime < navDelay)
                return;

            if (NativeControls.IsGameKeyPressed(0, GameKey.NavRight))
            {
                lastNavTime = DateTime.UtcNow;

                do
                {
                    currentTexture++;
                    if (currentTexture > maxTexture)
                    {
                        currentTorso = (currentTorso + 1) % maxTorso;
                        maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Torso, currentTorso) - 1;
                        currentTexture = 0;
                    }
                }
                while (IsVanillaClothing(PedComponents.Torso ,currentTorso, currentTexture)); // Skip vanilla clothing

                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_RIGHT");
                SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Torso, currentTorso, currentTexture);
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavLeft))
            {
                lastNavTime = DateTime.UtcNow;

                do
                {
                    if (currentTexture == 0)
                    {
                        currentTorso = (currentTorso - 1 + maxTorso) % maxTorso;
                        maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Torso, currentTorso) - 1;
                        currentTexture = maxTexture;
                    }
                    else
                    {
                        currentTexture--;
                    }
                }
                while (IsVanillaClothing(PedComponents.Torso, currentTorso, currentTexture)); // Skip vanilla clothing

                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_LEFT");
                SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Torso, currentTorso, currentTexture);
            }

            if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint))
            {
                if (!isOwned)
                {
                    lastNavTime = DateTime.UtcNow;
                    PurchaseClothing();
                }
            }

            //HandleTorsoAnims();
        }
        private static void HandleTorsoAnims()
        {
            var isAnimPlaying = IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "clothing", "examine shirt");
            REQUEST_ANIMS("clothing");
            if (!isAnimPlaying) 
                _TASK_PLAY_ANIM_NON_INTERRUPTABLE(Main.PlayerHandle,"examine shirt", "clothing", 8, 0, 0, 0, 0, -1);
        }
        private static void HandleLegsPurchase()
        {
            var currentLegs = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Legs);
            var maxLegs = GET_NUMBER_OF_CHAR_DRAWABLE_VARIATIONS(Main.PlayerHandle, PedComponents.Legs);
            var currentTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Legs);
            var maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Legs, currentLegs) - 1;

            var ownedMessage = "";
            var purchaseOrWear = "~n~Press ~INPUT_SPRINT~ to purchase.";
            var isOwned = false;

            // Determine if the current clothing is vanilla or addon based on the episode
            bool isVanilla = IsVanillaClothing(PedComponents.Legs, (uint)currentLegs, (uint)currentTexture);

            if (ImprovedWardrobeClothingTracker.PlayerOwnsClothing(PedComponents.Legs, (uint)currentLegs, (uint)currentTexture))
            {
                isOwned = true;
                ownedMessage = "~W~ - ~g~Owned~s~";
                purchaseOrWear = ""; 
            }

            var message = $"Lower Body {ownedMessage}~n~Type: {currentLegs + 1}/{maxLegs}, Style: {currentTexture + 1}/{maxTexture + 1}~n~Press ~PAD_DPAD_LEFT~ or ~PAD_DPAD_RIGHT~ to browse clothing.~n~Press ~INPUT_PICKUP~ to exit.{purchaseOrWear}";
            IVText.TheIVText.ReplaceTextOfTextLabel("PLACEHOLDER_1", message);
            PRINT_HELP_FOREVER_WITH_STRING_NO_SOUND("PLACEHOLDER_1", "PLACEHOLDER_1");

            if (DateTime.UtcNow - lastNavTime < navDelay)
                return;

            if (NativeControls.IsGameKeyPressed(0, GameKey.NavRight))
            {
                lastNavTime = DateTime.UtcNow;

                do
                {
                    currentTexture++;
                    if (currentTexture > maxTexture)
                    {
                        currentLegs = (currentLegs + 1) % maxLegs;
                        maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Legs, currentLegs) - 1;
                        currentTexture = 0;
                    }
                }
                while (IsVanillaClothing(PedComponents.Legs, (uint)currentLegs, (uint)currentTexture)); // Skip vanilla clothing

                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_RIGHT");
                SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Legs, currentLegs, currentTexture);
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavLeft))
            {
                lastNavTime = DateTime.UtcNow;

                do
                {
                    if (currentTexture == 0)
                    {
                        currentLegs = (currentLegs - 1 + maxLegs) % maxLegs;
                        maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Legs, currentLegs) - 1;
                        currentTexture = maxTexture;
                    }
                    else
                    {
                        currentTexture--;
                    }
                }
                while (IsVanillaClothing(PedComponents.Legs, (uint)currentLegs, (uint)currentTexture)); // Skip vanilla clothing

                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_LEFT");
                SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Legs, currentLegs, currentTexture);
            }

            if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint))
            {
                if (!isOwned)
                {
                    lastNavTime = DateTime.UtcNow;
                    PurchaseClothing();
                }
            }

            //HandleLegsAnims();
        }
        private static void HandleLegsAnims()
        {
            var isAnimPlaying = IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "clothing", "examine legs");
            REQUEST_ANIMS("clothing");
            if (!isAnimPlaying)
                _TASK_PLAY_ANIM_NON_INTERRUPTABLE(Main.PlayerHandle, "examine legs", "clothing", 8, 0, 0, 0, 0, -1);
        }
        private static void HandleFeetPurchase()
        {
            var currentFeet = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Feet);
            var maxFeet = GET_NUMBER_OF_CHAR_DRAWABLE_VARIATIONS(Main.PlayerHandle, PedComponents.Feet);
            var currentTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Feet);
            var maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Feet, currentFeet) - 1;

            var ownedMessage = "";
            var purchaseOrWear = "~n~Press ~INPUT_SPRINT~ to purchase.";
            var isOwned = false;

            // Determine if the current clothing is vanilla or addon based on the episode
            bool isVanilla = IsVanillaClothing(PedComponents.Feet, (uint)currentFeet, (uint)currentTexture);

            if (ImprovedWardrobeClothingTracker.PlayerOwnsClothing(PedComponents.Feet, (uint)currentFeet, (uint)currentTexture))
            {
                isOwned = true;
                ownedMessage = "~W~ - ~g~Owned~s~";
                purchaseOrWear = ""; 
            }

            var message = $"Footwear {ownedMessage}~n~Type: {currentFeet + 1}/{maxFeet}, Style: {currentTexture + 1}/{maxTexture + 1}~n~Press ~PAD_DPAD_LEFT~ or ~PAD_DPAD_RIGHT~ to browse clothing.~n~Press ~INPUT_PICKUP~ to exit.{purchaseOrWear}";
            IVText.TheIVText.ReplaceTextOfTextLabel("PLACEHOLDER_1", message);
            PRINT_HELP_FOREVER_WITH_STRING_NO_SOUND("PLACEHOLDER_1", "PLACEHOLDER_1");

            if (DateTime.UtcNow - lastNavTime < navDelay)
                return;

            if (NativeControls.IsGameKeyPressed(0, GameKey.NavRight))
            {
                lastNavTime = DateTime.UtcNow;

                do
                {
                    currentTexture++;
                    if (currentTexture > maxTexture)
                    {
                        currentFeet = (currentFeet + 1) % maxFeet;
                        maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Feet, currentFeet) - 1;
                        currentTexture = 0;
                    }
                }
                while (IsVanillaClothing(PedComponents.Feet, (uint)currentFeet, (uint)currentTexture)); // Skip vanilla clothing

                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_RIGHT");
                SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Feet, currentFeet, currentTexture);
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavLeft))
            {
                lastNavTime = DateTime.UtcNow;

                do
                {
                    if (currentTexture == 0)
                    {
                        currentFeet = (currentFeet - 1 + maxFeet) % maxFeet;
                        maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Feet, currentFeet) - 1;
                        currentTexture = maxTexture;
                    }
                    else
                    {
                        currentTexture--;
                    }
                }
                while (IsVanillaClothing(PedComponents.Feet, (uint)currentFeet, (uint)currentTexture)); // Skip vanilla clothing

                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_LEFT");
                SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Feet, currentFeet, currentTexture);
            }

            if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint))
            {
                if (!isOwned)
                {
                    lastNavTime = DateTime.UtcNow;
                    PurchaseClothing();
                }
            }

            //HandleFeetAnims();
        }
        private static void HandleFeetAnims()
        {
            var isAnimPlaying = IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "clothing", "examine shoes");
            REQUEST_ANIMS("clothing");
            if (!isAnimPlaying)
                _TASK_PLAY_ANIM_NON_INTERRUPTABLE(Main.PlayerHandle, "examine shoes", "clothing", 8, 0, 0, 0, 0, -1);
        }
        private static void HandleMiscPurchase()
        {
            _TASK_STAND_STILL(Main.PlayerHandle, 1000);
            var currentMisc = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Misc);
            var maxMisc = GET_NUMBER_OF_CHAR_DRAWABLE_VARIATIONS(Main.PlayerHandle, PedComponents.Misc);
            var currentTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Misc);
            var maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Misc, currentMisc) - 1;

            var ownedMessage = "";
            var purchaseOrWear = "~n~Press ~INPUT_SPRINT~ to purchase.";
            var isOwned = false;

            if (ImprovedWardrobeClothingTracker.PlayerOwnsClothing(PedComponents.Misc, (uint)currentMisc, (uint)currentTexture))
            {
                isOwned = true;
                ownedMessage = "~W~ - ~g~Owned~s~";
                purchaseOrWear = "";
            }

            var message = $"Misc {ownedMessage}~n~Type: {currentMisc + 1}/{maxMisc}, Style: {currentTexture + 1}/{maxTexture + 1}~n~Press ~PAD_DPAD_LEFT~ or ~PAD_DPAD_RIGHT~ to browse clothing.~n~Press ~INPUT_PICKUP~ to exit.{purchaseOrWear}";
            IVText.TheIVText.ReplaceTextOfTextLabel("PLACEHOLDER_1", message);
            PRINT_HELP_FOREVER_WITH_STRING_NO_SOUND("PLACEHOLDER_1", "PLACEHOLDER_1");

            if (DateTime.UtcNow - lastNavTime < navDelay)
                return;

            if (NativeControls.IsGameKeyPressed(0, GameKey.NavRight))
            {
                lastNavTime = DateTime.UtcNow;
                currentTexture++;
                if (currentTexture > maxTexture)
                {
                    currentMisc = (currentMisc + 1) % maxMisc;
                    maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Misc, currentMisc) - 1;
                    currentTexture = 0;
                }
                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_RIGHT");
                SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Misc, currentMisc, currentTexture);
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavLeft))
            {
                lastNavTime = DateTime.UtcNow;
                if (currentTexture == 0)
                {
                    currentMisc = (currentMisc - 1 + maxMisc) % maxMisc;
                    maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Misc, currentMisc) - 1;
                    currentTexture = maxTexture;
                }
                else
                {
                    currentTexture--;
                }
                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_LEFT");
                SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Misc, currentMisc, currentTexture);
            }

            if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint))
            {
                if (!isOwned)
                {
                    lastNavTime = DateTime.UtcNow;
                    PurchaseClothing();
                }
            }
        }
        private static void HandleMasksPurchase()
        {
            _TASK_STAND_STILL(Main.PlayerHandle, 1000);
            var currentMasks = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Masks);
            var maxMasks = GET_NUMBER_OF_CHAR_DRAWABLE_VARIATIONS(Main.PlayerHandle, PedComponents.Masks);
            var currentTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Masks);
            var maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Masks, currentMasks) - 1;

            var ownedMessage = "";
            var purchaseOrWear = "~n~Press ~INPUT_SPRINT~ to purchase.";
            var isOwned = false;

            if (ImprovedWardrobeClothingTracker.PlayerOwnsClothing(PedComponents.Masks, (uint)currentMasks, (uint)currentTexture))
            {
                isOwned = true;
                ownedMessage = "~W~ - ~g~Owned~s~";
                purchaseOrWear = "";
            }

            var message = $"Masks {ownedMessage}~n~Type: {currentMasks + 1}/{maxMasks}, Style: {currentTexture + 1}/{maxTexture + 1}~n~Press ~PAD_DPAD_LEFT~ or ~PAD_DPAD_RIGHT~ to browse clothing.~n~Press ~INPUT_PICKUP~ to exit.{purchaseOrWear}";
            IVText.TheIVText.ReplaceTextOfTextLabel("PLACEHOLDER_1", message);
            PRINT_HELP_FOREVER_WITH_STRING_NO_SOUND("PLACEHOLDER_1", "PLACEHOLDER_1");

            if (DateTime.UtcNow - lastNavTime < navDelay)
                return;

            if (NativeControls.IsGameKeyPressed(0, GameKey.NavRight))
            {
                lastNavTime = DateTime.UtcNow;
                currentTexture++;
                if (currentTexture > maxTexture)
                {
                    currentMasks = (currentMasks + 1) % maxMasks;
                    maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Masks, currentMasks) - 1;
                    currentTexture = 0;
                }
                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_RIGHT");
                SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Masks, currentMasks, currentTexture);
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavLeft))
            {
                lastNavTime = DateTime.UtcNow;
                if (currentTexture == 0)
                {
                    currentMasks = (currentMasks - 1 + maxMasks) % maxMasks;
                    maxTexture = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, PedComponents.Masks, currentMasks) - 1;
                    currentTexture = maxTexture;
                }
                else
                {
                    currentTexture--;
                }
                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_LEFT");
                SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Masks, currentMasks, currentTexture);
            }

            if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint))
            {
                if (!isOwned)
                {
                    lastNavTime = DateTime.UtcNow;
                    PurchaseClothing();
                }
            }
        }
        private static void HandleHatsPurchase()
        {
            _TASK_STAND_STILL(Main.PlayerHandle, 1000);
            var displayHats = new List<int> { -1 };
            for (int i = 0; i < MaxHatProps; i++)
                displayHats.Add(i);

            GET_CHAR_PROP_INDEX(Main.PlayerHandle, 0, out int currentHat);
            int currentIndex = displayHats.IndexOf(currentHat);
            if (currentIndex == -1)
                currentIndex = 0;

            bool isOwned = (currentHat == -1) || ImprovedWardrobeClothingTracker.PlayerOwnsHat((uint)currentHat);
            var ownedMessage = isOwned ? "~W~ - ~g~Owned~s~" : "";
            var purchaseOrWear = isOwned ? "" : "~n~Press ~INPUT_SPRINT~ to purchase.";

            var message = $"Hats {ownedMessage}~n~{currentIndex + 1}/{displayHats.Count}~n~Press ~PAD_DPAD_LEFT~ or ~PAD_DPAD_RIGHT~ to browse hats.~n~Press ~INPUT_PICKUP~ to exit.{purchaseOrWear}";
            IVText.TheIVText.ReplaceTextOfTextLabel("PLACEHOLDER_1", message);
            PRINT_HELP_FOREVER_WITH_STRING_NO_SOUND("PLACEHOLDER_1", "PLACEHOLDER_1");

            if (DateTime.UtcNow - lastNavTime < navDelay)
                return;

            if (NativeControls.IsGameKeyPressed(0, GameKey.NavRight))
            {
                lastNavTime = DateTime.UtcNow;
                currentIndex = (currentIndex + 1) % displayHats.Count;
                int hat = displayHats[currentIndex];
                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_RIGHT");
                if (hat == -1)
                    CLEAR_CHAR_PROP(Main.PlayerHandle, 0);
                else
                    SET_CHAR_PROP_INDEX(Main.PlayerHandle, 0, (uint)hat);
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavLeft))
            {
                lastNavTime = DateTime.UtcNow;
                currentIndex = (currentIndex - 1 + displayHats.Count) % displayHats.Count;
                int hat = displayHats[currentIndex];
                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_LEFT");
                if (hat == -1)
                    CLEAR_CHAR_PROP(Main.PlayerHandle, 0);
                else
                    SET_CHAR_PROP_INDEX(Main.PlayerHandle, 0, (uint)hat);
            }

            if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint) && !isOwned)
            {
                lastNavTime = DateTime.UtcNow;
                PurchaseHat(currentHat);
            }
        }
        private static void HandleGlassesPurchase()
        {
            _TASK_STAND_STILL(Main.PlayerHandle, 1000);
            var displayGlasses = new List<int> { -1 };
            for (int i = 0; i < MaxGlassesProps; i++)
                displayGlasses.Add(i);

            GET_CHAR_PROP_INDEX(Main.PlayerHandle, 1, out int currentGlasses);
            int currentIndex = displayGlasses.IndexOf(currentGlasses);
            if (currentIndex == -1)
                currentIndex = 0;

            bool isOwned = (currentGlasses == -1) || ImprovedWardrobeClothingTracker.PlayerOwnsGlasses((uint)currentGlasses);
            var ownedMessage = isOwned ? "~W~ - ~g~Owned~s~" : "";
            var purchaseOrWear = isOwned ? "" : "~n~Press ~INPUT_SPRINT~ to purchase.";

            var message = $"Glasses {ownedMessage}~n~{currentIndex + 1}/{displayGlasses.Count}~n~Press ~PAD_DPAD_LEFT~ or ~PAD_DPAD_RIGHT~ to browse glasses.~n~Press ~INPUT_PICKUP~ to exit.{purchaseOrWear}";
            IVText.TheIVText.ReplaceTextOfTextLabel("PLACEHOLDER_1", message);
            PRINT_HELP_FOREVER_WITH_STRING_NO_SOUND("PLACEHOLDER_1", "PLACEHOLDER_1");

            if (DateTime.UtcNow - lastNavTime < navDelay)
                return;

            if (NativeControls.IsGameKeyPressed(0, GameKey.NavRight))
            {
                lastNavTime = DateTime.UtcNow;
                currentIndex = (currentIndex + 1) % displayGlasses.Count;
                int glasses = displayGlasses[currentIndex];
                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_RIGHT");
                if (glasses == -1)
                    CLEAR_CHAR_PROP(Main.PlayerHandle, 1);
                else
                    SET_CHAR_PROP_INDEX(Main.PlayerHandle, 1, (uint)glasses);
            }
            else if (NativeControls.IsGameKeyPressed(0, GameKey.NavLeft))
            {
                lastNavTime = DateTime.UtcNow;
                currentIndex = (currentIndex - 1 + displayGlasses.Count) % displayGlasses.Count;
                int glasses = displayGlasses[currentIndex];
                PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_LEFT");
                if (glasses == -1)
                    CLEAR_CHAR_PROP(Main.PlayerHandle, 1);
                else
                    SET_CHAR_PROP_INDEX(Main.PlayerHandle, 1, (uint)glasses);
            }

            if (NativeControls.IsGameKeyPressed(0, GameKey.Sprint) && !isOwned)
            {
                lastNavTime = DateTime.UtcNow;
                PurchaseGlasses(currentGlasses);
            }
        }
        private static void PurchaseHat(int hatIndex)
        {
            if (hatIndex < 0) return; 
            if (ImprovedWardrobeClothingTracker.PlayerOwnsHat((uint)hatIndex))
            {
                IVGame.ShowSubtitleMessage("You already own this hat.");
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_ERROR");
                return;
            }
            if (Main.PlayerPed.PlayerInfo.GetMoney() < price)
            {
                IVGame.ShowSubtitleMessage("You don't have enough money to purchase this hat.");
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_ERROR");
                return;
            }
            Main.PlayerPed.PlayerInfo.RemoveMoney(price);
            ImprovedWardrobeClothingTracker.AddOwnedHat((uint)hatIndex);
            PLAY_SOUND_FRONTEND(-1, "WARDROBE_BUY");
            IVGame.ShowSubtitleMessage($"Purchased hat for $~g~{price}~s~");
            hasPurchasedClothing = true;
        }
        private static void PurchaseGlasses(int glassesIndex)
        {
            if (glassesIndex < 0) return;
            if (ImprovedWardrobeClothingTracker.PlayerOwnsGlasses((uint)glassesIndex))
            {
                IVGame.ShowSubtitleMessage("You already own these glasses.");
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_ERROR");
                return;
            }
            if (Main.PlayerPed.PlayerInfo.GetMoney() < price)
            {
                IVGame.ShowSubtitleMessage("You don't have enough money to purchase these glasses.");
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_ERROR");
                return;
            }
            Main.PlayerPed.PlayerInfo.RemoveMoney(price);
            ImprovedWardrobeClothingTracker.AddOwnedGlasses((uint)glassesIndex);
            PLAY_SOUND_FRONTEND(-1, "WARDROBE_BUY");
            IVGame.ShowSubtitleMessage($"Purchased glasses for $~g~{price}~s~");
            hasPurchasedClothing = true;
        }
        private static void PurchaseClothing()
        {
            int totalCost = 0;
            int newComponentCount = 0;

            var itemsToPurchase = new List<(uint Component, uint Drawable, uint Texture)>();

            foreach (var component in pedComponentsOrder)
            {
                var currentDrawable = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, component);
                var currentTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, (uint)component);

                if (ImprovedWardrobeClothingTracker.PlayerOwnsClothing(
                        (uint)component,
                        (uint)currentDrawable,
                        (uint)currentTexture))
                {
                    continue;
                }

                totalCost += price;
                newComponentCount++;

                itemsToPurchase.Add(
                (
                    (uint)component,
                    (uint)currentDrawable,
                    (uint)currentTexture
                ));

                currentSelectedClothing[(uint)component] =
                (
                    (uint)currentDrawable,
                    (uint)currentTexture
                );
            }

            if (newComponentCount == 0)
            {
                IVGame.ShowSubtitleMessage("You already own all the clothing items.");
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_ERROR");
                return;
            }

            if (Main.PlayerPed.PlayerInfo.GetMoney() < totalCost)
            {
                IVGame.ShowSubtitleMessage("You don't have enough money to purchase all items.");
                PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_ERROR");
                return;
            }

            Main.PlayerPed.PlayerInfo.RemoveMoney(totalCost);

            foreach (var item in itemsToPurchase)
            {
                ImprovedWardrobeClothingTracker.AddClothingWithTexture(
                    item.Component,
                    item.Drawable,
                    item.Texture);
            }

            PLAY_SOUND_FRONTEND(-1, "WARDROBE_BUY");
            IVGame.ShowSubtitleMessage($"Purchased all new clothing for $~g~{totalCost}~s~");

            hasPurchasedClothing = true;
        }
        private static void ApplyAllPurchasedClothing()
        {
            foreach (var component in pedComponentsOrder)
            {
                var currentDrawable = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, component);
                var currentTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, (uint)component);

                if (ImprovedWardrobeClothingTracker.PlayerOwnsClothing((uint)component, (uint)currentDrawable, (uint)currentTexture))
                {
                    SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, (uint)component, (uint)currentDrawable, (uint)currentTexture);
                }
                else if (lastKnownOwnedClothing.TryGetValue(component, out var ownedClothing))
                {
                    SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, (uint)component, (uint)ownedClothing.Drawable, (uint)ownedClothing.Texture);
                }
            }

            Main.Log("Applied all purchased clothing.");
        }
        private static void ApplyCurrentSelectedClothing()
        {
            foreach (var component in pedComponentsOrder)
            {
                if (currentSelectedClothing.TryGetValue((uint)component, out var clothing))
                {
                    SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, (uint)component, (uint)clothing.Drawable, (uint)clothing.Texture);
                }
            }

            Main.Log("Applied currently selected clothing.");
        }
    }
}

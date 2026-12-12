using CCL.GTAIV;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Vml;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    public class PedComponents
    {
        public const int Torso = 1;
        public const int Legs = 2;
        public const int Feet = 5;
        public const int Head = 0;
        public const int Hair = 7;
        public const int Hands = 4;
        public const int Face = 10;
        public const int Misc = 3;
        public const int Masks = 8;
    }

    internal class ImprovedWardrobe
    {
        private static bool enable;
        public static bool disableVanillaScript;
        private static bool firstFrame = true;
        private static readonly List<(Vector3 Position, float Heading)> wardrobeLocations = new List<(Vector3, float)>();
        public static string Section { get; private set; }

        public static bool wardrobeActive;
        private static NativeCamera cam;
        private const int Hats = 100;
        private const int Glasses = 101;

        private static readonly int[] pedComponentsOrder =
        {
            PedComponents.Hair,
            PedComponents.Head,
            PedComponents.Torso,
            PedComponents.Hands,
            PedComponents.Legs,
            PedComponents.Feet,
            PedComponents.Misc,
            PedComponents.Masks,
            Hats,
            Glasses
        };

        private static NativeUIMenu wardrobeMenu;

        private const string navRightTexture = "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_RIGHT";
        private const string navLeftTexture = "GENERAL_FRONTEND_MENU_SCROLL_ALT_1_LEFT";

        private static DateTime lastToggleTime = DateTime.MinValue;
        private static readonly TimeSpan toggleDelay = TimeSpan.FromMilliseconds(250);

        private static bool messageShown = false;
        public  static bool unlockAllClothing = false;
        private static bool unlockAllAddonClothing = false;
        public static bool enableClothingVans = false;
        public static bool enableClothingVansAlwaysBlips = false;

        private struct SavedClothing
        {
            public int Hair;
            public int HairTexture;

            public int Head;
            public int HeadTexture;

            public int Torso;
            public int TorsoTexture;

            public int Hands;
            public int HandsTexture;

            public int Legs;
            public int LegsTexture;

            public int Feet;
            public int FeetTexture;

            public int Misc;
            public int MiscTexture;

            public int Masks;
            public int MasksTexture;

            public int Hat;
            public int Glasses;
        }

        private static SavedClothing savedClothing;
        private static bool hasSavedClothing = false;

        private static bool BypassOwnership(int componentId)
        {
            return componentId == PedComponents.Hair ||
                   componentId == PedComponents.Head ||
                   componentId == PedComponents.Hands;
        }

        public static void Init(SettingsFile settings, string section)
        {
            Section = section;
            enable = settings.GetBoolean(section, "Improved Wardrobe", false);
            disableVanillaScript = settings.GetBoolean(section, "Improved Wardrobe - Disable Vanilla Script", false);
            unlockAllClothing = settings.GetBoolean(section, "Improved Wardrobe - Unlock All Clothing", false);
            unlockAllAddonClothing = settings.GetBoolean(section, "Improved Wardrobe - Unlock All Addon Clothing", false);
            enableClothingVans = settings.GetBoolean(section, "Improved Wardrobe - Enable Clothing Vans", false);
            enableClothingVansAlwaysBlips = settings.GetBoolean(section, "Improved Wardrobe - Clothing Van Show Blip Always", false);

            if (enable)
            {
                Main.Log("script initialized...");
                Main.Log($"Unlock All Clothing: {unlockAllClothing}");
                Main.Log($"Unlock All Addon Clothing: {unlockAllAddonClothing}");
                LoadWardrobeSpots(settings);
            }

            if (enableClothingVans)
            {
                ImprovedWardrobeClothingVan.Init();
            }
        }

        public static void IngameStartup()
        {
            firstFrame = true;
        }

        private static void InitializeFirstFrame()
        {
            ImprovedWardrobeClothingTracker.Load();
            ImprovedWardrobeClothingTracker.AddVanillaClothingToOwnedForTBoGT();

            if (enableClothingVansAlwaysBlips)
                ImprovedWardrobeClothingVan.InitializeFarBlip();

            if (Main.Episode == (uint)Episode.TLaD)
                SaveCurrentClothing();

            firstFrame = false;
        }

        private static void LoadWardrobeSpots(SettingsFile settings)
        {
            string[] lines = System.IO.File.ReadAllLines(settings.FilePath);
            bool inWardrobeSection = false;

            foreach (var line in lines)
            {
                if (line.Trim().Equals("[Wardrobe Locations]", StringComparison.OrdinalIgnoreCase))
                {
                    inWardrobeSection = true;
                    continue;
                }

                if (inWardrobeSection)
                {
                    if (line.StartsWith("[") && line.EndsWith("]"))
                        break;

                    if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith(";"))
                        continue;

                    var parts = line.Split(',');
                    if (parts.Length == 4 &&
                        float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                        float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) &&
                        float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float z) &&
                        float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float heading))
                    {
                        wardrobeLocations.Add((new Vector3(x, y, z), heading));
                        Main.Log($"Wardrobe location added: {x}, {y}, {z}, heading: {heading}");
                    }
                }
            }
        }

        public static void Tick()
        {
            if (!enable) return;

            if (firstFrame)
            {
                InitializeFirstFrame();
                return;
            }

            ImprovedWardrobeClothingTracker.Tick();
            ImprovedWardrobeClothingTracker.Save();

            if (disableVanillaScript)
            {
                if (NativeGame.IsScriptRunning("ambwardrobe"))
                    NativeGame.TerminateScriptsWithThisName("ambwardrobe");
            }
            else
            {
                if (NativeGame.IsScriptRunning("ambwardrobe"))
                    return;
            }

            HandleArrows();

            if (enableClothingVans)
                ImprovedWardrobeClothingVan.Tick();

            if (IsPlayerNearWardrobe(out var nearestWardrobe))
            {
                if (!messageShown)
                    ShowWardrobeMessage();

                if (NativeControls.IsGameKeyPressed(0, GameKey.Action) && CanToggleWardrobe())
                {
                    _TASK_STAND_STILL(Main.PlayerHandle, 2000);
                    ToggleWardrobe(nearestWardrobe);
                }
            }

            if (wardrobeActive)
            {
                RequestFont();
                HideHUD();

                if (wardrobeMenu != null && wardrobeMenu.IsActive)
                {
                    wardrobeMenu.Tick();
                }

                RenderWardrobeControls();
                HandleCameraMovement();
                HandlePlayerRotation();
                DrawLight();
            }

            if (Main.Episode == (uint)Episode.TLaD && IS_PLAYER_PLAYING(Main.PlayerIndex))
            {
                if (Main.Episode == (uint)Episode.TBoGT || Main.Episode == (uint)Episode.IV)
                    return;

                if (ImprovedWardrobeClothesVanStore.hasPurchasedClothing)
                    SaveCurrentClothing();

                StopTLADChangingClothes();
            }
        }

        private static void BuildWardrobeMenu()
        {
            wardrobeMenu = new NativeUIMenu("Wardrobe", "Select Outfit", NativeUIMenu.MenuStyle.Default);

            foreach (int componentId in pedComponentsOrder)
            {
                int comp = componentId;
                string label = GetComponentName(comp);

                wardrobeMenu.AddItem(
                    label: label,
                    onSelect: () => { },
                    description: null,
                    onLeft: () => CycleComponent(comp, false),
                    onRight: () => CycleComponent(comp, true),
                    valueText: () => GetFormattedComponentPosition(comp)
                );
            }

            wardrobeMenu.OnHide = () =>
            {
                if (wardrobeActive)
                {
                    PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_BACK");
                    ResetWardrobe();
                    RestoreHUD();
                }
            };
        }

        private static string GetFormattedComponentPosition(int componentId)
        {
            (int current, int total) pos;

            if (componentId == Hats)
            {
                GET_CHAR_PROP_INDEX(Main.PlayerHandle, 0, out int propIdx);
                pos = GetPropPosition(propIdx);
            }
            else if (componentId == Glasses)
            {
                GET_CHAR_PROP_INDEX(Main.PlayerHandle, 1, out int propIdx);
                pos = GetPropPosition(propIdx);
            }
            else
            {
                var draw = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, componentId);
                var tex = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, (uint)componentId);
                pos = GetClothingPosition(componentId, (int)draw, (int)tex, !BypassOwnership(componentId));
            }

            return $"{pos.current}/{pos.total}";
        }

        private static void CycleComponent(int componentId, bool forward)
        {
            if (componentId == Hats)
            {
                GET_CHAR_PROP_INDEX(Main.PlayerHandle, 0, out int propIdx);
                propIdx = forward ? propIdx + 1 : propIdx - 1;

                if (propIdx >= 10) propIdx = -1;
                if (propIdx < -1) propIdx = 9;

                if (propIdx == -1) CLEAR_CHAR_PROP(Main.PlayerHandle, 0);
                else SET_CHAR_PROP_INDEX(Main.PlayerHandle, 0, (uint)propIdx);

                PLAY_SOUND_FRONTEND(-1, forward ? navRightTexture : navLeftTexture);
            }
            else if (componentId == Glasses)
            {
                GET_CHAR_PROP_INDEX(Main.PlayerHandle, 1, out int propIdx);
                propIdx = forward ? propIdx + 1 : propIdx - 1;

                if (propIdx >= 10) propIdx = -1;
                if (propIdx < -1) propIdx = 9;

                if (propIdx == -1) CLEAR_CHAR_PROP(Main.PlayerHandle, 1);
                else SET_CHAR_PROP_INDEX(Main.PlayerHandle, 1, (uint)propIdx);

                PLAY_SOUND_FRONTEND(-1, forward ? navRightTexture : navLeftTexture);
            }
            else
            {
                int currentDraw = (int)GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, componentId);
                int currentTex = (int)GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, (uint)componentId);

                if (GetNextOwnedClothing(componentId, currentDraw, currentTex, forward, out int nextDraw, out int nextTex))
                {
                    SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, (uint)componentId, (uint)nextDraw, (uint)nextTex);
                    PLAY_SOUND_FRONTEND(-1, forward ? navRightTexture : navLeftTexture);
                }
            }
        }

        private static void SaveCurrentClothing()
        {
            savedClothing = new SavedClothing
            {
                Hair = (int)GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Hair),
                HairTexture = (int)GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Hair),

                Head = (int)GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Head),
                HeadTexture = (int)GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Head),

                Torso = (int)GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Torso),
                TorsoTexture = (int)GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Torso),

                Hands = (int)GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Hands),
                HandsTexture = (int)GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Hands),

                Legs = (int)GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Legs),
                LegsTexture = (int)GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Legs),

                Feet = (int)GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Feet),
                FeetTexture = (int)GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Feet),

                Misc = (int)GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Misc),
                MiscTexture = (int)GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Misc),

                Masks = (int)GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Masks),
                MasksTexture = (int)GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Masks)
            };

            GET_CHAR_PROP_INDEX(Main.PlayerHandle, 0, out savedClothing.Hat);
            GET_CHAR_PROP_INDEX(Main.PlayerHandle, 1, out savedClothing.Glasses);

            hasSavedClothing = true;
        }

        private static void RestoreSavedClothing()
        {
            if (!hasSavedClothing)
                return;

            SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Hair, (uint)savedClothing.Hair, (uint)savedClothing.HairTexture);
            SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Head, (uint)savedClothing.Head, (uint)savedClothing.HeadTexture);
            SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Torso, (uint)savedClothing.Torso, (uint)savedClothing.TorsoTexture);
            SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Hands, (uint)savedClothing.Hands, (uint)savedClothing.HandsTexture);
            SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Legs, (uint)savedClothing.Legs, (uint)savedClothing.LegsTexture);
            SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Feet, (uint)savedClothing.Feet, (uint)savedClothing.FeetTexture);
            SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Misc, (uint)savedClothing.Misc, (uint)savedClothing.MiscTexture);
            SET_CHAR_COMPONENT_VARIATION(Main.PlayerHandle, PedComponents.Masks, (uint)savedClothing.Masks, (uint)savedClothing.MasksTexture);

            if (savedClothing.Hat == -1)
                CLEAR_CHAR_PROP(Main.PlayerHandle, 0);
            else
                SET_CHAR_PROP_INDEX(Main.PlayerHandle, 0, (uint)savedClothing.Hat);

            if (savedClothing.Glasses == -1)
                CLEAR_CHAR_PROP(Main.PlayerHandle, 1);
            else
                SET_CHAR_PROP_INDEX(Main.PlayerHandle, 1, (uint)savedClothing.Glasses);
        }

        private static bool IsCurrentClothingDifferent()
        {
            if (!hasSavedClothing)
                return false;

            if (GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Hair) != savedClothing.Hair ||
                GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Hair) != savedClothing.HairTexture)
                return true;

            if (GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Head) != savedClothing.Head ||
                GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Head) != savedClothing.HeadTexture)
                return true;

            if (GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Torso) != savedClothing.Torso ||
                GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Torso) != savedClothing.TorsoTexture)
                return true;

            if (GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Hands) != savedClothing.Hands ||
                GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Hands) != savedClothing.HandsTexture)
                return true;

            if (GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Legs) != savedClothing.Legs ||
                GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Legs) != savedClothing.LegsTexture)
                return true;

            if (GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Feet) != savedClothing.Feet ||
                GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Feet) != savedClothing.FeetTexture)
                return true;

            if (GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Misc) != savedClothing.Misc ||
                GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Misc) != savedClothing.MiscTexture)
                return true;

            if (GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, PedComponents.Masks) != savedClothing.Masks ||
                GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, PedComponents.Masks) != savedClothing.MasksTexture)
                return true;

            GET_CHAR_PROP_INDEX(Main.PlayerHandle, 0, out int currentHat);
            if (currentHat != savedClothing.Hat)
                return true;

            GET_CHAR_PROP_INDEX(Main.PlayerHandle, 1, out int currentGlasses);
            if (currentGlasses != savedClothing.Glasses)
                return true;

            return false;
        }

        private static string GetComponentName(int componentId)
        {
            switch (componentId)
            {
                case PedComponents.Hair: return "Hair";
                case PedComponents.Head: return "Head";
                case PedComponents.Torso: return "Upper Body";
                case PedComponents.Hands: return "Hands";
                case PedComponents.Legs: return "Lower Body";
                case PedComponents.Feet: return "Feet";
                case PedComponents.Misc: return "Accessories";
                case PedComponents.Masks: return "Masks";
                case Hats: return "Hats";
                case Glasses: return "Glasses";
                default: return "Unknown";
            }
        }

        private static (int Current, int Total) GetPropPosition(int currentPropIndex)
        {
            int maxProps = 10;
            int current = currentPropIndex == -1 ? 0 : currentPropIndex + 1;
            int total = maxProps;

            return (current, total);
        }

        private static void StopTLADChangingClothes()
        {
            if (wardrobeActive || ImprovedWardrobeClothesVanStore.storeActive || !hasSavedClothing)
                return;

            if (IsCurrentClothingDifferent())
            {
                RestoreSavedClothing();
            }
        }

        private static void HandleArrows()
        {
            foreach (var location in wardrobeLocations)
            {
                CommonHelpers.DrawArrow(location.Position, 1f, System.Drawing.Color.Yellow, 90);
            }
        }

        private static bool CanToggleWardrobe()
        {
            if (DateTime.UtcNow - lastToggleTime >= toggleDelay)
            {
                lastToggleTime = DateTime.UtcNow;
                return true;
            }
            return false;
        }

        private static bool IsPlayerNearWardrobe(out (Vector3 Position, float Heading) nearestWardrobe)
        {
            nearestWardrobe = wardrobeLocations
                .FirstOrDefault(location => Vector3.Distance(Main.PlayerPos, location.Position) < 1f);

            if (nearestWardrobe.Position != default)
            {
                return true;
            }

            messageShown = false;
            return false;
        }

        private static (int Current, int Total) GetClothingPosition(
            int component,
            int currentDrawable,
            int currentTexture,
            bool useOwnership)
        {
            var current = 0;
            var total = 0;

            if (BypassOwnership(component))
            {
                useOwnership = false;
            }

            var drawableCount = GET_NUMBER_OF_CHAR_DRAWABLE_VARIATIONS(Main.PlayerHandle, (uint)component);

            if (drawableCount <= 0)
                return (0, 0);

            for (int drawable = 0; drawable < drawableCount; drawable++)
            {
                var textureCount = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, (uint)component, (uint)drawable);

                for (int texture = 0; texture < textureCount; texture++)
                {
                    if (useOwnership)
                    {
                        bool owned = unlockAllClothing || ImprovedWardrobeClothingTracker.PlayerOwnsClothing((uint)component, (uint)drawable, (uint)texture);
                        if (!owned) continue;
                    }

                    total++;

                    if (drawable == currentDrawable && texture == currentTexture)
                        current = total;
                }
            }

            return (current, total);
        }

        private static void DrawLight()
        {
            if (wardrobeActive && cam != null && cam.IsActive)
            {
                LightHelper.AddPointLight(cam.Position, System.Drawing.Color.White, 5f, 10f, true, (UIntPtr)22332222);
            }
        }

        private static void ShowWardrobeMessage()
        {
            Main.TryShowMessage("Press ~INPUT_PICKUP~ to access your wardrobe.");
            messageShown = true;
        }

        private static void ToggleWardrobe((Vector3 Position, float Heading) wardrobe)
        {
            CommonHelpers.HandleScreenFade(500, true, () =>
            {
                wardrobeActive = !wardrobeActive;

                if (wardrobeActive)
                {
                    PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_TOGGLE_ON");
                    ActivateWardrobe(wardrobe);
                    HideHUD();

                    BuildWardrobeMenu();
                    wardrobeMenu.Show();
                }
                else
                {
                    if (wardrobeMenu != null && wardrobeMenu.IsActive)
                        wardrobeMenu.Hide();

                    PLAY_SOUND_FRONTEND(-1, "FRONTEND_MENU_BACK");
                    ResetWardrobe();
                    RestoreHUD();
                }
            });
        }

        private static void RequestFont()
        {
            if (!IS_FONT_LOADED(7))
                LOAD_TEXT_FONT(7);
        }

        private static void HideHUD()
        {
            DISPLAY_HUD(false);
            DISPLAY_RADAR(false);
        }

        private static void RestoreHUD()
        {
            DISPLAY_HUD(true);
            DISPLAY_RADAR(true);
        }

        private static void ActivateWardrobe((Vector3 Position, float Heading) wardrobe)
        {
            if (cam == null)
            {
                cam = NativeCamera.Create();
                cam.Activate();

                CLEAR_CHAR_TASKS_IMMEDIATELY(Main.PlayerHandle);
                SET_CHAR_HEADING(Main.PlayerHandle, wardrobe.Heading);
                BLOCK_PED_WEAPON_SWITCHING(Main.PlayerHandle, true);
                Main.PlayerPed.Teleport(wardrobe.Position, false, true);

                GET_OFFSET_FROM_CHAR_IN_WORLD_COORDS(Main.PlayerHandle, new Vector3(1f, 4f, 0f), out Vector3 offset);
                cam.SetTargetPed(Main.PlayerHandle);
                cam.PointAtPed(Main.PlayerHandle);

                cam.Position = new Vector3(offset.X, offset.Y, offset.Z + 1f);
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
            if (!wardrobeActive) return;

            if (NativeControls.IsGameKeyPressed(0, GameKey.Attack))
            {
                SET_GAME_CAMERA_CONTROLS_ACTIVE(false);
                float input;

                if (IS_USING_CONTROLLER())
                {
                    NativeControls.GetAnalogueStickPositions(0, out _, out Vector2 controllerRight);
                    input = controllerRight.X * 15.0f;
                }
                else
                {
                    GET_MOUSE_INPUT(out int mouseX, out _);
                    input = mouseX;
                }

                float deltaTime = NativeGame.FrameTime;
                _smoothedMouseX = (_smoothedMouseX * (1.0f - MouseSmoothing)) + (input * MouseSmoothing);

                if (Math.Abs(_smoothedMouseX) > Deadzone)
                {
                    _rotationVelocity += _smoothedMouseX * RotationAcceleration;
                }

                _rotationVelocity = CommonHelpers.Clamp(_rotationVelocity, -MaxRotationSpeed, MaxRotationSpeed);
                _desiredHeading += _rotationVelocity * deltaTime;
                _rotationVelocity *= Damping;

                while (_desiredHeading < 0.0f) _desiredHeading += 360.0f;
                while (_desiredHeading >= 360.0f) _desiredHeading -= 360.0f;

                _TASK_ACHIEVE_HEADING(Main.PlayerHandle, _desiredHeading);
            }
            else
            {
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
                GET_OFFSET_FROM_CHAR_IN_WORLD_COORDS(Main.PlayerHandle, new Vector3(0f, 5f, 0f), out Vector3 offset);
                cam.Position = Vector3.Lerp(offset, gameCamPos, followStrength);
                cam.Rotation = gameCamRot;
                cam.FOV = 40;
            }
        }

        private static void ResetWardrobe()
        {
            if (Main.Episode == (uint)Episode.TLaD)
                SaveCurrentClothing();

            if (cam != null)
            {
                cam.Deactivate();
                cam.Delete();
                cam = null;
            }

            CLEAR_CHAR_TASKS_IMMEDIATELY(Main.PlayerHandle);
            CLEAR_HELP();
            wardrobeActive = false;
            SET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, (int)eWeaponType.WEAPON_UNARMED, true);
            _TASK_STAND_STILL(Main.PlayerHandle, 200);
            BLOCK_PED_WEAPON_SWITCHING(Main.PlayerHandle, false);
        }

        private static void RenderWardrobeControls()
        {
            if (IS_FONT_LOADED(7))
            {
                SET_TEXT_FONT(7);
                SET_TEXT_SCALE(0.25f, 0.4f);
                SET_TEXT_COLOUR(255, 255, 255, 255);
                SET_TEXT_DROPSHADOW(true, 0, 0, 0, 255);
                DISPLAY_TEXT_WITH_LITERAL_STRING(
                    0.65f,
                    0.88f,
                    "STRING",
                    "~PAD_DPAD_UP~~PAD_DPAD_DOWN~~PAD_DPAD_LEFT~~PAD_DPAD_RIGHT~ Scroll ~INPUT_PICKUP~ Back"
                );

                SET_TEXT_FONT(7);
                SET_TEXT_SCALE(0.25f, 0.4f);
                SET_TEXT_COLOUR(255, 255, 255, 255);
                SET_TEXT_DROPSHADOW(true, 0, 0, 0, 255);
                DISPLAY_TEXT_WITH_LITERAL_STRING(
                    0.65f,
                    0.91f,
                    "STRING",
                    "~INPUT_ATTACK~+~PAD_RSTICK_ALL~ Rotate ~PAD_BACK~ Change Camera"
                );
            }

            _TASK_STAND_STILL(Main.PlayerHandle, 2000);
        }

        private static bool GetNextOwnedClothing(int component, int currentDrawable, int currentTexture, bool forward, out int outDrawable, out int outTexture)
        {
            outDrawable = currentDrawable;
            outTexture = currentTexture;

            var drawableCount = GET_NUMBER_OF_CHAR_DRAWABLE_VARIATIONS(Main.PlayerHandle, (uint)component);
            if (drawableCount <= 0)
                return false;

            List<(int Drawable, int Texture)> validItems = new List<(int, int)>();
            bool ignoreOwnership = BypassOwnership(component);

            for (int d = 0; d < drawableCount; d++)
            {
                var textureCount = GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(Main.PlayerHandle, (uint)component, (uint)d);
                for (int t = 0; t < textureCount; t++)
                {
                    bool owned = ignoreOwnership || unlockAllClothing || ImprovedWardrobeClothingTracker.PlayerOwnsClothing((uint)component, (uint)d, (uint)t);
                    if (owned)
                    {
                        validItems.Add((d, t));
                    }
                }
            }

            if (validItems.Count == 0)
                return false;

            int currentIndex = validItems.FindIndex(item => item.Drawable == currentDrawable && item.Texture == currentTexture);

            if (currentIndex == -1)
            {
                outDrawable = validItems[0].Drawable;
                outTexture = validItems[0].Texture;
                return true;
            }

            if (forward)
            {
                currentIndex = (currentIndex + 1) % validItems.Count;
            }
            else
            {
                currentIndex--;
                if (currentIndex < 0) currentIndex = validItems.Count - 1;
            }

            outDrawable = validItems[currentIndex].Drawable;
            outTexture = validItems[currentIndex].Texture;
            return true;
        }
    }
}
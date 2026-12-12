using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Native;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal static class BlipLocator
    {
        private const float DegToRad = (float)Math.PI / 180f;

        private const float EdgeMinX = 0.00f;
        private const float EdgeMaxX = 0.97f;
        private const float EdgeMinY = 0.08f;
        private const float EdgeMaxY = 0.92f;

        private const float IconScaleX = 0.28f;
        private const float IconScaleY = 0.42f;
        private const float SelectedIconScaleX = 0.34f;
        private const float SelectedIconScaleY = 0.50f;

        private const int SelectedBackgroundGlyph = 4;
        private const float BackgroundScale = 1.0f;
        private const float BackgroundOffsetX = 0.0f;
        private const float BackgroundOffsetY = 0.0f;

        private const uint SelectGreenR = 0;
        private const uint SelectGreenG = 255;
        private const uint SelectGreenB = 0;

        private const float LabelScaleX = 0.22f;
        private const float LabelScaleY = 0.35f;
        private const float LabelOffsetX = 0.02f;
        private const float LabelOffsetY = -0.004f;
        private const float LabelLineStep = 0.02f;

        private const float DistanceScaleX = 0.17f;
        private const float DistanceScaleY = 0.27f;
        private const uint DistanceR = 200;
        private const uint DistanceG = 200;
        private const uint DistanceB = 200;

        private const float PromptScaleX = 0.18f;
        private const float PromptScaleY = 0.29f;

        private const float CrosshairW = 0.003f;
        private const float CrosshairH = 0.005f;
        private const float CrosshairShadowW = 0.005f;
        private const float CrosshairShadowH = 0.008f;

        private const GameKey SetWaypointKey = GameKey.SeekCover;
        private const string WaypointPromptIcon = "~INPUT_COVER~";
        private const string SetWaypointPrompt = WaypointPromptIcon + " Set Waypoint";
        private const string ClearWaypointPrompt = WaypointPromptIcon + " Clear Waypoint";

        private const float FadeFrames = 12f;
        private const float SelectFrames = 6f;
        private const float PositionSmoothing = 0.35f;
        private const float OverlayFadeFrames = 12f;

        private const float WaypointMatchDistance = 1.0f;

        private static bool enable;
        private static bool showDistance;
        private static int maxVisibleLocators;
        private static float maxDistance;
        private static bool priorityLongRange;
        private static bool enableCrosshair;
        private static float lookCosine;

        private static float selectionHysteresisDeg;

        private static bool enableChangeVisuals;
        private static float slowMotionScale;
        private static float overlayMaxAlpha;
        private static float overlayAmount;
        private static bool slowMotionActive;

        private static bool waypointKeyWasDown;
        private static bool waypointActive;
        private static bool waypointEnabled;
        private static Vector3 waypointPosition;
        private static int selectedBlipId;

        private static readonly Dictionary<int, DisplayEntry> displayEntries =
            new Dictionary<int, DisplayEntry>();

        private static readonly List<Category> categories = new List<Category>();

        public static string Section { get; private set; }

        private class Category
        {
            public string Name;
            public bool Enabled;
            public bool IsMission;
            public int[] BlipTypes;
        }

        private class LocatorData
        {
            public int BlipType;
            public int BlipId;
            public string Name;
            public Vector3 Position;
            public float Distance;
            public bool Priority;
            public bool IsMission;
        }

        private class DisplayEntry
        {
            public LocatorData Locator;
            public Vector2 Pos;
            public bool HasPos;
            public float Alpha;
            public float Select;
            public bool Present;
            public bool Selected;
            public bool Routed;
        }

        private struct CameraBasis
        {
            public Vector3 Position;
            public Vector3 Forward;
            public Vector3 Right;
            public Vector3 Up;
        }

        private static readonly int[] MissionTypes =
        {
            23,25,26,27,28,31,32,33,34,35,36,37,
            38,39,40,41,42,43,44,45,53,55,
            63,64,69,74,76,77,78,80,92
        };

        private static readonly int[] SafehouseTypes = { 29 };
        private static readonly int[] PayNSprayTypes = { 75 };
        private static readonly int[] WeaponTypes = { 59 };
        private static readonly int[] ClothingTypes = { 50 };
        private static readonly int[] RestaurantTypes = { 21, 22, 57 };
        private static readonly int[] InternetCafeTypes = { 24 };
        private static readonly int[] HelitourTypes = { 56 };

        private static readonly Dictionary<int, string> BlipNames =
            new Dictionary<int, string>
        {
            { 0, "Destination" }, { 1, "Destination" }, { 2, "Destination" },
            { 3, "Objective" }, { 4, "Objective" }, { 5, "Objective" },
            { 6, "Player" }, { 7, "North" }, { 8, "Waypoint" },
            { 9, "Pistol" }, { 10, "Shotgun" }, { 11, "SMG" }, { 12, "Rifle" },
            { 13, "Rocket" }, { 14, "Grenade" }, { 15, "Molotov" }, { 16, "Sniper" },
            { 17, "Baseball Bat" }, { 18, "Knife" }, { 19, "Health" }, { 20, "Armor" },
            { 21, "Burger Shot" }, { 22, "Cluckin' Bell" },
            { 23, "Vlad" }, { 24, "Internet" }, { 25, "Manny" }, { 26, "Little Jacob" },
            { 27, "Roman" }, { 28, "Faustin" }, { 29, "Safehouse" }, { 30, "Taxi Rank" },
            { 31, "Bernie" }, { 32, "Brucie" }, { 33, "Unknown Contact" }, { 34, "Dwayne" },
            { 35, "Elizabeta" }, { 36, "Gambetti" }, { 37, "Jimmy Pegorino" },
            { 38, "Derrick" }, { 39, "Francis" }, { 40, "Gerry" }, { 41, "Katie" },
            { 42, "Packie" }, { 43, "Phil Bell" }, { 44, "Playboy X" }, { 45, "Ray Boccino" },
            { 46, "8 Ball" }, { 47, "Bar" }, { 48, "Boat Tour" }, { 49, "Bowling" },
            { 50, "Clothes Shop" }, { 51, "Club" }, { 52, "Darts" }, { 53, "Dwayne" },
            { 54, "Date" }, { 55, "Playboy X" }, { 56, "Helitour" }, { 57, "Restaurant" },
            { 58, "Station" }, { 59, "Weapons" }, { 60, "Police Station" },
            { 61, "Fire Station" }, { 62, "Hospital" }, { 63, "Male" }, { 64, "Female" },
            { 65, "Finish Line" }, { 66, "Strip Club" }, { 67, "Console Game" },
            { 68, "Cop Car" }, { 69, "Dimitri" }, { 70, "Comedy Club" }, { 71, "Cabaret Club" },
            { 72, "Ransom" }, { 73, "Cop Chopper" }, { 74, "Michelle" }, { 75, "Pay 'n' Spray" },
            { 76, "Assassin" }, { 77, "Revenge" }, { 78, "Deal" }, { 79, "Garage" },
            { 80, "Lawyer" }, { 81, "Trophy" }, { 82, "Multiplayer Tutorial" },
            { 83, "Station 3" }, { 84, "Station 8" }, { 85, "Station A" }, { 86, "Station B" },
            { 87, "Station C" }, { 88, "Station E" }, { 89, "Station J" }, { 90, "Station K" },
            { 91, "Car Wash" }, { 92, "United Liberty Paper" }, { 93, "Boss" }, { 94, "Base" },
        };

        public static void Init(SettingsFile settings, string section)
        {
            Section = section;
            string name = "Blip Locator";

            enable = settings.GetBoolean(section, name, true);

            maxVisibleLocators = settings.GetInteger(section, $"{name} - Max Visible", 60);
            maxDistance = settings.GetFloat(section, $"{name} - Max Distance", 5000f);
            showDistance = settings.GetBoolean(section, $"{name} - Show Distance", true);
            priorityLongRange = settings.GetBoolean(section, $"{name} - Priority Long Range", true);
            enableCrosshair = settings.GetBoolean(section, $"{name} - Center Crosshair", true);
            waypointEnabled = settings.GetBoolean(section, $"{name} - Waypoint", true);

            float lookAngle = settings.GetFloat(section, $"{name} - Look Angle", 10f);
            lookCosine = (float)Math.Cos(lookAngle * DegToRad);

            selectionHysteresisDeg = settings.GetFloat(section, $"{name} - Selection Hysteresis", 0.25f);

            enableChangeVisuals = settings.GetBoolean(section, $"{name} - Change Visuals", true);
            slowMotionScale = settings.GetFloat(section, $"{name} - Time Scale", 0.1f);
            overlayMaxAlpha = settings.GetFloat(section, $"{name} - Overlay Alpha", 0.25f);

            categories.Clear();
            categories.Add(new Category
            {
                Name = "Mission",
                Enabled = settings.GetBoolean(section, $"{name} - Missions", true),
                IsMission = true,
                BlipTypes = MissionTypes
            });
            categories.Add(new Category
            {
                Name = "Safehouse",
                Enabled = settings.GetBoolean(section, $"{name} - Safehouses", true),
                BlipTypes = SafehouseTypes
            });
            categories.Add(new Category
            {
                Name = "Pay 'n' Spray",
                Enabled = settings.GetBoolean(section, $"{name} - PayNSprays", true),
                BlipTypes = PayNSprayTypes
            });
            categories.Add(new Category
            {
                Name = "Weapons",
                Enabled = settings.GetBoolean(section, $"{name} - Weapons", true),
                BlipTypes = WeaponTypes
            });
            categories.Add(new Category
            {
                Name = "Clothing",
                Enabled = settings.GetBoolean(section, $"{name} - Clothing", true),
                BlipTypes = ClothingTypes
            });
            categories.Add(new Category
            {
                Name = "Restaurant",
                Enabled = settings.GetBoolean(section, $"{name} - Restaurants", true),
                BlipTypes = RestaurantTypes
            });
            categories.Add(new Category
            {
                Name = "Internet Cafe",
                Enabled = settings.GetBoolean(section, $"{name} - Internet Cafes", true),
                BlipTypes = InternetCafeTypes
            });
            categories.Add(new Category
            {
                Name = "Helitour",
                Enabled = settings.GetBoolean(section, $"{name} - Helitour", true),
                BlipTypes = HelitourTypes
            });

            if (enable)
                Main.Log("script initialized...");
        }

        public static void IngameStartup()
        {
            if (!enable)
                return;

            slowMotionActive = false;
            SET_TIME_SCALE(1f);
            overlayAmount = 0f;

            displayEntries.Clear();
            selectedBlipId = 0;
            waypointActive = false;
        }

        public static void Tick()
        {
            bool hudVisible =
                enable &&
                IVMenuManager.HudOn &&
                !IS_PAUSE_MENU_ACTIVE();

            bool active =
                hudVisible &&
                NativeControls.IsGameKeyPressed(0, GameKey.RadarZoom);

            SetSlowMotion(active);

            NativeCamera gameCam = hudVisible ? NativeCamera.GetGameCam() : null;

            if (!hudVisible || gameCam == null)
            {
                displayEntries.Clear();
                selectedBlipId = 0;
                waypointKeyWasDown = false;
                overlayAmount = 0f;
                return;
            }

            CameraBasis cam = GetCameraBasis(gameCam);

            List<LocatorData> locators = active
                ? CollectLocators()
                : new List<LocatorData>();

            LocatorData selected = FindSelectedLocator(locators, cam);

            bool waypointKeyDown = NativeControls.IsGameKeyPressed(0, SetWaypointKey);

            if (selected != null && waypointKeyDown && !waypointKeyWasDown)
            {
                if (IsWaypointOn(selected))
                    ClearWaypoint();
                else
                    SetWaypointToLocator(selected);
            }

            waypointKeyWasDown = waypointKeyDown;

            bool selectedIsWaypoint = IsWaypointOn(selected);

            UpdateOverlay(active);
            DrawOverlay();

            if (active && enableCrosshair)
                DrawCrosshair();

            UpdateDisplay(locators, selected, selectedIsWaypoint, cam);
            StepDisplay();
            DrawDisplay();
        }

        private static void SetSlowMotion(bool on)
        {
            if (on)
            {
                SET_TIME_SCALE(slowMotionScale);
                SET_PLAYER_CAN_USE_COVER(Main.PlayerIndex, false);
                slowMotionActive = true;
            }
            else if (slowMotionActive)
            {
                SET_TIME_SCALE(1f);
                SET_PLAYER_CAN_USE_COVER(Main.PlayerIndex, true);
                slowMotionActive = false;
            }
        }

        private static void UpdateOverlay(bool on)
        {
            float target = (enableChangeVisuals && on) ? 1f : 0f;
            overlayAmount = Approach(overlayAmount, target, 1f / OverlayFadeFrames);
        }

        private static void DrawOverlay()
        {
            if (overlayAmount <= 0f)
                return;

            int alpha = (int)(overlayAmount * overlayMaxAlpha * 255f);

            DRAW_RECT(0.5f, 0.5f, 1.0f, 1.0f, 0, 0, 0, alpha);
        }

        private static void DrawCrosshair()
        {
            var texture = GET_TEXTURE_FROM_STREAMED_TXD("hud", "gallery_button_base");

            DRAW_SPRITE((uint)texture, 0.5f, 0.5f, CrosshairShadowW, CrosshairShadowH, 0.0f, 0, 0, 0, 255);
            DRAW_SPRITE((uint)texture, 0.5f, 0.5f, CrosshairW, CrosshairH, 0.0f, 255, 255, 255, 255);
        }

        private static LocatorData FindSelectedLocator(List<LocatorData> locators, CameraBasis cam)
        {
            LocatorData best = null;
            float bestAngle = float.MaxValue;

            LocatorData previous = null;
            float previousAngle = float.MaxValue;

            foreach (LocatorData locator in locators)
            {
                Vector3 worldPos = locator.Position + new Vector3(0f, 0f, 2f);
                Vector3 delta = worldPos - cam.Position;

                if (delta.LengthSquared() < 0.0001f)
                    continue;

                float dot = Vector3.Dot(Vector3.Normalize(delta), cam.Forward);

                if (dot < lookCosine)
                    continue;

                float angle = (float)Math.Acos(Clamp(dot, -1f, 1f)) / DegToRad;

                if (angle < bestAngle)
                {
                    bestAngle = angle;
                    best = locator;
                }

                if (locator.BlipId == selectedBlipId)
                {
                    previous = locator;
                    previousAngle = angle;
                }
            }

            if (previous != null && previousAngle - bestAngle <= selectionHysteresisDeg)
                best = previous;

            selectedBlipId = best != null ? best.BlipId : 0;
            return best;
        }

        private static bool IsWaypointOn(LocatorData locator)
        {
            if (locator == null || !waypointActive)
                return false;

            if (FindWaypointBlipId() == 0)
            {
                waypointActive = false;
                waypointPosition = Vector3.Zero;
                return false;
            }

            Vector2 waypointXY = new Vector2(waypointPosition.X, waypointPosition.Y);
            Vector2 locatorXY = new Vector2(locator.Position.X, locator.Position.Y);

            return Vector2.Distance(waypointXY, locatorXY) < WaypointMatchDistance;
        }

        private static void SetWaypointToLocator(LocatorData locator)
        {
            if (!waypointEnabled)
                return;

            ClearWaypoint();

            IVFrontEnd.SwitchOnWaypoint(
                8,
                locator.Position.X,
                locator.Position.Y,
                false,
                out Vector3 placedAt);

            if (FindWaypointBlipId() == 0)
            {
                Main.Log("BlipLocator: waypoint not found after placing it.");
                return;
            }

            waypointPosition = locator.Position;
            waypointActive = true;

            Main.Log($"BlipLocator: waypoint placed at {placedAt}");
        }

        private static void ClearWaypoint()
        {
            if (waypointActive)
                IVFrontEnd.SwitchOffWaypoint();

            waypointActive = false;
            waypointPosition = Vector3.Zero;
        }

        private static int FindWaypointBlipId()
        {
            for (int type = 0; type < 10; type++)
            {
                int blipId = GET_FIRST_BLIP_INFO_ID(type);

                while (blipId != 0 && DOES_BLIP_EXIST(blipId))
                {
                    if (GET_BLIP_SPRITE(blipId) == 8)
                        return blipId;

                    blipId = GET_NEXT_BLIP_INFO_ID(type);
                }
            }

            return 0;
        }

        private static List<LocatorData> CollectLocators()
        {
            var found = new List<LocatorData>();

            foreach (Category category in categories)
            {
                if (!category.Enabled)
                    continue;

                AddBlipsOfCategory(category, found);
            }

            List<LocatorData> priority = found
                .Where(l => l.Priority)
                .ToList();

            List<LocatorData> others = found
                .Where(l => !l.Priority)
                .GroupBy(l => l.BlipType)
                .Select(group => group.OrderBy(l => l.Distance).First())
                .OrderBy(l => l.Distance)
                .Take(maxVisibleLocators)
                .ToList();

            return priority.Concat(others).ToList();
        }

        private static void AddBlipsOfCategory(Category category, List<LocatorData> results)
        {
            Vector3 playerPos = Main.PlayerPos;

            foreach (int blipType in category.BlipTypes)
            {
                int blipId = GET_FIRST_BLIP_INFO_ID(blipType);

                while (blipId != 0)
                {
                    GET_BLIP_COORDS(blipId, out Vector3 pos);

                    bool alwaysOn = !IS_BLIP_SHORT_RANGE(blipId);
                    bool priority = category.IsMission || (priorityLongRange && alwaysOn);

                    float distance = Vector3.Distance(playerPos, pos);

                    if (priority || distance <= maxDistance)
                    {
                        results.Add(new LocatorData
                        {
                            BlipType = blipType,
                            BlipId = blipId,
                            Name = GetBlipLabel(blipType, category.Name),
                            Position = pos,
                            Distance = distance,
                            Priority = priority,
                            IsMission = category.IsMission
                        });
                    }

                    blipId = GET_NEXT_BLIP_INFO_ID(blipType);
                }
            }
        }

        private static void UpdateDisplay(
            List<LocatorData> locators,
            LocatorData selected,
            bool selectedIsWaypoint,
            CameraBasis cam)
        {
            foreach (DisplayEntry entry in displayEntries.Values)
            {
                entry.Present = false;
                entry.Selected = false;
                entry.Routed = false;
            }

            foreach (LocatorData locator in locators)
            {
                if (!displayEntries.TryGetValue(locator.BlipId, out DisplayEntry entry))
                {
                    entry = new DisplayEntry();
                    displayEntries[locator.BlipId] = entry;
                }

                Vector2 target = GetScreenTarget(locator, cam);

                if (!entry.HasPos)
                {
                    entry.Pos = target;
                    entry.HasPos = true;
                }
                else
                {
                    entry.Pos = Vector2.Lerp(entry.Pos, target, PositionSmoothing);
                }

                entry.Locator = locator;
                entry.Present = true;

                bool isSelected = selected != null && locator.BlipId == selected.BlipId;
                entry.Selected = isSelected;
                entry.Routed = isSelected && selectedIsWaypoint;
            }
        }

        private static void StepDisplay()
        {
            float fadeStep = 1f / FadeFrames;
            float selectStep = 1f / SelectFrames;

            var finished = new List<int>();

            foreach (KeyValuePair<int, DisplayEntry> pair in displayEntries)
            {
                DisplayEntry entry = pair.Value;

                entry.Alpha = Approach(entry.Alpha, entry.Present ? 1f : 0f, fadeStep);
                entry.Select = Approach(entry.Select, entry.Present && entry.Selected ? 1f : 0f, selectStep);

                if (!entry.Present && entry.Alpha <= 0f)
                    finished.Add(pair.Key);
            }

            foreach (int key in finished)
                displayEntries.Remove(key);
        }

        private static void DrawDisplay()
        {
            foreach (DisplayEntry entry in displayEntries.Values)
            {
                if (entry.Alpha > 0f && entry.Select <= 0f)
                    DrawEntry(entry);
            }

            foreach (DisplayEntry entry in displayEntries.Values)
            {
                if (entry.Alpha > 0f && entry.Select > 0f)
                    DrawEntry(entry);
            }
        }

        private static void DrawEntry(DisplayEntry entry)
        {
            float alpha = entry.Alpha;
            float select = entry.Select;

            float iconScaleX = Lerp(IconScaleX, SelectedIconScaleX, select);
            float iconScaleY = Lerp(IconScaleY, SelectedIconScaleY, select);

            if (SelectedBackgroundGlyph >= 0 && select > 0f && !entry.Locator.IsMission)
            {
                DrawText(
                    entry.Pos.X + BackgroundOffsetX,
                    entry.Pos.Y + BackgroundOffsetY,
                    $"~BLIP_{SelectedBackgroundGlyph}~",
                    iconScaleX * BackgroundScale,
                    iconScaleY * BackgroundScale,
                    SelectGreenR,
                    SelectGreenG,
                    SelectGreenB,
                    ToByte(alpha * select));
            }

            DrawText(
                entry.Pos.X,
                entry.Pos.Y,
                $"~BLIP_{entry.Locator.BlipType}~",
                iconScaleX,
                iconScaleY,
                255,
                255,
                255,
                ToByte(alpha));

            float labelAlpha = alpha * select;
            if (labelAlpha <= 0f)
                return;

            uint labelByte = ToByte(labelAlpha);

            float labelX = entry.Pos.X + LabelOffsetX;
            float labelY = entry.Pos.Y + LabelOffsetY;

            DrawText(
                labelX,
                labelY,
                entry.Locator.Name,
                LabelScaleX,
                LabelScaleY,
                255,
                255,
                255,
                labelByte);

            float lineY = labelY + LabelLineStep;

            if (showDistance)
            {
                DrawText(
                    labelX,
                    lineY,
                    FormatDistance(entry.Locator.Distance),
                    DistanceScaleX,
                    DistanceScaleY,
                    DistanceR,
                    DistanceG,
                    DistanceB,
                    labelByte);

                lineY += LabelLineStep;
            }

            string prompt = entry.Routed ? ClearWaypointPrompt : SetWaypointPrompt;

            DrawText(
                labelX,
                lineY,
                prompt,
                PromptScaleX,
                PromptScaleY,
                255,
                255,
                255,
                labelByte);
        }

        private static Vector2 GetScreenTarget(LocatorData locator, CameraBasis cam)
        {
            Vector3 worldPos = locator.Position + new Vector3(0f, 0f, 2f);
            Vector3 delta = worldPos - cam.Position;

            if (delta.LengthSquared() < 0.0001f)
                return GetDirectionalPlacement(0f, 0f);

            Vector3 toTarget = Vector3.Normalize(delta);

            float dForward = Vector3.Dot(toTarget, cam.Forward);
            float dRight = Vector3.Dot(toTarget, cam.Right);
            float dUp = Vector3.Dot(toTarget, cam.Up);

            bool inFront = dForward > 0f;

            Vector2 screenPos = Vector2.Zero;
            bool projected =
                inFront &&
                MiscHelpers.TryGetScreenPosition(worldPos, out screenPos);

            bool onScreen =
                projected &&
                screenPos.X >= 0f && screenPos.X <= 1f &&
                screenPos.Y >= 0f && screenPos.Y <= 1f;

            if (onScreen)
                return screenPos;

            if (projected)
            {
                return new Vector2(
                    Clamp(screenPos.X, EdgeMinX, EdgeMaxX),
                    Clamp(screenPos.Y, EdgeMinY, EdgeMaxY));
            }

            return GetDirectionalPlacement(dRight, dUp);
        }

        private static Vector2 GetDirectionalPlacement(float dRight, float dUp)
        {
            Vector2 dir = new Vector2(dRight, -dUp);

            if (dir.LengthSquared() < 0.000001f)
                dir = new Vector2(0f, 1f);

            dir = Vector2.Normalize(dir);

            Vector2 center = new Vector2(
                (EdgeMinX + EdgeMaxX) * 0.5f,
                (EdgeMinY + EdgeMaxY) * 0.5f);

            float halfW = (EdgeMaxX - EdgeMinX) * 0.5f;
            float halfH = (EdgeMaxY - EdgeMinY) * 0.5f;

            float tx = dir.X != 0f ? halfW / Math.Abs(dir.X) : float.MaxValue;
            float ty = dir.Y != 0f ? halfH / Math.Abs(dir.Y) : float.MaxValue;
            float t = Math.Min(tx, ty);

            return center + dir * t;
        }

        private static float Clamp(float value, float min, float max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        private static float Lerp(float from, float to, float t)
        {
            return from + (to - from) * t;
        }

        private static float Approach(float current, float target, float step)
        {
            if (current < target)
                return Math.Min(current + step, target);

            return Math.Max(current - step, target);
        }

        private static uint ToByte(float value)
        {
            return (uint)(Clamp(value, 0f, 1f) * 255f);
        }

        private static string GetBlipLabel(int blipType, string fallback)
        {
            return BlipNames.TryGetValue(blipType, out string name) ? name : fallback;
        }

        private static void DrawText(
            float x,
            float y,
            string text,
            float scaleX,
            float scaleY,
            uint r = 255,
            uint g = 255,
            uint b = 255,
            uint a = 255)
        {
            SET_TEXT_FONT(0);
            SET_TEXT_SCALE(scaleX, scaleY);
            SET_TEXT_COLOUR(r, g, b, a);
            SET_TEXT_DROPSHADOW(true, 0, 0, 0, a);

            DISPLAY_TEXT_WITH_LITERAL_STRING(x, y, "STRING", text);
        }

        private static CameraBasis GetCameraBasis(NativeCamera cam)
        {
            Vector3 rot = cam.Rotation;

            float pitch = rot.X * DegToRad;
            float yaw = rot.Z * DegToRad;

            float cosPitch = (float)Math.Cos(pitch);

            Vector3 forward = Vector3.Normalize(new Vector3(
                -(float)Math.Sin(yaw) * cosPitch,
                (float)Math.Cos(yaw) * cosPitch,
                (float)Math.Sin(pitch)));

            Vector3 right = new Vector3(
                (float)Math.Cos(yaw),
                (float)Math.Sin(yaw),
                0f);

            Vector3 up = Vector3.Normalize(Vector3.Cross(right, forward));

            return new CameraBasis
            {
                Position = cam.Position,
                Forward = forward,
                Right = right,
                Up = up
            };
        }

        private static string FormatDistance(float distanceMeters)
        {
            float feet = distanceMeters * 3.28084f;

            if (feet < 1000f)
                return ((int)feet) + "ft";

            float miles = feet / 5280f;
            return miles.ToString("0.0") + "mi";
        }
    }
}
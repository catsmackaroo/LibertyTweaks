using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Native;
using System;
using System.Collections.Generic;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal static class Tagging
    {
        private const float DegToRad = (float)Math.PI / 180f;

        private static GameKey TagKey = GameKey.SoundHorn;

        private const string TagGlyph = "~BLIP_94~";

        private const string KeyboardKeyGlyph = "~INPUT_VEH_HORN~";
        private const string ControllerKeyGlyph = "~INPUT_NAV_UP~";

        private const float HeadHeight = 1.1f;

        private const float ArrowScaleX = 0.30f;
        private const float ArrowScaleY = 0.42f;

        private const float PromptX = 0.66f;
        private const float PromptY = 0.86f;
        private const float PromptScaleX = 0.22f;
        private const float PromptScaleY = 0.33f;

        private const float EdgeMinX = 0.03f;
        private const float EdgeMaxX = 0.97f;
        private const float EdgeMinY = 0.08f;
        private const float EdgeMaxY = 0.92f;

        private const float FadeFrames = 12f;
        private const float FocusFrames = 6f;
        private const float PositionSmoothing = 0.35f;

        private static bool enable;
        private static float maxDistance;
        private static float aimCosine;
        private static float baseAlpha;
        private static float tagGap;
        private static bool edgeAwareness;
        private static bool showPrompt;
        private static int untagHoldFrames;

        private static bool tagKeyWasDown;
        private static int heldPedHandle;
        private static int heldFrames;

        private static readonly Dictionary<int, TagEntry> tags = new Dictionary<int, TagEntry>();

        public static string Section { get; private set; }

        private class TagEntry
        {
            public Vector3 WorldHead;
            public Vector2 Pos;
            public bool HasPos;
            public bool Tagged;
            public float Alpha;  
            public float Focus;   
        }

        private struct CameraBasis
        {
            public Vector3 Position;
            public Vector3 Forward;
            public Vector3 Right;
            public Vector3 Up;
        }

        public static void Init(SettingsFile settings, string section)
        {
            Section = section;
            string name = "Enemy Tagging";

            enable = settings.GetBoolean(section, name, true);
            maxDistance = settings.GetFloat(section, $"{name} - Max Distance", 80f);

            float aimAngle = settings.GetFloat(section, $"{name} - Aim Angle", 12f);
            aimCosine = (float)Math.Cos(aimAngle * DegToRad);

            int alpha = settings.GetInteger(section, $"{name} - Alpha", 128);
            baseAlpha = Clamp(alpha / 255f, 0f, 1f);

            tagGap = settings.GetFloat(section, $"{name} - Gap", 0.04f);
            edgeAwareness = settings.GetBoolean(section, $"{name} - Edge Awareness", true);
            showPrompt = settings.GetBoolean(section, $"{name} - Prompt", true);

            float holdSeconds = settings.GetFloat(section, $"{name} - Untag Hold", 0.6f);
            untagHoldFrames = Math.Max(1, (int)(holdSeconds * 60f));

            if (enable)
                Main.Log("script initialized...");
        }

        public static void IngameStartup()
        {
            tags.Clear();
            tagKeyWasDown = false;
            heldPedHandle = 0;
            heldFrames = 0;
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (IS_USING_CONTROLLER())
                TagKey = GameKey.NavUp;


            bool hudVisible = IVMenuManager.HudOn && !IS_PAUSE_MENU_ACTIVE();

            if (!hudVisible)
            {
                tagKeyWasDown = false;
                heldPedHandle = 0;
                heldFrames = 0;
                return;
            }

            NativeCamera gameCam = NativeCamera.GetGameCam();
            if (gameCam == null)
                return;

            CameraBasis cam = GetCameraBasis(gameCam);

            RefreshTags();

            int aimed = FindAimedPed(cam);
            bool aimedTagged = aimed != 0 && IsTagged(aimed);

            bool keyDown = NativeControls.IsGameKeyPressed(0, TagKey);
            bool keyPressed = keyDown && !tagKeyWasDown;
            tagKeyWasDown = keyDown;

            if (!keyDown)
            {
                heldPedHandle = 0;
                heldFrames = 0;
            }
            else if (keyPressed && aimed != 0)
            {
                if (aimedTagged)
                {
                    heldPedHandle = aimed;
                    heldFrames = 0;
                }
                else
                {
                    SetTagged(aimed, true);
                }
            }
            else if (heldPedHandle != 0)
            {
                if (aimed != heldPedHandle)
                {
                    heldPedHandle = 0;
                    heldFrames = 0;
                }
                else
                {
                    heldFrames++;

                    if (heldFrames >= untagHoldFrames)
                    {
                        SetTagged(heldPedHandle, false);
                        heldPedHandle = 0;
                        heldFrames = 0;
                    }
                }
            }

            UpdateTags(cam);
            DrawTags(cam);

            if (showPrompt && aimed != 0)
                DrawPrompt(aimedTagged, heldPedHandle != 0 && heldPedHandle == aimed);
        }

        private static bool IsTagged(int pedHandle)
        {
            return tags.TryGetValue(pedHandle, out TagEntry entry) && entry.Tagged;
        }

        private static void SetTagged(int pedHandle, bool on)
        {
            TagEntry entry;

            if (!tags.TryGetValue(pedHandle, out entry))
            {
                if (!on)
                    return;

                if (!TryGetHeadPosition(pedHandle, out Vector3 head))
                    return;

                entry = new TagEntry { WorldHead = head };
                tags[pedHandle] = entry;
            }

            entry.Tagged = on;
        }

        private static void RefreshTags()
        {
            foreach (KeyValuePair<int, TagEntry> pair in tags)
            {
                TagEntry entry = pair.Value;

                if (!IsPedAlive(pair.Key))
                {
                    entry.Tagged = false;
                    continue;
                }

                if (TryGetHeadPosition(pair.Key, out Vector3 head))
                    entry.WorldHead = head;
            }
        }

        private static void UpdateTags(CameraBasis cam)
        {
            float fadeStep = 1f / FadeFrames;
            float focusStep = 1f / FocusFrames;
            float focusSpan = Math.Max(0.0001f, 1f - aimCosine);

            var finished = new List<int>();

            foreach (KeyValuePair<int, TagEntry> pair in tags)
            {
                TagEntry entry = pair.Value;

                Vector3 delta = entry.WorldHead - cam.Position;
                float distance = delta.Length();
                bool inRange = distance <= maxDistance;

                bool wantVisible = entry.Tagged && inRange;
                entry.Alpha = Approach(entry.Alpha, wantVisible ? 1f : 0f, fadeStep);

                float focusTarget = 0f;
                if (inRange && distance > 0.01f)
                {
                    float dot = Vector3.Dot(delta / distance, cam.Forward);
                    focusTarget = Clamp((dot - aimCosine) / focusSpan, 0f, 1f);
                }

                entry.Focus = Approach(entry.Focus, focusTarget, focusStep);

                if (!entry.Tagged && entry.Alpha <= 0f)
                    finished.Add(pair.Key);
            }

            foreach (int key in finished)
                tags.Remove(key);
        }

        private static void DrawTags(CameraBasis cam)
        {
            foreach (TagEntry entry in tags.Values)
            {
                if (entry.Alpha <= 0f)
                    continue;

                if (!TryGetTagPosition(entry.WorldHead, cam, out Vector2 target))
                    continue;

                if (!entry.HasPos)
                {
                    entry.Pos = target;
                    entry.HasPos = true;
                }
                else
                {
                    entry.Pos = Vector2.Lerp(entry.Pos, target, PositionSmoothing);
                }

                float alpha = entry.Alpha * Lerp(baseAlpha, 1f, entry.Focus);

                DrawGlyph(
                    entry.Pos.X,
                    entry.Pos.Y - tagGap,
                    TagGlyph,
                    ArrowScaleX,
                    ArrowScaleY,
                    ToByte(alpha),
                    true);
            }
        }

        private static void DrawPrompt(bool aimedTagged, bool holding)
        {
            string glyph = IS_USING_CONTROLLER() ? ControllerKeyGlyph : KeyboardKeyGlyph;

            if (!WeaponHelpers.IsPlayerAiming())
                return;

            string action;
            if (holding)
                action = "Removing Tag...";
            else if (aimedTagged)
                action = "Hold to Remove Tag";
            else
                action = "Tag";

            DrawGlyph(
                PromptX,
                PromptY,
                $"{glyph} {action}",
                PromptScaleX,
                PromptScaleY,
                255,
                false);
        }

        private static void DrawGlyph(float x, float y, string text, float scaleX, float scaleY, uint alpha, bool centre)
        {
            SET_TEXT_FONT(0);
            SET_TEXT_SCALE(scaleX, scaleY);
            SET_TEXT_CENTRE(centre);
            SET_TEXT_COLOUR(255, 255, 255, alpha);
            SET_TEXT_DROPSHADOW(true, 0, 0, 0, 255);

            DISPLAY_TEXT_WITH_LITERAL_STRING(x, y, "STRING", text);
        }

        private static bool TryGetTagPosition(Vector3 headPos, CameraBasis cam, out Vector2 pos)
        {
            pos = Vector2.Zero;

            Vector3 delta = headPos - cam.Position;
            float distance = delta.Length();

            if (distance < 0.01f)
                return false;

            Vector3 toTarget = delta / distance;

            float dForward = Vector3.Dot(toTarget, cam.Forward);
            float dRight = Vector3.Dot(toTarget, cam.Right);
            float dUp = Vector3.Dot(toTarget, cam.Up);

            Vector2 screen = Vector2.Zero;
            bool projected = dForward > 0f && MiscHelpers.TryGetScreenPosition(headPos, out screen);

            bool onScreen =
                projected &&
                screen.X >= 0f && screen.X <= 1f &&
                screen.Y >= 0f && screen.Y <= 1f;

            if (onScreen)
            {
                pos = screen;
                return true;
            }

            if (!edgeAwareness)
                return false;

            if (projected)
            {
                pos = new Vector2(
                    Clamp(screen.X, EdgeMinX, EdgeMaxX),
                    Clamp(screen.Y, EdgeMinY, EdgeMaxY));
                return true;
            }

            pos = GetDirectionalPlacement(dRight, dUp);
            return true;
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

        private static int FindAimedPed(CameraBasis cam)
        {
            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                int pedHandle = kvp.Value;

                if (!IsTaggable(pedHandle))
                    continue;

                if (WeaponHelpers.IsPlayerAiming())
                {
                    if (IS_PLAYER_FREE_AIMING_AT_CHAR(Main.PlayerIndex, pedHandle) ||
                    IS_PLAYER_TARGETTING_CHAR(Main.PlayerIndex, pedHandle))
                    {
                        return pedHandle;
                    }
                }
            }

            int best = 0;
            float bestDot = aimCosine;

            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                int pedHandle = kvp.Value;

                if (!IsTaggable(pedHandle))
                    continue;

                if (!TryGetHeadPosition(pedHandle, out Vector3 headPos))
                    continue;

                Vector3 delta = headPos - cam.Position;

                if (delta.LengthSquared() < 0.0001f)
                    continue;

                float dot = Vector3.Dot(Vector3.Normalize(delta), cam.Forward);

                if (dot >= bestDot)
                {
                    bestDot = dot;
                    best = pedHandle;
                }
            }

            return best;
        }

        private static bool IsTaggable(int pedHandle)
        {
            if (pedHandle == 0 || pedHandle == Main.PlayerHandle)
                return false;

            if (!IsPedAlive(pedHandle))
                return false;

            if (!TryGetHeadPosition(pedHandle, out Vector3 headPos))
                return false;

            return Vector3.Distance(Main.PlayerPos, headPos) <= maxDistance;
        }

        private static bool IsPedAlive(int pedHandle)
        {
            if (pedHandle == 0 || !DOES_CHAR_EXIST(pedHandle))
                return false;

            return !IS_CHAR_DEAD(pedHandle);
        }

        private static bool TryGetHeadPosition(int pedHandle, out Vector3 head)
        {
            head = Vector3.Zero;

            IVPed ped = NativeWorld.GetPedInstanceFromHandle(pedHandle);
            if (ped == null)
                return false;

            head = ped.Matrix.Pos + new Vector3(0f, 0f, HeadHeight);
            return true;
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
    }
}
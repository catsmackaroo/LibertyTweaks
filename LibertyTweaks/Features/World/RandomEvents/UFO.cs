using System;
using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System.Numerics;

namespace LibertyTweaks
{
    internal class UFO
    {
        private static bool enable;

        private static readonly int cube = 655935014;
        private static int objId = 0;
        private static readonly List<Vector3> locations = new List<Vector3>
        {
            new Vector3(1189.591f, 1366.345f, 16.569f),
            new Vector3(1577.317F, 856.825f, 89.708f),
            new Vector3(1582.072f, 30.498f, 1.291f),
            new Vector3(-1540.793f, 147.621f, 25.029f),
            new Vector3(-1074.722f, -670.890f, 5.722f),
            new Vector3(-2043.410f, -406.308f, 4.339f),
            new Vector3(427.176f, 2103.726f, 6.704f),
            new Vector3(109.802f, -277.622f, 14.738f),
        };

        private static readonly UIntPtr activeUfo = UIntPtr.Zero;
        private static float animationTime = 0f;
        private static readonly float animationSpeed = 0.2f; 
        private static readonly float fadeDuration = 5.0f;   
        private static float fade = 0f;             
        private static float beepTimer = 0f;
        private static float nextBeep = 1.0f;
        private static readonly Random rand = new Random();

        private static bool ufoGone = false;
        private static bool flyAwayStarted = false;
        private static float flyAwayTimer = 0f;
        private static readonly float flyAwayDuration = 14.0f; 

        private static bool ufoActive = false;
        private static float ufoLifetime = 0f;
        private static readonly float ufoAppearDuration = 25.0f; 

        private static Vector3? flyAwayStartPos = null;
        private static Vector3 flyAwayDirection = Vector3.Zero;
        private static Vector3 activeUfoBasePos;

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            UFO.Section = section;
            var name = "Random Events - UFOs";
            enable = settings.GetBoolean(section, $"{name}", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable || ufoGone)
                return;

            if (Main.Episode != (int)Episode.IV)
                return;
            GET_TIME_OF_DAY(out int hour, out _);
            var isNightTime = hour < 3 || hour > 22;
            if (!isNightTime)
                return;


            Vector3? ufoBasePos = null;

            if (!ufoActive)
            {
                foreach (var position in locations)
                {
                    if (Vector3.Distance(Main.PlayerPos, position) < 5.0f)
                    {
                        ufoBasePos = position;
                        activeUfoBasePos = position; 
                        ufoActive = true;
                        ufoLifetime = 0f;
                        fade = 0f; 

                        if (objId != 0)
                        {
                            MARK_OBJECT_AS_NO_LONGER_NEEDED(objId);
                            DELETE_OBJECT(ref objId);
                            objId = 0;
                        }
                        else
                        {
                            REQUEST_MODEL(cube);
                            CREATE_OBJECT(cube, Main.PlayerPos + new Vector3(0f, 0f, 10f), out objId, false);
                            SET_OBJECT_COLLISION(objId, false);
                            SET_OBJECT_VISIBLE(objId, false);
                            PLAY_SOUND_FROM_OBJECT(-1, "times_square_hum", objId);
                        }
                            
                        break;
                    }
                }
            }
            else
            {
                ufoBasePos = activeUfoBasePos; 
            }

            float deltaTime = 1f / 60f;

            if (flyAwayStarted)
            {
                flyAwayTimer += deltaTime;
                fade -= deltaTime / fadeDuration;
                if (fade < 0f) fade = 0f;

                if (ufoBasePos.HasValue && fade > 0.01f)
                {
                    animationTime += deltaTime * animationSpeed;

                    float minBlink = 0.85f;
                    float blink = (float)Math.Sin(animationTime * Main.GenerateRandomNumberFloat(20.0f, 40.0f)) * 0.5f + 0.5f;
                    blink = minBlink + (1f - minBlink) * blink;
                    float upDown = (float)Math.Sin(animationTime * 1.2f) * 8.0f;

                    if (flyAwayStartPos == null)
                    {
                        float anim = (float)Math.Sin(animationTime) * 0.5f + 0.5f;
                        float swoopDistance = 60f;
                        float yAnim = (float)Math.Sin(animationTime * 0.7f) * 20f; 
                        float xAnim = (anim - 0.5f) * swoopDistance;
                        float zAnim = 60f + upDown;
                        Vector3 swoopOffset = new Vector3(xAnim, yAnim, zAnim);
                        flyAwayStartPos = ufoBasePos.Value + swoopOffset;

                        double angle = rand.NextDouble() * Math.PI * 2.0;
                        flyAwayDirection = new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f);
                    }

                    float t = Math.Min(flyAwayTimer / flyAwayDuration, 1f);
                    float easedT = EaseOutCubic(t);
                    float flyAwayDistance = 120f * easedT;
                    Vector3 ufoPos = flyAwayStartPos.Value + flyAwayDirection * flyAwayDistance;
                    ufoPos.Z += upDown;

                    float intensity = 50f * fade * blink;
                    float volIntensity = 100f * fade * blink;
                    float intensity2 = 50f * fade * blink;
                    float volIntensity2 = 90f * fade * blink;
                    float intensity3 = 50f * fade * blink;
                    float volIntensity3 = 80f * fade * blink;
                    float intensity4 = 40f * fade * blink;
                    float volIntensity4 = 70f * fade * blink;

                    LightHelper.AddSpotLight(
                        ufoPos,
                        Main.PlayerPos,
                        System.Drawing.Color.Green,
                        intensity, 80f, 3f, 3f, volIntensity, 35f,
                        activeUfo
                    );
                    LightHelper.AddSpotLight(
                        ufoPos,
                        Main.PlayerPos,
                        System.Drawing.Color.DarkGreen,
                        intensity2, 80f, 8f, 8f, volIntensity2, 35f,
                        activeUfo
                    );
                    LightHelper.AddSpotLight(
                        ufoPos,
                        Main.PlayerPos,
                        System.Drawing.Color.White,
                        intensity3, 80f, 1f, 1f, volIntensity3, 35f,
                        activeUfo
                    );
                    LightHelper.AddSpotLight(
                        ufoPos,
                        Main.PlayerPos,
                        System.Drawing.Color.IndianRed,
                        intensity4, 80f, 0.25f, 0.25f, volIntensity4, 35f,
                        activeUfo
                    );

                    if (fade > 0.05)
                    {
                        float volume = 0.5f;
                        Vector3 soundPos = Vector3.Lerp(ufoPos, Main.PlayerPos, volume);
                        if (objId != 0)
                            SET_OBJECT_COORDINATES(objId, soundPos.X, soundPos.Y, soundPos.Z);
                    }
                    else
                    {
                        SET_OBJECT_COORDINATES(objId, 9999f, 9999f, 9999f);
                        //IVGame.ShowSubtitleMessage("test;");
                    }
                }

                if (flyAwayTimer >= flyAwayDuration && fade <= 0.01f)
                {
                    if (objId != 0)
                    {
                        DELETE_OBJECT(ref objId);
                        objId = 0;
                    }
                    ufoGone = true;
                    flyAwayStartPos = null;
                }

                return;
            }

            if (ufoActive && fade < 1f)
            {
                fade += deltaTime / fadeDuration;
                if (fade > 1f) fade = 1f;
            }

            if (fade > 0.01f && ufoBasePos.HasValue)
            {
                animationTime += deltaTime * animationSpeed;

                float minBlink = 0.85f;
                float blink = (float)Math.Sin(animationTime * Main.GenerateRandomNumberFloat(20.0f, 40.0f)) * 0.5f + 0.5f;
                blink = minBlink + (1f - minBlink) * blink;

                float upDown = (float)Math.Sin(animationTime * 1.2f) * 8.0f; 

                float anim = (float)Math.Sin(animationTime) * 0.5f + 0.5f; 
                float swoopDistance = 60f;
                float yAnim = (float)Math.Sin(animationTime * 0.7f) * 20f; 
                float xAnim = (anim - 0.5f) * swoopDistance;
                float zAnim = 60f + upDown;
                Vector3 swoopOffset = new Vector3(xAnim, yAnim, zAnim);
                Vector3 ufoPos = ufoBasePos.Value + swoopOffset;

                float intensity = 50f * fade * blink;
                float volIntensity = 100f * fade * blink;
                float intensity2 = 50f * fade * blink;
                float volIntensity2 = 90f * fade * blink;
                float intensity3 = 50f * fade * blink;
                float volIntensity3 = 80f * fade * blink;
                float intensity4 = 40f * fade * blink;
                float volIntensity4 = 70f * fade * blink;

                LightHelper.AddSpotLight(
                    ufoPos,
                    Main.PlayerPos,
                    System.Drawing.Color.Green,
                    intensity, 80f, 3f, 3f, volIntensity, 35f,
                    activeUfo
                );
                LightHelper.AddSpotLight(
                    ufoPos,
                    Main.PlayerPos,
                    System.Drawing.Color.DarkGreen,
                    intensity2, 80f, 8f, 8f, volIntensity2, 35f,
                    activeUfo
                );
                LightHelper.AddSpotLight(
                    ufoPos,
                    Main.PlayerPos,
                    System.Drawing.Color.White,
                    intensity3, 80f, 1f, 1f, volIntensity3, 35f,
                    activeUfo
                );
                LightHelper.AddSpotLight(
                    ufoPos,
                    Main.PlayerPos,
                    System.Drawing.Color.IndianRed,
                    intensity4, 80f, 0.25f, 0.25f, volIntensity4, 35f,
                    activeUfo
                );

                beepTimer += deltaTime;
                if (beepTimer >= nextBeep)
                {
                    float volume = 0.6f;
                    Vector3 soundPos = Vector3.Lerp(ufoPos, Main.PlayerPos, volume);
                    PLAY_SOUND_FROM_POSITION(-1, "beep_loop_env", soundPos);
                    beepTimer = 0f;
                    nextBeep = 0.7f + (float)rand.NextDouble() * 1.5f;
                }

                if (objId != 0)
                {
                    float volume = 0.8f;
                    Vector3 soundPos = Vector3.Lerp(ufoPos, Main.PlayerPos, volume);
                    SET_OBJECT_COORDINATES(objId, soundPos.X, soundPos.Y, soundPos.Z);
                }

                if (ufoActive)
                {
                    ufoLifetime += deltaTime;
                    if (ufoLifetime >= ufoAppearDuration && !flyAwayStarted)
                    {
                        flyAwayStarted = true;
                        flyAwayTimer = 0f;
                        flyAwayStartPos = null;
                    }
                }
            }
            else
            {
                beepTimer = 0f;
            }
        }

        private static float EaseOutCubic(float t)
        {
            return 1f - (float)Math.Pow(1f - t, 3);
        }
    }
}

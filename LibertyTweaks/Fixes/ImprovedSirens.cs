using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Linq;

namespace LibertyTweaks
{
    internal class ImprovedSirens
    {
        private static bool enable;
        private static bool enableLightMultiplierMethod;
        private static bool enableRealisticMethod;
        private static bool enableHorn;
        private static readonly Random rng = new Random();

        private static readonly SirenPattern[] AvailablePatterns = new SirenPattern[]
        {
            SirenPattern.DoubleFlash,
            SirenPattern.QuadFlash,
            SirenPattern.Alternating,
            SirenPattern.RapidStrobe
        };

        private static readonly HashSet<int> activeSirenCars = new HashSet<int>();

        private static readonly Dictionary<int, SirenPattern> carPatterns = new Dictionary<int, SirenPattern>();
        private static readonly Dictionary<int, SirenPattern> carHornPatterns = new Dictionary<int, SirenPattern>();
        private static readonly Dictionary<int, float> carHornTimers = new Dictionary<int, float>();
        private static readonly Dictionary<int, bool> carPrevHornActive = new Dictionary<int, bool>();

        private static float globalTimer = 0.0f;

        private enum SirenPattern
        {
            DoubleFlash,
            QuadFlash,
            Alternating,
            RapidStrobe,
            HornRapid
        }

        private static HashSet<uint> excludedModels = new HashSet<uint>();
        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            ImprovedSirens.Section = section;
            var name = "Improved Sirens";
            enable = settings.GetBoolean(section, $"{name}", true);
            enableLightMultiplierMethod = settings.GetBoolean(section, $"{name} - Light Multiplier", false);
            enableRealisticMethod = settings.GetBoolean(section, $"{name} - Light Blinking", false);
            enableHorn = settings.GetBoolean(section, $"{name} - NPCs Use Horn", true);

            string excludedRaw = settings.GetValue(section, $"{name} - Excluded Models", "");
            excludedModels = excludedRaw
                .Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => uint.TryParse(s, out uint id) ? id : 0)
                .Where(id => id != 0)
                .ToHashSet();

            Main.Log($"Excluded vehicles: {string.Join(", ", excludedModels)}");

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            float frameTime = NativeGame.FrameTime;
            globalTimer += frameTime;

            if (globalTimer > 10000.0f)
                globalTimer -= 10000.0f;

            int msTotal = (int)(globalTimer * 1000.0f);

            HashSet<int> currentTickSirenCars = new HashSet<int>();

            foreach (var kvp in PedAndVehicleHelper.VehHandles)
            {
                int car = kvp.Value;

                if (car == 0 || IS_CAR_DEAD(car))
                {
                    CleanupCar(car);
                    continue;
                }

                if (!IS_CAR_SIREN_ON(car))
                {
                    CleanupCar(car);
                    continue;
                }

                if (IsModelExcluded(car))
                    continue;

                currentTickSirenCars.Add(car);

                if (enableLightMultiplierMethod)
                {
                    if (!carPatterns.TryGetValue(car, out SirenPattern activePattern))
                    {
                        activePattern = AvailablePatterns[rng.Next(AvailablePatterns.Length)];
                        carPatterns[car] = activePattern;
                    }

                    GET_DRIVER_OF_CAR(car, out int driver);
                    bool isDriverValid = driver != 0 && driver != Main.PlayerHandle && !IS_CHAR_DEAD(driver);

                    if (!carHornTimers.TryGetValue(car, out float remainingHornTimer))
                    {
                        remainingHornTimer = 0.0f;
                    }

                    remainingHornTimer -= frameTime;

                    if (remainingHornTimer <= 0.0f)
                    {
                        if (enableHorn)
                        {
                            if (rng.NextDouble() < 0.2)
                            {
                                if (isDriverValid)
                                {
                                    SOUND_CAR_HORN(car, (uint)Main.GenerateRandomNumber(500, 5000));
                                    remainingHornTimer = (float)rng.Next(30, 60);
                                }
                            }
                            else
                            {
                                remainingHornTimer = (float)Main.GenerateRandomNumber(5, 10);
                            }
                        }
                    }

                    carHornTimers[car] = remainingHornTimer;

                    bool hornActive = isDriverValid && remainingHornTimer > 0.0f;

                    carPrevHornActive.TryGetValue(car, out bool prevHornActive);
                    if (!prevHornActive && hornActive)
                    {
                        carPatterns[car] = AvailablePatterns[rng.Next(AvailablePatterns.Length)];
                    }
                    carPrevHornActive[car] = hornActive;

                    SirenPattern patternToUse = carPatterns[car];

                    if (hornActive)
                    {
                        if (!carHornPatterns.ContainsKey(car))
                            carHornPatterns[car] = SirenPattern.HornRapid;

                        patternToUse = carHornPatterns[car];
                    }
                    else
                    {
                        carHornPatterns.Remove(car);
                    }

                    float pulse = 0.5f;
                    switch (patternToUse)
                    {
                        case SirenPattern.DoubleFlash:
                            {
                                int ms = msTotal % 1200;
                                pulse = ((ms < 200) || (ms >= 400 && ms < 600)) ? 1.5f : 0.5f;
                                break;
                            }
                        case SirenPattern.QuadFlash:
                            {
                                int ms = msTotal % 1600;
                                pulse = ((ms < 150) || (ms >= 300 && ms < 450) || (ms >= 600 && ms < 750) || (ms >= 900 && ms < 1050)) ? 1.5f : 0.5f;
                                break;
                            }
                        case SirenPattern.Alternating:
                            {
                                int ms = msTotal % 1000;
                                pulse = (ms < 500) ? 1.5f : 0.5f;
                                break;
                            }
                        case SirenPattern.RapidStrobe:
                            {
                                int ms = msTotal % 400;
                                pulse = (ms % 200 < 100) ? 1.5f : 0.5f;
                                break;
                            }
                        case SirenPattern.HornRapid:
                            {
                                int ms = msTotal % 300;
                                pulse = (ms < 100) ? 2.0f : 0.75f;
                                break;
                            }
                    }

                    SET_CAR_LIGHT_MULTIPLIER(car, pulse);
                }

                if (enableRealisticMethod)
                {
                    var veh = NativeWorld.GetVehicleInstanceFromHandle(car);
                    if (veh != null && veh.Exists() && veh.EngineHealth > 900 && !veh.IsDead())
                    {
                        int ms = msTotal % 1000;
                        bool leftOn = ms < 500;

                        var lights = veh.Lights;
                        if (lights != null && lights.Length >= 2)
                        {
                            lights[0] = (byte)(leftOn ? 0 : 1);
                            lights[1] = (byte)(leftOn ? 1 : 0);
                            veh.Lights = lights;
                        }
                    }
                }
            }

            var stoppedCars = activeSirenCars.Except(currentTickSirenCars).ToList();
            foreach (int car in stoppedCars)
            {
                ResetCarLights(car);
            }

            activeSirenCars.Clear();
            foreach (int car in currentTickSirenCars)
            {
                activeSirenCars.Add(car);
            }
        }

        private static bool IsModelExcluded(int vehHandle)
        {
            GET_CAR_MODEL(vehHandle, out uint model);
            return excludedModels.Contains(model);
        }

        private static void ResetCarLights(int car)
        {
            CleanupCar(car);

            if (car == 0 || !DOES_VEHICLE_EXIST(car))
                return;

            if (enableLightMultiplierMethod)
            {
                SET_CAR_LIGHT_MULTIPLIER(car, 1.0f);
            }

            if (enableRealisticMethod)
            {
                var veh = NativeWorld.GetVehicleInstanceFromHandle(car);
                if (veh != null && veh.Exists())
                {
                    var lights = veh.Lights;
                    if (lights != null && lights.Length >= 2)
                    {
                        lights[0] = 0;
                        lights[1] = 0;
                        veh.Lights = lights;
                    }
                }
            }
        }

        private static void CleanupCar(int car)
        {
            carPatterns.Remove(car);
            carHornPatterns.Remove(car);
            carHornTimers.Remove(car);
            carPrevHornActive.Remove(car);
        }
    }
}
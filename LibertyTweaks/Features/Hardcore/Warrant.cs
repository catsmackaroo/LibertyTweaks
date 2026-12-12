using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class Warrant
    {
        private static bool enable;
        private static bool enableForClothing;
        private static bool enableForVehicle;
        private static bool enableForStolenVehicles;

        private static float minWarrantDurationMinutes = 1440f;

        private enum ClothingRecognitionLevel
        {
            Clear,
            Suspicious,
            Wanted
        }

        private enum VehicleRecognitionLevel
        {
            Clear,
            Suspicious,
            Wanted
        }

        private static float clothingDetectionProgress = 0.0f;
        private static float vehicleDetectionProgress = 0.0f;

        private const float MIN_DETECTION_DIST = 3.0f;
        private const float MAX_DETECTION_DIST = 35.0f;
        private const float STOLEN_CAR_WITNESS_DIST = 35.0f;
        private const int STOLEN_CAR_WARRANT_CHANCE = 75;

        private static bool clothingWarrantIsActive = false;
        private static bool vehicleWarrantIsActive = false;

        private static int clothingWarrantWantedLevel = 2;
        private static int vehicleWarrantWantedLevel = 2;
        private static float clothingWarrantIssueTime = -1f;
        private static float vehicleWarrantIssueTime = -1f;

        private static int vehicleModel;
        private static int vehicleColor1;
        private static int vehicleColor2;
        private static int warrantVehicleHandle;

        private static uint clothingUpper;
        private static uint clothingUpperTexture;
        private static uint clothingLower;
        private static uint clothingLowerTexture;

        private static int _lastCarsStolenAmount;
        private static int _CurrentCarsStolenAmount;

        private static int _pendingWitnessHandle = 0;
        private static Vector3 _stolenLoc = Vector3.Zero;
        private static bool _stolenVehiclePending = false;
        private static bool _witnessReportedTheft = false;
        private static bool _seenByCopDirectly = false;
        private static int _stolenVehicleTimeoutTicks = 0;
        private static bool _pendingDispatchReport = false;
        private static int _dispatchReportTimeTicks = 0;
        private static int _pendingVehicleModel;
        private static int _pendingVehicleColor1;
        private static int _pendingVehicleColor2;
        private static int _pendingVehicleHandle;
        private static float _pendingIssueTime;

        private static float _frameTime;

        private static readonly float iconSizes = 1f;
        private static uint warrantStartsAtWantedLevel = 2;

        private static bool firstFrame = true;
        public static string Section { get; private set; }

        public static float GetGameTimeInMinutes()
        {
            GET_TIME_OF_DAY(out int hours, out int minutes);
            var dayOfWeek = GET_CURRENT_DAY_OF_WEEK();

            return (dayOfWeek * 24f * 60f) + (hours * 60f) + minutes;
        }

        private static float GetWarrantDurationInMinutes(int starLevel)
        {
            if (starLevel <= 2)
                return minWarrantDurationMinutes;
            if (starLevel <= 4)
                return minWarrantDurationMinutes * 2f;

            return minWarrantDurationMinutes * 3f;
        }

        public static void Init(SettingsFile settings, string section)
        {
            Warrant.Section = section;
            var name = "Police Warrants";
            enable = settings.GetBoolean(section, $"{name}", false);
            enableForClothing = settings.GetBoolean(section, $"{name} - Enable for Clothing", false);
            enableForVehicle = settings.GetBoolean(section, $"{name} - Enable for Vehicle", false);
            enableForStolenVehicles = settings.GetBoolean(section, $"{name} - Warrants From Stolen Vehicles", false);
            warrantStartsAtWantedLevel = (uint)settings.GetInteger(section, $"{name} - Start at Stars", 2);
            minWarrantDurationMinutes = settings.GetFloat(section, $"{name} - Min Warrant Duration Minutes", 1440f);

            if (enable)
            {
                Main.Log("script initialized...");
                Main.Log($"Clothing {enableForClothing} | Vehicle {enableForVehicle} | Stolen Vehicles {enableForStolenVehicles} | Min Duration: {minWarrantDurationMinutes}m");
            }
        }

        private static void Load()
        {
            var saveGame = Main.GetTheSaveGame();
            if (saveGame != null)
            {
                clothingWarrantIsActive = saveGame.GetBoolean("WarrantClothingActive", false);
                clothingUpper = (uint)saveGame.GetInteger("WarrantClothing1", 0);
                clothingUpperTexture = (uint)saveGame.GetInteger("WarrantClothing2", 0);
                clothingLower = (uint)saveGame.GetInteger("WarrantClothingTex1", 0);
                clothingLowerTexture = (uint)saveGame.GetInteger("WarrantClothingTex2", 0);
                clothingWarrantWantedLevel = saveGame.GetInteger("WarrantClothingStars", 2);
                clothingWarrantIssueTime = saveGame.GetFloat("WarrantClothingIssueTime", -1f);

                vehicleWarrantIsActive = saveGame.GetBoolean("WarrantVehicleActive", false);
                vehicleModel = saveGame.GetInteger("WarrantVehicleModel", 0);
                vehicleColor1 = saveGame.GetInteger("WarrantVehicleCol1", 0);
                vehicleColor2 = saveGame.GetInteger("WarrantVehicleCol2", 0);
                vehicleWarrantWantedLevel = saveGame.GetInteger("WarrantVehicleStars", 2);
                vehicleWarrantIssueTime = saveGame.GetFloat("WarrantVehicleIssueTime", -1f);
            }

            _lastCarsStolenAmount = GET_INT_STAT((int)eIntStatistic.STAT_CARS_STOLEN);
            _CurrentCarsStolenAmount = _lastCarsStolenAmount;
            Main.Log("Loaded warrant info");
            firstFrame = false;
        }

        private static void Save()
        {
            var saveGame = Main.GetTheSaveGame();
            if (saveGame != null)
            {
                saveGame.SetBoolean("WarrantClothingActive", clothingWarrantIsActive);
                saveGame.SetInteger("WarrantClothing1", (int)clothingUpper);
                saveGame.SetInteger("WarrantClothing2", (int)clothingUpperTexture);
                saveGame.SetInteger("WarrantClothingTex1", (int)clothingLower);
                saveGame.SetInteger("WarrantClothingTex2", (int)clothingLowerTexture);
                saveGame.SetInteger("WarrantClothingStars", (int)clothingWarrantWantedLevel);
                saveGame.SetFloat("WarrantClothingIssueTime", clothingWarrantIssueTime);

                saveGame.SetBoolean("WarrantVehicleActive", vehicleWarrantIsActive);
                saveGame.SetInteger("WarrantVehicleModel", vehicleModel);
                saveGame.SetInteger("WarrantVehicleCol1", vehicleColor1);
                saveGame.SetInteger("WarrantVehicleCol2", vehicleColor2);
                saveGame.SetInteger("WarrantVehicleStars", (int)vehicleWarrantWantedLevel);
                saveGame.SetFloat("WarrantVehicleIssueTime", vehicleWarrantIssueTime);
            }

            Main.Log("Saved warrant info");
        }

        public static void IngameStartup()
        {
            if (!enable)
                return;

            firstFrame = true;
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (firstFrame)
            {
                Load();
            }

            if (Main.GameSaved)
            {
                Save();
            }

            _frameTime = NativeGame.FrameTime;
            float currentTime = GetGameTimeInMinutes();

            _CurrentCarsStolenAmount = GET_INT_STAT((int)eIntStatistic.STAT_CARS_STOLEN);

            CheckStolenVehicles(currentTime);
            ProcessPendingDispatchReport();

            if (Main.PlayerWantedLevel >= warrantStartsAtWantedLevel)
            {
                if (clothingWarrantIsActive)
                {
                    clothingWarrantWantedLevel = Math.Max(clothingWarrantWantedLevel, Main.PlayerWantedLevel);
                    clothingWarrantIssueTime = currentTime;
                }

                if (vehicleWarrantIsActive)
                {
                    vehicleWarrantWantedLevel = Math.Max(vehicleWarrantWantedLevel, Main.PlayerWantedLevel);
                    vehicleWarrantIssueTime = currentTime;
                }
            }

            if (ShouldWarrantBeIssuedForClothing() && !clothingWarrantIsActive)
            {
                clothingUpper = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, MiscHelpers.PedComponents.Torso);
                clothingUpperTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, MiscHelpers.PedComponents.Torso);
                clothingLower = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, MiscHelpers.PedComponents.Legs);
                clothingLowerTexture = GET_CHAR_TEXTURE_VARIATION(Main.PlayerHandle, MiscHelpers.PedComponents.Legs);

                clothingWarrantWantedLevel = Main.PlayerWantedLevel;
                clothingWarrantIssueTime = currentTime;
                clothingWarrantIsActive = true;
                clothingDetectionProgress = 0.0f;

                Main.Log($"Clothing warrant issued at {clothingWarrantWantedLevel} stars.");
            }

            if (ShouldWarrantBeIssuedForVehicle())
            {
                int currentHandle = Main.PlayerVehicle.GetHandle();

                if (!vehicleWarrantIsActive || currentHandle != warrantVehicleHandle)
                {
                    vehicleModel = Main.PlayerVehicle.ModelIndex;
                    vehicleColor1 = Main.PlayerVehicle.PrimaryColor;
                    vehicleColor2 = Main.PlayerVehicle.SecondaryColor;
                    warrantVehicleHandle = currentHandle;

                    vehicleWarrantWantedLevel = Main.PlayerWantedLevel;
                    vehicleWarrantIssueTime = currentTime;
                    vehicleWarrantIsActive = true;

                    Main.Log($"Vehicle warrant issued/replaced at {vehicleWarrantWantedLevel} stars.");
                }
            }

            CheckWarrantExpirations(currentTime);

            if (Main.PlayerPed.Dead || Main.HasBeenArrested)
            {
                ClearWarrantClothing();
                ClearWarrantVehicle();
                _pendingDispatchReport = false;
                _stolenVehiclePending = false;
            }

            CheckClothingWarrantClear();
            CheckClothingRecognition();

            if (Main.PlayerPed.IsInVehicle())
            {
                CheckVehicleRecognition();
                CheckVehicleWarrantClear();
            }
            else
            {
                vehicleDetectionProgress = 0.0f;
            }

            HandleIcons();
        }

        private static void CheckStolenVehicles(float currentTime)
        {
            if (Main.PlayerWantedLevel >= 2 || vehicleWarrantIsActive)
            {
                _stolenVehiclePending = false;
                _pendingDispatchReport = false;
                _lastCarsStolenAmount = _CurrentCarsStolenAmount;
                return;
            }

            if (HasPlayerStolenCar())
            {
                if (enableForStolenVehicles)
                {
                    _stolenVehiclePending = true;
                    _seenByCopDirectly = PlayerHelper.IsPlayerSeenByPolice();
                    _witnessReportedTheft = _seenByCopDirectly || TryRollWitnessReport(out _pendingWitnessHandle);
                    _stolenVehicleTimeoutTicks = Environment.TickCount + 8000;
                }

                _lastCarsStolenAmount = _CurrentCarsStolenAmount;
            }

            if (_stolenVehiclePending)
            {
                if (Environment.TickCount > _stolenVehicleTimeoutTicks || IS_CHAR_DEAD(Main.PlayerHandle))
                {
                    _stolenVehiclePending = false;
                    _witnessReportedTheft = false;
                    _seenByCopDirectly = false;
                    _pendingWitnessHandle = 0;
                    return;
                }

                if (!_witnessReportedTheft && TryRollWitnessReport(out _pendingWitnessHandle))
                {
                    _witnessReportedTheft = true;
                    if (PlayerHelper.IsPlayerSeenByPolice())
                        _seenByCopDirectly = true;
                }

                if (Main.PlayerPed.IsInVehicle() && Main.PlayerVehicle != null)
                {
                    if (_witnessReportedTheft)
                    {
                        if (_seenByCopDirectly)
                        {
                            if (Main.PlayerWantedLevel <= 1)
                            {
                                ApplyVehicleWarrant(
                                    Main.PlayerVehicle.ModelIndex,
                                    Main.PlayerVehicle.PrimaryColor,
                                    Main.PlayerVehicle.SecondaryColor,
                                    Main.PlayerVehicle.GetHandle(),
                                    currentTime);

                                Main.TryShowMessage("Police have spotted you in a stolen vehicle!");

                                ALTER_WANTED_LEVEL(Main.PlayerIndex, 1);
                                APPLY_WANTED_LEVEL_CHANGE_NOW(Main.PlayerIndex);
                            }
                        }
                        else
                        {
                            int randomDelayMs = Main.GenerateRandomNumber(15000, 30000);

                            _pendingVehicleModel = Main.PlayerVehicle.ModelIndex;
                            _pendingVehicleColor1 = Main.PlayerVehicle.PrimaryColor;
                            _pendingVehicleColor2 = Main.PlayerVehicle.SecondaryColor;
                            _pendingVehicleHandle = Main.PlayerVehicle.GetHandle();
                            _pendingIssueTime = currentTime;
                            _dispatchReportTimeTicks = Environment.TickCount + randomDelayMs;
                            _pendingDispatchReport = true;
                        }
                    }

                    _stolenVehiclePending = false;
                    _witnessReportedTheft = false;
                    _seenByCopDirectly = false;
                }
            }
        }

        private static void ProcessPendingDispatchReport()
        {
            if (!_pendingDispatchReport)
                return;

            if (Main.PlayerWantedLevel >= 2 || vehicleWarrantIsActive)
            {
                _pendingDispatchReport = false;
                _pendingWitnessHandle = 0;
                return;
            }

            if (Environment.TickCount >= _dispatchReportTimeTicks)
            {
                if (_pendingWitnessHandle != 0 && DOES_CHAR_EXIST(_pendingWitnessHandle))
                {
                    if (IS_CHAR_DEAD(_pendingWitnessHandle))
                    {
                        Main.Log("Pending stolen vehicle report cancelled: Witness was killed.");
                        _pendingDispatchReport = false;
                        _pendingWitnessHandle = 0;
                        return;
                    }
                }

                ApplyVehicleWarrant(
                    _pendingVehicleModel,
                    _pendingVehicleColor1,
                    _pendingVehicleColor2,
                    _pendingVehicleHandle,
                    _pendingIssueTime);

                if (!TutorialManager.IsTutorialShown("WarrantsStolenVehicle"))
                {
                    TutorialManager.TryShowTutorial(
                        "WarrantsStolenVehicle",
                        "A witness may report stolen vehicles to the police if they see you. Avoid committing crimes in sight of civilians or officers.",
                        requireOnFoot: false,
                        allowOnMission: true
                    );
                }
                else
                {
                    Main.TryShowMessage("A witness has reported this vehicle as stolen.");
                }

                if (_stolenLoc != Vector3.Zero)
                {
                    GET_CURRENT_BASIC_POLICE_CAR_MODEL(out uint model);
                    CREATE_EMERGENCY_SERVICES_CAR_THEN_WALK(model, _stolenLoc);
                }
                Main.Log($"Delayed stolen vehicle warrant issued for model {_pendingVehicleModel}.");

                _pendingDispatchReport = false;
                _pendingWitnessHandle = 0;
            }
        }

        private static void ApplyVehicleWarrant(int model, int col1, int col2, int handle, float time)
        {
            vehicleModel = model;
            vehicleColor1 = col1;
            vehicleColor2 = col2;
            warrantVehicleHandle = handle;

            vehicleWarrantWantedLevel = (int)warrantStartsAtWantedLevel;
            vehicleWarrantIssueTime = time;
            vehicleWarrantIsActive = true;
        }

        private static bool TryRollWitnessReport(out int witnessHandle)
        {
            witnessHandle = 0;

            if (PlayerHelper.IsPlayerSeenByPolice())
                return true;

            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                int pedHandle = kvp.Value;

                if (pedHandle == Main.PlayerHandle)
                    continue;

                IVPed pedPed = NativeWorld.GetPedInstanceFromHandle(pedHandle);

                if (pedPed == null || IS_CHAR_DEAD(pedHandle))
                    continue;

                GET_PED_TYPE(pedHandle, out uint pedType);

                if (PedAndVehicleHelper.AnyGang.Contains(pedType))
                    continue;

                float dist = Vector3.Distance(Main.PlayerPos, pedPed.Matrix.Pos);
                if (dist > STOLEN_CAR_WITNESS_DIST)
                    continue;

                bool sawTheft = false;

                if (pedPed.IsInVehicle() && Main.IsPlayerInCarProper)
                {
                    GET_CAR_CHAR_IS_USING(pedHandle, out int vHandle);
                    IVVehicle witnessCar = NativeWorld.GetVehicleInstanceFromHandle(vHandle);

                    if (witnessCar != null && Main.PlayerVehicle != null && IVVehicleExtensions.CanVehicleSeeVehicle(witnessCar, Main.PlayerVehicle.GetHandle()))
                    {
                        _stolenLoc = witnessCar.Matrix.Pos;
                        sawTheft = true;
                    }
                }
                else if (MiscHelpers.CanCharSeeChar(pedPed, Main.PlayerHandle))
                {
                    _TASK_USE_MOBILE_PHONE_TIMED(pedHandle, 15000);
                    sawTheft = true;
                }

                if (sawTheft && Main.GenerateRandomNumber(0, 99) < STOLEN_CAR_WARRANT_CHANCE)
                {
                    witnessHandle = pedHandle;
                    return true;
                }
            }

            return false;
        }

        private static bool HasPlayerStolenCar()
        {
            return _CurrentCarsStolenAmount > _lastCarsStolenAmount;
        }

        private static void CheckWarrantExpirations(float currentTime)
        {
            const float totalWeeklyMinutes = 7f * 24f * 60f;

            if (clothingWarrantIsActive && clothingWarrantIssueTime >= 0f)
            {
                float elapsed = currentTime - clothingWarrantIssueTime;
                if (elapsed < 0f) elapsed += totalWeeklyMinutes;

                if (elapsed >= GetWarrantDurationInMinutes(clothingWarrantWantedLevel))
                {
                    ClearWarrantClothing();
                    Main.TryShowMessage("Your clothing warrant has been cleared.");
                    Main.Log("Clothing warrant expired naturally.");
                }
            }

            if (vehicleWarrantIsActive && vehicleWarrantIssueTime >= 0f)
            {
                float elapsed = currentTime - vehicleWarrantIssueTime;
                if (elapsed < 0f) elapsed += totalWeeklyMinutes;

                if (elapsed >= GetWarrantDurationInMinutes(vehicleWarrantWantedLevel))
                {
                    ClearWarrantVehicle();
                    Main.TryShowMessage("Your vehicle warrant has been cleared.");
                    Main.Log("Vehicle warrant expired naturally.");
                }
            }
        }

        private static float GetDistanceToClosestObservingCop()
        {
            if (PlayerHelper.copsSeeingPlayer == null || PlayerHelper.copsSeeingPlayer.Count == 0)
                return float.MaxValue;

            float minDistance = float.MaxValue;

            foreach (IVPed copPed in PlayerHelper.copsSeeingPlayer)
            {
                if (copPed != null && !IS_CHAR_DEAD(copPed.GetHandle()))
                {
                    float dist = Vector3.Distance(Main.PlayerPos, copPed.Matrix.Pos);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                    }
                }
            }

            return minDistance;
        }

        private static float GetDynamicFillRate(float distance, double baseRecognitionTime)
        {
            float clampedDist = Math.Max(MIN_DETECTION_DIST, Math.Min(MAX_DETECTION_DIST, distance));
            float distanceFactor = 1.0f - ((clampedDist - MIN_DETECTION_DIST) / (MAX_DETECTION_DIST - MIN_DETECTION_DIST));
            float speedMultiplier = 1.0f + (distanceFactor * 2.0f);

            return (float)(1.0 / baseRecognitionTime) * speedMultiplier;
        }

        private static void ClearWarrantClothing()
        {
            clothingUpper = 0;
            clothingUpperTexture = 0;
            clothingLower = 0;
            clothingLowerTexture = 0;

            clothingWarrantWantedLevel = 2;
            clothingWarrantIssueTime = -1f;
            clothingDetectionProgress = 0.0f;
            clothingWarrantIsActive = false;
        }

        private static void ClearWarrantVehicle()
        {
            vehicleModel = 0;
            vehicleColor1 = 0;
            vehicleColor2 = 0;

            vehicleWarrantWantedLevel = 2;
            vehicleWarrantIssueTime = -1f;
            vehicleDetectionProgress = 0.0f;
            vehicleWarrantIsActive = false;
        }

        private static void CheckClothingWarrantClear()
        {
            if (!clothingWarrantIsActive)
                return;

            if (GetClothingRecognitionLevel() != ClothingRecognitionLevel.Clear)
                return;

            ClearWarrantClothing();
            Main.Log("Clothing warrant cleared.");
        }

        private const float VEHICLE_WARRANT_COOLOFF_SECONDS = 30f;
        private static float _vehicleCooloffTimer = 0f;
        private static void CheckVehicleWarrantClear()
        {
            if (!vehicleWarrantIsActive)
            {
                _vehicleCooloffTimer = 0f;
                return;
            }

            bool unrecognized = GetVehicleRecognitionLevel() == VehicleRecognitionLevel.Clear;
            bool beingSeen = PlayerHelper.IsPlayerSeenByPolice();

            if (!unrecognized || beingSeen)
            {
                _vehicleCooloffTimer = 0f;
                return;
            }

            _vehicleCooloffTimer += _frameTime;

            if (_vehicleCooloffTimer >= VEHICLE_WARRANT_COOLOFF_SECONDS)
            {
                ClearWarrantVehicle();
                Main.TryShowMessage("Your vehicle warrant has been cleared.");
                Main.Log("Vehicle warrant cleared after cool-off.");
                _vehicleCooloffTimer = 0f;
            }
        }

        private static bool ShouldWarrantBeIssuedForClothing()
        {
            if (!enableForClothing)
                return false;

            if (Main.PlayerWantedLevel < warrantStartsAtWantedLevel)
                return false;

            if (!PlayerHelper.IsPlayerSeenByPolice())
                return false;

            return true;
        }

        private static bool ShouldWarrantBeIssuedForVehicle()
        {
            if (!enableForVehicle)
                return false;

            if (!Main.PlayerPed.IsInVehicle())
                return false;

            if (Main.PlayerWantedLevel < warrantStartsAtWantedLevel)
                return false;

            if (PLAYER_HAS_FLASHING_STARS_ABOUT_TO_DROP(Main.PlayerIndex) || PLAYER_HAS_GREYED_OUT_STARS(Main.PlayerIndex))
                return false;

            if (!PlayerHelper.IsPlayerSeenByPolice())
                return false;

            if (Main.PlayerVehicle != null && Main.PlayerVehicle.GetHandle() != 0)
            {
                return true;
            }

            return false;
        }

        private static double GetClothingRecognitionTime()
        {
            double baseTime;

            switch (GetClothingRecognitionLevel())
            {
                case ClothingRecognitionLevel.Wanted:
                    baseTime = 8;
                    break;

                case ClothingRecognitionLevel.Suspicious:
                    baseTime = 12;
                    break;

                default:
                    return double.MaxValue;
            }

            double recognitionTime = baseTime * PlayerHelper.GetEnvironmentalVisibilityMultiplier();

            if (IsPlayerWearingMask())
            {
                recognitionTime *= 3.0;
            }

            return recognitionTime;
        }

        private static double GetVehicleRecognitionTime()
        {
            double baseTime;

            switch (GetVehicleRecognitionLevel())
            {
                case VehicleRecognitionLevel.Wanted:
                    baseTime = 3;
                    break;

                case VehicleRecognitionLevel.Suspicious:
                    baseTime = 8;
                    break;

                default:
                    return double.MaxValue;
            }

            return baseTime * PlayerHelper.GetEnvironmentalVisibilityMultiplier();
        }

        private static ClothingRecognitionLevel GetClothingRecognitionLevel()
        {
            uint currUpper = GET_CHAR_DRAWABLE_VARIATION(
                Main.PlayerHandle,
                MiscHelpers.PedComponents.Torso);

            uint currUpperTex = GET_CHAR_TEXTURE_VARIATION(
                Main.PlayerHandle,
                MiscHelpers.PedComponents.Torso);

            uint currLower = GET_CHAR_DRAWABLE_VARIATION(
                Main.PlayerHandle,
                MiscHelpers.PedComponents.Legs);

            uint currLowerTex = GET_CHAR_TEXTURE_VARIATION(
                Main.PlayerHandle,
                MiscHelpers.PedComponents.Legs);

            bool upperMatch =
                currUpper == clothingUpper &&
                currUpperTex == clothingUpperTexture;

            bool lowerMatch =
                currLower == clothingLower &&
                currLowerTex == clothingLowerTexture;

            if (upperMatch && lowerMatch)
                return ClothingRecognitionLevel.Wanted;

            if (upperMatch || lowerMatch)
                return ClothingRecognitionLevel.Suspicious;

            return ClothingRecognitionLevel.Clear;
        }

        private const float VEHICLE_REPAINT_MAX_DIST = 12f;
        private static VehicleRecognitionLevel GetVehicleRecognitionLevel()
        {
            if (!Main.PlayerPed.IsInVehicle() || Main.PlayerVehicle == null)
                return VehicleRecognitionLevel.Clear;

            var vehicle = Main.PlayerVehicle;

            bool sameModel = vehicle.ModelIndex == vehicleModel;
            bool color1Match = vehicle.PrimaryColor == vehicleColor1;
            bool color2Match = vehicle.SecondaryColor == vehicleColor2;

            if (!sameModel)
                return VehicleRecognitionLevel.Clear;

            if (color1Match && color2Match)
                return VehicleRecognitionLevel.Wanted;

            if (color1Match || color2Match)
                return VehicleRecognitionLevel.Suspicious;

            return GetDistanceToClosestObservingCop() <= VEHICLE_REPAINT_MAX_DIST
                ? VehicleRecognitionLevel.Suspicious
                : VehicleRecognitionLevel.Clear;
        }

        private static int _lastCopTaskTime = 0;
        private static void CheckClothingRecognition()
        {
            if (!clothingWarrantIsActive)
            {
                clothingDetectionProgress = 0.0f;
                return;
            }

            if (Main.PlayerWantedLevel > 0 || GetClothingRecognitionLevel() == ClothingRecognitionLevel.Clear)
            {
                clothingDetectionProgress = 0.0f;
                return;
            }

            if (!PlayerHelper.IsPlayerSeenByPolice())
            {
                clothingDetectionProgress = Math.Max(0.0f, clothingDetectionProgress - (0.5f * _frameTime));
                return;
            }

            if (Environment.TickCount > _lastCopTaskTime + 3000)
            {
                MakeObservingCopsInvestigatePlayer();
                _lastCopTaskTime = Environment.TickCount;
            }

            float distance = GetDistanceToClosestObservingCop();
            if (distance < MAX_DETECTION_DIST)
            {
                double baseTime = GetClothingRecognitionTime();
                float fillRate = GetDynamicFillRate(distance, baseTime);

                clothingDetectionProgress += fillRate * _frameTime;

                if (clothingDetectionProgress >= 1.0f)
                {
                    HandlePlayerBecomingWanted();
                    clothingDetectionProgress = 0.0f;
                }
            }
            else
            {
                clothingDetectionProgress = Math.Max(0.0f, clothingDetectionProgress - (0.5f * _frameTime));
            }
        }

        private static void CheckVehicleRecognition()
        {
            if (!vehicleWarrantIsActive || !Main.PlayerPed.IsInVehicle())
            {
                vehicleDetectionProgress = 0.0f;
                return;
            }

            if (Main.PlayerWantedLevel > 0 || GetVehicleRecognitionLevel() == VehicleRecognitionLevel.Clear)
            {
                vehicleDetectionProgress = 0.0f;
                return;
            }

            if (!PlayerHelper.IsPlayerSeenByPolice())
            {
                vehicleDetectionProgress = Math.Max(0.0f, vehicleDetectionProgress - (0.5f * _frameTime));
                return;
            }

            if (Environment.TickCount > _lastCopTaskTime + 3000)
            {
                MakeObservingCopsInvestigatePlayer();
                _lastCopTaskTime = Environment.TickCount;
            }

            float distance = GetDistanceToClosestObservingCop();

            if (distance < MAX_DETECTION_DIST)
            {
                double baseTime = GetVehicleRecognitionTime();
                float fillRate = GetDynamicFillRate(distance, baseTime);

                vehicleDetectionProgress += fillRate * _frameTime;

                if (vehicleDetectionProgress >= 1.0f)
                {
                    HandleVehicleRecognition();
                    vehicleDetectionProgress = 0.0f;
                }
            }
            else
            {
                vehicleDetectionProgress = Math.Max(0.0f, vehicleDetectionProgress - (0.5f * _frameTime));
            }
        }

        private static void HandlePlayerBecomingWanted()
        {
            uint fullWantedStars = (uint)Math.Floor(clothingWarrantWantedLevel * (2.0 / 3.0));
            uint wantedLevel;

            switch (GetClothingRecognitionLevel())
            {
                case ClothingRecognitionLevel.Wanted:
                    wantedLevel = Math.Max(1, fullWantedStars);
                    break;

                case ClothingRecognitionLevel.Suspicious:
                    wantedLevel = Math.Max(1, fullWantedStars - 1);
                    break;

                default:
                    return;
            }

            if (Main.PlayerWantedLevel < wantedLevel)
            {
                ALTER_WANTED_LEVEL(Main.PlayerIndex, wantedLevel);
                APPLY_WANTED_LEVEL_CHANGE_NOW(Main.PlayerIndex);

                Main.Log($"Player recognized from clothing warrant. Granted {wantedLevel} stars.");
            }
        }

        private static void HandleVehicleRecognition()
        {
            uint fullWantedStars = (uint)Math.Floor(vehicleWarrantWantedLevel * (2.0 / 3.0));
            uint wantedLevel;

            switch (GetVehicleRecognitionLevel())
            {
                case VehicleRecognitionLevel.Wanted:
                    wantedLevel = Math.Max(1, fullWantedStars);
                    break;

                case VehicleRecognitionLevel.Suspicious:
                    wantedLevel = Math.Max(1, fullWantedStars - 1);
                    break;

                default:
                    return;
            }

            if (Main.PlayerWantedLevel < wantedLevel)
            {
                ALTER_WANTED_LEVEL(Main.PlayerIndex, wantedLevel);
                APPLY_WANTED_LEVEL_CHANGE_NOW(Main.PlayerIndex);

                Main.Log($"Player recognized from vehicle warrant. Granted {wantedLevel} stars.");
            }
        }

        private static void MakeObservingCopsInvestigatePlayer()
        {
            if (Main.PlayerWantedLevel > 0)
                return;

            if (PlayerHelper.copsSeeingPlayer == null || PlayerHelper.copsSeeingPlayer.Count == 0)
                return;

            foreach (IVPed copPed in PlayerHelper.copsSeeingPlayer)
            {
                if (copPed != null && !IS_CHAR_DEAD(copPed.GetHandle()))
                {
                    if (IS_CHAR_IN_ANY_CAR(copPed.GetHandle()))
                        continue;

                    _TASK_GOTO_CHAR_OFFSET(copPed.GetHandle(), Main.PlayerHandle, 99999999, 0f, 0f);
                }
            }
        }

        private const float ICON_POS_X = 0.1725f;
        private const float ICON_POS_Y = 0.795f;
        private const float ICON_HEIGHT = 0.032f;
        private const float CIRCLE_GLYPH_SCALE = 0.74f;
        private const float VEHICLE_GLYPH_SCALE = 0.64f;

        private struct HudColor
        {
            public int R, G, B, A;

            public HudColor(int r, int g, int b, int a = 255)
            {
                R = r;
                G = g;
                B = b;
                A = a;
            }
        }

        private static readonly HudColor ColIdleBack = new HudColor(80, 80, 80, 255);
        private static readonly HudColor ColIdleGlyph = new HudColor(0, 0, 0, 255);
        private static readonly HudColor ColWatchStart = new HudColor(255, 200, 0, 255);
        private static readonly HudColor ColWatchGlyph = new HudColor(20, 20, 20, 255);
        private static readonly HudColor ColRed = new HudColor(235, 35, 35, 255);
        private static readonly HudColor ColBlue = new HudColor(40, 110, 255, 255);

        private static float _screenAspect = 0f;

        private static int TXD = 0;
        private static void HandleIcons()
        {
            if (!IVMenuManager.HudOn)
                return;

            GET_CINEMATIC_CAM(out int cam);
            if (cam != 0)
                return;

            if (MiscHelpers.IsCutscene())
                return;

            if (!IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
                return;

            if (IS_CHAR_DEAD(Main.PlayerHandle))
                return;

            if (ImprovedWardrobe.wardrobeActive)
                return;

            if (ImprovedWardrobeClothesVanStore.storeActive)
                return;

            if (PNSOverhaul.CustomsMenuOpened)
                return;

            if (TXD == 0)
            {
                TXD = LOAD_TXD("network");
            }

            if (vehicleWarrantIsActive &&
                GetVehicleRecognitionLevel() != VehicleRecognitionLevel.Clear)
            {
                DrawWarrantIcon("ICON_W_CAR_STOLEN", vehicleDetectionProgress, true);
                return;
            }

            if (clothingWarrantIsActive)
            {
                DrawWarrantIcon("ICON_W_PLAYER", clothingDetectionProgress, false);
                return;
            }

            if (IsPlayerWearingMask())
            {
                DrawWarrantIcon("ICON_W_CRIMINAL", clothingDetectionProgress, false);

                if (!TutorialManager.IsTutorialShown("WarrantsMask"))
                {
                    TutorialManager.TryShowTutorial(
                        "WarrantsMask",
                        "You're wearing a mask. While wearing a mask, it is harder for you to obtain a warrant.",
                        requireOnFoot: false,
                        allowOnMission: true
                    );
                }
                return;
            }
        }
        private static void DrawWarrantIcon(string glyphName, float detectionProgress, bool isVehicle)
        {
            if (TXD == 0)
                return;

            uint glyphTex = (uint)GET_TEXTURE_FROM_STREAMED_TXD("network", glyphName);
            uint badgeTex = (uint)GET_TEXTURE_FROM_STREAMED_TXD("blips", "radar_level");

            if (glyphTex == 0 || badgeTex == 0)
                return;

            HudColor back = ColIdleBack;
            HudColor front = ColIdleGlyph;

            bool beingWatched = PlayerHelper.copsSeeingPlayer != null && PlayerHelper.copsSeeingPlayer.Count > 0;
            bool wanted = Main.PlayerWantedLevel > 0 && !PLAYER_HAS_GREYED_OUT_STARS(Main.PlayerIndex);

            if (wanted)
            {
                bool blueBadge = IsWarrantFlashing();
                back = blueBadge ? ColBlue : ColRed;
            }
            else if (beingWatched)
            {
                back = LerpColor(ColWatchStart, ColRed, detectionProgress);
                front = ColWatchGlyph;
            }

            float aspect = GetScreenAspect();
            float h = ICON_HEIGHT * iconSizes;
            float w = h / aspect;

            float bgScale = 0.92f;
            DrawTinted(badgeTex, ICON_POS_X, ICON_POS_Y, w * bgScale, h * bgScale, back);

            float glyphScale = isVehicle ? VEHICLE_GLYPH_SCALE : CIRCLE_GLYPH_SCALE;
            float gh = h * glyphScale;
            float gw = gh / aspect;

            DrawTinted(glyphTex, ICON_POS_X, ICON_POS_Y, gw, gh, front);
        }
        private static void DrawTinted(uint texture, float x, float y, float width, float height, HudColor c)
        {
            DRAW_SPRITE(texture, x, y, width, height, 0.0f, c.R, c.G, c.B, c.A);
        }
        private static HudColor LerpColor(HudColor a, HudColor b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));

            return new HudColor(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t),
                (int)(a.A + (b.A - a.A) * t));
        }

        private static float GetScreenAspect()
        {
            if (_screenAspect > 0f)
                return _screenAspect;

            GET_SCREEN_RESOLUTION(out int resX, out int resY);

            if (resX <= 0 || resY <= 0)
                return 16f / 9f;

            _screenAspect = (float)resX / resY;
            return _screenAspect;
        }

        private static bool IsPlayerWearingMask()
        {
            uint maskDrawable = GET_CHAR_DRAWABLE_VARIATION(Main.PlayerHandle, MiscHelpers.PedComponents.Masks);
            return maskDrawable > 0;
        }
        private static bool IsWarrantFlashing()
        {
            return (Environment.TickCount / 400) % 2 == 0;
        }
    }
}
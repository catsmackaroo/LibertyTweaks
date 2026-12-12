using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Native;
using System;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    public class FuelSystem
    {
        public static bool Enable = true;
        private static bool _disableWhenOnAMission = false;

        private static float _carConsumptionMultiplier = 1.0f;
        private static float _bikeConsumptionMultiplier = 1.0f;
        private static bool _useSimpleFuelConsumptionMethod = false;
        private static float _simpleFuelConsumptionFixedValue = 0.05f;

        private static float _lastPetrolTankHealth = -1f;

        public const float MaxTankLiters = 60.0f;
        private const float MaxPetrolTankHealth = 1000.0f;

        public static float BaseFuelConsumptionRate = 0.01f;
        public static float MaxMassDragMultiplier = 3.0f;
        public static float RPMConsumptionMultiplier = 0.2f;
        public static float IdleConsumptionRate = 0.0025f;

        private const float ReferenceMass = 1500.0f;
        private const float ReferenceDrag = 0.3f;

        // Reflects nearest whole number in-game
        private static int _ronPricePerLiter = 4;
        private static int _globeOilPricePerLiter = 2;
        private static int _terrOilPricePerLiter = 2;
        private static float _pendingFuelCost = 0f;

        private static uint ronGasPumpModel;
        private static uint globeOilGasPumpModel;
        private static uint terrOilGasPumpModel;

        private static bool isFillingUpCar;
        private static bool suppressNotificationSound;
        private static bool showedLowFuelWarningMessage;

        private static GasStation currentGasStation = GasStation.None;
        private static GasStation previousGasStation = GasStation.None;

        private static bool _firstFrame = true;
        private static bool _tutorialShown;
        private static DateTime _tutorialStartTime;
        private static bool _tutorialActive;
        private const double TutorialDurationSeconds = 10.0;
        private static float _tutorialFlashAlpha = 1f;

        public static bool EnableFuelBar = true;
        private static bool _alwaysShowBar = true;
        private static bool _showBelowPercent = true;
        private static float _showBelowPercentValue = 0.25f;

        public static float BarWidth = 0.005f;
        public static float BarHeight = 0.12f;
        public static float BarX = 0.17f;
        public static float BarY = 0.942f;

        private static float _barAlpha = 0f;
        private static bool _isFadingIn = false;
        private static bool _isFadingOut = false;
        private static DateTime _fadeStartTime;
        private const float _fadeDuration = 0.4f;

        private static bool _blinkVisible = true;
        private static DateTime _lastBlinkTime = DateTime.Now;
        private const int _blinkIntervalMs = 300;

        private static bool _wasInVehicle = false;
        private static float _lastVehicleFuel = 1000f;

        private static bool _showRefuelText;
        private static string _refuelText = "";
        private static Vector2 _refuelTextPos;
        private static float _refuelTextAlpha = 0f;
        private static DateTime _refuelLastUpdate = DateTime.Now;
        private const float RefuelTextFadeSeconds = 0.25f;

        // Fixes a bug with personal vehicles
        public static bool IsSpawningVehicle = false;

        public enum GasStation
        {
            None,
            Ron,
            GlobeOil,
            Terroil
        }

        public static void Init(SettingsFile settings, string section)
        {
            var name = "Fuel";
            Enable = settings.GetBoolean(section, "Fuel", false);
            _disableWhenOnAMission = settings.GetBoolean(section, $"{name} - Disable on Mission", false);

            BaseFuelConsumptionRate = settings.GetFloat(section, $"{name} - Base Fuel Consumption Rate", 0.05f);
            MaxMassDragMultiplier = settings.GetFloat(section, $"{name} - Max Mass Drag Multiplier", 3.0f);
            IdleConsumptionRate = settings.GetFloat(section, $"{name} - Idle Fuel Consumption Rate", 0.005f);
            RPMConsumptionMultiplier = settings.GetFloat(section, $"{name} - RPM Consumption Multiplier", 0.2f);

            _carConsumptionMultiplier = settings.GetFloat(section, $"{name} - Car Consumption Multiplier", 1.0f);
            _bikeConsumptionMultiplier = settings.GetFloat(section, $"{name} - Bike Consumption Multiplier", 1.0f);
            _useSimpleFuelConsumptionMethod = settings.GetBoolean(section, $"{name} - Use Simple Fuel Consumption", false);
            _simpleFuelConsumptionFixedValue = settings.GetFloat(section, $"{name} - Simple Fuel Consumption Value", 0.05f);

            _ronPricePerLiter = settings.GetInteger(section, $"{name} - RON Price Per Liter", 4);
            _globeOilPricePerLiter = settings.GetInteger(section, $"{name} - Globe Oil Price Per Liter", 2);
            _terrOilPricePerLiter = settings.GetInteger(section, $"{name} - Terroil Price Per Liter", 2);

            EnableFuelBar = settings.GetBoolean(section, $"{name} - Bar of Remaining Fuel", true);
            _alwaysShowBar = settings.GetBoolean(section, $"{name} - Bar Always Show", true);
            _showBelowPercent = settings.GetBoolean(section, $"{name} - Bar Show Only Below Percent", false);
            _showBelowPercentValue = settings.GetFloat(section, $"{name} - Bar Show Only Below Percent Value", 0.95f);
            BarX = settings.GetFloat(section, $"{name} - Bar X", 0.17f);
            BarY = settings.GetFloat(section, $"{name} - Bar Y", 0.942f);
            BarWidth = settings.GetFloat(section, $"{name} - Bar Width", 0.005f);
            BarHeight = settings.GetFloat(section, $"{name} - Bar Height", 0.12f);
        }

        public static void IngameStartup()
        {
            if (!Enable)
                return;
            _firstFrame = true;
        }

        private static void LoadModels()
        {
            if (ronGasPumpModel != 0 && globeOilGasPumpModel != 0 && terrOilGasPumpModel != 0)
                return;

            ronGasPumpModel      = RAGE.AtStringHash("bm_gaspump");
            globeOilGasPumpModel = RAGE.AtStringHash("bm_gaspump2");
            terrOilGasPumpModel  = RAGE.AtStringHash("bm_gaspump3");
        }

        public static void Tick()
        {
            if (!Enable || IS_PAUSE_MENU_ACTIVE())
                return;

            UpdateRefuelText();
            _showRefuelText = false;

            ProcessFuelRandomization();

            if (_disableWhenOnAMission && GET_MISSION_FLAG()) return;

            LoadModels();

            bool inValidVehicle = Main.PlayerPed != null && Main.PlayerVehicle != null && IS_CHAR_IN_ANY_CAR(Main.PlayerHandle);

            if (inValidVehicle)
            {
                GET_CAR_MODEL(Main.PlayerVehicle.GetHandle(), out uint modelValue);
                if (IS_THIS_MODEL_A_BOAT(modelValue) || IS_THIS_MODEL_A_HELI(modelValue))
                    inValidVehicle = false;
            }

            if (!inValidVehicle)
            {
                if (_wasInVehicle)
                {
                    StartFadeOut();
                    _wasInVehicle = false;
                }

                HandleFade();

                if (_barAlpha > 0.01f && EnableFuelBar && IVMenuManager.HudOn)
                {
                    DrawFuelBar(_lastVehicleFuel, 0f, 1000f, _blinkVisible, _barAlpha);
                }
                return;
            }

            _wasInVehicle = true;
            _lastVehicleFuel = Main.PlayerVehicle.PetrolTankHealth;

            HandleTutorialLogic();

            if (_tutorialActive)
                return;

            HandleRepairs();

            if (!Main.PlayerVehicle.IsDriver(Main.PlayerPed) || PNSOverhaul.CustomsMenuOpened)
            {
                if (Main.PlayerVehicle.VehicleFlags.EngineOn && Main.PlayerVehicle.PetrolTankHealth <= 0f)
                    Main.PlayerVehicle.VehicleFlags4.OldCarExhaustFX = true;

                ShouldBarShow(false);
                return;
            }

            ProcessFuelConsumption();
            ProcessRefueling();
            ProcessFuelBar();
        }

        private static void ProcessFuelRandomization()
        {
            foreach (var kvp in PedAndVehicleHelper.VehHandles)
            {
                int vehHandle = kvp.Value;

                if (!DOES_VEHICLE_EXIST(vehHandle)) continue;
                var veh = NativeWorld.GetVehicleInstanceFromHandle(vehHandle);
                if (veh == null) continue;

                if (PersonalVehicleHandler.BasicVehicle != null && vehHandle == PersonalVehicleHandler.BasicVehicle.GetHandle())
                    continue;

                if (PersonalVehicleHandler.TrackedVehicle != null && vehHandle == PersonalVehicleHandler.TrackedVehicle.GetHandle())
                    continue;

                if (veh.PetrolTankHealth >= 1000f)
                {
                    float randomFuel = Main.GenerateRandomNumberFloat(100f, 999f);
                    veh.PetrolTankHealth = randomFuel;
                }
            }
        }

        private static void ProcessFuelConsumption()
        {
            if (isFillingUpCar)
                return;

            if (Main.PlayerVehicle == null || !Main.PlayerVehicle.VehicleFlags.EngineOn || Main.firstFrame)
                return;

            GET_CAR_MODEL(Main.PlayerVehicle.GetHandle(), out uint modelValue);

            if (IS_THIS_MODEL_A_BOAT(modelValue) || IS_THIS_MODEL_A_HELI(modelValue))
                return;

            float fuelConsumptionSpeed;
            if (!_useSimpleFuelConsumptionMethod)
            {
                float rpm = Main.PlayerVehicle.EngineRPM;
                float mass = Main.PlayerVehicle.Handling.Mass;
                float drag = Main.PlayerVehicle.Handling.DragMult;

                float massRatio = mass / ReferenceMass;
                float dragRatio = drag / ReferenceDrag;

                float calculatedLoadFactor = (massRatio * 0.7f) + (dragRatio * 0.3f);
                float loadMultiplier = Math.Max(1.0f, Math.Min(MaxMassDragMultiplier, calculatedLoadFactor));

                if (rpm <= 0.2f)
                {
                    fuelConsumptionSpeed = IdleConsumptionRate;
                }
                else
                {
                    float rpmFactor = (rpm * rpm) * RPMConsumptionMultiplier;
                    fuelConsumptionSpeed = rpmFactor * BaseFuelConsumptionRate * loadMultiplier;
                }
            }
            else
            {
                fuelConsumptionSpeed = Main.PlayerVehicle.EngineRPM * _simpleFuelConsumptionFixedValue;
            }

            if (fuelConsumptionSpeed < 0f)
                fuelConsumptionSpeed = -fuelConsumptionSpeed;

            if (IS_THIS_MODEL_A_BIKE(modelValue))
            {
                fuelConsumptionSpeed *= _bikeConsumptionMultiplier;
            }
            else if (IS_THIS_MODEL_A_CAR(modelValue))
            {
                fuelConsumptionSpeed *= _carConsumptionMultiplier;
            }
            else
            {
                return;
            }

            float petrolTankHealth = Main.PlayerVehicle.PetrolTankHealth - fuelConsumptionSpeed;

            if (petrolTankHealth <= 0f)
            {
                petrolTankHealth = 0f;
                IVGame.ShowSubtitleMessage("Your vehicle ran out of fuel.");
                Main.PlayerVehicle.VehicleFlags4.OldCarExhaustFX = true;
                Main.PlayerVehicle.VehicleFlags.EngineOn = false;
            }
            else if (petrolTankHealth < 100f)
            {
                if (!showedLowFuelWarningMessage)
                {
                    IVGame.ShowSubtitleMessage("Your vehicle is running low on fuel!", 3000);
                    showedLowFuelWarningMessage = true;
                }
            }
            else
            {
                showedLowFuelWarningMessage = false;
            }

            Main.PlayerVehicle.PetrolTankHealth = petrolTankHealth;
        }

        private static void ProcessRefueling()
        {
            GET_CAR_SPEED(Main.PlayerVehicle.GetHandle(), out float currentVehicleSpeedRaw);

            if (currentVehicleSpeedRaw > 3f) return;

            IVPad pad = IVPad.GetPad();
            bool isUsingController = IS_USING_CONTROLLER();

            if (isUsingController)
                isFillingUpCar = pad.Values[(int)ePadControls.INPUT_FRONTEND_ACCEPT].CurrentValue == 255;
            else
                isFillingUpCar = pad.Values[(int)ePadControls.INPUT_PICKUP].CurrentValue == 255;

            int playerID = (int)GET_PLAYER_ID();
            IVPool objectPool = IVPools.GetObjectPool();

            int nearestHandle = -1;
            float nearestDistance = float.MaxValue;
            GasStation nearestStation = GasStation.None;

            for (int i = 0; i < objectPool.Count; i++)
            {
                UIntPtr objPtr = objectPool.Get(i);
                if (objPtr == UIntPtr.Zero) continue;

                int objHandle = (int)objectPool.GetIndex(objPtr);
                GET_OBJECT_MODEL(objHandle, out uint objModelValue);

                GasStation station;
                if (objModelValue == ronGasPumpModel)
                    station = GasStation.Ron;
                else if (objModelValue == globeOilGasPumpModel)
                    station = GasStation.GlobeOil;
                else if (objModelValue == terrOilGasPumpModel)
                    station = GasStation.Terroil;
                else
                    continue;

                GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(objHandle, new Vector3(0f, 2f, 0f), out Vector3 posFront);
                GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(objHandle, new Vector3(0f, -2f, 0f), out Vector3 posBack);

                float distFront = Vector3.Distance(Main.PlayerPed.Matrix.Pos, posFront);
                float distBack = Vector3.Distance(Main.PlayerPed.Matrix.Pos, posBack);
                float distance = Math.Min(distFront, distBack);

                if (distance < 5f && distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestHandle = objHandle;
                    nearestStation = station;
                }
            }

            currentGasStation = nearestStation;

            if (nearestHandle == -1)
                return;

            int pricePerLiter;
            if (nearestStation == GasStation.Ron)
                pricePerLiter = _ronPricePerLiter;
            else if (nearestStation == GasStation.GlobeOil)
                pricePerLiter = _globeOilPricePerLiter;
            else
                pricePerLiter = _terrOilPricePerLiter;

            float currentHealth = Main.PlayerVehicle.PetrolTankHealth;
            float missingHealth = MaxPetrolTankHealth - currentHealth;
            float missingLiters = (missingHealth / MaxPetrolTankHealth) * MaxTankLiters;

            if (isFillingUpCar)
            {
                Main.PlayerVehicle.VehicleFlags.EngineOn = false;

                STORE_SCORE(playerID, out uint money);
                if (money < (uint)pricePerLiter && !IVNetwork.IsNetworkGameRunning())
                {
                    NativeGame.DisplayCustomHelpMessage("You currently don't have enough funds to fill up your car.", true);
                    _pendingFuelCost = 0f;
                    return;
                }

                if (missingHealth <= 0f)
                {
                    _pendingFuelCost = 0f;
                    DrawFillPercentText(100f);
                    return;
                }

                float healthToAdd = 0.55f;
                float nextHealth = Math.Min(MaxPetrolTankHealth, currentHealth + healthToAdd);
                float healthAdded = nextHealth - currentHealth;

                if (healthAdded > 0f)
                {
                    if (!IVNetwork.IsNetworkGameRunning())
                    {
                        float litersAdded = (healthAdded / MaxPetrolTankHealth) * MaxTankLiters;
                        _pendingFuelCost += litersAdded * pricePerLiter;

                        int deductAmount = (int)Math.Floor(_pendingFuelCost);
                        if (deductAmount > 0)
                        {
                            ADD_SCORE(playerID, -deductAmount);
                            _pendingFuelCost -= deductAmount;
                        }
                    }

                    Main.PlayerVehicle.PetrolTankHealth = nextHealth;
                }

                DrawFillPercentText(nextHealth / MaxPetrolTankHealth * 100f);
            }
            else
            {
                _pendingFuelCost = 0f;

                Main.PlayerVehicle.VehicleFlags.EngineOn = true;
                if (previousGasStation != currentGasStation)
                {
                    previousGasStation = currentGasStation;
                    suppressNotificationSound = false;
                }

                if (missingLiters > 0.05f)
                {
                    int fullFillUpCost = (int)Math.Ceiling(missingLiters * pricePerLiter);
                    GET_OBJECT_COORDINATES(nearestHandle, out float x, out float y, out float z);

                    Vector3 pumpPos = new Vector3(x, y, z + 1.25f);

                    if (fullFillUpCost > 0 && MiscHelpers.TryGetScreenPosition(pumpPos, out Vector2 screenPos))
                    {
                        string keyText = isUsingController
                            ? "~INPUT_FRONTEND_ACCEPT~"
                            : "~INPUT_PICKUP~";

                        _refuelText = $"{keyText} Refuel (${fullFillUpCost})";
                        _refuelTextPos = screenPos;
                        _showRefuelText = true;
                    }
                }

                if (!suppressNotificationSound)
                    suppressNotificationSound = true;
            }
        }

        private static void UpdateRefuelText()
        {
            if (IS_PLAYER_DEAD(Main.PlayerIndex))
                return;

            double dt = (DateTime.Now - _refuelLastUpdate).TotalSeconds;
            _refuelLastUpdate = DateTime.Now;
            if (dt > 0.1) dt = 0.1; // Avoids potential big jump after a hitch or loading screen

            float step = (float)(dt / RefuelTextFadeSeconds);
            if (_showRefuelText)
                _refuelTextAlpha = Math.Min(1f, _refuelTextAlpha + step);
            else
                _refuelTextAlpha = Math.Max(0f, _refuelTextAlpha - step);

            if (_refuelTextAlpha <= 0f)
                return;

            int a = (int)(255f * _refuelTextAlpha);

            SET_TEXT_FONT(0);
            SET_TEXT_COLOUR(255, 255, 255, (uint)a);
            SET_TEXT_DROPSHADOW(true, 0, 0, 0, (uint)a);
            SET_TEXT_SCALE(0.194f, 0.366f);
            DISPLAY_TEXT_WITH_LITERAL_STRING(_refuelTextPos.X, _refuelTextPos.Y, "STRING", _refuelText);
        }

        private static void DrawFillPercentText(float percent)
        {
            if (IS_PLAYER_DEAD(Main.PlayerIndex))
                return;

            float x = BarX;
            float y = BarY - BarHeight - 0.04f;

            SET_TEXT_FONT(0);
            SET_TEXT_COLOUR(255, 255, 255, 255);
            SET_TEXT_DROPSHADOW(true, 0, 0, 0, 255);
            SET_TEXT_SCALE(0.2f, 0.4f);
            DISPLAY_TEXT_WITH_LITERAL_STRING(x, y, "STRING", $"Fuel: {(int)percent}%");
        }

        private static void HandleRepairs()
        {
            if (!Main.IsPlayerInCarProper || Main.PlayerVehicle == null)
            {
                _lastPetrolTankHealth = -1f;
                return;
            }

            int vehHandle = Main.PlayerVehicle.GetHandle();
            if (!DOES_VEHICLE_EXIST(vehHandle))
            {
                _lastPetrolTankHealth = -1f;
                return;
            }

            float currentPetrolTankHealth = Main.PlayerVehicle.PetrolTankHealth;

            if (_lastPetrolTankHealth < 0f)
            {
                _lastPetrolTankHealth = currentPetrolTankHealth;
                return;
            }

            float healthDifference = currentPetrolTankHealth - _lastPetrolTankHealth;

            if (healthDifference > 10f && !isFillingUpCar)
            {
                Main.PlayerVehicle.PetrolTankHealth = _lastPetrolTankHealth;
            }
            else
            {
                _lastPetrolTankHealth = currentPetrolTankHealth;
            }
        }

        private static void ProcessFuelBar()
        {
            if (!EnableFuelBar)
            {
                ShouldBarShow(false);
                return;
            }

            if (!ShouldBarShow())
            {
                ShouldBarShow(false);
                return;
            }

            float currentFuel = Main.PlayerVehicle.PetrolTankHealth;
            float maxFuel = 1000f;

            bool belowThreshold = _showBelowPercent && currentFuel < (maxFuel * _showBelowPercentValue);

            bool shouldShow = _alwaysShowBar || belowThreshold || isFillingUpCar;

            ShouldBarShow(shouldShow);

            if (currentFuel < 100f)
            {
                if ((DateTime.Now - _lastBlinkTime).TotalMilliseconds > _blinkIntervalMs)
                {
                    _blinkVisible = !_blinkVisible;
                    _lastBlinkTime = DateTime.Now;
                }
            }
            else
            {
                _blinkVisible = true;
                _lastBlinkTime = DateTime.Now;
            }

            if (_barAlpha > 0.01f)
            {
                DrawFuelBar(currentFuel, 0f, maxFuel, _blinkVisible, _barAlpha);
            }
        }

        private static bool ShouldBarShow()
        {
            if (IS_SCREEN_FADING() || IS_SCREEN_FADING_OUT() || IS_SCREEN_FADING_IN())
                return false;
            if (IS_PAUSE_MENU_ACTIVE())
                return false;
            if (!IVMenuManager.HudOn)
                return false;
            if (!IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                return false;
            if (IS_CHAR_DEAD(Main.PlayerHandle))
                return false;
            if (!IS_PLAYER_CONTROL_ON(Main.PlayerIndex) || !IS_PLAYER_PLAYING(Main.PlayerIndex))
                return false;

            if (Main.PlayerVehicle != null)
            {
                GET_CAR_MODEL(Main.PlayerVehicle.GetHandle(), out uint modelValue);
                if (IS_THIS_MODEL_A_BOAT(modelValue) || IS_THIS_MODEL_A_HELI(modelValue))
                    return false;
            }

            return true;
        }

        public static void ShouldBarShow(bool shouldShow)
        {
            if (shouldShow)
                StartFadeIn();
            else
                StartFadeOut();

            HandleFade();
        }

        private static void StartFadeIn()
        {
            if (_isFadingIn || _barAlpha >= 1f) return;
            _isFadingIn = true;
            _isFadingOut = false;
            _fadeStartTime = DateTime.Now;
        }

        private static void StartFadeOut()
        {
            if (_isFadingOut || _barAlpha <= 0f) return;
            _isFadingOut = true;
            _isFadingIn = false;
            _fadeStartTime = DateTime.Now;
        }

        private static void HandleFade()
        {
            if (_isFadingIn)
            {
                double elapsed = (DateTime.Now - _fadeStartTime).TotalSeconds;
                _barAlpha = (float)Math.Min(1.0, elapsed / _fadeDuration);
                if (_barAlpha >= 1f) _isFadingIn = false;
            }
            else if (_isFadingOut)
            {
                double elapsed = (DateTime.Now - _fadeStartTime).TotalSeconds;
                _barAlpha = (float)Math.Max(0.0, 1.0 - (elapsed / _fadeDuration));
                if (_barAlpha <= 0f) _isFadingOut = false;
            }
        }

        private static void DrawFuelBar(float fuel, float fuelMin, float fuelMax, bool showForeground, float alpha)
        {

            float barCenterX = BarX + BarWidth / 2f;
            float barCenterY = BarY - BarHeight / 2f;

            float shadowWidth = BarWidth * 1.6f;
            float shadowHeight = BarHeight * 1.05f;

            GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_BLACK, out int shadowR, out int shadowG, out int shadowB, out int shadowA);
            GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_MENU_GREY_DARK, out int bgR, out int bgG, out int bgB, out int bgA);
            GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_ORANGE, out int fgR, out int fgG, out int fgB, out int fgA);
            GET_HUD_COLOUR((uint)eHudColour.HUD_COLOUR_REDDARK, out int blinkR, out int blinkG, out int blinkB, out int blinkA);

            shadowA = (int)(shadowA * alpha);
            bgA = (int)(bgA * alpha);
            fgA = (int)(fgA * alpha);
            blinkA = (int)(blinkA * alpha);

            float fuelClamped = Math.Max(fuelMin, Math.Min(fuel, fuelMax));
            float percent = (fuelClamped - fuelMin) / (fuelMax - fuelMin);

            float fgHeight = BarHeight * percent;
            float fgCenterY = BarY - fgHeight / 2f;

            DRAW_RECT(barCenterX, barCenterY, shadowWidth, shadowHeight, shadowR, shadowG, shadowB, shadowA);
            DRAW_RECT(barCenterX, barCenterY, BarWidth, BarHeight, bgR, bgG, bgB, bgA);

            if (fgHeight > 0.001f)
            {
                if (fuel < 100f)
                {
                    if (showForeground)
                        DRAW_RECT(barCenterX, fgCenterY, BarWidth, fgHeight, fgR, fgG, fgB, fgA);
                    else
                        DRAW_RECT(barCenterX, fgCenterY, BarWidth, fgHeight, blinkR, blinkG, blinkB, blinkA);
                }
                else
                {
                    DRAW_RECT(barCenterX, fgCenterY, BarWidth, fgHeight, fgR, fgG, fgB, fgA);
                }
            }
        }

        private static void HandleTutorialLogic()
        {
            if (_tutorialActive && (DateTime.Now - _tutorialStartTime).TotalSeconds > TutorialDurationSeconds)
                _tutorialActive = false;

            if (_tutorialActive)
            {
                if ((DateTime.Now - _lastBlinkTime).TotalMilliseconds > _blinkIntervalMs)
                {
                    _tutorialFlashAlpha = _tutorialFlashAlpha > 0.5f ? 0f : 1f;
                    _lastBlinkTime = DateTime.Now;
                }

                float fuel = Main.PlayerVehicle != null ? Main.PlayerVehicle.PetrolTankHealth : 1000f;
                DrawFuelBar(fuel, 0f, 1000f, true, _tutorialFlashAlpha);
                return;
            }

            if (_firstFrame)
            {
                GrabIfTutorialShouldShow();
                _firstFrame = false;
            }

            if (CanTutorialBeShownNow() && !_tutorialShown)
            {
                ShowTutorial();
                _tutorialShown = true;
            }

            HandleSaving();
        }

        private static void GrabIfTutorialShouldShow()
        {
            _tutorialShown = Main.GetTheSaveGame().GetBoolean("FuelBarTutorialShown");
        }

        private static bool CanTutorialBeShownNow()
        {
            if (IVTheScripts.IsPlayerOnAMission())
                return false;

            if (!IS_PLAYER_PLAYING(Main.PlayerIndex))
                return false;

            if (!IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
                return false;

            if (IS_SCREEN_FADING_IN())
                return false;

            if (_firstFrame)
                return false;

            if (!IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                return false;

            if (IS_INTERIOR_SCENE())
                return false;

            if (IS_HELP_MESSAGE_BEING_DISPLAYED())
                return false;

            if (IS_MESSAGE_BEING_DISPLAYED())
                return false;

            if (Main.PlayerVehicle == null)
                return false;

            if (Main.PlayerVehicle.PetrolTankHealth > 900f)
                return false;

            return true;
        }

        private static void ShowTutorial()
        {
            Main.TryShowMessage("The flashing bar indicates how much fuel your vehicle has remaining.");
            _tutorialStartTime = DateTime.Now;
            _tutorialActive = true;
        }

        private static void HandleSaving()
        {
            if (Main.GameSaved)
            {
                Main.GetTheSaveGame().SetBoolean("FuelBarTutorialShown", _tutorialShown);
            }
        }
    }
}
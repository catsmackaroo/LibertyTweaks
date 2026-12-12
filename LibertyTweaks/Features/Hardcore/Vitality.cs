using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class Vitality
    {
        public static bool Enable;

        private static bool _firstFrame = true;
        public static float LastHealthAdjustmentGameMinutes = -1f;

        private static bool _warningLowVitalityShown = false;

        private static float _deathVitalityReset = 50.0f;
        private static float _arrestVitalityReset = 30.0f;
        private static bool _wasDead = false;
        private static bool _wasArrested = false;

        private static float _vitality = 100.0f;
        private static float _lastStamina = 0f;
        private static bool hasSleptFlag = false;

        private static int _lastFoodCount = 0;
        private static int _lastDrinkCount = 0;

        private static float _lastGameMinutes = -1f;
        private static float _lastEatenGameTime = -1f;
        private static float _lastDrankGameTime = -1f;
        private static float _lastSleptGameTime = -1f;

        private static float _restoreCooldownGameMinutes = 120.0f;

        private static float _baseDecayRatePerGameMinute = 0.05f;
        private static float _sprintDecayMultiplier = 0.02f;
        private static float _staminaLossCostMultiplier = 0.01f;
        private static float _maxSingleSkipDecay = 20.0f;

        public static float StaminaPenaltyScale = 0.05f;
        public static float MaxHealthPenaltyScale = 0.4f;
        public static float MaxHealthPenaltyThreshold = 25.0f;

        private static float sleepDeprivationThresholdHours = 16f;
        private static float sleepDrainMultiplierWeight = 1.0f;

        private static float hungerThresholdHours = 6f;
        private static float foodDrainMultiplierWeight = 1.0f;

        private static float thirstThresholdHours = 4f;
        private static float drinkDrainMultiplierWeight = 1.0f;

        private static float _sleepRestoreAmount = 50.0f;
        private static float _foodRestoreAmount = 50.0f;
        private static float _drinkRestoreAmount = 25.0f;

        public static float CurrentVitality => _vitality;
        public static string Section { get; private set; }

        public static float GetGameTimeInMinutes()
        {
            GET_TIME_OF_DAY(out int hours, out int minutes);
            var dayOfWeek = GET_CURRENT_DAY_OF_WEEK();

            return (dayOfWeek * 24f * 60f) + (hours * 60f) + minutes;
        }

        public static void Init(SettingsFile settings, string section)
        {
            Section = section;
            var name = "Vitality";
            Enable = settings.GetBoolean(section, name, true);
            _vitality = settings.GetFloat(section, $"{name} - Initial Amount", 100.0f);

            _baseDecayRatePerGameMinute = settings.GetFloat(section, $"{name} - Passive Decay Rate Per Game Minute", 0.05f);
            _sprintDecayMultiplier = settings.GetFloat(section, $"{name} - Sprint Decay Multiplier", 0.02f);
            _staminaLossCostMultiplier = settings.GetFloat(section, $"{name} - Stamina Loss Cost", 0.01f);
            _maxSingleSkipDecay = settings.GetFloat(section, $"{name} - Max Single Skip Decay", 20.0f);

            StaminaPenaltyScale = settings.GetFloat(section, $"{name} - Stamina Penalty Scale", 0.05f);
            MaxHealthPenaltyScale = settings.GetFloat(section, $"{name} - Max Health Penalty Scale", 0.4f);
            MaxHealthPenaltyThreshold = settings.GetFloat(section, $"{name} - Max Health Penalty Threshold", 25.0f);

            _foodRestoreAmount = settings.GetFloat(section, $"{name} - Food Restoration", 50.0f);
            _drinkRestoreAmount = settings.GetFloat(section, $"{name} - Drink Restoration", 25.0f);
            _sleepRestoreAmount = settings.GetFloat(section, $"{name} - Sleep Restoration", 50.0f);

            _deathVitalityReset = settings.GetFloat(section, $"{name} - Death Vitality Reset", 50.0f);
            _arrestVitalityReset = settings.GetFloat(section, $"{name} - Arrest Vitality Reset", 30.0f);

            _restoreCooldownGameMinutes = settings.GetFloat(section, $"{name} - Restore Cooldown Game Minutes", 120.0f);

            sleepDeprivationThresholdHours = settings.GetFloat(section, "Sleep Deprivation Threshold Hours", 16f);
            sleepDrainMultiplierWeight = settings.GetFloat(section, "Sleep Drain Multiplier Weight", 1.0f);

            hungerThresholdHours = settings.GetFloat(section, "Hunger Threshold Hours", 6f);
            foodDrainMultiplierWeight = settings.GetFloat(section, "Food Drain Multiplier Weight", 1.0f);

            thirstThresholdHours = settings.GetFloat(section, "Thirst Threshold Hours", 4f);
            drinkDrainMultiplierWeight = settings.GetFloat(section, "Drink Drain Multiplier Weight", 1.0f);

            if (Enable)
            {
                Main.Log("script initialized...");
            }
        }

        private static void Load()
        {
            if (!Enable)
                return;

            var saveGame = Main.GetTheSaveGame();
            if (saveGame != null)
            {
                _vitality = saveGame.GetFloat("Vitality", 100.0f);
                _lastEatenGameTime = saveGame.GetFloat("Vitality_LastEatenGameTime", -1f);
                _lastDrankGameTime = saveGame.GetFloat("Vitality_LastDrankGameTime", -1f);
                _lastSleptGameTime = saveGame.GetFloat("Vitality_LastSleptGameTime", -1f);
            }

            _vitality = Math.Max(0.0f, Math.Min(100.0f, _vitality));

            float currentGameMinutes = GetGameTimeInMinutes();
            _lastGameMinutes = currentGameMinutes;

            if (_lastEatenGameTime < 0f) _lastEatenGameTime = currentGameMinutes;
            if (_lastDrankGameTime < 0f) _lastDrankGameTime = currentGameMinutes;
            if (_lastSleptGameTime < 0f) _lastSleptGameTime = currentGameMinutes;

            _lastFoodCount = GetFoodConsumptionCount();
            _lastDrinkCount = GetDrinkConsumptionCount();
        }

        public static void IngameStartup()
        {
            if (!Enable)
                return;

            Load();
            _firstFrame = false;
        }

        private static void Save()
        {
            if (!Enable)
                return;

            var saveGame = Main.GetTheSaveGame();
            if (saveGame != null)
            {
                if (Main.GameSaved)
                {
                    saveGame.SetFloat("Vitality", _vitality);
                    saveGame.SetFloat("Vitality_LastEatenGameTime", _lastEatenGameTime);
                    saveGame.SetFloat("Vitality_LastDrankGameTime", _lastDrankGameTime);
                    saveGame.SetFloat("Vitality_LastSleptGameTime", _lastSleptGameTime);
                }
            }
        }

        public static void Tick()
        {
            if (!Enable)
                return;

            if (_firstFrame)
            {
                IngameStartup();
                _firstFrame = false;
                return;
            }

            if (!DOES_CHAR_EXIST(Main.PlayerHandle) || IS_CHAR_DEAD(Main.PlayerHandle))
            {
                _wasDead = true;
                return;
            }

            if (Main.HasBeenArrested)
            {
                _wasArrested = true;
                return;
            }

            if (_wasDead || _wasArrested)
            {
                if (IS_SCREEN_FADING() || IS_SCREEN_FADING_IN() || !IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
                {
                    return;
                }

                float currentGameMinutes = GetGameTimeInMinutes();

                if (_wasDead)
                {
                    _vitality = Math.Max(_vitality, _deathVitalityReset);
                    _wasDead = false;
                }
                else if (_wasArrested)
                {
                    _vitality = Math.Max(_vitality, _arrestVitalityReset);
                    _wasArrested = false;
                }

                _lastGameMinutes = currentGameMinutes;
                _lastEatenGameTime = currentGameMinutes;
                _lastDrankGameTime = currentGameMinutes;
                _lastSleptGameTime = currentGameMinutes;

                _lastFoodCount = GetFoodConsumptionCount();
                _lastDrinkCount = GetDrinkConsumptionCount();

                Save();
                return;
            }

            if (_vitality <= 60.0f)
            {
                TutorialManager.TryShowTutorial(
                    "VitalityLow",
                    "Your ~y~Vitality~s~ is low. Low Vitality reduces stamina and slows health regeneration. Eat food, buy a drink, or sleep in a safehouse bed to maintain your energy."
                );
            }

            if (_vitality < MaxHealthPenaltyThreshold && IS_PLAYER_PLAYING(Main.PlayerIndex) && !_warningLowVitalityShown)
            {
                Main.TryShowMessage("You are exhausted! Find a safehouse to ~y~sleep~s~ or grab something to ~y~eat~s~!");
                _warningLowVitalityShown = true;
            }
            else if (_vitality >= MaxHealthPenaltyThreshold && _warningLowVitalityShown)
            {
                _warningLowVitalityShown = false;
            }

            CheckSleep();
            CheckFoodConsumption();

            UpdateVitality(Main.PlayerHandle);
            ApplyScaledPenalties(Main.PlayerHandle);
            ApplyMaxHealth(_vitality);
            Save();
        }

        private static void UpdateVitality(int ped)
        {
            float currentGameMinutes = GetGameTimeInMinutes();

            if (_lastGameMinutes < 0f)
            {
                _lastGameMinutes = currentGameMinutes;
                return;
            }

            float elapsedGameMinutes = currentGameMinutes - _lastGameMinutes;

            const float totalWeeklyMinutes = 7f * 24f * 60f;
            if (elapsedGameMinutes < 0f)
            {
                elapsedGameMinutes += totalWeeklyMinutes;
            }

            _lastGameMinutes = currentGameMinutes;

            float baseDrainRate = elapsedGameMinutes * _baseDecayRatePerGameMinute;
            float totalDrainMultiplier = 1.0f + GetSleepDrainMultiplier() + GetFoodDrainMultiplier() + GetDrinkDrainMultiplier();
            float drainThisFrame = baseDrainRate * totalDrainMultiplier;

            if (IS_PLAYER_CONTROL_ON(Main.PlayerIndex))
            {
                if (Main.PlayerPed != null && Main.PlayerPed.PedMoveBlendOnFoot != null)
                {
                    float moveState = Main.PlayerPed.PedMoveBlendOnFoot.MoveState;
                    if (moveState > 1.5f)
                    {
                        drainThisFrame += (moveState * _sprintDecayMultiplier * elapsedGameMinutes);
                    }
                }

                if (Main.PlayerPed?.PlayerInfo != null)
                {
                    float currentStamina = Main.PlayerPed.PlayerInfo.Stamina;
                    if (currentStamina < _lastStamina)
                    {
                        float staminaUsed = _lastStamina - currentStamina;
                        drainThisFrame += (staminaUsed * _staminaLossCostMultiplier);
                    }
                    _lastStamina = currentStamina;
                }
            }

            if (drainThisFrame > _maxSingleSkipDecay)
            {
                drainThisFrame = _maxSingleSkipDecay;
            }

            _vitality = Math.Max(0.0f, _vitality - drainThisFrame);
        }

        private static void ApplyScaledPenalties(int ped)
        {
            float missingVitalityFactor = (100.0f - _vitality) / 100.0f;

            if (Main.PlayerPed != null && Main.PlayerPed.PedMoveBlendOnFoot != null)
            {
                if (Main.PlayerPed.PedMoveBlendOnFoot.MoveState > 1.5f)
                {
                    float extraStaminaLoss = missingVitalityFactor * StaminaPenaltyScale;
                    StaminaLoss.DecreaseStamina(extraStaminaLoss);
                }
            }
        }

        private static bool CheckSleep()
        {
            bool isGettingOutOfBed = IS_CHAR_PLAYING_ANIM(Main.PlayerPed.GetHandle(), "amb@savegame", "get_out_bed_l") ||
                                     IS_CHAR_PLAYING_ANIM(Main.PlayerPed.GetHandle(), "amb@savegame", "get_out_bed_r");

            if (isGettingOutOfBed)
            {
                if (!hasSleptFlag)
                {
                    RestoreVitalityWithCooldown(_sleepRestoreAmount, ref _lastSleptGameTime);
                    hasSleptFlag = true;
                    return true;
                }
            }
            else
            {
                hasSleptFlag = false;
            }

            return false;
        }

        private static void CheckFoodConsumption()
        {
            int currentFood = GetFoodConsumptionCount();
            if (currentFood > _lastFoodCount)
            {
                RestoreVitalityWithCooldown(_foodRestoreAmount, ref _lastEatenGameTime);
                _lastFoodCount = currentFood;
            }

            int currentDrink = GetDrinkConsumptionCount();
            if (currentDrink > _lastDrinkCount)
            {
                RestoreVitalityWithCooldown(_drinkRestoreAmount, ref _lastDrankGameTime);
                _lastDrinkCount = currentDrink;
            }
        }

        private static int GetFoodConsumptionCount()
        {
            int meals = GET_INT_STAT((int)eIntStatistic.STAT_MEALS_EATEN);
            int hotdogs = GET_INT_STAT((int)eIntStatistic.STAT_HOTDOGS_EATEN);
            int burgers = GET_INT_STAT((int)eIntStatistic.STAT_BURGERS_EATEN);
            int nuts = GET_INT_STAT((int)eIntStatistic.STAT_NUTS_EATEN);

            var eaten = meals + hotdogs + burgers + nuts;
            return eaten;
        }

        private static int GetDrinkConsumptionCount()
        {
            return GET_INT_STAT(374);
        }

        public static float GetHealthRegenMultiplier()
        {
            if (!Enable) return 1.0f;

            return _vitality / 100.0f;
        }

        public static void ApplyMaxHealth(float currentVitality)
        {
            if (!DOES_CHAR_EXIST(Main.PlayerHandle) || IS_CHAR_DEAD(Main.PlayerHandle))
                return;

            const float minHealth = 100.0f;
            const float maxHealth = 200.0f;
            const float usableHealthPool = maxHealth - minHealth;

            if (currentVitality >= MaxHealthPenaltyThreshold)
            {
                GET_CHAR_HEALTH(Main.PlayerHandle, out uint health);
                if (health > maxHealth)
                {
                    SET_CHAR_HEALTH(Main.PlayerHandle, (uint)maxHealth);
                }
                LastHealthAdjustmentGameMinutes = GetGameTimeInMinutes();
                return;
            }

            float dangerZoneMissingFactor = (MaxHealthPenaltyThreshold - currentVitality) / Math.Max(1.0f, MaxHealthPenaltyThreshold);
            float poolReduction = usableHealthPool * dangerZoneMissingFactor * MaxHealthPenaltyScale;
            uint targetHealthCap = (uint)(maxHealth - poolReduction);

            GET_CHAR_HEALTH(Main.PlayerHandle, out uint currentHealth);

            if (currentHealth > targetHealthCap)
            {
                float currentGameMinutes = GetGameTimeInMinutes();

                if (LastHealthAdjustmentGameMinutes > 0f)
                {
                    float elapsedGameMinutes = currentGameMinutes - LastHealthAdjustmentGameMinutes;

                    const float totalWeeklyMinutes = 7f * 24f * 60f;
                    if (elapsedGameMinutes < 0f)
                    {
                        elapsedGameMinutes += totalWeeklyMinutes;
                    }

                    float drainRatePerGameMinute = 0.5f;
                    float healthToDrain = elapsedGameMinutes * drainRatePerGameMinute;

                    if (healthToDrain >= 1.0f)
                    {
                        uint newHealth = (uint)Math.Max((float)targetHealthCap, currentHealth - healthToDrain);
                        SET_CHAR_HEALTH(Main.PlayerHandle, newHealth);
                        LastHealthAdjustmentGameMinutes = currentGameMinutes;
                    }
                }
                else
                {
                    LastHealthAdjustmentGameMinutes = currentGameMinutes;
                }
            }
            else
            {
                LastHealthAdjustmentGameMinutes = GetGameTimeInMinutes();
            }
        }

        private static void RestoreVitalityWithCooldown(float basePercentage, ref float lastActionGameTime)
        {
            float currentGameMinutes = GetGameTimeInMinutes();
            float efficiencyMultiplier = 1.0f;

            if (lastActionGameTime >= 0f)
            {
                float gameMinutesPassed = currentGameMinutes - lastActionGameTime;

                const float totalWeeklyMinutes = 7f * 24f * 60f;
                if (gameMinutesPassed < 0)
                {
                    gameMinutesPassed += totalWeeklyMinutes;
                }

                if (gameMinutesPassed < _restoreCooldownGameMinutes)
                {
                    efficiencyMultiplier = gameMinutesPassed / _restoreCooldownGameMinutes;
                }
            }

            lastActionGameTime = currentGameMinutes;

            if (efficiencyMultiplier <= 0.20f)
            {
                TutorialManager.TryShowTutorial(
                    "VitalityCooldown",
                    "Gluttony has its limits. Spamming food, drinks, or sleep yields diminishing returns. Give yourself time between rests to properly recover ~y~Vitality~s~."
                );
            }

            if (efficiencyMultiplier <= 0.01f)
            {
                return;
            }

            float effectivePercentage = basePercentage * efficiencyMultiplier;

            RestoreVitality(effectivePercentage);
        }

        public static void RestoreVitality(float basePercentage)
        {
            basePercentage = Math.Max(0.0f, Math.Min(100.0f, basePercentage));

            float missingVitality = 100.0f - _vitality;

            float amountToRestore = missingVitality * (basePercentage / 100.0f);

            _vitality = Math.Min(100.0f, Math.Max(0.0f, _vitality + amountToRestore));
            Main.TryShowMessage($"~y~Vitality~s~ restored ~g~{(int)amountToRestore}~s~%~n~({(int)_vitality}% Total)");
        }

        public static float GetTimeSinceLastSleepHours()
        {
            if (_lastSleptGameTime < 0f) return 0f;
            float current = GetGameTimeInMinutes();
            float diff = current - _lastSleptGameTime;
            const float totalWeeklyMinutes = 7f * 24f * 60f;
            if (diff < 0f) diff += totalWeeklyMinutes;
            return diff / 60f;
        }

        public static float GetTimeSinceLastMealHours()
        {
            if (_lastEatenGameTime < 0f) return 0f;
            float current = GetGameTimeInMinutes();
            float diff = current - _lastEatenGameTime;
            const float totalWeeklyMinutes = 7f * 24f * 60f;
            if (diff < 0f) diff += totalWeeklyMinutes;
            return diff / 60f;
        }

        public static float GetTimeSinceLastDrinkHours()
        {
            if (_lastDrankGameTime < 0f) return 0f;
            float current = GetGameTimeInMinutes();
            float diff = current - _lastDrankGameTime;
            const float totalWeeklyMinutes = 7f * 24f * 60f;
            if (diff < 0f) diff += totalWeeklyMinutes;
            return diff / 60f;
        }

        public static void RecordSleep()
        {
            _lastSleptGameTime = GetGameTimeInMinutes();
        }

        public static void RecordMealConsumption()
        {
            _lastEatenGameTime = GetGameTimeInMinutes();
        }

        public static void RecordDrinkConsumption()
        {
            _lastDrankGameTime = GetGameTimeInMinutes();
        }

        public static float GetSleepDrainMultiplier()
        {
            float hours = GetTimeSinceLastSleepHours();
            if (hours <= sleepDeprivationThresholdHours) return 0f;
            return (hours - sleepDeprivationThresholdHours) * 0.1f * sleepDrainMultiplierWeight;
        }

        public static float GetFoodDrainMultiplier()
        {
            float hours = GetTimeSinceLastMealHours();
            if (hours <= hungerThresholdHours) return 0f;
            return (hours - hungerThresholdHours) * 0.15f * foodDrainMultiplierWeight;
        }

        public static float GetDrinkDrainMultiplier()
        {
            float hours = GetTimeSinceLastDrinkHours();
            if (hours <= thirstThresholdHours) return 0f;
            return (hours - thirstThresholdHours) * 0.2f * drinkDrainMultiplierWeight;
        }
    }
}
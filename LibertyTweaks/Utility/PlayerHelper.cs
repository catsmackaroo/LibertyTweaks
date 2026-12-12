using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    public class PlayerHelper
    {
        private static readonly Dictionary<int, long> _keyCooldowns = new Dictionary<int, long>();

        private static readonly float nightMultiplier = 1.5f;
        private static readonly Dictionary<eWeather, float> weatherMultipliers = new Dictionary<eWeather, float>
        {
            { eWeather.WEATHER_EXTRA_SUNNY, 0.75f },
            { eWeather.WEATHER_SUNNY, 0.9f },
            { eWeather.WEATHER_DRIZZLE, 1.05f },
            { eWeather.WEATHER_FOGGY, 1.15f },
            { eWeather.WEATHER_RAINING, 1.2f },
            { eWeather.WEATHER_LIGHTNING, 1.35f }
        };

        public static float GetEnvironmentalVisibilityMultiplier()
        {
            float multiplier = 1.0f;

            GET_CURRENT_WEATHER(out int weather);
            if (weatherMultipliers.TryGetValue((eWeather)weather, out float weatherMult))
            {
                multiplier *= weatherMult;
            }

            GET_TIME_OF_DAY(out int hour, out _);
            if (hour >= 20 || hour <= 7)
            {
                multiplier *= nightMultiplier;
            }

            return multiplier;
        }

        /// <summary>
        /// Checks if a keyboard key is pressed with a minimum delay (ms) required between accepted inputs.
        /// </summary>
        public static bool IsKeyboardKeyPressedWithDelay(int key, int cooldownMs = 250)
        {
            if (!IS_GAME_KEYBOARD_KEY_PRESSED(key))
            {
                return false;
            }

            long currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            if (_keyCooldowns.TryGetValue(key, out long lastPressedTime))
            {
                if (currentTime - lastPressedTime < cooldownMs)
                {
                    return false;
                }
            }

            _keyCooldowns[key] = currentTime;
            return true;
        }

        public static float GetTotalSpeedVehicle(IVVehicle vehicleIV)
        {
            var speedVector = vehicleIV.GetSpeedVector(true);
            return (speedVector.Y + speedVector.X + speedVector.Z);
        }
        public static bool IsPlayerInOrNearCombat()
        {
            if (Main.PlayerWantedLevel > 0)
                return true;

            IVPool pedPool = IVPools.GetPedPool();
            for (int i = 0; i < pedPool.Count; i++)
            {
                UIntPtr ptr = pedPool.Get(i);
                if (ptr != UIntPtr.Zero)
                {
                    if (ptr == IVPlayerInfo.FindThePlayerPed())
                        continue;

                    int pedHandle = (int)pedPool.GetIndex(ptr);

                    if (pedHandle == 0) continue;
                    if (!DOES_CHAR_EXIST(pedHandle)) continue;

                    bool areThereAnyEnemiesNearby = IS_PED_IN_COMBAT(pedHandle) && !IS_PED_FLEEING(pedHandle)
                        && !IS_CHAR_RESPONDING_TO_EVENT(pedHandle, 2);

                    return areThereAnyEnemiesNearby;
                }
            }
            return false;
        }
        public static List<IVPed> copsSeeingPlayer = new List<IVPed>();
        public static bool IsPlayerSeenByPolice()
        {
            copsSeeingPlayer.Clear();

            if (Main.PlayerPed == null || !DOES_CHAR_EXIST(Main.PlayerHandle) || IS_CHAR_DEAD(Main.PlayerHandle))
                return false;

            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                int pedHandle = kvp.Value;
                IVPed pedPed = NativeWorld.GetPedInstanceFromHandle(pedHandle);

                if (pedPed == null || !pedPed.Exists() || IS_CHAR_DEAD(pedHandle))
                    continue;

                GET_CHAR_MODEL(pedHandle, out uint pedModel);
                GET_PED_TYPE(pedHandle, out uint pedType);

                bool isCop = PedAndVehicleHelper.AnyCop.Contains(pedModel) || pedType == (uint)ePedType.PED_TYPE_COP;
                if (!isCop)
                    continue;

                bool copCanSeePlayer = false;

                if (pedPed.IsInVehicle())
                {
                    GET_CAR_CHAR_IS_USING(pedHandle, out int copCarHandle);
                    IVVehicle copCar = NativeWorld.GetVehicleInstanceFromHandle(copCarHandle);

                    if (copCar != null && copCar.Exists())
                    {
                        if (Main.IsPlayerInCarProper && Main.PlayerVehicle != null && Main.PlayerVehicle.Exists())
                        {
                            copCanSeePlayer = IVVehicleExtensions.CanVehicleSeeVehicle(copCar, Main.PlayerVehicle.GetHandle());
                        }
                        else
                        {
                            copCanSeePlayer = MiscHelpers.CanCharSeeChar(pedPed, Main.PlayerHandle);
                        }
                    }
                }
                else
                {
                    if (Main.IsPlayerInCarProper && Main.PlayerVehicle != null && Main.PlayerVehicle.Exists())
                    {
                        copCanSeePlayer = MiscHelpers.CanCharSeeChar(pedPed, Main.PlayerHandle)
                                       || MiscHelpers.CanCharSeeVehicle(pedPed, Main.PlayerVehicle);
                    }
                    else
                    {
                        copCanSeePlayer = MiscHelpers.CanCharSeeChar(pedPed, Main.PlayerHandle);
                    }
                }

                if (copCanSeePlayer)
                {
                    copsSeeingPlayer.Add(pedPed);
                }
            }

            return copsSeeingPlayer.Count > 0;
        }
        private static uint currentHealth = 0;
        private static uint previousHealth = 0;
        private static bool damagedTaken = false;
        public static bool HasPlayerBeenDamagedHealth()
        {

            GET_CHAR_HEALTH(Main.PlayerHandle, out previousHealth);

            if (previousHealth < currentHealth && currentHealth > 0 && previousHealth > 0)
                damagedTaken = true;

            GET_CHAR_HEALTH(Main.PlayerHandle, out currentHealth);

            if (damagedTaken)
            {
                previousHealth = currentHealth;
                damagedTaken = false;
                return true;
            }
            else
                return false;

        }
        private static uint currentArmor = 0;
        private static uint previousArmor = 0;
        private static bool armorDamageTaken = false;
        public static bool HasPlayerBeenDamagedArmor()
        {
            GET_CHAR_ARMOUR(Main.PlayerHandle, out previousArmor);

            if (previousArmor < currentArmor && currentArmor > 0 && previousArmor > 0)
                armorDamageTaken = true;

            GET_CHAR_ARMOUR(Main.PlayerHandle, out currentArmor);

            if (armorDamageTaken)
            {
                previousArmor = currentArmor;
                armorDamageTaken = false;
                return true;
            }
            else
                return false;
        }
        private static DateTime lastShotTime = DateTime.MinValue;
        private static readonly TimeSpan timeBetweenShots = TimeSpan.FromSeconds(1);
        public static bool HasPlayerShotRecently()
        {
            if (IS_CHAR_SHOOTING(Main.PlayerHandle))
            {
                DateTime currentTime = DateTime.Now;

                TimeSpan elapsed = currentTime - lastShotTime;

                if (elapsed <= timeBetweenShots)
                {
                    lastShotTime = currentTime;
                    return true;
                }

                lastShotTime = currentTime;
            }
            return false;
        }
        private static uint previousVehicleHealth = 0;
        private static uint currentVehicleHealth = 0;
        public static (int damageAmount, int damageLevel, float normalizedDamage) GetVehicleDamage()
        {
            int damageAmount = 0;
            int damageLevel = 0;
            float normalizedDamage = 0f;

            if (!IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
            {
                previousVehicleHealth = 0;
                currentVehicleHealth = 0;
                return (0, 0, 0f);
            }

            GET_CAR_CHAR_IS_USING(Main.PlayerHandle, out int currentVehicle);

            GET_DRIVER_OF_CAR(currentVehicle, out int driverHandle);
            if (driverHandle != Main.PlayerHandle)
                return (0, 0, 0f);

            GET_CAR_HEALTH(currentVehicle, out uint currentHealth);

            if (previousVehicleHealth == 0 
                || currentVehicleHealth == 0
                || currentHealth > previousVehicleHealth)
            {
                previousVehicleHealth = currentHealth;
                currentVehicleHealth = currentHealth;
                return (0, 0, 0f);
            }

            currentVehicleHealth = currentHealth;

            if (currentVehicleHealth < previousVehicleHealth)
            {
                damageAmount = (int)(previousVehicleHealth - currentVehicleHealth);
                if (damageAmount > 50) 
                {
                    normalizedDamage = CommonHelpers.Clamp((float)damageAmount / 2f, 0f, 100f);
                }
                else
                {
                    damageAmount = 0;
                    normalizedDamage = 0f;
                }
            }

            previousVehicleHealth = currentVehicleHealth;

            if (damageAmount > 400) damageLevel = 4;
            else if (damageAmount > 200) damageLevel = 3;
            else if (damageAmount > 100) damageLevel = 2;
            else if (damageAmount > 0) damageLevel = 1;

            return (damageAmount, damageLevel, normalizedDamage);
        }
        
        public static bool IsJumping() => IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "jump_std", "jump_inair_l") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "jump_std", "jump_inair_r") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "jump_rifle", "jump_inair_l") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "jump_rifle", "jump_inair_r");
        public static bool IsPlayerSkidding()
        {
            if (!IS_CHAR_IN_ANY_CAR(Main.PlayerHandle)
                || IS_PAUSE_MENU_ACTIVE()
                || IS_CHAR_IN_ANY_BOAT(Main.PlayerHandle)
                || IS_CHAR_IN_ANY_HELI(Main.PlayerHandle))
            {
                return false;
            }

            IVVehicle playerVehicle = IVVehicle.FromUIntPtr(Main.PlayerPed.GetVehicle());
            GET_CAR_ROLL(playerVehicle.GetHandle(), out float roll);
            float sideSpeed = playerVehicle.GetSpeedVector(true).X;

            if ((sideSpeed > 8 || sideSpeed < -8)
                && !IS_CAR_IN_AIR_PROPER(playerVehicle.GetHandle())
                && roll < 20 && roll > -20)
            {
                return true;
            }

            return false;
        }
        public static bool isPlayerDucking = IS_CHAR_DUCKING(Main.PlayerHandle);
        public static bool IsPlayerDoingBurnout()
        {
            if (Main.PlayerVehicle == null)
                return false;
            float carspeed = Main.PlayerVehicle.GetSpeed();

            if (IS_CAR_IN_AIR_PROPER(Main.PlayerVehicle.GetHandle()) || carspeed > 2f)
                return false;

            bool only2wheels = Main.PlayerVehicle.WheelCount <= 2;
            float combinedSpeed;
            float speed;
            float speed2;
            float speed3 = 0;
            float speed4 = 0;
            IVVehicleWheel vehWheel1 = Main.PlayerVehicle.Wheels[0];
            IVVehicleWheel vehWheel2 = Main.PlayerVehicle.Wheels[1];
            IVVehicleWheel vehWheel3 = null;
            IVVehicleWheel vehWheel4 = null;

            if (!only2wheels)
            {
                vehWheel3 = Main.PlayerVehicle.Wheels[2];
                vehWheel4 = Main.PlayerVehicle.Wheels[3];
            }

            if (!only2wheels && (vehWheel3 != null && vehWheel4 != null))
            {
                speed3 = vehWheel3.Speed;
                speed4 = vehWheel4.Speed;
            }

            speed = vehWheel1.Speed;
            speed2 = vehWheel2.Speed;

            combinedSpeed = speed + speed2 + speed3 + speed4;

            if (combinedSpeed < -70)
                return true;
            else
                return false;
        }
        public static bool IsPlayerAimingAtAnyChar()
        {
            GET_SCREEN_RESOLUTION(out int width, out int height);
            float centerX = width / 2f;
            float centerY = height / 2f;

            float aimThresholdRadius = 50.0f;
            float thresholdSq = aimThresholdRadius * aimThresholdRadius;

            GET_GAME_VIEWPORT_ID(out int viewport);

            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                int pedHandle = kvp.Value;

                if (!DOES_CHAR_EXIST(pedHandle) || IS_CHAR_DEAD(pedHandle))
                    continue;

                if (!IS_CHAR_ON_SCREEN(pedHandle))
                    continue;

                if (!IS_PLAYER_FREE_AIMING_AT_CHAR(Main.PlayerIndex, pedHandle))
                    continue;

                eBone[] allBones = (eBone[])Enum.GetValues(typeof(eBone));

                foreach (eBone bone in allBones)
                {
                    GET_PED_BONE_POSITION(pedHandle, (uint)bone, 0.0f, 0.0f, 0.0f, out Vector3 pPosition);
                    GET_VIEWPORT_POSITION_OF_COORD(pPosition.X, pPosition.Y, pPosition.Z, viewport, out float screenX, out float screenY);
                    float dx = screenX - centerX;
                    float dy = screenY - centerY;
                    float distSq = (dx * dx) + (dy * dy);

                    if (distSq <= thresholdSq)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static readonly Dictionary<int, uint> pedHealths = new Dictionary<int, uint>();

        public static bool HasPlayerDamagedAnyChar()
        {
            bool damaged = false;
            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                int pedHandle = kvp.Value;
                if (IS_CHAR_DEAD(pedHandle))
                    continue;

                GET_CHAR_HEALTH(pedHandle, out uint currentHealth);

                if (pedHealths.TryGetValue(pedHandle, out uint lastHealth))
                {
                    if (currentHealth < lastHealth)
                    {
                        if (IS_PLAYER_FREE_AIMING_AT_CHAR(Main.PlayerIndex, pedHandle) || IS_CHAR_SHOOTING(Main.PlayerHandle))
                        {
                            damaged = true;
                        }
                    }
                }
                pedHealths[pedHandle] = currentHealth;
            }
            return damaged;
        }
        
        public static bool IsActionKeyPressedOnController()
        {
            ControllerButton button = ControllerButton.BUTTON_BUMPER_LEFT;

            if (NativeControls.IsControllerButtonPressed(2, button))
                return true;

            return false;
        }
        public static bool IsAimKeyPressedOnController()
        {
            uint standard = 0;
            var settings = IVMenuManager.GetSetting(IVSDKDotNet.Enums.eSettings.SETTING_CONFIGURATION);
            ControllerButton button;

            if (settings == standard
                && !IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                button = ControllerButton.BUTTON_TRIGGER_LEFT;
            else
                button = ControllerButton.BUTTON_BUMPER_LEFT;


            if (NativeControls.IsControllerButtonPressed(2, button))
                return true;

            return false;
        }
        public static float GetCameraCharMisalignment(NativeCamera cam)
        {
            if (Main.PlayerHandle == 0 || cam == null) return 0.0f;

            GET_CHAR_HEADING(Main.PlayerHandle, out float heading);
            float camHeading = cam.Rotation.Z;

            float headingDifference = Math.Abs(heading - camHeading);
            if (headingDifference > 180.0f)
                headingDifference = 360.0f - headingDifference;

            return headingDifference;
        }
    }
}

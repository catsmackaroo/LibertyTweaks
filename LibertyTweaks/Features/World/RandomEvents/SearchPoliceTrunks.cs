using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Numerics;

namespace LibertyTweaks
{
    internal class SearchPoliceTrunks
    {
        private static bool enable;

        private static uint chance = 80;
        private static bool _messageShown = false;
        private static List<int> searchedVehicles = new List<int>();

        private enum SearchState { None, Opening, Withdrawing, Closing, Done }
        private static SearchState _state = SearchState.None;
        private static int _currentCarHandle = 0;

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            SearchPoliceTrunks.Section = section;
            var name = "Search Police Trunks";
            enable = settings.GetBoolean(section, $"{name}", false);
            chance = settings.GetUInteger(section, $"{name} - Chance", 80);

            searchedVehicles.Clear();

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (Main.IsPlayerInCarProper)
            {
                if (_state != SearchState.None)
                    _state = SearchState.Done;
                else
                    return;
            }

            if (IsPlayerSeenWhileSearching())
            {
                if (Main.PlayerWantedLevel == 0)
                {
                    ALTER_WANTED_LEVEL(Main.PlayerIndex, 1);
                    APPLY_WANTED_LEVEL_CHANGE_NOW(Main.PlayerIndex);
                }
            }

            if (_state != SearchState.None && _currentCarHandle != 0)
            {
                var car = NativeWorld.GetVehicleInstanceFromHandle(_currentCarHandle);
                var playAnim = Main.PlayerPed.GetAnimationController();

                switch (_state)
                {
                    case SearchState.Opening:
                        {
                            var animSet = "amb@car_stash";
                            var animName = "open_boot";
                            if (!playAnim.IsPlaying(animSet, animName))
                                playAnim.Play(animSet, animName, 1.0f);

                            var openTime = playAnim.GetCurrentAnimationTime(animSet, animName);
                            if (openTime > 0.4f)
                                OPEN_CAR_DOOR(_currentCarHandle, 5);

                            if (openTime > 0.95f)
                            {
                                playAnim.Play(animSet, "boot_withdraw", 1.0f);
                                _state = SearchState.Withdrawing;
                            }
                        }
                        break;
                    case SearchState.Withdrawing:
                        {
                            var animSet = "amb@car_stash";
                            var animName = "boot_withdraw";
                            var withdrawTime = playAnim.GetCurrentAnimationTime(animSet, animName);
                            if (withdrawTime > 0.95f)
                            {
                                var chance = Main.GenerateRandomNumber(0, 99);

                                if (chance < SearchPoliceTrunks.chance)
                                {
                                    var rng = Main.GenerateRandomNumber(1, 3);
                                    switch (rng)
                                    {
                                        case 1:
                                            Main.TryShowMessage("You found a combat shotgun.");
                                            GIVE_WEAPON_TO_CHAR(Main.PlayerHandle, (int)eWeaponType.WEAPON_BARETTA, 10, false);
                                            break;
                                        case 2:
                                            Main.TryShowMessage("You found a pistol.");
                                            GIVE_WEAPON_TO_CHAR(Main.PlayerHandle, (int)eWeaponType.WEAPON_PISTOL, 15, false);
                                            break;
                                        case 3:
                                            Main.TryShowMessage("You found some armor.");
                                            Main.PlayerPed.AddArmourToChar(Main.GenerateRandomNumber(10, 25));
                                            break;
                                    }
                                }
                                else
                                {
                                    Main.TryShowMessage("You found nothing.");
                                    _state = SearchState.Closing;
                                }
                                playAnim.Play(animSet, "open_boot",1.0f);
                                _state = SearchState.Closing;
                            }
                        }
                        break;
                    case SearchState.Closing:
                        {
                            if (!playAnim.IsPlaying("car_boot", "close_boot"))
                                playAnim.Play("car_boot", "close_boot", 1.0f);

                            var animSet = "car_boot";
                            var animName = "close_boot";
                            var closeTime = playAnim.GetCurrentAnimationTime(animSet, animName);
                            if (closeTime > 0.5f)
                            {
                                SHUT_CAR_DOOR(_currentCarHandle, 5);
                                SET_PLAYER_CONTROL(Main.PlayerIndex, true);
                                SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(Main.PlayerHandle, false);
                                searchedVehicles.Add(_currentCarHandle);
                                _state = SearchState.Done;
                            }
                        }
                        break;
                    case SearchState.Done:
                        _state = SearchState.None;
                        _currentCarHandle = 0;
                        break;
                }
                return;
            }

            foreach (var kvp in PedAndVehicleHelper.VehHandles)
            {
                var carHandle = kvp.Value;

                if (carHandle == 0)
                    continue;

                var car = NativeWorld.GetVehicleInstanceFromHandle(carHandle);

                if (car == null || !car.Exists() || car.Matrix.Pos == new Vector3(0f, 0f, 0f))
                {
                    if (searchedVehicles.Contains(carHandle))
                        searchedVehicles.Remove(carHandle);

                    continue;
                }

                if (searchedVehicles.Contains(carHandle))
                    continue;

                if (!IS_EMERGENCY_SERVICES_VEHICLE(carHandle))
                {
                    searchedVehicles.Add(carHandle);
                    continue;
                }

                if (IS_CAR_DEAD(carHandle))
                {
                    searchedVehicles.Add(carHandle);
                    continue;
                }   

                GET_DRIVER_OF_CAR(carHandle, out int driver);

                if (driver != 0)
                    continue;

                if (Vector3.Distance(Main.PlayerPos, car.Matrix.Pos) < 5f)
                {
                    var vehForward = car.Matrix.GetForward();
                    var trunkPos = car.Matrix.Pos + vehForward * -2.5f;
                    float distToTrunk = Vector3.Distance(Main.PlayerPos, trunkPos);
                    if (distToTrunk < 1.5f && !IS_CAR_DOOR_DAMAGED(carHandle, 5))
                    {
                        if (!_messageShown)
                        {
                            IVGame.ShowSubtitleMessage("Press ~INPUT_PICKUP~ to search the trunk.", 5000);
                            _messageShown = true;
                        }

                        if (NativeControls.IsGameKeyPressed(0, GameKey.Action))
                        {
                            _currentCarHandle = carHandle;
                            Main.PlayerPed.SetHeading(car.GetHeading());
                            var playAnim = Main.PlayerPed.GetAnimationController();
                            REQUEST_ANIMS("amb@car_stash");
                            REQUEST_ANIMS("car_boot");
                            playAnim.Play("amb@car_stash", "open_boot", 1.0f);
                            _state = SearchState.Opening;
                            return;
                        }
                    }
                    else
                    {
                        if (_messageShown)
                        {
                            _messageShown = false;
                        }
                    }
                }
            }
        }

        private static bool IsPlayerSeenWhileSearching()
        {
            if (_state == SearchState.Opening || _state == SearchState.Withdrawing)
            {
                if (PlayerHelper.IsPlayerSeenByPolice())
                {
                    return true;
                }
            }
            
             return false;  
        }
    }
}

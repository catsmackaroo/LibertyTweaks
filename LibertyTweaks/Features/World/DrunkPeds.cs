using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class DrunkPeds
    {
        private static bool _enable;

        private static int _chanceGangsDrunk;
        private static int _chanceGangsHigh;
        private static int _chanceBumsDrunk;
        private static int _chanceBumsHigh;
        private static int _chanceCiviliansDrunk;
        private static int _chanceCiviliansHigh;

        private static float _dayChanceMultiplier = 0.1f;

        private static readonly HashSet<int> _notApplicable = new HashSet<int>();
        private static readonly HashSet<int> _drunkards_or_fiends = new HashSet<int>();

        private const int minRng = 0;
        private const int maxRng = 99;

        private static readonly Dictionary<int, PedState> _pedStates = new Dictionary<int, PedState>();
        private static readonly Dictionary<int, DateTime> _lastFOffTime = new Dictionary<int, DateTime>();
        private static readonly TimeSpan FOffCooldown = TimeSpan.FromSeconds(10);

        private enum PedState
        {
            Drunk,
            High
        }

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            DrunkPeds.Section = section;
            var name = "Intoxicated Peds";
            _enable = settings.GetBoolean(section, $"{name}", false);

            _chanceGangsDrunk = settings.GetInteger(section, $"{name} - Chance for Gang Members Drunk", 4);
            _chanceGangsHigh = settings.GetInteger(section, $"{name} - Chance for Gang Members High", 2);
            _chanceBumsDrunk = settings.GetInteger(section, $"{name} - Chance for Hobos Drunk", 25);
            _chanceBumsHigh = settings.GetInteger(section, $"{name} - Chance for Hobos High", 15);
            _chanceCiviliansDrunk = settings.GetInteger(section, $"{name} - Chance for Civilians Drunk", 2);
            _chanceCiviliansHigh = settings.GetInteger(section, $"{name} - Chance for Civilians High", 1);

            _dayChanceMultiplier = settings.GetFloat(section, $"{name} - Day Chance Multiplier", 0.1f);

            if (_enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!_enable)
                return;


            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                var ped = kvp.Value;

                CleanupSets(ped);

                if (IS_CHAR_IN_ANY_CAR(ped) || IS_PED_A_MISSION_PED(ped))
                {
                    _notApplicable.Add(ped);
                    continue;
                }

                if (_notApplicable.Contains(ped))
                    continue;

                if (_drunkards_or_fiends.Contains(ped))
                {
                    var pPed = NativeWorld.GetPedInstanceFromHandle(ped);
                    //NativeCheckpoint.DrawCheckpoint(pPed.Matrix.Pos, 1f, System.Drawing.Color.Red);

                    if (_pedStates.TryGetValue(ped, out var state))
                    {
                        SET_CHAR_WANTED_BY_POLICE(ped, true);

                        if (state == PedState.Drunk)
                        {
                            if (IS_CHAR_GETTING_UP(ped))
                                continue;

                            if (!IS_PED_RAGDOLL(ped))
                                ActivateDrunkRagdollForPed(ped, 10000);

                            bool isPlayerTooClose = Vector3.Distance(Main.PlayerPos, pPed.Matrix.Pos) < 2f;

                            if (isPlayerTooClose && CanSayFOff(ped))
                            {
                                pPed.SayAmbientSpeech("GENERIC_FUCK_OFF");
                                _lastFOffTime[ped] = DateTime.UtcNow;
                            }

                            if (Main.GenerateRandomNumber(0, 100) < 10)
                            {
                                Vector3 basePos = pPed.Matrix.Pos;
                                Vector3 rndMovement = basePos;

                                if (Main.GenerateRandomNumber(0, 100) < 50)
                                    rndMovement.X += Main.GenerateRandomNumberFloat(1f, 3f);
                                else
                                    rndMovement.X -= Main.GenerateRandomNumberFloat(1f, 3f);

                                if (Main.GenerateRandomNumber(0, 100) < 50)
                                    rndMovement.Y += Main.GenerateRandomNumberFloat(1f, 3f);
                                else
                                    rndMovement.Y -= Main.GenerateRandomNumberFloat(1f, 3f);

                                CREATE_NM_MESSAGE(true, (int)eNaturalMotionMessageID.nm119_leanToPosition);
                                SET_NM_MESSAGE_VEC3(121, rndMovement);
                                SET_NM_MESSAGE_FLOAT(122, 0.2f);
                                SEND_NM_MESSAGE(ped);
                            }
                        }
                        else if (state == PedState.High)
                        {
                            if (!IS_PED_RAGDOLL(ped))
                                ActivateDrunkRagdollForPed(ped, 999999);
                        }
                    }
                    continue;
                }

                PopulatePotentialDrunks(ped);
            }

            //IVGame.ShowSubtitleMessage($"Nonapplicable: {_notApplicable.Count}, drunks: {_fighting.Count}");
        }

        private static bool CanSayFOff(int ped)
        {
            if (!_lastFOffTime.TryGetValue(ped, out var lastTime))
                return true;
            return (DateTime.UtcNow - lastTime) > FOffCooldown;
        }

        private static void PopulatePotentialDrunks(int ped)
        {
            if (IS_CHAR_DEAD(ped))
                _notApplicable.Add(ped);

            if (IS_CHAR_IN_WATER(ped))
                _notApplicable.Add(ped);

            GET_PED_TYPE(ped, out uint type);

            int chanceDrunk = 0, chanceHigh = 0;

            if (PedAndVehicleHelper.AnyGang.Contains(type))
            {
                chanceDrunk = _chanceGangsDrunk;
                chanceHigh = _chanceGangsHigh;
            }
            else if (type == (uint)ePedType.PED_TYPE_BUM)
            {
                chanceDrunk = _chanceBumsDrunk;
                chanceHigh = _chanceBumsHigh;
            }
            else if (type == (uint)ePedType.PED_TYPE_CIV_MALE || type == (uint)ePedType.PED_TYPE_CIV_FEMALE)
            {
                chanceDrunk = _chanceCiviliansDrunk;
                chanceHigh = _chanceCiviliansHigh;
            }

            GET_TIME_OF_DAY(out int hour, out _);
            bool isNight = (hour >= 18 || hour < 6);

            if (!isNight)
            {
                chanceDrunk = (int)Math.Floor(chanceDrunk * _dayChanceMultiplier);
                chanceHigh = (int)Math.Floor(chanceHigh * _dayChanceMultiplier);
            }

            var rngDrunk = Main.GenerateRandomNumber(minRng, maxRng);
            var rngHigh = Main.GenerateRandomNumber(minRng, maxRng);

            if (rngDrunk < chanceDrunk)
            {
                _drunkards_or_fiends.Add(ped);
                _pedStates[ped] = PedState.Drunk;
                return;
            }
            if (rngHigh < chanceHigh)
            {
                _drunkards_or_fiends.Add(ped);
                _pedStates[ped] = PedState.High;
                return;
            }

            _notApplicable.Add(ped);
        }

        private static void ActivateDrunkRagdollForPed(int ped, int ragdollTime)
        {
            SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(ped, true);
            SWITCH_PED_TO_RAGDOLL(ped, 0, ragdollTime, true, true, true, false);
            CREATE_NM_MESSAGE(true, (int)eNaturalMotionMessageID.nm079_bodyBalance);
            SET_NM_MESSAGE_FLOAT(89, 8.70000000f);
            SET_NM_MESSAGE_FLOAT(98, 0.60000000f);
            SET_NM_MESSAGE_FLOAT(81, 8.39999900f);
            SET_NM_MESSAGE_FLOAT(82, 0.70000000f);
            SET_NM_MESSAGE_INT(85, ragdollTime + 1);
            SET_NM_MESSAGE_BOOL(95, true);
            SET_NM_MESSAGE_FLOAT(101, 0.80000000f);
            SET_NM_MESSAGE_FLOAT(102, 999.00000000f);
            SET_NM_MESSAGE_FLOAT(84, 1.40000000f);
            SET_NM_MESSAGE_FLOAT(83, 1.95000000f);
            SET_NM_MESSAGE_FLOAT(94, 1.00000000f);
            SET_NM_MESSAGE_FLOAT(110, 0.00000000f);
            SET_NM_MESSAGE_FLOAT(111, 0.10000000f);
            SET_NM_MESSAGE_FLOAT(112, 0.10000000f);
            SET_NM_MESSAGE_FLOAT(108, 0.00000000f);
            SET_NM_MESSAGE_FLOAT(113, 0.60000000f);
            SET_NM_MESSAGE_FLOAT(109, 0.20000000f);
            SET_NM_MESSAGE_FLOAT(91, 0.10000000f);
            SET_NM_MESSAGE_FLOAT(93, 0.10000000f);
            SET_NM_MESSAGE_FLOAT(106, -0.30000000f);
            SEND_NM_MESSAGE(ped);
        }

        public static void CleanupSets(int ped)
        {
            if (!DOES_CHAR_EXIST(ped))
            {
                _notApplicable.Remove(ped);
                _drunkards_or_fiends.Remove(ped);
                _pedStates.Remove(ped);
                _lastFOffTime.Remove(ped);
            }
            else
            {
                var pPed = NativeWorld.GetPedInstanceFromHandle(ped);
                if (Vector3.Distance(pPed.Matrix.Pos, Main.PlayerPos) > 100f)
                {
                    _notApplicable.Remove(ped);
                    _drunkards_or_fiends.Remove(ped);
                    _lastFOffTime.Remove(ped);
                }
            }
        }
    }
}
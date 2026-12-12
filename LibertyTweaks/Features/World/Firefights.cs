using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using CCL.GTAIV;
using System.Numerics;
using System;

namespace LibertyTweaks
{
    internal class Firefights
    {
        private static bool _enable = false;

        private static int _chanceGangs;

        private static bool _giveWeapons;
        private static int _weaponChanceGangs;

        private const int MinRng = 0;
        private const int MaxRng = 100;
        private const float CombatRadius = 35.0f;

        private static readonly HashSet<int> _notApplicable = new HashSet<int>();
        private static readonly HashSet<int> _fighting = new HashSet<int>();

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            Firefights.Section = section;
            var name = "Random Firefights";
            _enable = settings.GetBoolean(section, $"{name}", false);

            _chanceGangs = settings.GetInteger(section, $"{name} - Gang Member Chance", 70);
            _weaponChanceGangs = settings.GetInteger(section, $"{name} - Gang Weapon Chance", 80);
            _giveWeapons = settings.GetBoolean(section, $"{name} - Give Weapons", true);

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

                if (!DOES_CHAR_EXIST(ped) || IS_CHAR_DEAD(ped))
                    continue;

                if (IS_CHAR_IN_ANY_CAR(ped) || IS_PED_A_MISSION_PED(ped) || ped == Main.PlayerHandle)
                {
                    _notApplicable.Add(ped);
                    continue;
                }

                if (_notApplicable.Contains(ped))
                    continue;

                if (_fighting.Contains(ped))
                {
                    ProcessFightingPed(ped);
                    continue;
                }

                EvaluatePedForFirefight(ped);
            }
        }

        private static void EvaluatePedForFirefight(int ped)
        {
            if (IS_CHAR_IN_WATER(ped))
            {
                _notApplicable.Add(ped);
                return;
            }

            GET_PED_TYPE(ped, out uint type);

            int chanceToFight = 0;
            int weaponChance = 0;

            if (PedAndVehicleHelper.AnyGang.Contains(type))
            {
                chanceToFight = _chanceGangs;
                weaponChance = _weaponChanceGangs;
            }
            GET_TIME_OF_DAY(out int hour, out _);
            bool isNight = (hour >= 20 || hour < 5);

            if (isNight)
            {
                chanceToFight = (int)(chanceToFight * 1.5f);
            }

            int rngFight = Main.GenerateRandomNumber(MinRng, MaxRng);

            if (rngFight < chanceToFight)
            {
                _fighting.Add(ped);
                InitiatePedCombat(ped, weaponChance);
                return;
            }

            _notApplicable.Add(ped);
        }

        private static void InitiatePedCombat(int ped, int weaponChance)
        {
            if (_giveWeapons)
            {
                int rngWeapon = Main.GenerateRandomNumber(MinRng, MaxRng);
                if (rngWeapon < weaponChance)
                {
                    ArmPedForFirefight(ped);
                }
            }

            _TASK_COMBAT_HATED_TARGETS_AROUND_CHAR(ped, CombatRadius);

            Main.Log($"Ped {ped} initiated in firefight.");
        }

        private static void ProcessFightingPed(int ped)
        {
            if (IS_CHAR_DEAD(ped))
            {
                _fighting.Remove(ped);
                _notApplicable.Add(ped);
                return;
            }
            _TASK_COMBAT_HATED_TARGETS_AROUND_CHAR(ped, CombatRadius);
        }

        private static void ArmPedForFirefight(int ped)
        {
            GET_PED_TYPE(ped, out uint type);

            eWeaponType weapon = eWeaponType.WEAPON_PISTOL;

            if (PedAndVehicleHelper.AnyGang.Contains(type))
            {
                eWeaponType[] gangWeapons = {
                    eWeaponType.WEAPON_PISTOL,
                    eWeaponType.WEAPON_MICRO_UZI,
                    eWeaponType.WEAPON_SHOTGUN,
                    eWeaponType.WEAPON_MP5
                };
                weapon = gangWeapons[Main.GenerateRandomNumber(0, gangWeapons.Length)];
            }
            
            GIVE_WEAPON_TO_CHAR(ped, (int)weapon, 120, true);
            SET_CURRENT_CHAR_WEAPON(ped, (int)weapon, true);
        }

        public static void CleanupSets(int ped)
        {
            if (!DOES_CHAR_EXIST(ped))
            {
                _notApplicable.Remove(ped);
                _fighting.Remove(ped);
            }
            else
            {
                IVPed pPed = NativeWorld.GetPedInstanceFromHandle(ped);
                if (pPed != null && Vector3.Distance(pPed.Matrix.Pos, Main.PlayerPos) > 120f)
                {
                    _notApplicable.Remove(ped);
                    _fighting.Remove(ped);
                }
            }
        }
    }
}
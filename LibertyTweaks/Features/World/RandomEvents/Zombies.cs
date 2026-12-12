using CCL.GTAIV;
using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System;
using System.Numerics;

namespace LibertyTweaks
{
    internal class Zombies
    {
        private static bool enable;

        private static readonly List<Vector3> locations = new List<Vector3>
        {
            new Vector3(-1553.856f, 116.559f, 3.009f),
            new Vector3(771.182f, 1320.137f, 21.617f),
            new Vector3(605.660f, 1058.860f, 2.873f),
            new Vector3(468.418f, 390.797f, 8.281f),
            new Vector3(-203.740f, 1532.887f, 22.262f),
            new Vector3(-1600.458f, 523.821f, 25.450f),
        };

        private const float ZombieTargetRadius = 50.0f;
        private const float ZombieAttackDistance = 0.75f;

        private static bool _zombieSpawned = false;

        private static IVPed activeZombie = null;
        private static IVPed currentTarget = null;

        private static bool _playerHasBeenTargeted = false;

        private static int _combatTargetHandle = 0;

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            Zombies.Section = section;

            var name = "Random Events - Zombies";
            enable = settings.GetBoolean(section, $"{name}", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (Main.Episode != (int)Episode.IV)
                return;

            GET_TIME_OF_DAY(out int hour, out int minute);

            var isNightTime = hour < 3 || hour > 22;

            if (!isNightTime)
                return;

            var mpModel = 2274661858;

            REQUEST_MODEL((int)mpModel);

            if (!HAS_MODEL_LOADED((int)mpModel))
                return;

            if (IVTheScripts.IsPlayerOnAMission())
                return;

            foreach (var position in locations)
            {
                if (Vector3.Distance(Main.PlayerPos, position) < 50.0f)
                {
                    if (!_zombieSpawned)
                    {
                        SpawnZombie(position);
                        break;
                    }
                }
            }

            HandleZombieBehavior();
        }

        private static void SpawnZombie(Vector3 position)
        {
            var mpModel = 2274661858;

            REQUEST_MODEL((int)mpModel);

            if (!HAS_MODEL_LOADED((int)mpModel))
                return;

            CREATE_CHAR(
                (int)ePedType.PED_TYPE_CRIMINAL,
                (int)mpModel,
                position.X,
                position.Y,
                position.Z,
                out int zombie,
                false
            );

            var zombiePed = NativeWorld.GetPedInstanceFromHandle(zombie);

            if (zombiePed == null || !zombiePed.Exists())
                return;

            SET_AMBIENT_VOICE_NAME(
                zombie,
                "M_ZOMBIE"
            );

            SET_CHAR_COMPONENT_VARIATION(
                zombie,
                PedComponents.Hair,
                0,
                0
            );

            SET_CHAR_COMPONENT_VARIATION(
                zombie,
                PedComponents.Face,
                0,
                0
            );

            SET_CHAR_COMPONENT_VARIATION(
                zombie,
                PedComponents.Head,
                3,
                3
            );

            SET_CHAR_COMPONENT_VARIATION(
                zombie,
                PedComponents.Torso,
                4,
                1
            );

            SET_CHAR_COMPONENT_VARIATION(
                zombie,
                PedComponents.Legs,
                3,
                0
            );

            SET_CHAR_COMPONENT_VARIATION(
                zombie,
                PedComponents.Feet,
                0,
                0
            );

            CLEAR_ALL_CHAR_PROPS(zombie);

            SET_CHAR_MONEY(
                zombie,
                69
            );

            SET_ANIM_GROUP_FOR_CHAR(
                zombie,
                "MOVE_M@COWER"
            );

            SET_CHAR_RELATIONSHIP_GROUP(
                zombie,
                31
            );

            SET_RELATIONSHIP(
                5,
                31,
                0
            );

            SET_CHAR_MAX_HEALTH(
                zombie,
                400
            );

            SET_CHAR_HEALTH(
                zombie,
                400
            );

            GIVE_WEAPON_TO_CHAR(
                zombie,
                (int)eWeaponType.WEAPON_KNIFE,
                1,
                true
            );

            SET_CURRENT_CHAR_WEAPON(
                zombie,
                (int)eWeaponType.WEAPON_KNIFE,
                true
            );

            BLOCK_PED_WEAPON_SWITCHING(
                zombie,
                true
            );

            zombiePed.PreventRagdoll(true);

            SET_CHAR_AS_ENEMY(
                zombie,
                true
            );

            SET_CHAR_ALL_ANIMS_SPEED(
                zombie,
                1.25f
            );

            activeZombie = zombiePed;

            currentTarget = null;

            _combatTargetHandle = 0;

            _playerHasBeenTargeted = false;

            _zombieSpawned = true;

            MiscHelpers.FlashRadar();

            Main.Log("Zombie spawned.");
        }

        private static IVPed FindNearestTarget()
        {
            if (activeZombie == null || !activeZombie.Exists())
                return null;

            IVPed nearestPed = null;

            float nearestDistance = ZombieTargetRadius;

            Vector3 zombiePosition = activeZombie.Matrix.Pos;

            if (Main.PlayerPed != null && Main.PlayerPed.Exists())
            {
                if (!IS_CHAR_DEAD(Main.PlayerHandle))
                {
                    float playerDistance = Vector3.Distance(
                        zombiePosition,
                        Main.PlayerPos
                    );

                    if (playerDistance < nearestDistance)
                    {
                        nearestDistance = playerDistance;
                        nearestPed = Main.PlayerPed;
                    }
                }
            }

            foreach (int pedHandle in PedAndVehicleHelper.PedHandles.Values)
            {
                if (pedHandle == 0)
                    continue;

                if (pedHandle == activeZombie.GetHandle())
                    continue;

                if (pedHandle == Main.PlayerHandle)
                    continue;

                IVPed ped = NativeWorld.GetPedInstanceFromHandle(pedHandle);

                if (ped == null || !ped.Exists())
                    continue;

                if (IS_CHAR_DEAD(pedHandle))
                    continue;

                float distance = Vector3.Distance(
                    zombiePosition,
                    ped.Matrix.Pos
                );

                if (distance >= nearestDistance)
                    continue;

                nearestDistance = distance;
                nearestPed = ped;
            }

            return nearestPed;
        }

        private static void ClearCurrentTarget()
        {
            currentTarget = null;
            _combatTargetHandle = 0;
        }

        private static void HandleZombieBehavior()
        {
            if (activeZombie == null || !activeZombie.Exists())
                return;

            int zombieHandle = activeZombie.GetHandle();

            if (IS_CHAR_DEAD(zombieHandle))
            {
                activeZombie.PreventRagdoll(false);

                activeZombie = null;
                currentTarget = null;

                _combatTargetHandle = 0;
                _playerHasBeenTargeted = false;

                _zombieSpawned = false;

                return;
            }

            if (IS_CHAR_GETTING_UP(zombieHandle))
                return;

            if (activeZombie.Health > 250)
                activeZombie.PedFlags.NoHeadshots = true;
            else
                activeZombie.PedFlags.NoHeadshots = false;

            GET_CURRENT_CHAR_WEAPON(
                zombieHandle,
                out int currentZombieWeap
            );

            if (currentZombieWeap != (int)eWeaponType.WEAPON_KNIFE)
            {
                GIVE_WEAPON_TO_CHAR(
                    zombieHandle,
                    (int)eWeaponType.WEAPON_KNIFE,
                    1,
                    true
                );

                SET_CURRENT_CHAR_WEAPON(
                    zombieHandle,
                    (int)eWeaponType.WEAPON_KNIFE,
                    true
                );
            }

            SET_CHAR_RELATIONSHIP_GROUP(
                zombieHandle,
                31
            );

            SET_RELATIONSHIP(
                5,
                31,
                0
            );

            SET_CHAR_ALL_ANIMS_SPEED(
                zombieHandle,
                1.25f
            );

            if (_playerHasBeenTargeted)
            {
                currentTarget = Main.PlayerPed;

                int playerHandle = Main.PlayerHandle;

                if (_combatTargetHandle != 0)
                {
                    activeZombie.GetTaskController().ClearAll();
                    _combatTargetHandle = 0;
                }

                HandlePlayerAttack();

                return;
            }

            bool needNewTarget = false;

            if (currentTarget == null)
            {
                needNewTarget = true;
            }
            else if (!currentTarget.Exists())
            {
                needNewTarget = true;
            }
            else if (IS_CHAR_DEAD(currentTarget.GetHandle()))
            {
                needNewTarget = true;
            }
            else
            {
                float targetDistance = Vector3.Distance(
                    activeZombie.Matrix.Pos,
                    currentTarget.Matrix.Pos
                );

                if (targetDistance > ZombieTargetRadius)
                    needNewTarget = true;
            }

            if (needNewTarget)
            {
                ClearCurrentTarget();

                currentTarget = FindNearestTarget();

                if (currentTarget == null)
                    return;
            }

            if (currentTarget.GetHandle() == Main.PlayerHandle)
            {
                _playerHasBeenTargeted = true;

                if (_combatTargetHandle != 0)
                {
                    activeZombie.GetTaskController().ClearAll();
                    _combatTargetHandle = 0;
                }

                HandlePlayerAttack();

                return;
            }

            HandlePedAttack(currentTarget);
        }

        private static void HandlePlayerAttack()
        {
            int zombieHandle = activeZombie.GetHandle();

            float distance = Vector3.Distance(
                activeZombie.Matrix.Pos,
                Main.PlayerPos
            );

            var animSet = "melee_knife_core";
            var animName = "med_swipe_start_b";

            if (distance > ZombieAttackDistance)
            {
                if (!IS_CHAR_PLAYING_ANIM(
                    zombieHandle,
                    animSet,
                    animName))
                {
                    _TASK_GO_STRAIGHT_TO_COORD(
                        zombieHandle,
                        Main.PlayerPos.X,
                        Main.PlayerPos.Y,
                        Main.PlayerPos.Z,
                        4,
                        45000
                    );
                }

                return;
            }

            if (!HAVE_ANIMS_LOADED(animSet))
            {
                REQUEST_ANIMS(animSet);
                return;
            }

            if (!IS_CHAR_PLAYING_ANIM(
                zombieHandle,
                animSet,
                animName))
            {
                activeZombie.SayAmbientSpeech(
                    "generic_insult"
                );

                _TASK_PLAY_ANIM_NON_INTERRUPTABLE(
                    zombieHandle,
                    animName,
                    animSet,
                    8.0f,
                    0,
                    0,
                    1,
                    0,
                    -1
                );
            }
            else
            {
                Main.PlayerPed.AddHealth(
                    -0.1f
                );
            }
        }

        private static void HandlePedAttack(IVPed target)
        {
            if (target == null || !target.Exists())
            {
                ClearCurrentTarget();
                return;
            }

            int targetHandle = target.GetHandle();

            if (IS_CHAR_DEAD(targetHandle))
            {
                ClearCurrentTarget();
                return;
            }

            if (targetHandle == Main.PlayerHandle)
            {
                _playerHasBeenTargeted = true;

                if (_combatTargetHandle != 0)
                {
                    activeZombie.GetTaskController().ClearAll();
                    _combatTargetHandle = 0;
                }

                HandlePlayerAttack();

                return;
            }

            if (_combatTargetHandle == targetHandle)
                return;

            SET_CHAR_RELATIONSHIP_GROUP(
                activeZombie.GetHandle(),
                31
            );

            SET_RELATIONSHIP(
                5,
                31,
                0
            );

            _TASK_COMBAT(
                activeZombie.GetHandle(),
                targetHandle
            );

            SET_CHAR_KEEP_TASK(
                activeZombie.GetHandle(),
                true
            );

            _combatTargetHandle = targetHandle;
        }
    }
}
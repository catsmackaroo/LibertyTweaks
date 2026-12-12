using CCL.GTAIV;
using IVSDKDotNet;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;
using System; 

namespace LibertyTweaks
{
    internal class ImprovedRolling
    {
        public static bool Enable;

        private static bool _tutorialActive = false;
        private static bool _enableDiagonalRolling;
        private static bool _enableForwardBackwardRolling;
        private static bool _enableSniperRolling;
        private static float speed;
        private static float fwbwSpeed;

        private static bool isRollingLeft;
        private static bool isCombatRollingLeft;
        private static bool isRollingRight;
        private static bool isCombatRollingRight;
        private static bool isCombatRollingForward;
        private static bool isCombatRollingBackward;
        private static bool isRolling;

        private static DateTime _lastDiagonalRollTime = DateTime.MinValue;

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            ImprovedRolling.Section = section;
            var name = "Improved Rolling";
            Enable = settings.GetBoolean(section, $"{name}", false);
            _enableDiagonalRolling = settings.GetBoolean(section, $"{name} - Diagonal Rolling", false);
            _enableForwardBackwardRolling = settings.GetBoolean(section, $"{name} - Forward/Backward Rolling", false);
            _enableSniperRolling = settings.GetBoolean(section, $"{name} - Sniper Rolling", false);
            speed = settings.GetFloat(section, $"{name} - Speed", 1.4f);
            fwbwSpeed = settings.GetFloat(section, $"{name} - Forward/Backward Speed", 1.0f);

            if (Enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!Enable || IS_PAUSE_MENU_ACTIVE() || IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                return;

            if (IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("FAU4_TUT_02") && !_tutorialActive)
            {
                Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(5), "Main", () =>
                {
                    Main.TryShowMessage("You may also roll diagonally, forward, and backward.");
                });
                _tutorialActive = true;
            }

            isRollingLeft = IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "ev_dives", "plyr_roll_left");
            isCombatRollingLeft = IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "move_crouch_rifle", "crouch_roll_l");
            isRollingRight = IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "ev_dives", "plyr_roll_right");
            isCombatRollingRight = IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "move_crouch_rifle", "crouch_roll_r");
            isCombatRollingForward = IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "move_crouch_rifle", "crouch_roll_fwd");
            isCombatRollingBackward = IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "move_crouch_rifle", "crouch_roll_bwd");
            isRolling = isRollingLeft || isRollingRight || isCombatRollingForward || isCombatRollingBackward || isCombatRollingLeft || isCombatRollingRight;

            if (_enableDiagonalRolling)
                HandleDiagonalRolling();

            if (_enableForwardBackwardRolling)
                HandleForwardBackwardRolling();

            if (_enableSniperRolling)
                HandleSniperRolling();

            HandleSpeed();
        }
        private static void HandleSpeed()
        {
            if (isRolling)
            {
                SET_CHAR_ANIM_SPEED(Main.PlayerHandle, "ev_dives", "plyr_roll_left", speed);
                SET_CHAR_ANIM_SPEED(Main.PlayerHandle, "ev_dives", "plyr_roll_right", speed);
                SET_CHAR_ANIM_SPEED(Main.PlayerHandle, "move_crouch_rifle", "crouch_roll_l", speed);
                SET_CHAR_ANIM_SPEED(Main.PlayerHandle, "move_crouch_rifle", "crouch_roll_r", speed);
                SET_CHAR_ANIM_SPEED(Main.PlayerHandle, "move_crouch_rifle", "crouch_roll_fwd", fwbwSpeed);
                SET_CHAR_ANIM_SPEED(Main.PlayerHandle, "move_crouch_rifle", "crouch_roll_bwd", fwbwSpeed);
            }
        }
        private static void HandleSniperRolling()
        {
            int currentWeapon = WeaponHelpers.GetCurrentWeaponType();
            if (currentWeapon == (int)IVSDKDotNet.Enums.eWeaponType.WEAPON_M40A1
                || currentWeapon == (int)IVSDKDotNet.Enums.eWeaponType.WEAPON_SNIPERRIFLE
                || currentWeapon == (int)IVSDKDotNet.Enums.eWeaponType.WEAPON_EPISODIC_15)
            {
                if (WeaponHelpers.IsPlayerAiming()
                && (PlayerHelper.IsAimKeyPressedOnController() || NativeControls.IsGameKeyPressed(0, GameKey.Aim)))
                {
                    if (NativeControls.IsGameKeyPressed(0, GameKey.MoveLeft) && NativeControls.IsGameKeyPressed(0, GameKey.Jump))
                    {
                        CLEAR_CHAR_TASKS_IMMEDIATELY(Main.PlayerHandle);
                        _TASK_COMBAT_ROLL(Main.PlayerHandle, 0);
                    }

                    if (NativeControls.IsGameKeyPressed(0, GameKey.MoveRight) && NativeControls.IsGameKeyPressed(0, GameKey.Jump))
                    {

                        CLEAR_CHAR_TASKS_IMMEDIATELY(Main.PlayerHandle);
                        _TASK_COMBAT_ROLL(Main.PlayerHandle, 1);
                    }
                }
            }
        }
        private static void HandleForceInRolls()
        {
            if (isRolling)
            {
                if (NativeControls.IsGameKeyPressed(0, GameKey.MoveForward))
                    Main.PlayerPed.ApplyForceRelative(new Vector3(0, 0.35f, 0));
                else if (NativeControls.IsGameKeyPressed(0, GameKey.MoveBackward))
                    Main.PlayerPed.ApplyForceRelative(new Vector3(0, -0.35f, 0));
                else if (NativeControls.IsGameKeyPressed(0, GameKey.MoveLeft))
                    Main.PlayerPed.ApplyForceRelative(new Vector3(-0.35f, 0, 0));
                else if (NativeControls.IsGameKeyPressed(0, GameKey.MoveRight))
                    Main.PlayerPed.ApplyForceRelative(new Vector3(0.35f, 0, 0));
            }
        }

        private static void HandleForwardBackwardRolling()
        {
            if (isRolling) return;

            if (NativeControls.IsGameKeyPressed(0, GameKey.MoveForward)
                && NativeControls.IsGameKeyPressed(0, GameKey.Jump)
                && WeaponHelpers.IsPlayerAiming()
                && !NativeControls.IsGameKeyPressed(0, GameKey.MoveRight)
                && !NativeControls.IsGameKeyPressed(0, GameKey.MoveLeft)
                && (PlayerHelper.IsAimKeyPressedOnController() || NativeControls.IsGameKeyPressed(0, GameKey.Aim)))
            {
                CLEAR_CHAR_TASKS_IMMEDIATELY(Main.PlayerHandle);
                _TASK_COMBAT_ROLL(Main.PlayerHandle, 2);
            }

            if (NativeControls.IsGameKeyPressed(0, GameKey.MoveBackward)
                && NativeControls.IsGameKeyPressed(0, GameKey.Jump)
                && WeaponHelpers.IsPlayerAiming()
                && !NativeControls.IsGameKeyPressed(0, GameKey.MoveRight)
                && !NativeControls.IsGameKeyPressed(0, GameKey.MoveLeft))
            {
                CLEAR_CHAR_TASKS_IMMEDIATELY(Main.PlayerHandle);
                _TASK_COMBAT_ROLL(Main.PlayerHandle, 3);
            }
        }
        private static void HandleDiagonalRolling()
        {
            if (isCombatRollingLeft || isCombatRollingRight || isCombatRollingForward || isCombatRollingBackward) return;

            if ((DateTime.UtcNow - _lastDiagonalRollTime).TotalMilliseconds < 500)
                return;

            if (NativeControls.IsGameKeyPressed(0, GameKey.MoveForward)
                && NativeControls.IsGameKeyPressed(0, GameKey.Jump)
                && WeaponHelpers.IsPlayerAiming()
                && NativeControls.IsGameKeyPressed(0, GameKey.MoveRight)
                && !NativeControls.IsGameKeyPressed(0, GameKey.MoveLeft)
                && (PlayerHelper.IsAimKeyPressedOnController() || NativeControls.IsGameKeyPressed(0, GameKey.Aim)))
            {
                CancelCurrentDefaultRoll();
                Main.PlayerPed.CurrentHeading -= 20;
                _TASK_COMBAT_ROLL(Main.PlayerHandle, 2);
                _lastDiagonalRollTime = DateTime.UtcNow;
                return;
            }

            if (NativeControls.IsGameKeyPressed(0, GameKey.MoveForward)
                && NativeControls.IsGameKeyPressed(0, GameKey.Jump)
                && WeaponHelpers.IsPlayerAiming()
                && !NativeControls.IsGameKeyPressed(0, GameKey.MoveRight)
                && NativeControls.IsGameKeyPressed(0, GameKey.MoveLeft))
            {
                CancelCurrentDefaultRoll();
                Main.PlayerPed.CurrentHeading += 20;
                _TASK_COMBAT_ROLL(Main.PlayerHandle, 2);
                _lastDiagonalRollTime = DateTime.UtcNow;
                return;
            }

            if (NativeControls.IsGameKeyPressed(0, GameKey.MoveBackward)
                && NativeControls.IsGameKeyPressed(0, GameKey.Jump)
                && WeaponHelpers.IsPlayerAiming()
                && NativeControls.IsGameKeyPressed(0, GameKey.MoveRight)
                && !NativeControls.IsGameKeyPressed(0, GameKey.MoveLeft))
            {
                CancelCurrentDefaultRoll();
                Main.PlayerPed.CurrentHeading += 20;
                _TASK_COMBAT_ROLL(Main.PlayerHandle, 3);
                _lastDiagonalRollTime = DateTime.UtcNow;
                return;
            }

            if (NativeControls.IsGameKeyPressed(0, GameKey.MoveBackward)
                && NativeControls.IsGameKeyPressed(0, GameKey.Jump)
                && WeaponHelpers.IsPlayerAiming()
                && !NativeControls.IsGameKeyPressed(0, GameKey.MoveRight)
                && NativeControls.IsGameKeyPressed(0, GameKey.MoveLeft))
            {
                CancelCurrentDefaultRoll();
                Main.PlayerPed.CurrentHeading -= 20;
                _TASK_COMBAT_ROLL(Main.PlayerHandle, 3);
                _lastDiagonalRollTime = DateTime.UtcNow;
                return;
            }
        }

        private static void CancelCurrentDefaultRoll()
        {
            if (isRollingLeft || isRollingRight)
            {
                CLEAR_CHAR_TASKS_IMMEDIATELY(Main.PlayerHandle);
                _lastDiagonalRollTime = DateTime.MinValue;
            }
        }
    }
}

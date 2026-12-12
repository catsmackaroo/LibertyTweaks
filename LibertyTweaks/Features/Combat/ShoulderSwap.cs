using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System;
using System.Numerics;
using System.Windows.Forms;
using static IVSDKDotNet.Native.Natives;

// Credits: ServalEd & catsmackaroo

namespace LibertyTweaks
{
    internal class ShoulderSwap
    {
        private static bool enable;
        public static bool enableCustomKeys;
        private static bool enableResetWhenNotAiming;
        public static Keys key;

        private static bool _tutorialActive = false;    

        // Controller Support
        private static ControllerButton controllerKey1;
        private static DateTime lastProcessTime = DateTime.MinValue;
        private static readonly TimeSpan delay = TimeSpan.FromMilliseconds(500);

        private static bool IsSwapped = false;
        private static int obj1 = 0;
        private static int obj2 = 0;
        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            ShoulderSwap.Section = section;
            enable = settings.GetBoolean(section, "Shoulder Swap", false);
            enableCustomKeys = settings.GetBoolean(section, "Shoulder Swap - Custom Keys", false);
            enableResetWhenNotAiming = settings.GetBoolean(section, "Shoulder Swap - Reset When Not Aiming", false);
            key = settings.GetKey(section, "Shoulder Swap - Key", Keys.B);
            controllerKey1 = (ControllerButton)settings.GetInteger(section, "Shoulder Swap - Controller Key", (int)ControllerButton.BUTTON_BUMPER_LEFT);

            if (enable)
            {
                Main.Log("script initialized...");
                Main.Log($"Key: {key} | Controller Key: {controllerKey1} | Reset When Not Aiming: {enableResetWhenNotAiming}");

            }
        }

        public static void Process()
        {
            if (!enable || IS_PAUSE_MENU_ACTIVE() || IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
                return;

            IsSwapped = !IsSwapped;
        }
        public static IVObject GetObjectInstFromHandle(int objectHandle)
        {
            UIntPtr at = IVPools.GetObjectPool().GetAt((uint)objectHandle);
            if (at != UIntPtr.Zero)
            {
                return IVObject.FromUIntPtr(at);
            }

            return null;
        }
        public static void Tick()
        {
            if (!enable || IS_PAUSE_MENU_ACTIVE())
                return;

            if (IsSwapped && FirstPersonActive())
            {
                if (obj1 != 0)
                    DELETE_OBJECT(ref obj1);

                if (obj2 != 0)
                    DELETE_OBJECT(ref obj2);
            }

            if (IsSwapped && IS_CHAR_IN_ANY_CAR(Main.PlayerHandle))
            {
                if (obj1 != 0)
                    DELETE_OBJECT(ref obj1);

                if (obj2 != 0)
                    DELETE_OBJECT(ref obj2);

                IsSwapped = false;
            }

            if (IS_THIS_HELP_MESSAGE_BEING_DISPLAYED("ROM6_32") && !_tutorialActive)
            {
                _tutorialActive = true;
                Main.TheDelayedCaller.Add(TimeSpan.FromSeconds(5), "Main", () =>
                {
                    Main.TryShowMessage("Use ~INPUT_PICKUP~ to swap shoulder view.");
                });
            }

            if (CanSwap())
            {
                if (NativeControls.IsGameKeyPressed(0, GameKey.Action) || NativeControls.IsControllerButtonPressed(0, controllerKey1))
                {
                    if (DateTime.Now - lastProcessTime >= delay)
                    {
                        Process();
                        lastProcessTime = DateTime.Now;
                    }
                }
            }

            NativeCamera cam = NativeCamera.GetGameCam();
            if (cam == null) return;

            if (CanSwap())
            {
                if (IsSwapped == true)
                {
                    if (obj2 == 0)
                    {
                        CREATE_OBJECT(GET_HASH_KEY("bm_poolcue"), Main.PlayerPed.Matrix.Pos + new Vector3(0f, 0f, 20f), out obj2, true);
                        SET_OBJECT_DYNAMIC(obj2, false);
                        ATTACH_OBJECT_TO_PED(obj2, Main.PlayerHandle, (uint)eBone.BONE_ROOT, 0.45f, 0.1f, 0.2f, 0f, 0f, 0f, 0);
                    }
                    else
                    {
                        SET_OBJECT_COLLISION(obj2, true);
                        SET_OBJECT_ALPHA(obj2, 0);
                        GET_CHAR_HEADING(Main.PlayerHandle, out float pHeading);
                        SET_OBJECT_HEADING(obj2, pHeading);
                    }
                }
                else
                {
                    if (obj2 != 0 && IsSwapped == false)
                    {
                        DELETE_OBJECT(ref obj2);
                    }
                }
            }
            else
            {
                if (enableResetWhenNotAiming)
                    IsSwapped = false;

                if (obj1 != 0 && IsSwapped == false)
                {
                    DELETE_OBJECT(ref obj1);
                }
                if (obj2 != 0 && IsSwapped == false)
                {
                    DELETE_OBJECT(ref obj2);
                }
            }

            EnsureObjectInvisible();
        }
        private static bool FirstPersonActive()
        {
            if (FirstPerson.enable && FirstPerson.fpCam != null)
                return (FirstPerson.fpCam.IsActive);
            else
                return WeaponHelpers.GetCurrentWeaponInfo().WeaponFlags.FirstPerson;
        }
        private static void EnsureObjectInvisible()
        {
            if (obj1 != 0)
            {
                SET_OBJECT_VISIBLE(obj1, false);
                SET_OBJECT_ALPHA(obj1, 0);
            }
            if (obj2 != 0)
            {
                SET_OBJECT_VISIBLE(obj2, false);
                SET_OBJECT_ALPHA(obj2, 0);
            }
        }
        private static bool CanSwap()
        {
            if (Main.PlayerPed.RagdollStatus != 2) return false;

            if (WeaponHelpers.IsHoldingGun() || WeaponHelpers.GetCurrentWeaponInfo().WeaponSlot == 8) 
            {
                if (NativeControls.IsGameKeyPressed(0, GameKey.Aim) 
                    || PlayerHelper.IsAimKeyPressedOnController() || NativeControls.IsGameKeyPressed(0, GameKey.Attack)
                    || WeaponHelpers.IsPlayerAiming())
                {
                    return true;
                }
            }

            return false;
        }
    }
}

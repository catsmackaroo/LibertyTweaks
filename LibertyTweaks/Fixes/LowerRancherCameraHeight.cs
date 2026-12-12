using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System.Numerics;
using static IVSDKDotNet.Native.Natives;

// Credits: catsmackaroo

namespace LibertyTweaks
{
    internal class LowerRancherCameraHeight
    {
        private static bool enable;
        private static Vector3 lastHeightOffset = Vector3.Zero;
        private const float lerpFactor = 0.05f;
        private static Vector3 targetHeight = new Vector3(0, 0, -0.25f);
        private static readonly Vector3 defaultTargetHeight = targetHeight;

        private const uint RANCHER_MODEL = 1390084576; 
        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            LowerRancherCameraHeight.section = section;
            enable = settings.GetBoolean(section, "Lower Rancher Camera Height", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable || IS_PAUSE_MENU_ACTIVE()) return;


            NativeCamera cam = NativeCamera.GetGameCam();
            if (Main.PlayerPed == null || cam == null) return;

            if (Main.IsPlayerInCarProper)
            {
                targetHeight = defaultTargetHeight;

                GET_CAR_CHAR_IS_USING(Main.PlayerHandle, out int vehicle);
                GET_CAR_MODEL(vehicle, out uint modelValue);

                if (WeaponHelpers.IsTryingToDriveBy())
                    targetHeight = Vector3.Zero;

                if (modelValue != RANCHER_MODEL)
                    targetHeight = Vector3.Zero;
            }
            else
            {
                targetHeight = Vector3.Zero;
            }

            HandleCarCamHeight( cam);
        }

        private static void HandleCarCamHeight(NativeCamera cam)
        {
            lastHeightOffset = Vector3.Lerp(lastHeightOffset, targetHeight, lerpFactor);
            cam.Position += lastHeightOffset;
        }
    }
}

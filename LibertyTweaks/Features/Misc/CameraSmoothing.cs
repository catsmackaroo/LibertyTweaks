using IVSDKDotNet;
using System.Numerics; 
using CCL.GTAIV;

namespace LibertyTweaks
{
    internal class CameraInertia
    {
        private static bool enable;
        private static Vector3 smoothedPosition = Vector3.Zero;
        private static Vector3 smoothedRotation = Vector3.Zero;
        public static string section { get; private set; }
        private const float inertia = 0.65f;
        private const float maxPositionOffset = 15.0f;
        private const float maxRotationOffset = 15.0f;

        public static void Init(SettingsFile settings, string section)
        {
            CameraInertia.section = section;
            enable = settings.GetBoolean(section, "Always Show Dot With Gun", true);

            if (enable)
                Main.Log("script initialized...");
        }
        public static void Tick()
        {
            if (!enable)
            {
                return;
            }

            var cam = NativeCamera.GetGameCam();
            if (cam == null || cam.Handle == 0 || Main.PlayerPed == null || Main.PlayerPed.Matrix == null)
                return;

            if (smoothedPosition == Vector3.Zero)
                smoothedPosition = cam.Position;

            if (smoothedRotation == Vector3.Zero)
                smoothedRotation = cam.Rotation;

            smoothedPosition = CommonHelpers.SmoothStepVector3(smoothedPosition, cam.Position, inertia);
            smoothedRotation = CommonHelpers.SmoothStepVector3(smoothedRotation, cam.Rotation, inertia);

            Vector3 positionOffset = smoothedPosition - cam.Position;
            if (positionOffset.Length() > maxPositionOffset)
                smoothedPosition = cam.Position + Vector3.Normalize(positionOffset) * maxPositionOffset;

            Vector3 rotationOffset = smoothedRotation - cam.Rotation;
            if (rotationOffset.Length() > maxRotationOffset)
                smoothedRotation = cam.Rotation + Vector3.Normalize(rotationOffset) * maxRotationOffset;

            cam.Position = smoothedPosition;
            cam.Rotation = smoothedRotation;
        }
    }
}

using CCL.GTAIV;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class NoProofsForPeds
    {

        public static bool enable;
        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            NoProofsForPeds.section = section;
            enable = settings.GetBoolean(section, "No Proofs For Peds (Experimental)", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            foreach (var kvp in PedAndVehicleHelper.PedHandles)
            {
                int pedHandle = kvp.Value;
                IVPed ped = NativeWorld.GetPedInstanceFromHandle(pedHandle);
                var isBulletProof = ped.PhysicalFlags.BulletProof;
                var isFireProof = ped.PhysicalFlags.FireProof;
                var isCollisionProof = ped.PhysicalFlags.CollisionProof;

                var hasAnyProofs = isBulletProof || isFireProof || isCollisionProof;

                if (hasAnyProofs) 
                {
                    ped.PhysicalFlags.BulletProof = false;
                    ped.PhysicalFlags.FireProof = false;
                    ped.PhysicalFlags.CollisionProof = false;

                }
            }
        }
    }
}

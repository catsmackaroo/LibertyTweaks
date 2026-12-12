using IVSDKDotNet.Enums;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using System.Collections.Generic;
using System.Linq;
using CCL.GTAIV;
using System.Numerics;

namespace LibertyTweaks
{
    internal class AlarmOnExplosions
    {
        private static bool _enable;
        private static int _chance;
        private static HashSet<int> processed = new HashSet<int>();

        public static string section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            AlarmOnExplosions.section = section;
            var name = "Car Alarms After Explosions";
            _enable = settings.GetBoolean(section, $"{name}", false);
            _chance = settings.GetInteger(section, $"{name} - Chance", 40);

            if (_enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!_enable)
                return;

            if (!Main.IsExplosionNearPlayer)
                return;

            foreach (var kvp in PedAndVehicleHelper.VehHandles)
            {
                int car = kvp.Value;

                if (!DOES_VEHICLE_EXIST(car))
                {
                    processed.Remove(car);
                    continue;
                }

                if (processed.Contains(car))
                    continue;

                var vCar = NativeWorld.GetVehicleInstanceFromHandle(car);
                if (vCar == null || !vCar.Exists() || IS_CAR_DEAD(car) || vCar.EngineRevs > 0)
                    continue;

                int rng = Main.GenerateRandomNumber(0, 100);
                if (rng < _chance)
                {
                    SET_VEH_ALARM(car, true);
                    TRIGGER_VEH_ALARM(car);
                }

                processed.Add(car);
            }
        }

    }
}

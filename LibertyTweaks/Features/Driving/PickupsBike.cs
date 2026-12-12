using CCL.GTAIV;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class PickupsBike
    {
        private static bool enable;
        private static bool _wasOnBike;

        private static readonly int _weapons = 15;
        private static readonly int _healthArmor = 2;

        public static string section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            PickupsBike.section = section;
            enable = settings.GetBoolean(section, "Pickups on Bikes", false);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable || IS_PAUSE_MENU_ACTIVE()) return;

            bool isOnBike = IS_CHAR_ON_ANY_BIKE(Main.PlayerHandle);

            if (isOnBike != _wasOnBike)
            {
                _wasOnBike = isOnBike;
                TogglePickups(isOnBike);
            }
        }

        private static void TogglePickups(bool canCollect)
        {
            SET_ALL_PICKUPS_OF_TYPE_COLLECTABLE_BY_CAR(_weapons, canCollect);
            SET_ALL_PICKUPS_OF_TYPE_COLLECTABLE_BY_CAR(_healthArmor, canCollect);
        }
    }
}
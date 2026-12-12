using CCL.GTAIV;
using DocumentFormat.OpenXml.Bibliography;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class MPPed
    {
        private static bool enable;
        private static readonly HashSet<int> _ignored = new HashSet<int>();
        private static int _chance = 2;
        private static readonly uint male = 2274661858;
        private static readonly uint female = 3653091386;

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            Section = section;
            enable = settings.GetBoolean(section, "Multiplayer Ped as Ped", true);
            _chance = settings.GetInteger(section, "Multiplayer Ped Chance", 2);

            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (!HAS_MODEL_LOADED((int)male))
                REQUEST_MODEL((int)male);

            if (!HAS_MODEL_LOADED((int)female))
                REQUEST_MODEL((int)female);


            foreach (int pedHandle in PedAndVehicleHelper.PedHandles.Values)
            {
                if (pedHandle == 0)
                    continue;

                FlushIgnored();

                if (_ignored.Contains(pedHandle))
                    continue;

                if (IS_CHAR_DEAD(pedHandle))
                {
                    _ignored.Add(pedHandle);
                    continue;
                }

                if (IS_PED_A_MISSION_PED(pedHandle))
                {
                    _ignored.Add(pedHandle);
                    continue;
                }

                if (MiscHelpers.CanCharSeeChar(Main.PlayerPed, pedHandle))
                {
                    _ignored.Add(pedHandle);
                    continue;
                }

                var rng = Main.GenerateRandomNumber(0, 99);
                
                if (rng < _chance)
                    SetAsMPPed(pedHandle);
                else
                    _ignored.Add(pedHandle);
            }
        }
        private static void FlushIgnored()
        {
            _ignored.RemoveWhere(ped =>
                ped == 0 || !DOES_CHAR_EXIST(ped));
        }
        private static void SetAsMPPed(int deletedPed)
        {
            if (!HAS_MODEL_LOADED((int)male) ||
                !HAS_MODEL_LOADED((int)female))
            {
                return;
            }

            GET_CHAR_COORDINATES(deletedPed, out float x, out float y, out float z);
            var wasInCar = IS_CHAR_IN_ANY_CAR(deletedPed);
            var vehicle = 0;
            if (wasInCar)
            {
                GET_CAR_CHAR_IS_USING(deletedPed, out vehicle);
                GET_CAR_COORDINATES(vehicle, out x, out y, out z);
                GET_DRIVER_OF_CAR(vehicle, out int driver);
                z = z + 10;
                if (driver != deletedPed)
                    wasInCar = false;
            }

            DELETE_CHAR(ref  deletedPed);

            uint model = Main.GenerateRandomNumber(0, 1) == 0
                ? male
                : female;

            CREATE_CHAR((int)ePedType.PED_TYPE_CIV_MALE, (int)model, x, y, z, out int mpPedHandle, true);
            SET_CHAR_RANDOM_COMPONENT_VARIATION((int)mpPedHandle);

            if (wasInCar && vehicle != 0 && DOES_VEHICLE_EXIST(vehicle))
            {
                WARP_CHAR_INTO_CAR(mpPedHandle, vehicle);
                _TASK_CAR_DRIVE_WANDER(mpPedHandle, vehicle, 10f, (int)eDrivingStyle.DRIVING_STYLE_NORMAL);
            }
            else
            {
                _TASK_WANDER_STANDARD(mpPedHandle);
            }

            //IVGame.ShowSubtitleMessage($"spawned MP ped driving: {wasInCar}");
            _ignored.Add(mpPedHandle);
            return;
        }
    }
}
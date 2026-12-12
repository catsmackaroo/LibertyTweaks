using CCL.GTAIV;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class SmootherPedals
    {
        private static bool enable;
        private static bool disableInCombat;

        private static float smoothedGas = 0f;
        private static float smoothedBrake = 0f;

        private static float GasAlphaIncrease = 0.02f;
        private static float GasAlphaDecrease = 0.45f;
        private static float BrakeAlphaIncrease = 0.05f;
        private static float BrakeAlphaDecrease = 0.2f;

        public static string Section { get; private set; }
        public static void Init(SettingsFile settings, string section)
        {
            SmootherPedals.Section = section;
            var name = "Smoother Pedals For Keyboard";
            enable = settings.GetBoolean(section, $"{name}", false);
            disableInCombat = settings.GetBoolean(section, $"{name} - Disable in Combat", false);
            GasAlphaIncrease = settings.GetFloat(section, $"{name} - Gas Increase Rate", 0.02f);
            GasAlphaDecrease = settings.GetFloat(section, $"{name} - Gas Decrease Rate", 0.45f);
            BrakeAlphaIncrease = settings.GetFloat(section, $"{name} - Brake Increase Rate", 0.05f);
            BrakeAlphaDecrease = settings.GetFloat(section, $"{name} - Brake Decrease Rate", 0.2f);


            if (enable)
                Main.Log("script initialized...");
        }

        public static void Tick()
        {
            if (!enable)
                return;

            if (IS_USING_CONTROLLER())
                return;

            if (!Main.PlayerPed.IsInVehicle())
                return;

            if (PlayerHelper.IsPlayerInOrNearCombat() && disableInCombat)
                return;

            var isSprintHeld = NativeControls.IsGameKeyPressed(0, GameKey.Sprint);
            if (isSprintHeld)
                return;

            var vehicle = Main.PlayerVehicle;

            if (vehicle == null)
                return;

            if (vehicle.GetHandle() == 0)
                return;

            float rawGas = vehicle.GasPedal;
            float rawBrake = vehicle.BrakePedal;

            if (rawGas < 0f)
            {
                smoothedGas = rawGas;
                vehicle.GasPedal = rawGas;
            }
            else if (rawGas == 0f && smoothedGas < 0f)
            {
                smoothedGas = 0f;
                vehicle.GasPedal = 0f;
            }
            else
            {
                if (rawGas > smoothedGas)
                    smoothedGas = smoothedGas + GasAlphaIncrease * (rawGas - smoothedGas);
                else
                    smoothedGas = smoothedGas + GasAlphaDecrease * (rawGas - smoothedGas);

                if (!NativeControls.IsGameKeyPressed(0, GameKey.MoveBackward))
                {
                    vehicle.GasPedal = smoothedGas;
                }
            }

            if (rawBrake > smoothedBrake)
                smoothedBrake = smoothedBrake + BrakeAlphaIncrease * (rawBrake - smoothedBrake);
            else
                smoothedBrake = smoothedBrake + BrakeAlphaDecrease * (rawBrake - smoothedBrake);

            if (!NativeControls.IsGameKeyPressed(0, GameKey.MoveForward))
            {
                vehicle.BrakePedal = smoothedBrake;
            }
        }
    }
}

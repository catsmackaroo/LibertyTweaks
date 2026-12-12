using CCL.GTAIV;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class StaminaSnapshot
    {
        public int Level;
        public double MilesOnFoot;
        public double NextThreshold;
        public int MaxStamina;
    }

    internal static class StaminaProgressionMenu
    {
        private static StaminaSnapshot BuildSnapshot()
        {
            int level = GetCurrentLevel();
            double miles = StaminaProgressionMiles();
            double next = GetNextThreshold(level);
            int maxStamina = StaminaProgression.CurrentStaminaMax;

            return new StaminaSnapshot
            {
                Level = level,
                MilesOnFoot = miles,
                NextThreshold = next,
                MaxStamina = maxStamina
            };
        }

        private static int GetCurrentLevel()
        {
            return Main.GetTheSaveGame().GetInteger("PlayerStaminaLevel");
        }

        private static double StaminaProgressionMiles()
        {
            return GET_INT_STAT(80) / 1610.0;
        }

        private static double GetNextThreshold(int level)
        {
            switch (level)
            {
                case 0:
                    return StaminaProgression.staminaLevel1;
                case 1:
                    return StaminaProgression.staminaLevel2;
                case 2:
                    return StaminaProgression.staminaLevel3;
                case 3:
                    return StaminaProgression.staminaLevel4;
                default:
                    return StaminaProgression.staminaLevel4;
            }
        }

        public static void Show(NativeUIMenu menu)
        {
            menu.ClearItems();
            menu.Title = "Liberty Tweaks";
            menu.Subtitle = "Stamina Progression";

            var s = BuildSnapshot();

            bool isMaxLevel = s.Level == 4;

            menu.AddItem(
                "Stamina Level",
                null,
                valueText: () => isMaxLevel ? "~g~MAX~s~" : s.Level.ToString()
            );

            if (!isMaxLevel)
            {
                menu.AddItem(
                    "Miles On Foot",
                    null,
                    valueText: () => $"{s.MilesOnFoot:F2}"
                );

                menu.AddItem(
                    "Next Level At",
                    null,
                    valueText: () => $"{s.NextThreshold:F1} mi"
                );

                menu.AddItem(
                    "Max Stamina",
                    null,
                    valueText: () => s.MaxStamina.ToString()
                );
            }

            menu.AddItem(
                "~r~Back~s~",
                () => { menu.Hide(); },
                description: () => "Return to the previous menu."
            );

            menu.Show();
        }
    }
}
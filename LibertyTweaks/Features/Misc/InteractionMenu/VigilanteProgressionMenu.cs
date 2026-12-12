using CCL.GTAIV;
using IVSDKDotNet;
using static IVSDKDotNet.Native.Natives;
using IVSDKDotNet.Enums;

namespace LibertyTweaks
{
    internal class CopBlipsSnapshot
    {
        public int Completed;
        public int Remaining;
    }

    internal static class VigilanteProgressionMenu
    {
        private static CopBlipsSnapshot BuildSnapshot()
        {
            int completed = GET_INT_STAT((int)eIntStatistic.STAT_MOST_WANTED_COMPLETED) - GET_INT_STAT((int)eIntStatistic.STAT_VIGILANTE_LEVELS_DONE);
            int remaining = 10 - completed;

            return new CopBlipsSnapshot
            {
                Completed = completed,
                Remaining = remaining < 0 ? 0 : remaining,
            };
        }

        public static void Show(NativeUIMenu menu)
        {
            menu.ClearItems();
            menu.Title = "Liberty Tweaks";
            menu.Subtitle = "Vigilante Progression";
            
            CopBlipsSnapshot s = BuildSnapshot();

            menu.AddItem(
                "Vigilante Completed",
                null,
                valueText: () => s.Completed.ToString()
            );

            menu.AddItem(
                "Remaining for Ability",
                null,
                valueText: () => s.Remaining.ToString()
            );

            menu.AddItem(
                "~r~Back~s~",
                () => { menu.Hide(); },
                description: () => "Return to the previous menu."
            );

            menu.Show();
        }
    }
}
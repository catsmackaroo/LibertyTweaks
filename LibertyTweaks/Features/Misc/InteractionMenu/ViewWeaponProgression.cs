using CCL.GTAIV;
using IVSDKDotNet;
using System.Collections.Generic;

namespace LibertyTweaks
{
    internal class WeaponProgressionSnapshot
    {
        public string Name;
        public int Level;
        public int XP;
        public int[] Thresholds;

        public float DamageMult;
        public float RangeMult;
        public float FirerateMult;
        public float AccuracyMult;
        public float MaxAmmoMult;
    }

    internal static class WeaponProgressionMenu
    {
        private static List<WeaponProgressionSnapshot> BuildSnapshot()
        {
            var list = new List<WeaponProgressionSnapshot>();

            for (int slot = 0; slot < WeaponProgression.SLOT_COUNT; slot++)
            {
                string name = WeaponProgression.SlotNames[slot];
                int level = WeaponProgression.activeWeaponLevels[slot];
                int xp = (int)WeaponProgression.GetTotalKillsForSlot(slot);

                int[] thresholds = WeaponProgression.slotLevelThresholds.ContainsKey(slot)
                    ? WeaponProgression.slotLevelThresholds[slot]
                    : WeaponProgression.levelThresholds;

                var snap = new WeaponProgressionSnapshot
                {
                    Name = name,
                    Level = level,
                    XP = xp,
                    Thresholds = thresholds,
                    DamageMult = WeaponProgression.levelMultipliersDamage[level],
                    RangeMult = WeaponProgression.levelMultipliersRange[level],
                    FirerateMult = WeaponProgression.levelMultipliersFirerate[level],
                    AccuracyMult = WeaponProgression.levelMultipliersAccuracy[level],
                    MaxAmmoMult = WeaponProgression.levelMultipliersMaxAmmo[level]
                };

                list.Add(snap);
            }

            return list;
        }

        public static void Show(NativeUIMenu menu)
        {
            menu.ClearItems();
            menu.Title = "Liberty Tweaks";
            menu.Subtitle = "Weapon Progression";

            var snapshot = BuildSnapshot();

            foreach (var s in snapshot)
            {
                string levelStr = s.Level >= 4 ? "~g~MAX~s~" : s.Level.ToString();

                menu.AddItem(
                    s.Name,
                    () => ShowDetails(menu, s),
                    description: () => $"View stats and progression for {s.Name}.",
                    valueText: () => levelStr
                );
            }

            menu.AddItem(
                "~r~Back~s~",
                () => { menu.Hide(); },
                description: () => "Return to the previous menu."
            );

            menu.Show();
        }

        private static void ShowDetails(NativeUIMenu parentMenu, WeaponProgressionSnapshot s)
        {
            NativeUIMenu detailMenu = new NativeUIMenu("Liberty Tweaks", s.Name, parentMenu.Style);

            bool isMaxLevel = s.Level >= s.Thresholds.Length;

            string progressText;
            string remainingText;

            if (isMaxLevel)
            {
                progressText = "MAX LEVEL";
                remainingText = "0";
            }
            else
            {
                int currentThreshold = (s.Level == 0) ? 0 : s.Thresholds[s.Level - 1];
                int nextThreshold = s.Thresholds[s.Level];

                int progressInLevel = s.XP - currentThreshold;
                int neededForLevel = nextThreshold - currentThreshold;
                int remaining = nextThreshold - s.XP;

                progressText = $"{progressInLevel} / {neededForLevel}";
                remainingText = remaining.ToString();
            }

            detailMenu.AddItem("Level", null, valueText: () => s.Level.ToString());
            detailMenu.AddItem("Progress", null, valueText: () => progressText);
            detailMenu.AddItem("Kills Remaining", null, valueText: () => remainingText);
            detailMenu.AddItem("Damage", null, valueText: () => $"x{s.DamageMult:F2}");
            detailMenu.AddItem("Range", null, valueText: () => $"x{s.RangeMult:F2}");
            detailMenu.AddItem("Firerate", null, valueText: () => $"x{s.FirerateMult:F2}");
            detailMenu.AddItem("Accuracy", null, valueText: () => $"x{s.AccuracyMult:F2}");
            detailMenu.AddItem("Max Ammo", null, valueText: () => $"x{s.MaxAmmoMult:F2}");

            detailMenu.AddItem(
                "~r~Back~s~",
                () => { detailMenu.Hide(); },
                description: () => "Return to weapon list."
            );

            detailMenu.Show();
        }
    }
}
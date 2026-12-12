using System;
using System.Collections.Generic;
using IVSDKDotNet;

namespace LibertyTweaks
{
    public static class SnackInventory
    {
        public class InventoryItem
        {
            public string Name { get; set; }
            public int Quantity { get; set; }
            public int HealthAmount { get; set; }
            public float VitalityAmount { get; set; }
            public bool IsDrink { get; set; }

            public InventoryItem(string name, int quantity, int healthAmount, float vitalityAmount, bool isDrink)
            {
                Name = name;
                Quantity = quantity;
                HealthAmount = healthAmount;
                VitalityAmount = vitalityAmount;
                IsDrink = isDrink;
            }
        }

        public static List<InventoryItem> Items = new List<InventoryItem>
        {
            new InventoryItem("Sprunk",        0, 15, 25.0f, true),
            new InventoryItem("eCola",         0, 10, 20.0f, true),
            new InventoryItem("EgoChaser",     0, 20, 30.0f, false),
            new InventoryItem("Meteorite Bar", 0, 25, 40.0f, false),
            new InventoryItem("P's & Q's",     0, 25, 35.0f, false)
        };

        public static void AddItem(string name, int amount = 1)
        {
            var item = Items.Find(i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (item != null)
            {
                item.Quantity = Math.Min(OverhauledVendor.MAX_CARRY_LIMIT, item.Quantity + amount);
                Save();
            }
        }

        public static int GetQuantity(string name)
        {
            var item = Items.Find(i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            return item != null ? item.Quantity : 0;
        }

        public static InventoryItem GetItem(string name)
        {
            return Items.Find(i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        public static bool ConsumeItem(InventoryItem item)
        {
            if (item == null || item.Quantity <= 0) return false;

            item.Quantity--;

            if (item.HealthAmount > 0 && Main.PlayerPed != null && !Main.PlayerPed.Dead)
            {
                Main.PlayerPed.Health = Math.Min(Main.PlayerPed.MaxHealth, Main.PlayerPed.Health + item.HealthAmount);
            }

            //IVGame.ShowSubtitleMessage($"Consumed ~y~{item.Name}~s~.");
            Save();
            return true;
        }

        public static void Save()
        {
            if (Main.GameSaved)
            {
                var saveGame = Main.GetTheSaveGame();
                if (saveGame == null) return;

                for (int i = 0; i < Items.Count; i++)
                {
                    saveGame.SetInteger($"SnackInventory_{Items[i].Name}", Items[i].Quantity);
                }
            }
        }

        public static void Load()
        {
            var saveGame = Main.GetTheSaveGame();
            if (saveGame == null) return;

            for (int i = 0; i < Items.Count; i++)
            {
                Items[i].Quantity = saveGame.GetInteger($"SnackInventory_{Items[i].Name}", 0);
            }
        }
    }
}
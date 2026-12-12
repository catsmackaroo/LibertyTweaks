using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using static IVSDKDotNet.Native.Natives;

namespace LibertyTweaks
{
    internal class PropertyCharges
    {
        private static bool enable;
        private static int chargeAmount = 25;
        private static int lastChargedDay = -1;
        private static int unpaidBalance = 0;
        private static bool firstFrame = true;

        public static string Section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            PropertyCharges.Section = section;
            var name = "Property Charges";
            enable = settings.GetBoolean(section, $"{name}", false);
            chargeAmount = settings.GetInteger(section, $"{name} - Amount Per Safehouse", 25);

            if (enable)
                Main.Log("Property Charges initialized...");
        }

        public static void IngameStartup()
        {
            if (!enable)
                return;

            firstFrame = true;
        }

        private static void Load()
        {
            var saveGame = Main.GetTheSaveGame();
            if (saveGame != null)
            {
                lastChargedDay = saveGame.GetInteger("PropertyCharges_LastDay", -1);
                unpaidBalance = saveGame.GetInteger("PropertyCharges_UnpaidBalance", 0);
            }

            firstFrame = false;
        }

        private static void Save()
        {
            var saveGame = Main.GetTheSaveGame();
            if (saveGame != null)
            {
                saveGame.SetInteger("PropertyCharges_LastDay", lastChargedDay);
                saveGame.SetInteger("PropertyCharges_UnpaidBalance", unpaidBalance);
            }
        }

        public static void Tick()
        {
            TaxisOnlyGoSameIsland.Tick();
            if (!enable || IVNetwork.IsNetworkGameRunning())
                return;

            if (firstFrame)
                Load();

            if (Main.GameSaved)
                Save();

            var currentDay = GET_CURRENT_DAY_OF_WEEK();

            if (lastChargedDay == -1)
            {
                lastChargedDay = (int)currentDay;
                return;
            }

            if (currentDay != lastChargedDay)
            {
                ProcessPropertyCharge();
                lastChargedDay = (int)currentDay;
            }
        }
        private static int GetSafehouseCount()
        {
            int count = 0;
            int blipId = GET_FIRST_BLIP_INFO_ID(29);

            while (blipId != 0)
            {
                count++;
                blipId = GET_NEXT_BLIP_INFO_ID(29);
            }

            return count;
        }

        private static void ProcessPropertyCharge()
        {
            int safehouseCount = GetSafehouseCount();

            if (safehouseCount <= 0 && unpaidBalance <= 0)
                return;

            int dailyFee = chargeAmount * safehouseCount;
            int totalOwed = dailyFee + unpaidBalance;

            STORE_SCORE(Main.PlayerIndex, out uint playerMoney);
            int currentMoney = (int)playerMoney;

            if (currentMoney >= totalOwed)
            {
                ADD_SCORE(Main.PlayerIndex, -totalOwed);
                unpaidBalance = 0;

                if (!TutorialManager.IsTutorialShown("PropertyCharges"))
                {
                    TutorialManager.TryShowTutorial(
                        "PropertyCharges",
                        "Utility and maintenance charges are billed daily for each safehouse in your possession.",
                        requireOnFoot: false,
                        allowOnMission: true
                    );
                }
                else
                {
                    Main.TryShowMessage($"You paid your ${totalOwed} daily property utility charge.");
                }
            }
            else
            {
                if (currentMoney > 0)
                {
                    ADD_SCORE(Main.PlayerIndex, -currentMoney);
                    totalOwed -= currentMoney;
                }

                unpaidBalance = totalOwed;

                if (!TutorialManager.IsTutorialShown("PropertyChargesOverdue"))
                {
                    TutorialManager.TryShowTutorial(
                        "PropertyChargesOverdue",
                        "Insufficient funds to settle property charges. Unpaid balances will carry over to your next daily bill.",
                        requireOnFoot: false,
                        allowOnMission: true
                    );
                }
                else
                {
                    Main.TryShowMessage($"Property utility charges overdue. ${unpaidBalance} added to your outstanding balance.");
                }
            }
        }
    }
}
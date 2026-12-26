using BepInEx.Configuration;

namespace TaxmanContracts
{
    /// <summary>All user settings. Contract rules are read on the host only; HUD settings are local.</summary>
    internal static class ModConfig
    {
        // General
        public static ConfigEntry<bool> Enabled;
        public static ConfigEntry<int> ContractsPerLevel;
        public static ConfigEntry<int> RewardBonusPerLevelPercent;
        public static ConfigEntry<int> MaxModContracts;
        public static ConfigEntry<int> ModContractChance;

        // Per contract
        public static ConfigEntry<bool> IntactEnabled;
        public static ConfigEntry<int> IntactReward;
        public static ConfigEntry<bool> IntactHalo;
        public static ConfigEntry<bool> IntactSymbol;

        public static ConfigEntry<bool> SilenceEnabled;
        public static ConfigEntry<int> SilenceReward;
        public static ConfigEntry<int> SilenceSeconds;
        public static ConfigEntry<float> SilenceDangerRadius;
        public static ConfigEntry<bool> SilenceMultiplayerOnly;

        public static ConfigEntry<bool> AllEnabled;
        public static ConfigEntry<int> AllReward;
        public static ConfigEntry<int> AllRequiredPercent;

        public static ConfigEntry<bool> HunterEnabled;
        public static ConfigEntry<int> HunterReward;
        public static ConfigEntry<int> HunterOrbsRequired;

        public static ConfigEntry<bool> NoDeathsEnabled;
        public static ConfigEntry<int> NoDeathsReward;

        public static ConfigEntry<bool> CursedEnabled;
        public static ConfigEntry<int> CursedReward;
        public static ConfigEntry<int> CursedRequired;
        public static ConfigEntry<bool> JackpotEnabled;
        public static ConfigEntry<int> JackpotReward;
        public static ConfigEntry<int> JackpotChance;
        public static ConfigEntry<bool> DogEnabled;
        public static ConfigEntry<int> DogReward;
        public static ConfigEntry<bool> VendingEnabled;
        public static ConfigEntry<int> VendingRequired, VendingReward;
        public static ConfigEntry<bool> SafeEnabled;
        public static ConfigEntry<int> SafeReward;
        public static ConfigEntry<int> SafeRequired;
        public static ConfigEntry<bool> BaitEnabled;
        public static ConfigEntry<int> BaitReward;
        public static ConfigEntry<int> BaitKillsRequired;
        public static ConfigEntry<bool> BaitNeedsOwnedBait;

        // HUD (local)
        public static ConfigEntry<bool> HudVisible;
        public static ConfigEntry<string> HudToggleKey;
        public static ConfigEntry<string> HudShowWith;
        public static ConfigEntry<float> HudPanelX;
        public static ConfigEntry<float> HudPanelY;

        /// <summary>True when the sheet should stay on screen even with the map closed.</summary>
        public static bool ShowAlways() => string.Equals(HudShowWith.Value, "Always", System.StringComparison.OrdinalIgnoreCase);
        public static ConfigEntry<float> HudScale;
        public static ConfigEntry<bool> Announcements;

        // Developer (local)
        public static ConfigEntry<bool> DevMenuEnabled;
        public static ConfigEntry<string> DevMenuKey;

        public static void Bind(ConfigFile cfg)
        {
            const string g = "1. General";
            Enabled = cfg.Bind(g, "Enabled", true, "Turn the Taxman's contracts on or off (host setting).");
            ContractsPerLevel = cfg.Bind(g, "ContractsPerLevel", 3,
                new ConfigDescription("How many contracts are offered each level (host setting).", new AcceptableValueRange<int>(1, 9)));
            RewardBonusPerLevelPercent = cfg.Bind(g, "RewardBonusPerLevelPercent", 10,
                new ConfigDescription("Rewards grow by this percentage for every level already completed in the run (host setting).", new AcceptableValueRange<int>(0, 100)));

            MaxModContracts = cfg.Bind(g, "MaxModContracts", 1,
                new ConfigDescription("Most contracts from other Sokenzane mods on one sheet, Jackpot included. 0 = never (host setting).", new AcceptableValueRange<int>(0, 5)));
            ModContractChance = cfg.Bind(g, "ModContractChancePercent", 50,
                new ConfigDescription("Chance that a level offers a contract from another Sokenzane mod. Rolled once for each contract MaxModContracts allows. Jackpot has its own chance (host setting).", new AcceptableValueRange<int>(0, 100)));

            const string c1 = "2. Intact Delivery";
            IntactEnabled = cfg.Bind(c1, "Enabled", true, "Extract one marked valuable without it losing any value.");
            IntactReward = cfg.Bind(c1, "RewardK", 2, new ConfigDescription("Reward in thousands of dollars ($K).", new AcceptableValueRange<int>(0, 50)));
            IntactHalo = cfg.Bind(c1, "ShowHalo", true, "Show a golden light on the marked valuable (local setting).");
            IntactSymbol = cfg.Bind(c1, "ShowSymbol", true, "Show a small symbol and the name of the marked valuable when you aim at it or hold it (local setting).");

            const string c2 = "3. Radio Silence";
            SilenceEnabled = cfg.Bind(c2, "Enabled", true, "Stay silent on voice chat while a monster is close.");
            SilenceReward = cfg.Bind(c2, "RewardK", 2, new ConfigDescription("Reward in thousands of dollars ($K).", new AcceptableValueRange<int>(0, 50)));
            SilenceSeconds = cfg.Bind(c2, "SilenceSeconds", 30,
                new ConfigDescription("Seconds of silence needed while a monster is close. Talking near a monster resets the timer.", new AcceptableValueRange<int>(10, 300)));
            // Up to 1.10.2 this was SecondsRequired, 60 by default. Drop that default, keep a value the player chose.
            var oldSeconds = cfg.Bind(c2, "SecondsRequired", 60, new ConfigDescription("Replaced by SilenceSeconds.", new AcceptableValueRange<int>(10, 300)));
            if (oldSeconds.Value != 60) SilenceSeconds.Value = oldSeconds.Value;
            cfg.Remove(oldSeconds.Definition);
            SilenceDangerRadius = cfg.Bind(c2, "DangerRadius", 12f,
                new ConfigDescription("A monster counts as close within this many meters of any living player.", new AcceptableValueRange<float>(4f, 40f)));
            SilenceMultiplayerOnly = cfg.Bind(c2, "MultiplayerOnly", true, "Only offer this contract in multiplayer, where voice chat exists.");

            const string c3 = "4. All or Nothing";
            AllEnabled = cfg.Bind(c3, "Enabled", true, "Extract every valuable on the map.");
            AllReward = cfg.Bind(c3, "RewardK", 5, new ConfigDescription("Reward in thousands of dollars ($K).", new AcceptableValueRange<int>(0, 50)));
            AllRequiredPercent = cfg.Bind(c3, "RequiredPercent", 100,
                new ConfigDescription("Share of the map's valuables that must be extracted. 100 means every single one.", new AcceptableValueRange<int>(50, 100)));

            const string c4 = "5. The Hunter";
            HunterEnabled = cfg.Bind(c4, "Enabled", true, "Extract the orb a monster drops when it dies.");
            HunterReward = cfg.Bind(c4, "RewardK", 3, new ConfigDescription("Reward in thousands of dollars ($K).", new AcceptableValueRange<int>(0, 50)));
            HunterOrbsRequired = cfg.Bind(c4, "OrbsRequired", 1, new ConfigDescription("How many monster orbs must be extracted.", new AcceptableValueRange<int>(1, 5)));

            const string c5 = "6. No Casualties";
            NoDeathsEnabled = cfg.Bind(c5, "Enabled", true, "Finish the level without any player dying.");
            NoDeathsReward = cfg.Bind(c5, "RewardK", 3, new ConfigDescription("Reward in thousands of dollars ($K).", new AcceptableValueRange<int>(0, 50)));

            // Numbered 9 so the existing sections keep their names (and saved values).
            const string c6 = "9. Cursed Cargo";
            CursedEnabled = cfg.Bind(c6, "Enabled", true,
                "Extract a cursed valuable. Only drawn when the Cursed Valuables mod is installed too (host setting).");
            CursedReward = cfg.Bind(c6, "RewardK", 4, new ConfigDescription("Reward in thousands of dollars ($K).", new AcceptableValueRange<int>(0, 50)));
            CursedRequired = cfg.Bind(c6, "CursedRequired", 1,
                new ConfigDescription("How many cursed valuables must be extracted (never more than the map holds).", new AcceptableValueRange<int>(1, 5)));

            const string c7 = "10. Safe Breaker";
            SafeEnabled = cfg.Bind(c7, "Enabled", true,
                "Crack a safe open. Only drawn when the Safe Cracking mod is installed and the level has a safe (host setting).");
            SafeReward = cfg.Bind(c7, "RewardK", 4, new ConfigDescription("Reward in thousands of dollars ($K).", new AcceptableValueRange<int>(0, 50)));
            SafeRequired = cfg.Bind(c7, "SafesRequired", 1,
                new ConfigDescription("How many safes must be cracked (never more than the level holds).", new AcceptableValueRange<int>(1, 4)));

            const string c8 = "11. Bait & Kill";
            BaitEnabled = cfg.Bind(c8, "Enabled", true,
                "Kill a monster while it is lured by a bait robot (or a few seconds after). Only drawn when the Monster Bait mod is installed (host setting).");
            BaitReward = cfg.Bind(c8, "RewardK", 5, new ConfigDescription("Reward in thousands of dollars ($K).", new AcceptableValueRange<int>(0, 50)));
            BaitKillsRequired = cfg.Bind(c8, "KillsRequired", 1,
                new ConfigDescription("How many lured monsters must be killed.", new AcceptableValueRange<int>(1, 3)));
            BaitNeedsOwnedBait = cfg.Bind(c8, "OnlyIfTeamOwnsBait", true,
                "Only draw it when the team owns at least one bait robot (bought in the shop and not used up yet).");

            const string c9 = "12. Vending Spree";
            VendingEnabled = cfg.Bind(c9, "Enabled", true,
                "Buy products from the vending machines of one level. Requires Vending Machines and enough stock (host setting).");
            VendingReward = cfg.Bind(c9, "RewardK", 4, new ConfigDescription("Reward in thousands of dollars ($K).", new AcceptableValueRange<int>(0, 50)));
            VendingRequired = cfg.Bind(c9, "PurchasesRequired", 3,
                new ConfigDescription("Products the team must buy from the level's vending machines.", new AcceptableValueRange<int>(3, 30)));

            const string c10 = "13. Jackpot";
            JackpotEnabled = cfg.Bind(c10, "Enabled", true,
                "Land on Resurrection in Death Lottery. Requires spins left and excludes No Casualties (host setting).");
            JackpotChance = cfg.Bind(c10, "ChancePercent", 5,
                new ConfigDescription("Chance that Jackpot is offered in a level where it can be played (host setting).", new AcceptableValueRange<int>(0, 100)));
            JackpotReward = cfg.Bind(c10, "JackpotRewardK", 25, new ConfigDescription("Reward in thousands of dollars ($K).", new AcceptableValueRange<int>(0, 50)));
            // 1.8.0 saved the reward as RewardK, 10 by default. Drop that default, keep a value the player chose.
            var oldReward = cfg.Bind(c10, "RewardK", 10, new ConfigDescription("Replaced by JackpotRewardK.", new AcceptableValueRange<int>(0, 50)));
            if (oldReward.Value != 10) JackpotReward.Value = oldReward.Value;
            cfg.Remove(oldReward.Definition);
            cfg.Save();

            const string c11 = "14. Good Dog";
            DogEnabled = cfg.Bind(c11, "Enabled", true,
                "Finish the level with a very happy dog. Only drawn when the crew has a dog from Company Pet (host setting).");
            DogReward = cfg.Bind(c11, "RewardK", 4, new ConfigDescription("Reward in thousands of dollars ($K).", new AcceptableValueRange<int>(0, 50)));

            const string h = "7. HUD";
            HudVisible = cfg.Bind(h, "Visible", true, "Show the contract sheet at all.");
            HudShowWith = cfg.Bind(h, "ShowWith", "Map", new ConfigDescription(
                "Map: the contract sheet only shows while you hold the map open (Tab). Always: it stays on screen.",
                new AcceptableValueList<string>("Map", "Always")));
            HudToggleKey = cfg.Bind(h, "ToggleKey", "F8", KeyChoices.Describe("Key that turns the contract sheet on or off (same as Visible)."));
            // New key names (1.3.0) so the old top-right corner position saved in existing configs is not reused.
            HudPanelX = cfg.Bind(h, "SheetAnchorX", 0.985f, new ConfigDescription("Horizontal anchor of the contract sheet, 0 = left edge, 1 = right edge.", new AcceptableValueRange<float>(0f, 1f)));
            HudPanelY = cfg.Bind(h, "SheetAnchorY", 0.02f, new ConfigDescription("Vertical anchor of the contract sheet, 0 = top, 1 = bottom.", new AcceptableValueRange<float>(0f, 1f)));
            HudScale = cfg.Bind(h, "Scale", 1f, new ConfigDescription("Size of the contract sheet. In the top right corner it shrinks on its own when needed to stay above the LEVEL number.", new AcceptableValueRange<float>(0.5f, 2f)));
            Announcements = cfg.Bind(h, "Announcements", true, "Show a big on-screen message when a contract is completed or failed.");

            const string d = "8. Developer";
            DevMenuEnabled = cfg.Bind(d, "DevMenuEnabled", false,
                "Enable the dev / test menu (host only). It can complete contracts and pay rewards, so leave it off in normal games.");
            DevMenuKey = cfg.Bind(d, "DevMenuKey", "F6",
                KeyChoices.Describe("Key that opens or closes the dev menu. F9 is kept free for the Sokenzane Dev Hub."));
        }
    }
}

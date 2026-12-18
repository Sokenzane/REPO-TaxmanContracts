namespace TaxmanContracts
{
    internal enum ContractType
    {
        IntactDelivery = 0,
        RadioSilence = 1,
        AllOrNothing = 2,
        TheHunter = 3,
        NoCasualties = 4,
        CursedCargo = 5, // only with the Cursed Valuables mod
    }

    internal enum ContractStatus
    {
        Active = 0,
        Completed = 1,
        Failed = 2,
    }

    internal sealed class Contract
    {
        public ContractType Type;
        public ContractStatus Status;
        public int Progress;
        public int Goal;
        public int RewardK;

        // Host only, not synced: counters at the moment the contract was given (dev menu resets).
        public int BaseCount;
        public int BaseLost;
        public int Pool;

        public Contract Clone() => (Contract)MemberwiseClone();

        public string Title => ContractTexts.Title(Type);
    }

    internal static class ContractTexts
    {
        public static string Title(ContractType t) => t switch
        {
            ContractType.IntactDelivery => "Intact Delivery",
            ContractType.RadioSilence => "Radio Silence",
            ContractType.AllOrNothing => "All or Nothing",
            ContractType.TheHunter => "The Hunter",
            ContractType.NoCasualties => "No Casualties",
            ContractType.CursedCargo => "Cursed Cargo",
            _ => t.ToString(),
        };

        public static string Objective(Contract c, string targetName)
        {
            switch (c.Type)
            {
                case ContractType.IntactDelivery:
                    return $"Extract the {(string.IsNullOrEmpty(targetName) ? "marked valuable" : targetName)} without a scratch";
                case ContractType.RadioSilence:
                    return $"Stay silent near monsters ({c.Progress}/{c.Goal}s)";
                case ContractType.AllOrNothing:
                    return c.Goal > 0 ? $"Extract the valuables ({c.Progress}/{c.Goal})" : "Extract every valuable";
                case ContractType.TheHunter:
                    return c.Goal > 1 ? $"Extract monster orbs ({c.Progress}/{c.Goal})" : "Extract a monster's orb";
                case ContractType.NoCasualties:
                    return "Do every extraction with nobody dead";
                case ContractType.CursedCargo:
                    return c.Goal > 1 ? $"Extract cursed valuables ({c.Progress}/{c.Goal})" : "Extract a cursed valuable";
                default:
                    return "";
            }
        }
    }
}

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
        SafeBreaker = 6, // only with the Safe Cracking mod
        BaitAndKill = 7, // only with the Monster Bait mod
        VendingSpree = 8, // only with Vending Machines
        Jackpot = 9, // only with Death Lottery
        GoodDog = 10, // only with Company Pet, when the crew has a dog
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
            ContractType.IntactDelivery => Lang.T("Intact Delivery", "Livraison intacte"),
            ContractType.RadioSilence => Lang.T("Radio Silence", "Silence radio"),
            ContractType.AllOrNothing => Lang.T("All or Nothing", "Tout ou rien"),
            ContractType.TheHunter => Lang.T("The Hunter", "Le Chasseur"),
            ContractType.NoCasualties => Lang.T("No Casualties", "Zéro victime"),
            ContractType.CursedCargo => Lang.T("Cursed Cargo", "Cargaison maudite"),
            ContractType.SafeBreaker => Lang.T("Safe Breaker", "Perceur de coffres"),
            ContractType.Jackpot => Lang.T("Jackpot", "Jackpot"),
            ContractType.GoodDog => Lang.T("Good Dog", "Bon toutou"),
            ContractType.VendingSpree => Lang.T("Vending Spree", "Frénésie d’achats"),
            ContractType.BaitAndKill => Lang.T("Bait & Kill", "Appât mortel"),
            _ => t.ToString(),
        };

        public static string Status(ContractStatus s) => s switch
        {
            ContractStatus.Completed => Lang.T("completed", "réussi"),
            ContractStatus.Failed => Lang.T("failed", "échoué"),
            _ => Lang.T("active", "en cours"),
        };

        public static string Objective(Contract c, string targetName)
        {
            switch (c.Type)
            {
                case ContractType.IntactDelivery:
                    return Lang.French
                        ? $"Extraire {(string.IsNullOrEmpty(targetName) ? "l'objet de valeur marqué" : "« " + targetName + " »")} sans une égratignure"
                        : $"Extract the {(string.IsNullOrEmpty(targetName) ? "marked valuable" : targetName)} without a scratch";
                case ContractType.RadioSilence:
                    return Lang.T($"Stay silent near monsters ({c.Progress}/{c.Goal}s)", $"Rester silencieux près des monstres ({c.Progress}/{c.Goal} s)");
                case ContractType.AllOrNothing:
                    return c.Goal > 0 ? Lang.T($"Extract the valuables ({c.Progress}/{c.Goal})", $"Extraire les objets de valeur ({c.Progress}/{c.Goal})") : Lang.T("Extract every valuable", "Extraire tous les objets de valeur");
                case ContractType.TheHunter:
                    return c.Goal > 1 ? Lang.T($"Extract monster orbs ({c.Progress}/{c.Goal})", $"Extraire des orbes de monstre ({c.Progress}/{c.Goal})") : Lang.T("Extract a monster's orb", "Extraire l'orbe d'un monstre");
                case ContractType.NoCasualties:
                    return Lang.T("Do every extraction with nobody dead", "Faire chaque extraction sans aucun mort");
                case ContractType.CursedCargo:
                    return c.Goal > 1 ? Lang.T($"Extract cursed valuables ({c.Progress}/{c.Goal})", $"Extraire des objets maudits ({c.Progress}/{c.Goal})") : Lang.T("Extract a cursed valuable", "Extraire un objet maudit");
                case ContractType.SafeBreaker:
                    return c.Goal > 1 ? Lang.T($"Crack safes ({c.Progress}/{c.Goal})", $"Ouvrir des coffres-forts ({c.Progress}/{c.Goal})") : Lang.T("Crack a safe", "Ouvrir un coffre-fort");
                case ContractType.Jackpot:
                    return Lang.T("Land on Resurrection", "Tomber sur Résurrection");
                case ContractType.GoodDog:
                    return Lang.T($"Finish with a very happy dog (food {c.Progress}/{c.Goal})", $"Finir avec un chien très heureux (faim {c.Progress}/{c.Goal})");
                case ContractType.VendingSpree:
                    return Lang.T($"Buy from the level's vending machines ({c.Progress}/{c.Goal})", $"Acheter aux distributeurs du niveau ({c.Progress}/{c.Goal})");
                case ContractType.BaitAndKill:
                    return c.Goal > 1 ? Lang.T($"Kill monsters lured by a bait ({c.Progress}/{c.Goal})", $"Tuer des monstres attirés par un appât ({c.Progress}/{c.Goal})") : Lang.T("Kill a monster lured by a bait", "Tuer un monstre attiré par un appât");
                default:
                    return "";
            }
        }
    }
}

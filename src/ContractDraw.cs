using System;
using System.Collections.Generic;
using System.Linq;

namespace TaxmanContracts
{
    /// <summary>
    /// Picks the contracts of a level. Contracts tied to another Sokenzane mod are rationed so they stay an extra,
    /// and Jackpot has its own, much lower chance.
    /// </summary>
    internal static class ContractDraw
    {
        /// <summary>True for a contract that needs another mod.</summary>
        public static bool FromMod(ContractType t) => t >= ContractType.CursedCargo;

        /// <param name="available">Every contract that can be played this level.</param>
        /// <param name="count">Contracts on the sheet.</param>
        /// <param name="maxMod">Most mod contracts on one sheet, Jackpot included.</param>
        /// <param name="modChance">Chance, in percent, that each of those places is used.</param>
        /// <param name="jackpotChance">Chance, in percent, that Jackpot takes one of those places.</param>
        /// <param name="range">Random integer, first value included, second excluded.</param>
        public static List<ContractType> Pick(IEnumerable<ContractType> available, int count, int maxMod,
            int modChance, int jackpotChance, Func<int, int, int> range)
        {
            var normal = Shuffle(available.Where(t => !FromMod(t)), range);
            var mods = Shuffle(available.Where(t => FromMod(t) && t != ContractType.Jackpot), range);
            int places = Math.Min(count, maxMod);
            var picked = new List<ContractType>();

            // Jackpot goes first so that its chance does not depend on the other contracts.
            if (places > 0 && available.Contains(ContractType.Jackpot) && range(0, 100) < jackpotChance)
            {
                picked.Add(ContractType.Jackpot);
                normal.Remove(ContractType.NoCasualties); // someone has to die to spin the wheel
                places--;
            }

            for (int i = 0; i < places && mods.Count > 0; i++)
            {
                if (range(0, 100) >= modChance) continue;
                picked.Add(mods[0]);
                mods.RemoveAt(0);
            }

            picked.AddRange(normal.Take(count - picked.Count));
            return picked.OrderBy(t => (int)t).ToList();
        }

        /// <summary>Test menu: everything at once, except one of the two contracts that exclude each other.</summary>
        public static List<ContractType> All(IEnumerable<ContractType> available, Func<int, int, int> range)
        {
            var all = available.OrderBy(t => (int)t).ToList();
            if (all.Contains(ContractType.Jackpot) && all.Contains(ContractType.NoCasualties))
                all.Remove(range(0, 2) == 0 ? ContractType.Jackpot : ContractType.NoCasualties);
            return all;
        }

        private static List<ContractType> Shuffle(IEnumerable<ContractType> source, Func<int, int, int> range)
        {
            var list = source.ToList();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }
    }
}

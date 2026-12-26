using System;
using System.Collections.Generic;
using static TaxmanContracts.DevCommand;

namespace TaxmanContracts
{
    // The same commands, for the Dev Menu's F9 window.
    internal sealed partial class DevMenu
    {
        internal IEnumerable<Dictionary<string, object>> Commands()
        {
            string Blocked() => !ContractManager.IsHost() ? Lang.T("Host only.", "Hôte seulement.")
                : ContractManager.Instance == null || !ContractManager.Instance.DevCanAct ? Lang.T("Contracts not active right now (not in a level, or level settled).", "Contrats inactifs pour l'instant (hors niveau, ou niveau réglé).") : null;
            string Do(int action) { _action = action; _status = ""; Run(); return _status; }
            Dictionary<string, object> OnContract(string id, int action, string en, string fr) =>
                Make(id, DevCommand.Actions, () => Lang.T(en, fr), () => Do(action), () => ContractTexts.Title(Types[_contract]),
                    step => _contract = (_contract + step + Types.Length) % Types.Length, null, Blocked);

            yield return OnContract("complete", 0, "Complete a contract (pays the reward)", "Réussir un contrat (paie la prime)");
            yield return OnContract("fail", 1, "Fail a contract", "Faire échouer un contrat");
            yield return OnContract("reset", 2, "Give a contract again from scratch", "Redonner un contrat à zéro");
            yield return Make("redraw", Draws, () => Lang.T("Redraw this level's contracts", "Refaire le tirage des contrats"), () => Do(3), blocked: Blocked);
            yield return Make("redraw-all", Draws, () => Lang.T("Redraw with every available contract", "Refaire le tirage avec tous les contrats"), () => Do(4), blocked: Blocked);
        }

        internal IEnumerable<string> Info()
        {
            var cm = ContractManager.Instance;
            if (cm == null || !ContractManager.IsHost()) yield break;
            var type = Types[_contract];
            var c = cm.DevGet(type);
            yield return ContractTexts.Title(type) + Lang.T(": ", " : ") + (c == null ? Lang.T("not offered", "non proposé")
                : $"{ContractTexts.Status(c.Status)}   {c.Progress}/{c.Goal}   ${c.RewardK}K");
            foreach (var line in cm.DevDebugLines()) yield return line;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TaxmanContracts
{
    /// <summary>
    /// Keyboard-driven test menu (arrows + Enter), so it never fights the game for the mouse.
    /// Disabled unless DevMenuEnabled is set; actions only run on the host.
    /// </summary>
    internal sealed partial class DevMenu : MonoBehaviour
    {
        private static readonly ContractType[] Types =
        {
            ContractType.IntactDelivery, ContractType.RadioSilence, ContractType.AllOrNothing,
            ContractType.TheHunter, ContractType.NoCasualties, ContractType.CursedCargo, ContractType.SafeBreaker,
            ContractType.BaitAndKill, ContractType.VendingSpree, ContractType.Jackpot, ContractType.GoodDog,
        };

        private static string[] Actions => Lang.French ? ActionsFr : ActionsEn;

        private static readonly string[] ActionsFr =
        {
            "Réussir (paie la prime)",
            "Échouer",
            "Redonner à zéro",
            "Refaire le tirage des contrats",
            "Refaire le tirage avec tous les contrats",
        };

        private static readonly string[] ActionsEn =
        {
            "Complete (pays the reward)",
            "Fail",
            "Give again from scratch",
            "Redraw this level's contracts",
            "Redraw with every available contract",
        };

        /// <summary>The running menu, used by the optional Dev Hub (see DevHubEntry).</summary>
        internal static DevMenu Instance { get; private set; }

        /// <summary>Opened or closed by the menu's own key, or by the Dev Hub.</summary>
        internal bool IsOpen { get => _open; set => _open = value; }

        private bool _open;
        private int _contract;
        private int _action;
        private string _status = "";
        private float _statusTimer;

        private Key _key = Key.F6;
        private string _keyRaw;

        private void Awake() => Instance = this;

        private void Update()
        {
            if (!ModConfig.DevMenuEnabled.Value)
            {
                _open = false;
                return;
            }

            var kb = Keyboard.current;
            if (kb == null) return;

            if (_keyRaw != ModConfig.DevMenuKey.Value)
            {
                _keyRaw = ModConfig.DevMenuKey.Value;
                _key = KeyChoices.Parse(_keyRaw, Key.F6);
            }

            try
            {
                if (!SafeNoTextInput()) return;
                if (kb[_key].wasPressedThisFrame) _open = !_open;
                if (!_open) return;

                if (kb.upArrowKey.wasPressedThisFrame) _action = (_action + Actions.Length - 1) % Actions.Length;
                if (kb.downArrowKey.wasPressedThisFrame) _action = (_action + 1) % Actions.Length;
                if (kb.leftArrowKey.wasPressedThisFrame) _contract = (_contract + Types.Length - 1) % Types.Length;
                if (kb.rightArrowKey.wasPressedThisFrame) _contract = (_contract + 1) % Types.Length;
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                {
                    if (ContractManager.IsHost()) DevPanel.Remember("Taxman Contracts", Actions[_action] + (_action <= 2 ? "  " + ContractTexts.Title(Types[_contract]) : ""));
                    Run();
                }
            }
            catch (Exception e)
            {
                SetStatus(Lang.T("Error: ", "Erreur : ") + e.Message);
                Plugin.Log.LogError($"Dev menu: {e}");
            }

            if (_statusTimer > 0f) _statusTimer -= Time.unscaledDeltaTime;
        }

        private static bool SafeNoTextInput()
        {
            try { return SemiFunc.NoTextInputsActive(); }
            catch { return true; }
        }

        private void Run()
        {
            var cm = ContractManager.Instance;
            if (cm == null) return;
            if (!ContractManager.IsHost()) { SetStatus(Lang.T("Only the host can use the dev menu.", "Seul l'hôte peut utiliser le menu dev.")); return; }
            if (!cm.DevCanAct) { SetStatus(Lang.T("Wait for the level's contracts to be handed out.", "Attends que les contrats du niveau soient distribués.")); return; }

            var type = Types[_contract];
            switch (_action)
            {
                case 0: SetStatus(cm.DevComplete(type)); break;
                case 1: SetStatus(cm.DevFail(type)); break;
                case 2: SetStatus(cm.DevReset(type)); break;
                case 3: SetStatus(cm.DevRedraw(false)); break;
                case 4: SetStatus(cm.DevRedraw(true)); break;
            }
        }

        private void SetStatus(string msg)
        {
            _status = msg;
            _statusTimer = 6f;
        }

        internal static readonly Color Accent = new Color(1f, .82f, .25f);

        private void OnGUI()
        {
            if (!_open || !ModConfig.DevMenuEnabled.Value || Event.current.type != EventType.Repaint) return;

            var cm = ContractManager.Instance;
            bool host = ContractManager.IsHost();
            var header = new List<DevPanel.Row>();
            var rows = new List<DevPanel.Row>();
            if (host)
            {
                var type = Types[_contract];
                var c = cm != null ? cm.DevGet(type) : null;
                header.Add(DevPanel.Row.Choice(Lang.T("Contract", "Contrat"), ContractTexts.Title(type)));
                header.Add(DevPanel.Row.Text(Lang.T("State", "État"), c == null ? Lang.T("not offered", "non proposé")
                    : $"{ContractTexts.Status(c.Status)}   {c.Progress}/{c.Goal}   ${c.RewardK}K"));
                foreach (var a in Actions) rows.Add(a);
            }

            string warning = !host ? Lang.T("Host only: the contracts are run by the host.", "Hôte seulement : les contrats sont gérés par l'hôte.")
                : cm != null && !cm.DevCanAct ? Lang.T("Contracts not active right now (not in a level, or level settled).", "Contrats inactifs pour l'instant (hors niveau, ou niveau réglé).") : null;
            string key = ModConfig.DevMenuKey.Value;
            DevPanel.Draw("Taxman Contracts", Accent, header, rows, _action, warning, _statusTimer > 0f ? _status : null,
                host && cm != null ? cm.DevDebugLines() : null,
                Lang.T($"Up/Down: choose   Left/Right: contract   Enter: run   {key}: close", $"Haut/Bas : choisir   Gauche/Droite : contrat   Entrée : lancer   {key} : fermer"));
        }
    }
}

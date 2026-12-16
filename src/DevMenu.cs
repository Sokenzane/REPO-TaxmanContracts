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
    internal sealed class DevMenu : MonoBehaviour
    {
        private static readonly ContractType[] Types =
        {
            ContractType.IntactDelivery, ContractType.RadioSilence, ContractType.AllOrNothing,
            ContractType.TheHunter, ContractType.NoCasualties, ContractType.CursedCargo,
        };

        private static readonly string[] Actions =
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

        private GUIStyle _text;
        private GUIStyle _title;
        private Texture2D _bg;
        private int _builtFor = -1;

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
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Run();
            }
            catch (Exception e)
            {
                SetStatus("Error: " + e.Message);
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
            if (!ContractManager.IsHost()) { SetStatus("Only the host can use the dev menu."); return; }
            if (!cm.DevCanAct) { SetStatus("Wait for the level's contracts to be handed out."); return; }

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

        private void OnGUI()
        {
            if (!_open || !ModConfig.DevMenuEnabled.Value) return;
            if (Event.current.type != EventType.Repaint) return;
            BuildStyles();

            var cm = ContractManager.Instance;
            var lines = new List<(string text, GUIStyle style)>();
            lines.Add(("TAXMAN CONTRACTS  -  DEV MENU", _title));

            if (!ContractManager.IsHost())
            {
                lines.Add(("<color=#FF9C8A>Host only: the contracts are run by the host.</color>", _text));
            }
            else
            {
                var type = Types[_contract];
                var c = cm != null ? cm.DevGet(type) : null;
                string state = c == null ? "<color=#9A9A9A>not offered</color>"
                    : $"{StatusColor(c.Status)}  {c.Progress}/{c.Goal}  ${c.RewardK}K";
                lines.Add(($"Contract:  <b>[ {ContractTexts.Title(type)} ]</b>  (Left/Right)   {state}", _text));
                lines.Add(("", _text));
                for (int i = 0; i < Actions.Length; i++)
                {
                    bool sel = i == _action;
                    string label = i <= 2 ? Actions[i] : $"<color=#C9C9C9>{Actions[i]}</color>";
                    lines.Add((sel ? $"<color=#FFD24A>> {label}</color>" : $"   {label}", _text));
                }
                lines.Add(("", _text));
                if (cm != null && !cm.DevCanAct)
                    lines.Add(("<color=#FF9C8A>Contracts not active right now (not in a level, or level settled).</color>", _text));
                if (_statusTimer > 0f && !string.IsNullOrEmpty(_status))
                    lines.Add(($"<color=#7CFF8A>{_status}</color>", _text));
                if (cm != null)
                    foreach (var l in cm.DevDebugLines())
                        lines.Add(($"<color=#BFD8FF>{l}</color>", _text));
            }
            lines.Add(("", _text));
            lines.Add(($"<color=#9A9A9A>Up/Down: action   Left/Right: contract   Enter run   {ModConfig.DevMenuKey.Value} close</color>", _text));

            float s = Screen.height / 1080f;
            float lineH = _text.fontSize * 1.4f;
            float width = 560f * s;
            float height = 20f * s + lines.Count * lineH + 8f * s;
            var rect = new Rect(20f * s, Screen.height * 0.18f, width, height);
            GUI.DrawTexture(rect, _bg);

            float y = rect.y + 10f * s;
            foreach (var (text, style) in lines)
            {
                GUI.Label(new Rect(rect.x + 12f * s, y, width - 24f * s, lineH * 1.2f), text, style);
                y += lineH;
            }
        }

        private static string StatusColor(ContractStatus st) => st switch
        {
            ContractStatus.Completed => "<color=#7CFF8A>completed</color>",
            ContractStatus.Failed => "<color=#FF6A5C>failed</color>",
            _ => "<color=#FFFFFF>active</color>",
        };

        private void BuildStyles()
        {
            if (_text != null && _builtFor == Screen.height) return;
            _builtFor = Screen.height;
            float s = Screen.height / 1080f;
            _text = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * s), richText = true, wordWrap = false, clipping = TextClipping.Clip };
            _text.normal.textColor = Color.white;
            _title = new GUIStyle(_text) { fontSize = Mathf.RoundToInt(18 * s), fontStyle = FontStyle.Bold };
            _title.normal.textColor = new Color(1f, 0.82f, 0.25f);
            if (_bg == null)
            {
                _bg = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                _bg.SetPixel(0, 0, new Color(0.04f, 0.04f, 0.08f, 0.82f));
                _bg.Apply();
            }
        }
    }
}

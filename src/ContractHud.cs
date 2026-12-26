using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TaxmanContracts
{
    /// <summary>
    /// The contract sheet: a stamped tax form that slides in at the top right of the screen while the player holds the map open (Tab).
    /// Drawn with IMGUI and textures made at runtime, so it needs no asset bundle and survives game updates.
    /// </summary>
    internal sealed class ContractHud : MonoBehaviour
    {
        // Ink and paper palette.
        private static readonly Color Ink = new Color(0.13f, 0.15f, 0.25f);
        private static readonly Color InkSoft = new Color(0.30f, 0.30f, 0.34f);
        private static readonly Color InkFaded = new Color(0.45f, 0.44f, 0.44f);
        private static readonly Color RedInk = new Color(0.74f, 0.11f, 0.09f);
        private static readonly Color GreenInk = new Color(0.08f, 0.46f, 0.20f);
        private static readonly Color AmberInk = new Color(0.66f, 0.36f, 0.02f);
        private static readonly Color RuleBlue = new Color(0.36f, 0.52f, 0.78f, 0.35f);
        private static readonly Color MarginRed = new Color(0.82f, 0.28f, 0.26f, 0.40f);

        private GUIStyle _agency;
        private GUIStyle _title;
        private GUIStyle _formNo;
        private GUIStyle _line;
        private GUIStyle _lineRight;
        private GUIStyle _sub;
        private GUIStyle _stamp;
        private GUIStyle _check;
        private GUIStyle _footer;
        private Font _serif;
        private Font _typewriter;
        private bool _fontsTried;
        private Texture2D _paper;
        private int _builtForHeight = -1;
        private float _builtForScale = -1f;

        private Key _toggleKey = Key.F8;
        private string _toggleKeyRaw;

        private bool _want;
        private float _shown; // 0 = hidden, 1 = fully slid in

        private const float NoticeSeconds = 3.5f;
        private float _noticeUntil = -1f;
        private readonly Hud _hud = new Hud();

        private const float MarkFade = 0.15f;
        private float _markUntil = -1f;
        private string _markName = "";

        /// <summary>True while the local player holds the map tool up.</summary>
        internal static bool MapOpen()
        {
            var map = MapToolController.instance;
            return map != null && map.Active;
        }

        private void Update()
        {
            try
            {
                if (_toggleKeyRaw != ModConfig.HudToggleKey.Value)
                {
                    _toggleKeyRaw = ModConfig.HudToggleKey.Value;
                    _toggleKey = KeyChoices.Parse(_toggleKeyRaw, Key.F8);
                }
                var kb = Keyboard.current;
                if (kb != null && kb[_toggleKey].wasPressedThisFrame)
                {
                    ModConfig.HudVisible.Value = !ModConfig.HudVisible.Value;
                    _noticeUntil = Time.unscaledTime + NoticeSeconds;
                }
            }
            catch
            {
                // Input is optional: the sheet can still be turned on or off from the config.
            }

            try
            {
                _want = ComputeWant();
            }
            catch
            {
                _want = false;
            }

            float speed = _want ? 7f : 10f;
            _shown = Mathf.MoveTowards(_shown, _want ? 1f : 0f, Time.unscaledDeltaTime * speed);
        }

        private static bool ComputeWant()
        {
            if (!ModConfig.HudVisible.Value) return false;
            var cm = ContractManager.Instance;
            var view = cm != null ? cm.View : null;
            if (view == null || view.Contracts.Count == 0) return false;
            if (!ContractManager.InLevel()) return false;
            if (GameDirector.instance == null || GameDirector.instance.currentState != GameDirector.gameState.Main) return false;
            if (MenuManager.instance != null && MenuManager.instance.currentMenuPage != null) return false; // a menu is open
            if (ModConfig.ShowAlways()) return true;
            return MapOpen();
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_shown <= 0.001f) return;

            var cm = ContractManager.Instance;
            var view = cm != null ? cm.View : null;
            if (view == null || view.Contracts.Count == 0) return;

            float footerLines = 1f;
            string targetLine = TargetLine(cm, view);
            if (targetLine != null) footerLines += 1f;

            float anchorX = ModConfig.HudPanelX.Value;
            float anchorY = ModConfig.HudPanelY.Value;
            float scale = FitScale(ModConfig.HudScale.Value, view.Contracts.Count, footerLines, anchorX, anchorY);
            BuildStyles(scale);

            float s = Screen.height / 1080f * scale;
            float width = 420f * s;
            float pad = 16f * s;
            float headerH = 78f * s;
            float rowH = _line.fontSize * 1.3f + _sub.fontSize * 1.35f + 12f * s;
            float footerH = footerLines * _footer.fontSize * 1.45f + 30f * s;
            float height = headerH + view.Contracts.Count * rowH + footerH;

            // Ease out while sliding in from the nearest side edge.
            float t = 1f - Mathf.Pow(1f - _shown, 3f);
            float x = Mathf.Clamp(Screen.width * anchorX - width * anchorX, 0f, Screen.width - width);
            float y = Mathf.Clamp(Screen.height * anchorY - height * anchorY, 0f, Screen.height - height);
            float from = anchorX > 0.5f ? Screen.width + 30f * s : -width - 30f * s;
            x = Mathf.Lerp(from, x, t);

            var oldMatrix = GUI.matrix;
            var oldColor = GUI.color;
            float alpha = Mathf.Clamp01(_shown * 1.6f);
            try
            {
                // A slightly crooked sheet, like paper clipped to a board.
                GUIUtility.RotateAroundPivot(-1.6f * t, new Vector2(x + width * 0.5f, y + height * 0.5f));
                DrawSheet(cm, view, new Rect(x, y, width, height), s, pad, headerH, rowH, targetLine, alpha);
            }
            finally
            {
                GUI.matrix = oldMatrix;
                GUI.color = oldColor;
            }
        }

        private void LateUpdate()
        {
            float notice = _noticeUntil - Time.unscaledTime;
            string marked = null;
            try { marked = MarkedInSight(); }
            catch { /* The mark is a help, never a reason to spam errors. */ }

            if (marked != null)
            {
                _markName = marked;
                _markUntil = Time.unscaledTime + MarkFade;
            }
            float mark = Mathf.Clamp01((_markUntil - Time.unscaledTime) / MarkFade);

            if ((notice <= 0f && mark <= 0f) || Hud.MenuOpen) { _hud.Hide(); return; }
            _hud.Begin(transform);
            if (notice > 0f) DrawNotice(notice);
            if (mark > 0f) DrawMark(mark);
            _hud.End();
        }

        /// <summary>
        /// A short message after the toggle key is pressed: the choice is saved between games,
        /// so an accidental press must not hide the sheet without a word.
        /// </summary>
        private void DrawNotice(float left)
        {
            string key = Hud.Key(ModConfig.HudToggleKey.Value);
            string msg = !ModConfig.HudVisible.Value
                ? Lang.T($"Contracts hidden, press {key} to show them", $"Contrats masqués, {key} pour les afficher")
                : ModConfig.ShowAlways()
                    ? Lang.T("Contracts shown", "Contrats affichés")
                    : Lang.T("Contracts shown, open the map to see them", "Contrats affichés, ouvre la carte pour les voir");
            var color = Hud.Ink;
            color.a = Mathf.Clamp01(left / 0.4f);
            _hud.Text(msg, 0f, -300f, Hud.Main, color, Hud.Side.Center, 1f + 0.18f * Hud.Pop(_noticeUntil - NoticeSeconds));
        }

        /// <summary>The form symbol and the name of the marked valuable, under the crosshair.</summary>
        private void DrawMark(float alpha)
        {
            const float size = 26f, gap = 6f;
            float left = -(size + gap + _hud.Width(_markName, Hud.Main)) * 0.5f;
            const float y = Hud.First + 1f;
            _hud.Picture(ContractIcon.Page, left + 1.5f, y - 2f, size, new Color(0f, 0f, 0f, 0.85f * alpha));
            _hud.Picture(ContractIcon.Page, left, y, size, new Color(0.1f, 0.09f, 0f, alpha));
            _hud.Picture(ContractIcon.Cut, left, y, size, new Color(Hud.Yellow.r, Hud.Yellow.g, Hud.Yellow.b, alpha));
            _hud.Text(_markName, left + size + gap, Hud.First, Hud.Main, new Color(Hud.Ink.r, Hud.Ink.g, Hud.Ink.b, alpha), Hud.Side.Left);
        }

        /// <summary>The marked valuable's name while the player aims at it or holds it, or null.</summary>
        private static string MarkedInSight()
        {
            if (!ModConfig.IntactSymbol.Value) return null;
            var cm = ContractManager.Instance;
            var view = cm != null ? cm.View : null;
            if (view == null || !ContractManager.InLevel() || MapOpen()) return null;
            bool active = false;
            foreach (var c in view.Contracts)
                if (c.Type == ContractType.IntactDelivery && c.Status == ContractStatus.Active) active = true;
            if (!active) return null;

            var target = cm.ResolveTarget();
            var seen = target != null ? InSight() : null;
            if (seen == null || seen.gameObject != target) return null;
            return string.IsNullOrEmpty(view.TargetName) ? Lang.T("Marked valuable", "Objet marqué") : Hud.Plain(view.TargetName);
        }

        /// <summary>
        /// What the player holds, or could grab right now. The game remembers the last object looked at
        /// and never forgets it, so this casts the same ray as the game's own grab check.
        /// </summary>
        private static PhysGrabObject InSight()
        {
            var grabber = PhysGrabber.instance;
            if (grabber == null) return null;
            if (grabber.grabbed) return grabber.grabbedPhysGrabObject;
            var player = grabber.playerAvatar;
            if (player == null || player.isDisabled || player.deadSet || player.localCamera == null) return null;
            var eye = player.localCamera.GetOverrideTransform();
            if (!Physics.Raycast(eye.position, eye.forward, out var hit, grabber.grabRange, grabber.mask, QueryTriggerInteraction.Ignore)) return null;
            return hit.transform.GetComponentInParent<PhysGrabObject>();
        }

        private void DrawSheet(ContractManager cm, Net.Snapshot view, Rect r, float s, float pad, float headerH, float rowH,
            string targetLine, float alpha)
        {
            var white = Texture2D.whiteTexture;

            // Drop shadow, then the paper.
            GUI.color = new Color(0f, 0f, 0f, 0.45f * alpha);
            GUI.DrawTexture(new Rect(r.x + 7f * s, r.y + 9f * s, r.width, r.height), white);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(r, _paper);

            // Staples.
            GUI.color = new Color(0.55f, 0.56f, 0.6f, alpha);
            GUI.DrawTexture(new Rect(r.x + 18f * s, r.y + 7f * s, 26f * s, 3f * s), white);
            GUI.DrawTexture(new Rect(r.xMax - 44f * s, r.y + 7f * s, 26f * s, 3f * s), white);

            // Header.
            float cy = r.y + 14f * s;
            Text(new Rect(r.x + pad, cy, r.width - pad * 2, _agency.fontSize * 1.4f), Lang.T("OFFICE OF THE TAXMAN", "BUREAU DU TAXMAN"), _agency, InkSoft, alpha);
            int level = RunManager.instance != null ? RunManager.instance.levelsCompleted + 1 : 1;
            Text(new Rect(r.x + pad, cy, r.width - pad * 2, _formNo.fontSize * 1.4f), Lang.T($"FORM TX-{level:00}", $"FORMULAIRE TX-{level:00}"), _formNo, InkSoft, alpha);
            cy += _agency.fontSize * 1.3f;
            Text(new Rect(r.x + pad, cy, r.width - pad * 2, _title.fontSize * 1.4f), Lang.T("CONTRACTS", "CONTRATS"), _title, Ink, alpha);
            cy = r.y + headerH - 8f * s;
            Fill(new Rect(r.x + pad, cy, r.width - pad * 2, 2f * s), Ink, alpha);
            Fill(new Rect(r.x + pad, cy + 4f * s, r.width - pad * 2, 1f * s), Ink, alpha);

            // Ruled lines and the red margin of ledger paper.
            float rowsTop = r.y + headerH;
            float marginX = r.x + pad + 30f * s;
            Fill(new Rect(marginX, rowsTop, 1.5f * s, view.Contracts.Count * rowH), MarginRed, alpha);

            cy = rowsTop + 6f * s;
            foreach (var c in view.Contracts)
            {
                DrawRow(c, view, new Rect(r.x + pad, cy, r.width - pad * 2, rowH), marginX, s, alpha);
                cy += rowH;
                Fill(new Rect(r.x + pad, cy - 3f * s, r.width - pad * 2, 1f * s), RuleBlue, alpha);
            }

            // Footer: running total and, when it matters, the marked valuable.
            int paid = 0, open = 0;
            foreach (var c in view.Contracts)
            {
                if (c.Status == ContractStatus.Completed) paid += c.RewardK;
                else if (c.Status == ContractStatus.Active) open += c.RewardK;
            }
            cy += 8f * s;
            float fh = _footer.fontSize * 1.45f;
            Text(new Rect(r.x + pad, cy, r.width - pad * 2, fh), Lang.T($"Paid ${paid}K   ·   On offer ${open}K", $"Payé ${paid}K   ·   En jeu ${open}K"), _footer, Ink, alpha);
            Text(new Rect(r.x + pad, cy, r.width - pad * 2, fh), Lang.T("— The Taxman", "— Le Taxman"), _lineRight, InkFaded, alpha, _footer.fontSize, FontStyle.Italic);
            cy += fh;
            if (targetLine != null)
                Text(new Rect(r.x + pad, cy, r.width - pad * 2, fh), targetLine, _footer, AmberInk, alpha);
        }

        private void DrawRow(Contract c, Net.Snapshot view, Rect row, float marginX, float s, float alpha)
        {
            float lineH = _line.fontSize * 1.3f;
            float subH = _sub.fontSize * 1.35f;
            bool done = c.Status == ContractStatus.Completed;
            bool failed = c.Status == ContractStatus.Failed;

            // Check box in the margin.
            float box = 15f * s;
            var boxRect = new Rect(row.x + 4f * s, row.y + (lineH - box) * 0.5f + 1f * s, box, box);
            Outline(boxRect, 1.5f * s, Ink, alpha);
            if (done) Text(new Rect(boxRect.x - 2f * s, boxRect.y - 5f * s, box + 6f * s, box + 8f * s), "X", _check, GreenInk, alpha);
            else if (failed) Text(new Rect(boxRect.x - 2f * s, boxRect.y - 5f * s, box + 6f * s, box + 8f * s), "X", _check, RedInk, alpha);

            float textX = marginX + 10f * s;
            float textW = row.xMax - textX;
            Color titleColor = failed ? InkFaded : Ink;
            Text(new Rect(textX, row.y, textW, lineH), c.Title, _line, titleColor, alpha);
            if (c.Type == ContractType.IntactDelivery && c.Status == ContractStatus.Active && ModConfig.IntactSymbol.Value)
            {
                // The same symbol as under the crosshair.
                float icon = 19f * s, after = _line.CalcSize(new GUIContent(c.Title)).x + 7f * s;
                GUI.color = new Color(Ink.r, Ink.g, Ink.b, Ink.a * alpha);
                GUI.DrawTexture(new Rect(textX + after, row.y + (lineH - icon) * 0.5f, icon, icon), ContractIcon.Cut);
            }
            Text(new Rect(textX, row.y, textW, lineH), $"${c.RewardK}K", _lineRight, failed ? InkFaded : GreenInk, alpha);

            if (failed)
            {
                // A pen stroke through the title.
                float w = _line.CalcSize(new GUIContent(c.Title)).x;
                Fill(new Rect(textX - 2f * s, row.y + lineH * 0.52f, w + 4f * s, 2f * s), RedInk, alpha * 0.85f);
            }

            string sub = done ? Lang.T("Done, reward paid.", "Fait, prime versée.")
                : failed ? Lang.T("Contract broken. No payment.", "Contrat rompu. Aucun paiement.")
                : ContractTexts.Objective(c, view.TargetName);
            Text(new Rect(textX, row.y + lineH, textW, subH), sub, _sub, failed ? InkFaded : InkSoft, alpha);

            if (done) Stamp(Lang.T("PAID", "PAYÉ"), new Vector2(row.xMax - 62f * s, row.y + lineH + subH * 0.35f), -11f, GreenInk, s, alpha);
            else if (failed) Stamp(Lang.T("VOID", "NUL"), new Vector2(row.xMax - 62f * s, row.y + lineH + subH * 0.35f), 9f, RedInk, s, alpha);
        }

        /// <summary>A rubber stamp: bold letters in a double frame, tilted and a bit see-through.</summary>
        private void Stamp(string word, Vector2 center, float angle, Color color, float s, float alpha)
        {
            var size = _stamp.CalcSize(new GUIContent(word));
            float w = size.x + 16f * s, h = size.y + 4f * s;
            var rect = new Rect(center.x - w * 0.5f, center.y - h * 0.5f, w, h);
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, center);
            float a = alpha * 0.82f;
            Outline(rect, 2.5f * s, color, a);
            Outline(new Rect(rect.x + 4f * s, rect.y + 4f * s, rect.width - 8f * s, rect.height - 8f * s), 1f * s, color, a);
            Text(rect, word, _stamp, color, a);
            GUI.matrix = m;
        }

        private static void Fill(Rect r, Color c, float alpha)
        {
            GUI.color = new Color(c.r, c.g, c.b, c.a * alpha);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
        }

        private static void Outline(Rect r, float t, Color c, float alpha)
        {
            Fill(new Rect(r.x, r.y, r.width, t), c, alpha);
            Fill(new Rect(r.x, r.yMax - t, r.width, t), c, alpha);
            Fill(new Rect(r.x, r.y, t, r.height), c, alpha);
            Fill(new Rect(r.xMax - t, r.y, t, r.height), c, alpha);
        }

        private static void Text(Rect r, string text, GUIStyle style, Color c, float alpha, int size = 0, FontStyle? fontStyle = null)
        {
            int oldSize = style.fontSize;
            var oldStyle = style.fontStyle;
            if (size > 0) style.fontSize = size;
            if (fontStyle.HasValue) style.fontStyle = fontStyle.Value;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            style.normal.textColor = new Color(c.r, c.g, c.b, c.a);
            GUI.Label(r, text, style);
            style.fontSize = oldSize;
            style.fontStyle = oldStyle;
        }

        private static string TargetLine(ContractManager cm, Net.Snapshot view)
        {
            bool active = false;
            foreach (var c in view.Contracts)
                if (c.Type == ContractType.IntactDelivery && c.Status == ContractStatus.Active) active = true;
            if (!active) return null;

            var target = cm.ResolveTarget();
            var cam = Camera.main;
            if (target == null || cam == null) return null;
            int meters = Mathf.RoundToInt(Vector3.Distance(cam.transform.position, target.transform.position));
            return Lang.T($"Marked valuable: {meters} m away", $"Objet marqué : à {meters} m");
        }

        private void LoadFonts()
        {
            if (_fontsTried) return;
            _fontsTried = true;
            try { _serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman", "DejaVu Serif" }, 20); }
            catch { _serif = null; }
            try { _typewriter = Font.CreateDynamicFontFromOSFont(new[] { "Courier New", "Consolas", "DejaVu Sans Mono" }, 16); }
            catch { _typewriter = null; }
        }

        private GUIStyle Style(Font font, int size, FontStyle fs, TextAnchor anchor)
        {
            var st = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = fs,
                alignment = anchor,
                richText = false,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
            };
            if (font != null) st.font = font;
            return st;
        }

        /// <summary>
        /// The game shows the upgrade list on the left and the LEVEL number on the right, in the middle of the
        /// screen, while the map is open. In the top right corner (the default), shrink the sheet if needed so
        /// it stays above the LEVEL number, whatever the number of contracts.
        /// </summary>
        private static float FitScale(float scale, int rows, float footerLines, float anchorX, float anchorY)
        {
            if (anchorX <= 0.5f || anchorY >= 0.5f) return scale;
            // Sheet height at scale 1 on a 1080p screen (same formula as OnGUI, before font rounding).
            float h1 = 78f + rows * (18f * 1.3f + 12f * 1.35f + 12f) + footerLines * 13f * 1.45f + 30f;
            const float maxH = 1080f * 0.37f; // the LEVEL label starts at about 39 % of the screen height
            if (h1 * scale <= maxH) return scale;
            return Mathf.Max(0.5f, Mathf.Floor(maxH / h1 * 100f) / 100f);
        }

        private void BuildStyles(float scale)
        {
            if (_title != null && _paper != null && _builtForHeight == Screen.height && Mathf.Approximately(_builtForScale, scale)) return;
            _builtForHeight = Screen.height;
            _builtForScale = scale;
            LoadFonts();

            float s = Screen.height / 1080f * scale;
            int Px(float v) => Mathf.Max(8, Mathf.RoundToInt(v * s));

            _agency = Style(_typewriter, Px(12), FontStyle.Bold, TextAnchor.UpperLeft);
            _formNo = Style(_typewriter, Px(12), FontStyle.Bold, TextAnchor.UpperRight);
            _title = Style(_serif, Px(30), FontStyle.Bold, TextAnchor.UpperLeft);
            _line = Style(_serif, Px(18), FontStyle.Bold, TextAnchor.UpperLeft);
            _lineRight = Style(_serif, Px(18), FontStyle.Bold, TextAnchor.UpperRight);
            _sub = Style(_typewriter, Px(12), FontStyle.Normal, TextAnchor.UpperLeft);
            _footer = Style(_typewriter, Px(13), FontStyle.Bold, TextAnchor.UpperLeft);
            _stamp = Style(_serif, Px(20), FontStyle.Bold, TextAnchor.MiddleCenter);
            _check = Style(_serif, Px(20), FontStyle.Bold, TextAnchor.MiddleCenter);

            if (_paper == null) _paper = MakePaper();
        }

        /// <summary>Old, slightly stained paper: warm tone, grain, darker edges and a faint coffee ring.</summary>
        private static Texture2D MakePaper()
        {
            const int w = 128, h = 192;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var rng = new System.Random(1040);
            var px = new Color[w * h];
            var baseColor = new Color(0.93f, 0.88f, 0.76f);
            var ringCenter = new Vector2(w * 0.80f, h * 0.18f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float grain = (float)(rng.NextDouble() - 0.5) * 0.045f;
                    float ex = Mathf.Min(x, w - 1 - x) / (w * 0.5f);
                    float ey = Mathf.Min(y, h - 1 - y) / (h * 0.5f);
                    float edge = Mathf.Clamp01(Mathf.Min(ex, ey) * 6f); // 0 at the border, 1 inside
                    float darken = (1f - edge) * 0.16f + (1f - ey) * 0.03f;
                    float ring = Mathf.Abs(Vector2.Distance(new Vector2(x, y), ringCenter) - 15f);
                    float stain = ring < 1.6f ? 0.07f * (1f - ring / 1.6f) : 0f;
                    var c = baseColor * (1f + grain - darken);
                    c.r -= stain * 0.5f;
                    c.g -= stain * 0.8f;
                    c.b -= stain * 1.2f;
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }
    }
}

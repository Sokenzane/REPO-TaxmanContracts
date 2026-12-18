using System;
using System.Collections.Generic;
using System.Linq;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace TaxmanContracts
{
    /// <summary>
    /// Runs the contracts. The host (or the single player) owns all the rules and the rewards;
    /// every client with the mod only displays what the host sends.
    /// </summary>
    internal sealed class ContractManager : MonoBehaviour, IOnEventCallback
    {
        public static ContractManager Instance { get; private set; }

        /// <summary>What the HUD shows. Same object on host and clients.</summary>
        public Net.Snapshot View { get; private set; }

        // ---------- host session state ----------
        private sealed class Tracked
        {
            public ValuableObject Obj;
            public bool Done;
        }

        private sealed class Pending
        {
            public ValuableObject Obj;
            public float Since;
            public float Value;
            public float Original;
            public bool IsOrb;
            public bool IsCursed;
        }

        private RoundDirector _sessionRound;
        private float _sessionSeenAt;
        private bool _sessionStarted;
        private bool _sessionEnded;
        private int _levelId;
        private readonly List<Contract> _contracts = new List<Contract>();
        private readonly Dictionary<int, Tracked> _tracked = new Dictionary<int, Tracked>();
        private readonly Dictionary<int, Pending> _pending = new Dictionary<int, Pending>();
        private ValuableObject _target;
        private int _targetId;
        private int _targetViewId;
        private string _targetName = "";
        private int _extracted;
        private int _lost;
        private int _orbsExtracted;
        private int _cursedExtracted;
        private float _cursedDoomedFor;
        private float _silence;
        private bool _debugDanger;
        private bool _debugTalking;
        private bool _forceAllNextDraw;
        private readonly HashSet<int> _seenAlive = new HashSet<int>();
        private float _scanTimer;
        private float _broadcastTimer;
        private bool _dirty;

        // ---------- presentation ----------
        private string _bigMessage;
        private string _bigEmoji;
        private Color _bigColor;
        private float _bigTimer;
        private readonly Queue<(string msg, string emoji, Color color)> _bigQueue = new Queue<(string, string, Color)>();
        private float _haloRetryTimer;

        private void Awake()
        {
            Instance = this;
        }

        private bool _callbacksRegistered;

        // Registered lazily: touching PhotonNetwork during plugin load would initialise Photon
        // before the game does.
        private void EnsureCallbacks()
        {
            if (_callbacksRegistered || GameManager.instance == null) return;
            PhotonNetwork.AddCallbackTarget(this);
            _callbacksRegistered = true;
        }

        private void OnDestroy()
        {
            if (_callbacksRegistered) PhotonNetwork.RemoveCallbackTarget(this);
        }

        // =====================================================================
        //  Main loop
        // =====================================================================

        private void Update()
        {
            try
            {
                EnsureCallbacks();
                if (IsHost())
                    HostUpdate();
                else if (!InLevel() && View != null)
                    ClearView();

                PresentationUpdate();
            }
            catch (Exception e)
            {
                // Never let a game update break the whole game loop: log once per second at most.
                if (Time.unscaledTime - _lastErrorTime > 1f)
                {
                    _lastErrorTime = Time.unscaledTime;
                    Plugin.Log.LogError($"Update failed: {e}");
                }
            }
        }

        private float _lastErrorTime = -10f;

        internal static bool IsHost()
        {
            return GameManager.instance != null && SemiFunc.IsMasterClientOrSingleplayer();
        }

        internal static bool InLevel()
        {
            return RunManager.instance != null
                && GameManager.instance != null
                && SemiFunc.RunIsLevel()
                && LevelGenerator.Instance != null
                && LevelGenerator.Instance.Generated
                && RoundDirector.instance != null
                && GameDirector.instance != null
                && ValuableDirector.instance != null;
        }

        // =====================================================================
        //  Host
        // =====================================================================

        private void HostUpdate()
        {
            if (!ModConfig.Enabled.Value || !InLevel())
            {
                if (_sessionRound != null) ResetSession();
                if (View != null) ClearView();
                return;
            }

            if (_sessionRound != RoundDirector.instance)
            {
                ResetSession();
                _sessionRound = RoundDirector.instance;
                _sessionSeenAt = Time.time;
            }

            if (_sessionEnded) return;

            if (!_sessionStarted)
            {
                float waited = Time.time - _sessionSeenAt;
                // Let every valuable run its Start() and get its price before we look at the map.
                if (waited < 4f) return;
                if (!ReadyToStart() && waited < 20f) return;
                // With Cursed Valuables, wait (a little) for its curses so Cursed Cargo can be drawn.
                if (ModConfig.CursedEnabled.Value && CursedLink.Active && CursedLink.CursedCount() < 0 && waited < 12f) return;
                StartSession();
                return;
            }

            TickSession();

            _broadcastTimer -= Time.deltaTime;
            if (_dirty || _broadcastTimer <= 0f)
            {
                Publish();
            }
        }

        private static bool ReadyToStart()
        {
            if (!RoundDirector.instance.extractionPointsFetched) return false;
            foreach (var v in ValuableDirector.instance.valuableList)
            {
                if (v != null && v.gameObject.activeInHierarchy && !v.dollarValueSet) return false;
            }
            return true;
        }

        private void ResetSession()
        {
            _sessionRound = null;
            _sessionStarted = false;
            _sessionEnded = false;
            _contracts.Clear();
            _tracked.Clear();
            _pending.Clear();
            _target = null;
            _targetId = 0;
            _targetViewId = 0;
            _targetName = "";
            _extracted = 0;
            _lost = 0;
            _orbsExtracted = 0;
            _cursedExtracted = 0;
            _cursedDoomedFor = 0f;
            _silence = 0f;
            _seenAlive.Clear();
            _dirty = false;
        }

        private void StartSession()
        {
            _sessionStarted = true;
            _levelId = UnityEngine.Random.Range(1, int.MaxValue);

            foreach (var v in ValuableDirector.instance.valuableList)
            {
                if (v == null || !v.gameObject.activeInHierarchy) continue;
                if (v.GetComponent<EnemyValuable>() != null) continue;
                int id = v.GetInstanceID();
                if (!_tracked.ContainsKey(id)) _tracked[id] = new Tracked { Obj = v };
            }

            var candidates = new List<ContractType>();
            bool multiplayer = SemiFunc.IsMultiplayer();
            if (ModConfig.IntactEnabled.Value && _tracked.Count > 0) candidates.Add(ContractType.IntactDelivery);
            if (ModConfig.SilenceEnabled.Value && (multiplayer || !ModConfig.SilenceMultiplayerOnly.Value)) candidates.Add(ContractType.RadioSilence);
            if (ModConfig.AllEnabled.Value && _tracked.Count > 0) candidates.Add(ContractType.AllOrNothing);
            if (ModConfig.HunterEnabled.Value) candidates.Add(ContractType.TheHunter);
            if (ModConfig.NoDeathsEnabled.Value) candidates.Add(ContractType.NoCasualties);
            if (CursedCargoAvailable()) candidates.Add(ContractType.CursedCargo);

            // Fisher-Yates shuffle, then keep the first N, shown in a stable order.
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }
            int count = _forceAllNextDraw ? candidates.Count : Mathf.Clamp(ModConfig.ContractsPerLevel.Value, 1, 6);
            _forceAllNextDraw = false;
            var picked = candidates.Take(count).OrderBy(t => (int)t).ToList();

            foreach (var type in picked)
                _contracts.Add(CreateContract(type));

            if (_contracts.Count == 0)
            {
                _sessionEnded = true;
                return;
            }

            Plugin.Log.LogInfo($"New level: {string.Join(", ", _contracts.Select(c => c.Title))} " +
                               $"({_tracked.Count} valuables{(_target ? ", target " + _targetName : "")}).");
            _dirty = true;
            Publish();
        }

        private Contract CreateContract(ContractType type)
        {
            int levelsDone = RunManager.instance != null ? RunManager.instance.levelsCompleted : 0;
            float multiplier = 1f + ModConfig.RewardBonusPerLevelPercent.Value / 100f * levelsDone;

            var c = new Contract { Type = type, Status = ContractStatus.Active };
            switch (type)
            {
                case ContractType.IntactDelivery:
                    c.Goal = 1;
                    c.RewardK = ModConfig.IntactReward.Value;
                    if (_target == null) PickTarget();
                    break;
                case ContractType.RadioSilence:
                    c.Goal = ModConfig.SilenceSeconds.Value;
                    c.RewardK = ModConfig.SilenceReward.Value;
                    _silence = 0f;
                    break;
                case ContractType.AllOrNothing:
                    // Counts from now on: valuables already extracted or lost are not counted again.
                    c.BaseCount = _extracted;
                    c.BaseLost = _lost;
                    int remaining = Mathf.Max(0, _tracked.Count - _extracted - _lost);
                    c.Pool = remaining;
                    c.Goal = Mathf.Max(1, Mathf.CeilToInt(remaining * ModConfig.AllRequiredPercent.Value / 100f));
                    c.RewardK = ModConfig.AllReward.Value;
                    break;
                case ContractType.TheHunter:
                    c.BaseCount = _orbsExtracted;
                    c.Goal = ModConfig.HunterOrbsRequired.Value;
                    c.RewardK = ModConfig.HunterReward.Value;
                    break;
                case ContractType.NoCasualties:
                    // Players who are already dead do not fail a contract given after their death.
                    _seenAlive.Clear();
                    c.Goal = 1;
                    c.RewardK = ModConfig.NoDeathsReward.Value;
                    break;
                case ContractType.CursedCargo:
                    // Never ask for more cursed valuables than the map holds.
                    c.BaseCount = _cursedExtracted;
                    c.Goal = Mathf.Max(1, Mathf.Min(ModConfig.CursedRequired.Value, Mathf.Max(1, CursedLink.CursedCount())));
                    c.RewardK = ModConfig.CursedReward.Value;
                    _cursedDoomedFor = 0f;
                    break;
            }
            c.RewardK = Mathf.RoundToInt(c.RewardK * multiplier);
            return c;
        }

        /// <summary>Cursed Cargo needs the Cursed Valuables mod, turned on, with at least one cursed valuable on the map.</summary>
        private static bool CursedCargoAvailable()
        {
            return ModConfig.CursedEnabled.Value && CursedLink.Active && CursedLink.CursedCount() > 0;
        }

        private void PickTarget()
        {
            var pool = _tracked.Values
                .Select(t => t.Obj)
                .Where(v => v != null && v.physGrabObject != null && v.dollarValueCurrent >= v.dollarValueOriginal - 0.5f)
                .OrderByDescending(v => v.dollarValueOriginal)
                .ToList();
            if (pool.Count == 0) return;

            // A random pick among the more valuable half keeps it interesting without always choosing the piano.
            int top = Mathf.Max(1, Mathf.CeilToInt(pool.Count / 2f));
            _target = pool[UnityEngine.Random.Range(0, top)];
            _targetId = _target.GetInstanceID();
            var pv = _target.GetComponent<PhotonView>();
            _targetViewId = pv != null ? pv.ViewID : 0;
            _targetName = CleanName(_target.gameObject.name);
        }

        internal static string CleanName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string n = raw.Replace("(Clone)", "").Trim();
            if (n.StartsWith("Valuable ", StringComparison.OrdinalIgnoreCase)) n = n.Substring(9).Trim();
            return n;
        }

        private Contract Find(ContractType t) => _contracts.FirstOrDefault(c => c.Type == t && c.Status == ContractStatus.Active);

        private void TickSession()
        {
            // 1) Confirm extractions: an object handed to the extractor counts once it is actually gone.
            if (_pending.Count > 0)
            {
                List<int> done = null;
                foreach (var kv in _pending)
                {
                    var p = kv.Value;
                    if (p.Obj == null)
                    {
                        (done ??= new List<int>()).Add(kv.Key);
                        OnExtracted(kv.Key, p);
                    }
                    else if (Time.time - p.Since > 15f)
                    {
                        // Another mod cancelled the extraction; forget it.
                        (done ??= new List<int>()).Add(kv.Key);
                    }
                }
                if (done != null) foreach (int id in done) _pending.Remove(id);
            }

            // 2) Lost valuables (broken, fell out of the map...). Checked a few times per second.
            _scanTimer -= Time.deltaTime;
            if (_scanTimer <= 0f)
            {
                _scanTimer = 0.2f;
                foreach (var kv in _tracked)
                {
                    var t = kv.Value;
                    if (t.Done || t.Obj != null || _pending.ContainsKey(kv.Key)) continue;
                    t.Done = true;
                    _lost++;
                    if (kv.Key == _targetId) Fail(Find(ContractType.IntactDelivery));
                }

                ScanPlayers();
            }

            // 3) Per-contract rules.
            var intact = Find(ContractType.IntactDelivery);
            if (intact != null && _target != null && _target.dollarValueCurrent < _target.dollarValueOriginal - 0.5f)
                Fail(intact);

            var all = Find(ContractType.AllOrNothing);
            if (all != null)
            {
                int done = _extracted - all.BaseCount;
                int lost = _lost - all.BaseLost;
                if (all.Progress != done) { all.Progress = done; _dirty = true; }
                if (lost > Mathf.Max(0, all.Pool - all.Goal)) Fail(all);
                else if (done >= all.Goal) Complete(all);
            }

            var hunter = Find(ContractType.TheHunter);
            if (hunter != null)
            {
                int orbs = _orbsExtracted - hunter.BaseCount;
                if (hunter.Progress != orbs) { hunter.Progress = orbs; _dirty = true; }
                if (orbs >= hunter.Goal) Complete(hunter);
            }

            var silence = Find(ContractType.RadioSilence);
            if (silence != null) TickSilence(silence);

            var cursed = Find(ContractType.CursedCargo);
            if (cursed != null) TickCursedCargo(cursed);

            // No Casualties is won as soon as every extraction point is done with nobody dead, so the
            // players see the check and the reward while still in the level. It used to be settled
            // only when the truck left, as the level was unloading, and nobody ever saw it.
            if (Find(ContractType.NoCasualties) != null
                && RoundDirector.instance != null && RoundDirector.instance.allExtractionPointsCompleted)
            {
                ScanPlayers(); // a death this very frame still fails it
                Complete(Find(ContractType.NoCasualties));
            }
        }

        private void TickCursedCargo(Contract c)
        {
            int done = _cursedExtracted - c.BaseCount;
            if (c.Progress != done) { c.Progress = done; _dirty = true; }
            if (done >= c.Goal)
            {
                Complete(c);
                return;
            }

            // Fails once there are not enough cursed valuables left on the map. Waits a moment first,
            // so a cursed valuable vanishing into the extractor is counted before we decide.
            int left = CursedLink.CursedCount();
            if (left >= 0 && done + left < c.Goal)
            {
                _cursedDoomedFor += Time.deltaTime;
                if (_cursedDoomedFor > 1.5f) Fail(c);
            }
            else
            {
                _cursedDoomedFor = 0f;
            }
        }

        private void ScanPlayers()
        {
            var noDeaths = Find(ContractType.NoCasualties);
            if (noDeaths == null) return;
            // Only a player we saw alive and who is now dead counts: some late-join mods bring
            // new players in as dead heads, which must not fail the contract.
            foreach (var p in GameDirector.instance.PlayerList)
            {
                if (p == null) continue;
                int id = p.GetInstanceID();
                if (!p.deadSet)
                {
                    _seenAlive.Add(id);
                }
                else if (_seenAlive.Contains(id))
                {
                    Fail(noDeaths);
                    return;
                }
            }
        }

        private void TickSilence(Contract c)
        {
            float radius = ModConfig.SilenceDangerRadius.Value;
            float radiusSq = radius * radius;
            bool danger = false;
            bool talking = false;

            var enemies = EnemyDirector.instance != null ? EnemyDirector.instance.enemiesSpawned : null;
            foreach (var p in GameDirector.instance.PlayerList)
            {
                if (p == null || p.deadSet || p.isDisabled) continue;
                if (p.voiceChat != null && p.voiceChat.isTalking) talking = true;
                if (danger || enemies == null) continue;

                Vector3 pos = p.transform.position;
                foreach (var ep in enemies)
                {
                    if (ep == null || !ep.Spawned || ep.Enemy == null) continue;
                    Transform t = ep.Enemy.CenterTransform != null ? ep.Enemy.CenterTransform : ep.Enemy.transform;
                    if ((t.position - pos).sqrMagnitude <= radiusSq)
                    {
                        danger = true;
                        break;
                    }
                }
            }

            _debugDanger = danger;
            _debugTalking = talking;
            if (!danger) return;

            if (talking)
            {
                if (_silence > 0f)
                {
                    _silence = 0f;
                    c.Progress = 0;
                    _dirty = true;
                }
                return;
            }

            _silence += Time.deltaTime;
            int secs = Mathf.FloorToInt(_silence);
            if (secs != c.Progress)
            {
                c.Progress = Mathf.Min(secs, c.Goal);
                _dirty = true;
            }
            if (_silence >= c.Goal) Complete(c);
        }

        private void OnExtracted(int id, Pending p)
        {
            if (p.IsOrb) _orbsExtracted++;
            if (p.IsCursed) _cursedExtracted++;

            if (_tracked.TryGetValue(id, out var t) && !t.Done)
            {
                t.Done = true;
                _extracted++;
            }

            if (id == _targetId)
            {
                var intact = Find(ContractType.IntactDelivery);
                if (intact != null)
                {
                    if (p.Value >= p.Original - 0.5f) { intact.Progress = 1; Complete(intact); }
                    else Fail(intact);
                }
            }
            _dirty = true;
        }

        private void Complete(Contract c)
        {
            if (c == null || c.Status != ContractStatus.Active) return;
            c.Status = ContractStatus.Completed;
            if (c.Type != ContractType.RadioSilence && c.Goal > 0) c.Progress = Mathf.Max(c.Progress, c.Goal);
            _dirty = true;

            if (c.RewardK > 0)
            {
                try
                {
                    SemiFunc.StatSetRunCurrency(SemiFunc.StatGetRunCurrency() + c.RewardK);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"Could not pay the reward for {c.Title}: {e.Message}");
                }
            }
            Plugin.Log.LogInfo($"Contract completed: {c.Title} (+${c.RewardK}K).");
        }

        private void Fail(Contract c)
        {
            if (c == null || c.Status != ContractStatus.Active) return;
            c.Status = ContractStatus.Failed;
            _dirty = true;
            Plugin.Log.LogInfo($"Contract failed: {c.Title}.");
        }

        private void Publish()
        {
            _dirty = false;
            _broadcastTimer = 2f;
            var s = new Net.Snapshot
            {
                LevelId = _levelId,
                TargetViewId = _targetViewId,
                TargetName = _targetName,
                Contracts = _contracts.Select(c => c.Clone()).ToList(),
            };
            ApplyView(s);
            try { Net.Send(s); }
            catch (Exception e) { Plugin.Log.LogWarning($"Could not send the contract update: {e.Message}"); }
        }

        // ---------- hooks called by Harmony patches (host only) ----------

        /// <summary>Called right before the extractor destroys everything in its haul list.</summary>
        internal void OnHaulAboutToBeExtracted(IEnumerable<GameObject> haul)
        {
            if (!_sessionStarted || _sessionEnded || haul == null) return;
            foreach (var go in haul)
            {
                if (go == null) continue;
                var v = go.GetComponent<ValuableObject>();
                if (v == null) continue;
                int id = v.GetInstanceID();
                if (_pending.ContainsKey(id)) continue;
                _pending[id] = new Pending
                {
                    Obj = v,
                    Since = Time.time,
                    Value = v.dollarValueCurrent,
                    Original = v.dollarValueOriginal,
                    IsOrb = go.GetComponent<EnemyValuable>() != null,
                    IsCursed = CursedLink.IsCursed(go),
                };
            }
        }

        /// <summary>Called by the host right before the game leaves the level.</summary>
        internal void OnLevelEnding(bool cleared)
        {
            if (!_sessionStarted || _sessionEnded || !IsHost()) return;

            // Settle anything that was being extracted this very frame.
            TickSession();

            foreach (var c in _contracts)
            {
                if (c.Status != ContractStatus.Active) continue;
                if (c.Type == ContractType.NoCasualties && cleared) Complete(c);
                else Fail(c);
            }
            _sessionEnded = true;
            Publish();
        }

        // =====================================================================
        //  Developer menu (host only)
        // =====================================================================

        /// <summary>True when the dev menu can act: host, in a level, contracts handed out and not settled yet.</summary>
        internal bool DevCanAct => IsHost() && InLevel() && _sessionStarted && !_sessionEnded;

        internal Contract DevGet(ContractType t) => _contracts.FirstOrDefault(c => c.Type == t);

        internal string DevComplete(ContractType t)
        {
            var c = DevGet(t);
            if (c == null) return $"{ContractTexts.Title(t)} is not offered this level.";
            if (c.Status != ContractStatus.Active) return $"{c.Title} is already {c.Status.ToString().ToLowerInvariant()}.";
            Complete(c);
            return DevLog($"Completed {c.Title} (+${c.RewardK}K paid).");
        }

        internal string DevFail(ContractType t)
        {
            var c = DevGet(t);
            if (c == null) return $"{ContractTexts.Title(t)} is not offered this level.";
            if (c.Status != ContractStatus.Active) return $"{c.Title} is already {c.Status.ToString().ToLowerInvariant()}.";
            Fail(c);
            return DevLog($"Failed {c.Title}.");
        }

        /// <summary>Gives the contract again from scratch (or adds it if it was not offered).</summary>
        internal string DevReset(ContractType t)
        {
            int i = _contracts.FindIndex(c => c.Type == t);
            if (t == ContractType.IntactDelivery)
            {
                _target = null;
                _targetId = 0;
                _targetViewId = 0;
                _targetName = "";
                TargetHalo.Clear();
            }
            var fresh = CreateContract(t);
            if (t == ContractType.IntactDelivery && _target == null)
                return "No undamaged valuable left to mark.";
            if (t == ContractType.CursedCargo && !CursedLink.Present)
                return "Cursed Cargo needs the Cursed Valuables mod.";
            if (t == ContractType.CursedCargo && CursedLink.CursedCount() <= 0)
                return "No cursed valuable on the map (curse one with the Cursed Valuables dev menu).";
            if (i >= 0) _contracts[i] = fresh;
            else
            {
                _contracts.Add(fresh);
                _contracts.Sort((a, b) => ((int)a.Type).CompareTo((int)b.Type));
            }
            _dirty = true;
            return DevLog(i >= 0 ? $"Reset {fresh.Title}." : $"Added {fresh.Title}.");
        }

        /// <summary>Throws away this level's contracts and draws new ones right away.</summary>
        internal string DevRedraw(bool allFive)
        {
            if (!IsHost() || !InLevel()) return "Only the host can do this, in a level.";
            var round = _sessionRound;
            ResetSession();
            _sessionRound = round ?? RoundDirector.instance;
            _sessionSeenAt = -100f;
            _forceAllNextDraw = allFive;
            TargetHalo.Clear();
            return DevLog(allFive ? "Redrawing with every available contract." : "Redrawing the contracts.");
        }

        internal IEnumerable<string> DevDebugLines()
        {
            if (!IsHost()) yield break;
            yield return $"Session: {(_sessionStarted ? (_sessionEnded ? "settled" : "running") : "waiting")}, level id {_levelId}";
            yield return $"Valuables: {_tracked.Count} tracked, {_extracted} extracted, {_lost} lost, {_pending.Count} in extractor";
            yield return $"Monster orbs extracted: {_orbsExtracted}";
            yield return !CursedLink.Present ? "Cursed Valuables: not installed"
                : !CursedLink.Active ? "Cursed Valuables: turned off"
                : $"Cursed Valuables: {Math.Max(0, CursedLink.CursedCount())} cursed on the map, {_cursedExtracted} extracted";
            if (_target != null)
                yield return $"Target: {_targetName}  ${Mathf.RoundToInt(_target.dollarValueCurrent)} / ${Mathf.RoundToInt(_target.dollarValueOriginal)}";
            else if (_targetId != 0)
                yield return "Target: gone";
            yield return $"Radio: monster close {(_debugDanger ? "YES" : "no")}, someone talking {(_debugTalking ? "YES" : "no")}, silence {_silence:0.0}s";
            int alive = 0, dead = 0;
            if (GameDirector.instance != null)
                foreach (var p in GameDirector.instance.PlayerList)
                    if (p != null) { if (p.deadSet) dead++; else alive++; }
            yield return $"Players: {alive} alive, {dead} dead";
        }

        private static string DevLog(string msg)
        {
            Plugin.Log.LogInfo("[Dev] " + msg);
            return msg;
        }

        // =====================================================================
        //  Clients: receive
        // =====================================================================

        public void OnEvent(EventData photonEvent)
        {
            if (photonEvent == null || photonEvent.Code != Net.EventCode) return;
            if (IsHost()) return;
            try
            {
                if (Net.TryRead(photonEvent, out var s)) ApplyView(s);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not read a contract update: {e.Message}");
            }
        }

        // =====================================================================
        //  Presentation (host and clients)
        // =====================================================================

        private void ApplyView(Net.Snapshot s)
        {
            var previous = View;
            View = s;

            if (previous == null || previous.LevelId != s.LevelId)
            {
                int active = s.Contracts.Count(c => c.Status == ContractStatus.Active);
                if (active > 0)
                    Announce($"THE TAXMAN HAS {active} CONTRACT{(active > 1 ? "S" : "")} FOR YOU", "{$$}", new Color(1f, 0.82f, 0.25f));
            }
            else
            {
                foreach (var c in s.Contracts)
                {
                    var old = previous.Contracts.FirstOrDefault(o => o.Type == c.Type);
                    if (old == null || old.Status == c.Status || old.Status != ContractStatus.Active) continue;
                    if (c.Status == ContractStatus.Completed)
                    {
                        Announce($"CONTRACT COMPLETE: {c.Title.ToUpperInvariant()}  +${c.RewardK}K", "{$$}", new Color(0.35f, 1f, 0.45f));
                        try { if (CurrencyUI.instance != null) CurrencyUI.instance.FetchCurrency(); } catch { /* cosmetic only */ }
                    }
                    else if (c.Status == ContractStatus.Failed)
                    {
                        Announce($"CONTRACT FAILED: {c.Title.ToUpperInvariant()}", "{X}", new Color(1f, 0.3f, 0.25f));
                    }
                }
            }

            RefreshHalo();
        }

        private void ClearView()
        {
            View = null;
            TargetHalo.Clear();
            _bigQueue.Clear();
            _bigTimer = 0f;
        }

        private void Announce(string msg, string emoji, Color color)
        {
            if (!ModConfig.Announcements.Value) return;
            _bigQueue.Enqueue((msg, emoji, color));
        }

        private void PresentationUpdate()
        {
            // BigMessageUI needs to be fed every frame while the message is up.
            if (_bigTimer <= 0f && _bigQueue.Count > 0)
            {
                var m = _bigQueue.Dequeue();
                _bigMessage = m.msg;
                _bigEmoji = m.emoji;
                _bigColor = m.color;
                _bigTimer = 3f;
            }
            if (_bigTimer > 0f)
            {
                _bigTimer -= Time.deltaTime;
                if (BigMessageUI.instance != null && InLevel())
                {
                    try { SemiFunc.UIBigMessage(_bigMessage, _bigEmoji, 22f, _bigColor, Color.white); }
                    catch { _bigTimer = 0f; }
                }
            }

            // Clients may receive the target id before the object exists locally: retry.
            if (View != null && !TargetHalo.HasHalo)
            {
                _haloRetryTimer -= Time.deltaTime;
                if (_haloRetryTimer <= 0f)
                {
                    _haloRetryTimer = 1f;
                    RefreshHalo();
                }
            }
        }

        private void RefreshHalo()
        {
            var v = View;
            bool wanted = v != null && ModConfig.IntactHalo.Value
                && v.Contracts.Any(c => c.Type == ContractType.IntactDelivery && c.Status == ContractStatus.Active);
            if (!wanted)
            {
                TargetHalo.Clear();
                return;
            }
            GameObject target = ResolveTarget();
            if (target != null) TargetHalo.Attach(target);
        }

        /// <summary>The marked valuable, on this machine.</summary>
        internal GameObject ResolveTarget()
        {
            if (IsHost()) return _target != null ? _target.gameObject : null;
            var v = View;
            if (v == null || v.TargetViewId == 0) return null;
            var pv = PhotonView.Find(v.TargetViewId);
            return pv != null ? pv.gameObject : null;
        }
    }
}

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
                // Same for Safe Cracking: its safes are placed a few seconds into the level.
                if (ModConfig.SafeEnabled.Value && SafeLink.Active && SafeLink.SafeCount() < 0 && waited < 12f) return;
                if (ModConfig.VendingEnabled.Value && VendingLink.Active && VendingLink.MachineCount() < 0 && waited < 12f) return;
                if (ModConfig.JackpotEnabled.Value && LotteryLink.Active && LotteryLink.SpinsLeft() < 0 && waited < 12f) return;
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
            if (ModConfig.SafeEnabled.Value && SafeLink.Active && SafeLink.SafeCount() > 0) candidates.Add(ContractType.SafeBreaker);
            if (ModConfig.VendingEnabled.Value && VendingAvailable()) candidates.Add(ContractType.VendingSpree);
            if (BaitAndKillAvailable()) candidates.Add(ContractType.BaitAndKill);
            if (ModConfig.JackpotEnabled.Value && LotteryLink.Available()) candidates.Add(ContractType.Jackpot);
            if (ModConfig.DogEnabled.Value && PetLink.HasPet) candidates.Add(ContractType.GoodDog);

            var picked = _forceAllNextDraw
                ? ContractDraw.All(candidates, UnityEngine.Random.Range)
                : ContractDraw.Pick(candidates, ModConfig.ContractsPerLevel.Value, ModConfig.MaxModContracts.Value,
                    ModConfig.ModContractChance.Value, ModConfig.JackpotChance.Value, UnityEngine.Random.Range);
            _forceAllNextDraw = false;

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
                    int remaining = _tracked.Values.Count(t => !t.Done);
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
                case ContractType.SafeBreaker:
                    c.BaseCount = Mathf.Max(0, SafeLink.OpenedCount());
                    c.Goal = Mathf.Max(1, Mathf.Min(ModConfig.SafeRequired.Value, Mathf.Max(1, SafeLink.SafeCount() - c.BaseCount)));
                    c.RewardK = ModConfig.SafeReward.Value;
                    break;
                case ContractType.Jackpot:
                    c.BaseCount = LotteryLink.JackpotCount();
                    c.Goal = 1;
                    c.RewardK = ModConfig.JackpotReward.Value;
                    break;
                case ContractType.GoodDog:
                    c.Goal = PetLink.Happy;
                    c.Progress = Mathf.Clamp(PetLink.Food, 0, c.Goal);
                    c.RewardK = ModConfig.DogReward.Value;
                    break;
                case ContractType.VendingSpree:
                    c.BaseCount = VendingLink.PurchaseCount();
                    c.Goal = ModConfig.VendingRequired.Value;
                    c.RewardK = ModConfig.VendingReward.Value;
                    break;
                case ContractType.BaitAndKill:
                    c.BaseCount = BaitLink.LuredKills();
                    c.Goal = Mathf.Max(1, ModConfig.BaitKillsRequired.Value);
                    c.RewardK = ModConfig.BaitReward.Value;
                    break;
            }
            c.RewardK = Mathf.RoundToInt(c.RewardK * multiplier);
            return c;
        }

        /// <summary>Cursed Cargo needs the Cursed Valuables mod, turned on, with at least one cursed valuable on the map.</summary>
        /// <summary>Bait &amp; Kill needs the Monster Bait mod, turned on, and (by default) a bait owned by the team.</summary>
        private static bool BaitAndKillAvailable()
        {
            if (!ModConfig.BaitEnabled.Value || !BaitLink.Active) return false;
            return !ModConfig.BaitNeedsOwnedBait.Value || BaitLink.OwnedBaits() != 0;
        }

        private static bool CursedCargoAvailable()
        {
            return ModConfig.CursedEnabled.Value && CursedLink.Active && CursedLink.CursedCount() > 0;
        }

        private static bool VendingAvailable() => VendingLink.Active && VendingLink.MachineCount() > 0
            && VendingLink.StockCount() >= ModConfig.VendingRequired.Value;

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
                    if (VendingLink.WasSpent(kv.Key))
                    {
                        // A payment is neither a loss nor an extraction. Only real
                        // extractions can pay the team or advance Cursed Cargo.
                        var delivery = Find(ContractType.AllOrNothing);
                        if (delivery != null)
                        {
                            delivery.Pool = Mathf.Max(0, delivery.Pool - 1);
                            delivery.Goal = Mathf.Max(1, Mathf.CeilToInt(delivery.Pool * ModConfig.AllRequiredPercent.Value / 100f));
                        }
                        if (kv.Key == _targetId && Find(ContractType.IntactDelivery) != null)
                        {
                            _target = null;
                            _targetId = _targetViewId = 0;
                            _targetName = "";
                            TargetHalo.Clear();
                            PickTarget();
                        }
                        _dirty = true;
                        continue;
                    }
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

            var safe = Find(ContractType.SafeBreaker);
            if (safe != null && safe.Status == ContractStatus.Active)
            {
                int cracked = Mathf.Max(0, SafeLink.OpenedCount() - safe.BaseCount);
                if (safe.Progress != cracked) { safe.Progress = cracked; _dirty = true; }
                if (cracked >= safe.Goal) Complete(safe);
            }

            // The final spin is reserved before it lands. Zero remaining spins cannot settle a loss.
            var jackpot = Find(ContractType.Jackpot);
            if (jackpot != null && LotteryLink.JackpotCount() > jackpot.BaseCount)
            {
                jackpot.Progress = 1;
                Complete(jackpot);
            }

            var spree = Find(ContractType.VendingSpree);
            if (spree != null)
            {
                int bought = Mathf.Max(0, VendingLink.PurchaseCount() - spree.BaseCount);
                if (spree.Progress != bought) { spree.Progress = bought; _dirty = true; }
                if (bought >= spree.Goal) Complete(spree);
            }

            // Settled once every extraction point is done. A hungry dog can still be fed before the truck leaves.
            var dog = Find(ContractType.GoodDog);
            if (dog != null && dog.Status == ContractStatus.Active)
            {
                if (PetLink.IsBroken) Fail(dog);
                else if (PetLink.HasPet)
                {
                    int food = Mathf.Clamp(PetLink.Food, 0, dog.Goal);
                    if (dog.Progress != food) { dog.Progress = food; _dirty = true; }
                    if (food >= dog.Goal && RoundDirector.instance != null && RoundDirector.instance.allExtractionPointsCompleted) Complete(dog);
                }
            }

            var bait = Find(ContractType.BaitAndKill);
            if (bait != null && bait.Status == ContractStatus.Active)
            {
                int kills = Mathf.Max(0, BaitLink.LuredKills() - bait.BaseCount);
                if (bait.Progress != kills) { bait.Progress = kills; _dirty = true; }
                if (kills >= bait.Goal) Complete(bait);
            }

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
            if (c == null) return Lang.T($"{ContractTexts.Title(t)} is not offered this level.", $"{ContractTexts.Title(t)} n'est pas proposé dans ce niveau.");
            if (c.Status != ContractStatus.Active) return Lang.T($"{c.Title} is already {ContractTexts.Status(c.Status)}.", $"{c.Title} est déjà {ContractTexts.Status(c.Status)}.");
            Complete(c);
            return DevLog(Lang.T($"Completed {c.Title} (+${c.RewardK}K paid).", $"{c.Title} réussi (+${c.RewardK}K payés)."));
        }

        internal string DevFail(ContractType t)
        {
            var c = DevGet(t);
            if (c == null) return Lang.T($"{ContractTexts.Title(t)} is not offered this level.", $"{ContractTexts.Title(t)} n'est pas proposé dans ce niveau.");
            if (c.Status != ContractStatus.Active) return Lang.T($"{c.Title} is already {ContractTexts.Status(c.Status)}.", $"{c.Title} est déjà {ContractTexts.Status(c.Status)}.");
            Fail(c);
            return DevLog(Lang.T($"Failed {c.Title}.", $"{c.Title} échoué."));
        }

        /// <summary>Gives the contract again from scratch (or adds it if it was not offered).</summary>
        internal string DevReset(ContractType t)
        {
            if ((t == ContractType.Jackpot && DevGet(ContractType.NoCasualties) != null) ||
                (t == ContractType.NoCasualties && DevGet(ContractType.Jackpot) != null))
                return Lang.T("Jackpot and No Casualties cannot share a sheet.", "Jackpot et Zéro victime sont incompatibles.");
            if (t == ContractType.Jackpot && !LotteryLink.Available())
                return Lang.T("Jackpot needs Death Lottery, Resurrection and a spin left.", "Jackpot nécessite Death Lottery, Résurrection et un tour disponible.");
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
                return Lang.T("No undamaged valuable left to mark.", "Plus aucun objet intact à marquer.");
            if (t == ContractType.CursedCargo && !CursedLink.Present)
                return Lang.T("Cursed Cargo needs the Cursed Valuables mod.", "Cargaison maudite demande le mod Cursed Valuables.");
            if (t == ContractType.BaitAndKill && !BaitLink.Active)
                return Lang.T("Bait & Kill needs the Monster Bait mod.", "Appât mortel demande le mod Monster Bait.");
            if (t == ContractType.VendingSpree && !VendingAvailable())
                return Lang.T("Vending Spree needs Vending Machines and enough stock.", "Frénésie d’achats nécessite Vending Machines et un stock suffisant.");
            if (t == ContractType.GoodDog && !PetLink.HasPet)
                return Lang.T("Good Dog needs the Company Pet mod and a dog in working order.", "Bon toutou demande le mod Company Pet et un chien en état de marche.");
            if (t == ContractType.SafeBreaker && SafeLink.SafeCount() <= 0)
                return Lang.T("No safe in this level (spawn one with the Safe Cracking dev menu).", "Aucun coffre-fort dans ce niveau (fais-en apparaître un avec le menu dev de Safe Cracking).");
            if (t == ContractType.CursedCargo && CursedLink.CursedCount() <= 0)
                return Lang.T("No cursed valuable on the map (curse one with the Cursed Valuables dev menu).", "Aucun objet maudit sur la carte (maudis-en un avec le menu dev de Cursed Valuables).");
            if (i >= 0) _contracts[i] = fresh;
            else
            {
                _contracts.Add(fresh);
                _contracts.Sort((a, b) => ((int)a.Type).CompareTo((int)b.Type));
            }
            _dirty = true;
            return DevLog(i >= 0 ? Lang.T($"Reset {fresh.Title}.", $"{fresh.Title} remis à zéro.") : Lang.T($"Added {fresh.Title}.", $"{fresh.Title} ajouté."));
        }

        /// <summary>Throws away this level's contracts and draws new ones right away.</summary>
        internal string DevRedraw(bool allFive)
        {
            if (!IsHost() || !InLevel()) return Lang.T("Only the host can do this, in a level.", "Seul l'hôte peut faire ça, dans un niveau.");
            var round = _sessionRound;
            ResetSession();
            _sessionRound = round ?? RoundDirector.instance;
            _sessionSeenAt = -100f;
            _forceAllNextDraw = allFive;
            TargetHalo.Clear();
            return DevLog(allFive ? Lang.T("Redrawing with every available contract.", "Nouveau tirage avec tous les contrats disponibles.") : Lang.T("Redrawing the contracts.", "Nouveau tirage des contrats."));
        }

        internal IEnumerable<string> DevDebugLines()
        {
            if (!IsHost()) yield break;
            yield return Lang.French
                ? $"Session : {(_sessionStarted ? (_sessionEnded ? "réglée" : "en cours") : "en attente")}, niveau n° {_levelId}"
                : $"Session: {(_sessionStarted ? (_sessionEnded ? "settled" : "running") : "waiting")}, level id {_levelId}";
            yield return Lang.T($"Valuables: {_tracked.Count} tracked, {_extracted} extracted, {_lost} lost, {_pending.Count} in extractor", $"Objets : {_tracked.Count} suivis, {_extracted} extraits, {_lost} perdus, {_pending.Count} dans l'extracteur");
            yield return Lang.T($"Monster orbs extracted: {_orbsExtracted}", $"Orbes de monstre extraits : {_orbsExtracted}");
            yield return !CursedLink.Present ? Lang.T("Cursed Valuables: not installed", "Cursed Valuables : pas installé")
                : !CursedLink.Active ? Lang.T("Cursed Valuables: turned off", "Cursed Valuables : désactivé")
                : Lang.T($"Cursed Valuables: {Math.Max(0, CursedLink.CursedCount())} cursed on the map, {_cursedExtracted} extracted", $"Cursed Valuables : {Math.Max(0, CursedLink.CursedCount())} maudit(s) sur la carte, {_cursedExtracted} extrait(s)");
            yield return !SafeLink.Present ? Lang.T("Safe Cracking: not installed", "Safe Cracking : pas installé")
                : !SafeLink.Active ? Lang.T("Safe Cracking: turned off", "Safe Cracking : désactivé")
                : Lang.T($"Safe Cracking: {Math.Max(0, SafeLink.SafeCount())} safe(s), {SafeLink.OpenedCount()} cracked", $"Safe Cracking : {Math.Max(0, SafeLink.SafeCount())} coffre(s), {SafeLink.OpenedCount()} ouvert(s)");
            yield return !VendingLink.Present ? Lang.T("Vending Machines: not installed", "Vending Machines : pas installé")
                : !VendingLink.Active ? Lang.T("Vending Machines: turned off", "Vending Machines : désactivé")
                : Lang.T($"Vending Machines: {VendingLink.MachineCount()} machines, {VendingLink.StockCount()} in stock, {VendingLink.PurchaseCount()} bought", $"Distributeurs : {VendingLink.MachineCount()}, stock : {VendingLink.StockCount()}, achats : {VendingLink.PurchaseCount()}");
            yield return !LotteryLink.Present ? Lang.T("Death Lottery: not installed", "Death Lottery : pas installé")
                : !LotteryLink.Active ? Lang.T("Death Lottery: turned off", "Death Lottery : désactivé")
                : Lang.T($"Death Lottery: {LotteryLink.SpinsLeft()} spins left, {LotteryLink.JackpotCount()} jackpots, eligible {LotteryLink.Available()}",
                    $"Death Lottery : {LotteryLink.SpinsLeft()} tours restants, {LotteryLink.JackpotCount()} jackpots, tirage possible {(LotteryLink.Available() ? "oui" : "non")}");
            yield return !PetLink.Present ? Lang.T("Company Pet: not installed", "Company Pet : pas installé")
                : !PetLink.HasPet ? Lang.T("Company Pet: no dog in working order", "Company Pet : pas de chien en état de marche")
                : Lang.T($"Company Pet: food {PetLink.Food}", $"Company Pet : faim {PetLink.Food}");
            yield return !BaitLink.Present ? Lang.T("Monster Bait: not installed", "Monster Bait : pas installé")
                : !BaitLink.Active ? Lang.T("Monster Bait: turned off", "Monster Bait : désactivé")
                : Lang.T($"Monster Bait: {BaitLink.OwnedBaits()} owned, {BaitLink.LuredKills()} lured kill(s) this level", $"Monster Bait : {BaitLink.OwnedBaits()} possédé(s), {BaitLink.LuredKills()} monstre(s) appâté(s) tué(s) ce niveau");
            if (_target != null)
                yield return $"{Lang.T("Target", "Cible")} : {_targetName}  ${Mathf.RoundToInt(_target.dollarValueCurrent)} / ${Mathf.RoundToInt(_target.dollarValueOriginal)}";
            else if (_targetId != 0)
                yield return Lang.T("Target: gone", "Cible : disparue");
            yield return Lang.French
                ? $"Radio : monstre proche {(_debugDanger ? "OUI" : "non")}, quelqu'un parle {(_debugTalking ? "OUI" : "non")}, silence {_silence:0.0} s"
                : $"Radio: monster close {(_debugDanger ? "YES" : "no")}, someone talking {(_debugTalking ? "YES" : "no")}, silence {_silence:0.0}s";
            int alive = 0, dead = 0;
            if (GameDirector.instance != null)
                foreach (var p in GameDirector.instance.PlayerList)
                    if (p != null) { if (p.deadSet) dead++; else alive++; }
            yield return Lang.T($"Players: {alive} alive, {dead} dead", $"Joueurs : {alive} en vie, {dead} mort(s)");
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
                    Announce(Lang.T($"THE TAXMAN HAS {active} CONTRACT{(active > 1 ? "S" : "")} FOR YOU", $"LE TAXMAN A {active} CONTRAT{(active > 1 ? "S" : "")} POUR VOUS"), "{$$}", new Color(1f, 0.82f, 0.25f));
            }
            else
            {
                foreach (var c in s.Contracts)
                {
                    var old = previous.Contracts.FirstOrDefault(o => o.Type == c.Type);
                    if (old == null || old.Status == c.Status || old.Status != ContractStatus.Active) continue;
                    if (c.Status == ContractStatus.Completed)
                    {
                        Announce(Lang.T($"CONTRACT COMPLETE: {c.Title.ToUpperInvariant()}  +${c.RewardK}K", $"CONTRAT RÉUSSI : {c.Title.ToUpperInvariant()}  +${c.RewardK}K"), "{$$}", new Color(0.35f, 1f, 0.45f));
                        try { if (CurrencyUI.instance != null) CurrencyUI.instance.FetchCurrency(); } catch { /* cosmetic only */ }
                    }
                    else if (c.Status == ContractStatus.Failed)
                    {
                        Announce(Lang.T($"CONTRACT FAILED: {c.Title.ToUpperInvariant()}", $"CONTRAT ÉCHOUÉ : {c.Title.ToUpperInvariant()}"), "{X}", new Color(1f, 0.3f, 0.25f));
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

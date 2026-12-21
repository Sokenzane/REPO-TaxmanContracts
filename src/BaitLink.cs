using System;
using BepInEx.Bootstrap;

namespace TaxmanContracts
{
    /// <summary>
    /// Optional link to the Monster Bait mod (Sokenzane.MonsterBait), found at runtime through its public
    /// MonsterBaitApi class. Without that mod the Bait &amp; Kill contract is simply never drawn.
    /// </summary>
    internal static class BaitLink
    {
        public const string Guid = "Sokenzane.MonsterBait";

        private static bool _resolved;
        private static Func<bool> _isEnabled;
        private static Func<int> _kills, _owned;

        public static bool Present { get { Resolve(); return _kills != null; } }

        public static bool Active
        {
            get
            {
                if (!Present) return false;
                try { return _isEnabled(); } catch { return false; }
            }
        }

        /// <summary>Monsters killed in this level while lured by a bait.</summary>
        public static int LuredKills()
        {
            if (!Present) return 0;
            try { return _kills(); } catch { return 0; }
        }

        /// <summary>Baits the team owns, or -1 if the mod can't tell.</summary>
        public static int OwnedBaits()
        {
            if (!Present || _owned == null) return -1;
            try { return _owned(); } catch { return -1; }
        }

        private static void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            try
            {
                if (!Chainloader.PluginInfos.TryGetValue(Guid, out var info) || info.Instance == null) return;
                var api = info.Instance.GetType().Assembly.GetType("MonsterBait.MonsterBaitApi");
                if (api == null) return;
                _isEnabled = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), api.GetMethod("IsEnabled", Type.EmptyTypes));
                var owned = api.GetMethod("OwnedBaits", Type.EmptyTypes);
                if (owned != null) _owned = (Func<int>)Delegate.CreateDelegate(typeof(Func<int>), owned);
                _kills = (Func<int>)Delegate.CreateDelegate(typeof(Func<int>), api.GetMethod("LuredKills", Type.EmptyTypes));
                Plugin.Log.LogInfo("Monster Bait found: the Bait & Kill contract can be drawn.");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not link to Monster Bait, Bait & Kill is off: {e.Message}");
                _isEnabled = null; _kills = null; _owned = null;
            }
        }
    }
}

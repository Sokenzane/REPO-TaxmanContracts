using System;
using BepInEx.Bootstrap;
using UnityEngine;

namespace TaxmanContracts
{
    /// <summary>
    /// Optional link to the Cursed Valuables mod (Sokenzane.CursedValuables), found at runtime through
    /// its public CursedApi class. Nothing here references that mod at compile time, so Taxman Contracts
    /// runs exactly the same when it is missing, and the Cursed Cargo contract is simply never drawn.
    /// </summary>
    internal static class CursedLink
    {
        public const string Guid = "Sokenzane.CursedValuables";

        private static bool _resolved;
        private static Func<bool> _isEnabled;
        private static Func<int> _count;
        private static Func<GameObject, bool> _isCursed;

        /// <summary>True when Cursed Valuables is installed and its API could be bound.</summary>
        public static bool Present
        {
            get
            {
                Resolve();
                return _count != null;
            }
        }

        /// <summary>Installed and turned on.</summary>
        public static bool Active
        {
            get
            {
                if (!Present) return false;
                try { return _isEnabled(); }
                catch { return false; }
            }
        }

        /// <summary>Cursed valuables left on the map, or -1 if the level's curses are not rolled yet.</summary>
        public static int CursedCount()
        {
            if (!Present) return -1;
            try { return _count(); }
            catch { return -1; }
        }

        public static bool IsCursed(GameObject go)
        {
            if (go == null || !Present) return false;
            try { return _isCursed(go); }
            catch { return false; }
        }

        private static void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            try
            {
                if (!Chainloader.PluginInfos.TryGetValue(Guid, out var info) || info.Instance == null) return;
                var api = info.Instance.GetType().Assembly.GetType("CursedValuables.CursedApi");
                if (api == null)
                {
                    Plugin.Log.LogWarning("Cursed Valuables is installed but has no CursedApi (too old?): Cursed Cargo is off.");
                    return;
                }
                var isEnabled = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), api.GetMethod("IsEnabled", Type.EmptyTypes));
                var count = (Func<int>)Delegate.CreateDelegate(typeof(Func<int>), api.GetMethod("CursedCount", Type.EmptyTypes));
                var isCursed = (Func<GameObject, bool>)Delegate.CreateDelegate(typeof(Func<GameObject, bool>),
                    api.GetMethod("IsCursed", new[] { typeof(GameObject) }));
                _isEnabled = isEnabled;
                _count = count;
                _isCursed = isCursed;
                Plugin.Log.LogInfo("Cursed Valuables found: the Cursed Cargo contract can be drawn.");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not link to Cursed Valuables, Cursed Cargo is off: {e.Message}");
                _isEnabled = null;
                _count = null;
                _isCursed = null;
            }
        }
    }
}

using System;
using BepInEx.Bootstrap;

namespace TaxmanContracts
{
    /// <summary>
    /// Optional link to the Safe Cracking mod (Sokenzane.SafeCracking), found at runtime through its public
    /// SafeCrackingApi class. Without that mod the Safe Breaker contract is simply never drawn.
    /// </summary>
    internal static class SafeLink
    {
        public const string Guid = "Sokenzane.SafeCracking";

        private static bool _resolved;
        private static Func<bool> _isEnabled;
        private static Func<int> _count, _opened;

        public static bool Present { get { Resolve(); return _count != null; } }

        public static bool Active
        {
            get
            {
                if (!Present) return false;
                try { return _isEnabled(); } catch { return false; }
            }
        }

        /// <summary>Safes in the level, or -1 before they are placed.</summary>
        public static int SafeCount()
        {
            if (!Present) return -1;
            try { return _count(); } catch { return -1; }
        }

        public static int OpenedCount()
        {
            if (!Present) return 0;
            try { return _opened(); } catch { return 0; }
        }

        private static void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            try
            {
                if (!Chainloader.PluginInfos.TryGetValue(Guid, out var info) || info.Instance == null) return;
                var api = info.Instance.GetType().Assembly.GetType("SafeCracking.SafeCrackingApi");
                if (api == null) return;
                var isEnabled = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), api.GetMethod("IsEnabled", Type.EmptyTypes));
                var count = (Func<int>)Delegate.CreateDelegate(typeof(Func<int>), api.GetMethod("SafeCount", Type.EmptyTypes));
                var opened = (Func<int>)Delegate.CreateDelegate(typeof(Func<int>), api.GetMethod("OpenedCount", Type.EmptyTypes));
                _isEnabled = isEnabled; _count = count; _opened = opened;
                Plugin.Log.LogInfo("Safe Cracking found: the Safe Breaker contract can be drawn.");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not link to Safe Cracking, Safe Breaker is off: {e.Message}");
                _isEnabled = null; _count = null; _opened = null;
            }
        }
    }
}

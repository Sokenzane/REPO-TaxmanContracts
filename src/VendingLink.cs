using System;
using BepInEx.Bootstrap;

namespace TaxmanContracts
{
    /// <summary>
    /// Optional link to the Vending Machines mod (Sokenzane.VendingMachines), found at runtime through its public
    /// VendingMachinesApi class. Without that mod the Vending Spree contract is simply never drawn.
    /// </summary>
    internal static class VendingLink
    {
        public const string Guid = "Sokenzane.VendingMachines";

        private static bool _resolved;
        private static Func<bool> _isEnabled;
        private static Func<int> _count, _purchases, _stock;
        private static Func<int, bool> _spent;

        public static int StockCount()
        {
            if (!Present) return 0;
            try { return _stock(); } catch { return 0; }
        }

        public static bool WasSpent(int id)
        {
            if (!Present || _spent == null) return false;
            try { return _spent(id); } catch { return false; }
        }

        public static bool Present { get { Resolve(); return _count != null; } }

        public static bool Active
        {
            get
            {
                if (!Present) return false;
                try { return _isEnabled(); } catch { return false; }
            }
        }

        /// <summary>Machines in the level, or -1 before they are placed.</summary>
        public static int MachineCount()
        {
            if (!Present) return -1;
            try { return _count(); } catch { return -1; }
        }

        public static int PurchaseCount()
        {
            if (!Present) return 0;
            try { return _purchases(); } catch { return 0; }
        }

        private static void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            try
            {
                if (!Chainloader.PluginInfos.TryGetValue(Guid, out var info) || info.Instance == null) return;
                var api = info.Instance.GetType().Assembly.GetType("VendingMachines.VendingMachinesApi");
                if (api == null) return;
                var isEnabled = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), api.GetMethod("IsEnabled", Type.EmptyTypes));
                var count = (Func<int>)Delegate.CreateDelegate(typeof(Func<int>), api.GetMethod("MachineCount", Type.EmptyTypes));
                var purchases = (Func<int>)Delegate.CreateDelegate(typeof(Func<int>), api.GetMethod("PurchaseCount", Type.EmptyTypes));
                _stock = (Func<int>)Delegate.CreateDelegate(typeof(Func<int>), api.GetMethod("StockCount", Type.EmptyTypes));
                var spent = api.GetMethod("WasSpent", new[] { typeof(int) });
                if (spent != null) _spent = (Func<int, bool>)Delegate.CreateDelegate(typeof(Func<int, bool>), spent);
                _isEnabled = isEnabled; _count = count; _purchases = purchases;
                Plugin.Log.LogInfo("Vending Machines found: the Vending Spree contract can be drawn.");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not link to Vending Machines, Vending Spree is off: {e.Message}");
                _isEnabled = null; _count = null; _purchases = null;
            }
        }
    }
}

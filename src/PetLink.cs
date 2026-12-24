using System;
using BepInEx.Bootstrap;

namespace TaxmanContracts
{
    /// <summary>
    /// Optional link to the Company Pet mod (Sokenzane.CompanyPet), found at runtime through its public CompanyPetApi class.
    /// Without that mod, or without a dog in the crew, the Good Dog contract is simply never drawn.
    /// </summary>
    internal static class PetLink
    {
        public const string Guid = "Sokenzane.CompanyPet";
        /// <summary>From here the dog counts as very happy (Company Pet's own limit).</summary>
        public const int Happy = 80;

        private static bool _resolved;
        private static Func<bool> _hasPet, _isBroken;
        private static Func<int> _food;

        public static bool Present { get { Resolve(); return _food != null; } }

        /// <summary>The crew has a dog in working order in this level.</summary>
        public static bool HasPet { get { try { return Present && _hasPet(); } catch { return false; } } }

        public static bool IsBroken { get { try { return Present && _isBroken(); } catch { return false; } } }

        /// <summary>0 to 100, -1 without a dog.</summary>
        public static int Food { get { try { return Present ? _food() : -1; } catch { return -1; } } }

        private static void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            try
            {
                if (!Chainloader.PluginInfos.TryGetValue(Guid, out var info) || info.Instance == null) return;
                var api = info.Instance.GetType().Assembly.GetType("CompanyPet.CompanyPetApi");
                if (api == null) return;
                T Get<T>(string name) where T : Delegate => (T)Delegate.CreateDelegate(typeof(T), api.GetProperty(name).GetGetMethod());
                var food = Get<Func<int>>("Food");
                _hasPet = Get<Func<bool>>("HasPet");
                _isBroken = Get<Func<bool>>("IsBroken");
                _food = food;
                Plugin.Log.LogInfo("Company Pet found: the Good Dog contract can be drawn.");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not link to Company Pet, Good Dog is off: {e.Message}");
                _food = null;
            }
        }
    }
}

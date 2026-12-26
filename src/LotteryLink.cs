using System;
using BepInEx.Bootstrap;

namespace TaxmanContracts
{
    // Resolve once, after BepInEx has loaded all plugins. Missing or older APIs leave the draw unchanged.
    internal static class LotteryLink
    {
        public const string Guid = "Sokenzane.DeathLottery";
        private static bool resolved;
        private static Func<bool> enabled, possible;
        private static Func<int> left, count;

        private static void Resolve()
        {
            if (resolved) return;
            resolved = true;
            try
            {
                if (!Chainloader.PluginInfos.TryGetValue(Guid, out var info) || info.Instance == null) return;
                var api = info.Instance.GetType().Assembly.GetType("DeathLottery.DeathLotteryApi");
                if (api == null) return;
                Func<T> Bind<T>(string name) => (Func<T>)Delegate.CreateDelegate(typeof(Func<T>), api.GetMethod(name, Type.EmptyTypes));
                left = Bind<int>("SpinsLeft");
                count = Bind<int>("JackpotCount");
                possible = Bind<bool>("JackpotPossible");
                enabled = Bind<bool>("IsEnabled");
                Plugin.Log.LogInfo("Death Lottery found. Jackpot is available.");
            }
            catch (Exception e) { Plugin.Log.LogWarning("Jackpot is unavailable. " + e.Message); }
        }

        public static bool Present { get { Resolve(); return enabled != null; } }
        public static bool Active { get { try { return Present && enabled(); } catch { return false; } } }
        public static int SpinsLeft() { try { return Active ? left() : 0; } catch { return 0; } }
        public static int JackpotCount() { try { return Active ? count() : 0; } catch { return 0; } }
        public static bool Available() { try { return SpinsLeft() > 0 && possible(); } catch { return false; } }
    }
}

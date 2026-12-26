using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace TaxmanContracts
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    [BepInDependency(CursedLink.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(BaitLink.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(VendingLink.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(PetLink.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(LotteryLink.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        internal static Plugin Instance { get; private set; }
        internal static ManualLogSource Log { get; private set; }

        private Harmony _harmony;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            Lang.Bind(Config, "1. General");
            ModConfig.Bind(Config);
            Lang.LocalizeConfig(Config);

            _harmony = new Harmony(PluginInfo.Guid);
            Patches.Apply(_harmony);

            // BepInEx's own manager object can be destroyed by some games on scene load,
            // so the runtime lives on its own persistent, hidden GameObject.
            var host = new GameObject("TaxmanContracts.Runtime");
            host.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(host);
            host.AddComponent<ContractManager>();
            host.AddComponent<ContractHud>();
            host.AddComponent<DevMenu>();

            Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded.");
        }
    }

    internal static class PluginInfo
    {
        public const string Guid = "Sokenzane.TaxmanContracts";
        public const string Name = "Taxman Contracts";
        public const string Version = "1.10.3";
    }
}

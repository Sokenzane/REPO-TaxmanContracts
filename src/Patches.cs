using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace TaxmanContracts
{
    /// <summary>
    /// The mod only reads game state from these hooks: every patch is a prefix that never skips
    /// the original method, so it stacks safely with other mods patching the same methods.
    /// Each patch is applied on its own; if a game update renames a method, only that hook is lost.
    /// </summary>
    internal static class Patches
    {
        public static void Apply(Harmony harmony)
        {
            TryPatch(harmony, typeof(ExtractionPoint), "DestroyAllPhysObjectsInHaulList", nameof(BeforeHaulExtraction));
            TryPatch(harmony, typeof(ExtractionPoint), "DestroyTheFirstPhysObjectsInHaulList", nameof(BeforeFirstHaulExtraction));
            TryPatch(harmony, typeof(RunManager), "ChangeLevel", nameof(BeforeChangeLevel));
        }

        private static void TryPatch(Harmony harmony, Type type, string method, string prefix)
        {
            try
            {
                MethodInfo original = AccessTools.Method(type, method);
                if (original == null)
                {
                    Plugin.Log.LogWarning($"Could not find {type.Name}.{method}; part of the mod will not work with this game version.");
                    return;
                }
                harmony.Patch(original, prefix: new HarmonyMethod(typeof(Patches), prefix));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Failed to patch {type.Name}.{method}: {e}");
            }
        }

        private static void BeforeHaulExtraction()
        {
            try
            {
                if (!ContractManager.IsHost() || RoundDirector.instance == null) return;
                List<GameObject> haul = RoundDirector.instance.dollarHaulList;
                if (haul == null || haul.Count == 0) return;
                // Copy: the original method clears the list right after.
                ContractManager.Instance?.OnHaulAboutToBeExtracted(new List<GameObject>(haul));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Extraction hook failed: {e}");
            }
        }

        private static void BeforeFirstHaulExtraction()
        {
            try
            {
                if (!ContractManager.IsHost() || RoundDirector.instance == null) return;
                List<GameObject> haul = RoundDirector.instance.dollarHaulList;
                if (haul == null || haul.Count == 0 || haul[0] == null) return;
                ContractManager.Instance?.OnHaulAboutToBeExtracted(new[] { haul[0] });
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Extraction hook failed: {e}");
            }
        }

        private static void BeforeChangeLevel(bool _completedLevel, bool _levelFailed, RunManager.ChangeLevelType _changeLevelType)
        {
            try
            {
                if (RunManager.instance == null || RunManager.instance.restarting) return;
                if (!SemiFunc.RunIsLevel()) return;
                // A real level clear: every extraction done and the truck leaving normally.
                // Quitting to the lobby (e.g. a "return to lobby" mod) or a game over is not a clear.
                bool cleared = _completedLevel && !_levelFailed
                               && _changeLevelType == RunManager.ChangeLevelType.Normal
                               && RoundDirector.instance != null && RoundDirector.instance.allExtractionPointsCompleted;
                ContractManager.Instance?.OnLevelEnding(cleared);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Level end hook failed: {e}");
            }
        }
    }
}

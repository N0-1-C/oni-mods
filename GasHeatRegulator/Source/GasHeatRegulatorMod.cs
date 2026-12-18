using System.Collections.Generic;
using HarmonyLib;
using KMod;
using PeterHan.PLib.Core;
using UnityEngine;

namespace GasHeatRegulator
{
    /// <summary>
    /// Mod entry point. Inherits from UserMod2 for the latest modding API.
    /// Applies all Harmony patches on load.
    /// Phase C: initializes PLib before applying patches (side screen uses PLib UI).
    /// </summary>
    public class GasHeatRegulatorMod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);

            // 初始化 PLib（必须在任何 PLib UI 组件被创建之前调用）
            PUtil.InitLibrary(false);

            // Patch all Harmony patches in this assembly
            harmony.PatchAll(GetType().Assembly);

            UnityEngine.Debug.Log($"[GasHeatRegulator] Mod loaded successfully.");
        }

        public override void OnAllModsLoaded(Harmony harmony, IReadOnlyList<Mod> mods)
        {
            base.OnAllModsLoaded(harmony, mods);
            UnityEngine.Debug.Log($"[GasHeatRegulator] All mods loaded. {mods.Count} mods active.");
        }
    }
}
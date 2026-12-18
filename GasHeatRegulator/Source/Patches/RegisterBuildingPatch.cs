using HarmonyLib;
using KMod;
using PeterHan.PLib.UI;
using STRINGS;
using UnityEngine;

namespace GasHeatRegulator
{
    /// <summary>
    /// Harmony patches to register the Gas Heat Regulator building.
    /// Phase A: registration only, no UI side screen yet.
    ///
    /// NOTE: the game calls GeneratedBuildings.LoadGeneratedBuildings / Db.Initialize
    /// more than once during startup (observed twice in Player.log), so every
    /// registration step below MUST be idempotent (guard flags / Contains checks).
    /// </summary>

    // --- Register display strings and add to build menu ---
    [HarmonyPatch(typeof(GeneratedBuildings), "LoadGeneratedBuildings")]
    public static class RegisterBuilding_Patch
    {
        private static bool registered;

        public static void Prefix()
        {
            if (registered)
                return;
            registered = true;

            string id = GasHeatRegulatorConfig.ID;
            string upperId = id.ToUpperInvariant();

            // 注意：Strings.Add(params string[]) 的每个数组会被 StringTable.Add 当作
            // “一段路径 + 结尾的值”递归解析，因此一次调用只能传一对 key,value：
            //   Strings.Add("完整键名", "文本")
            // 之前传 6 个元素（三对）会被错误地当成深层嵌套路径，导致界面显示 MISSING.STRINGS...
            Strings.Add(
                $"STRINGS.BUILDINGS.PREFABS.{upperId}.NAME",
                UI.FormatAsLink("气体恒温调节器", id));
            Strings.Add(
                $"STRINGS.BUILDINGS.PREFABS.{upperId}.DESC",
                "一台可以直接改写管道气体温度的热交换装置。把气体管道接入左下角进气口和右下角出气口并通电，选中建筑后在右侧面板拖动滑条设定目标温度，气体经过一次就会被调整为设定值。");
            Strings.Add(
                $"STRINGS.BUILDINGS.PREFABS.{upperId}.EFFECT",
                "• 出气温度精确等于面板设定值（一次经过直接到位，不限速）。\n• 气体从左下口进、右下口出；耗电 1W，可接自动化信号控制启停。\n• 调温所需热量由建筑自身承担：加热气体时建筑降温，冷却气体时建筑升温，建筑温度会随之变化，超过 1000°C 会过热损坏。\n• 可设定范围：-272°C ~ 1726°C。");

            ModUtil.AddBuildingToPlanScreen("HVAC", id);
            Debug.Log("[GasHeatRegulator] Registered strings + plan screen entry (once).");
        }
    }

    // --- Add to tech tree ---
    [HarmonyPatch(typeof (Db), "Initialize")]
    public static class AddToTechTree_Patch
    {
        public static void Postfix()
        {
            Db db = Db.Get();
            Tech targetTech = db.Techs.Get("TemperatureModulation");
            if (targetTech == null)
            {
                Debug.LogWarning("[GasHeatRegulator] TemperatureModulation tech not found.");
                return;
            }

            if (!targetTech.unlockedItemIDs.Contains(GasHeatRegulatorConfig.ID))
            {
                targetTech.unlockedItemIDs.Add(GasHeatRegulatorConfig.ID);
                Debug.Log("[GasHeatRegulator] Added to tech tree: TemperatureModulation");
            }
        }
    }

    // --- Phase C: register the PLib control-panel side screen ---
    // DetailsScreen.OnPrefabInit 之后 DetailsScreen.Instance 才可用，
    // 此时调用 PLib 的 AddSideScreenContent<T>() 注册侧屏。
    // 该补丁必须幂等（防止重复注册同一个侧屏）。
    [HarmonyPatch(typeof(DetailsScreen), "OnPrefabInit")]
    public static class RegisterSideScreen_Patch
    {
        private static bool added;

        public static void Postfix()
        {
            if (added)
                return;
            if (DetailsScreen.Instance == null)
                return;

            added = true;
            PUIUtils.AddSideScreenContent<GasHeatRegulatorSideScreen>();
            Debug.Log("[GasHeatRegulator] Side screen registered.");
        }
    }
}
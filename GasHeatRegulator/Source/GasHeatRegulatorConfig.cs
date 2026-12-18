using System.Collections.Generic;
using TUNING;
using UnityEngine;

namespace GasHeatRegulator
{
    /// <summary>
    /// Building configuration for the Gas Heat Regulator.
    /// Phase B: follows the official AirConditionerConfig / LiquidConditionerConfig pattern:
    /// ConduitConsumer + Storage (gas buffered there) + custom GasHeatRegulatorComponent
    /// that pushes temperature-adjusted gas back into the pipe via gasConduitFlow.AddElement.
    /// No ConduitDispenser is used (the official conditioner buildings don't use one either).
    /// </summary>
    public class GasHeatRegulatorConfig : IBuildingConfig
    {
        public const string ID = "GasHeatRegulator";

        private static readonly List<Storage.StoredItemModifier> StoredItemModifiers = new List<Storage.StoredItemModifier>
        {
            Storage.StoredItemModifier.Hide,
            Storage.StoredItemModifier.Seal,
            Storage.StoredItemModifier.Insulate
        };

        public override BuildingDef CreateBuildingDef()
        {
            BuildingDef def = BuildingTemplates.CreateBuildingDef(
                id:                     ID,
                width:                  2,
                height:                 2,
                anim:                   "liquidconditioner_kanim",  // verified real kanim asset name
                hitpoints:              BUILDINGS.HITPOINTS.TIER2,
                construction_time:      BUILDINGS.CONSTRUCTION_TIME_SECONDS.TIER2,
                construction_mass:      BUILDINGS.CONSTRUCTION_MASS_KG.TIER2,
                construction_materials: MATERIALS.RAW_MINERALS,
                melting_point:          BUILDINGS.MELTING_POINT_KELVIN.TIER3,
                build_location_rule:    BuildLocationRule.OnFloor,
                decor:                  BUILDINGS.DECOR.PENALTY.TIER1,
                noise:                  NOISE_POLLUTION.NOISY.TIER1
            );

            // --- Power ---
            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = 1f;
            def.PowerInputOffset = new CellOffset(1, 1);   // top-right (was (0,0), which overlapped the gas input port)

            // --- Gas pipeline input ---
            def.InputConduitType = ConduitType.Gas;
            def.UtilityInputOffset = new CellOffset(0, 0);  // bottom-left

            // --- Gas pipeline output ---
            def.OutputConduitType = ConduitType.Gas;
            def.UtilityOutputOffset = new CellOffset(1, 0); // bottom-right

            // --- Automation port ---
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(
                new CellOffset(0, 1));

            // --- Thermal properties: heat-neutral ---
            def.ExhaustKilowattsWhenActive = 0f;
            def.SelfHeatKilowattsWhenActive = 0f;
            def.Overheatable = true;
            def.OverheatTemperature = 1273.15f;  // 1000 °C

            // --- Misc ---
            def.Floodable = false;
            def.Entombable = true;
            def.ViewMode = OverlayModes.GasConduits.ID;
            def.AudioCategory = "HollowMetal";
            def.PermittedRotations = PermittedRotations.Unrotatable;

            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            // Room constraint tag
            go.GetComponent<KPrefabID>().AddTag(
                RoomConstraints.ConstraintTags.IndustrialMachinery);

            // --- Runtime behavior component (Phase B) ---
            go.AddOrGet<GasHeatRegulatorComponent>();

            // --- Storage (required by ConduitConsumer; gas waits here between ticks) ---
            Storage storage = BuildingTemplates.CreateDefaultStorage(go);
            storage.showInUI = true;
            storage.capacityKg = 2f;   // = 2 x consumptionRate (same ratio as LiquidConditionerConfig)
            storage.SetDefaultStoredItemModifiers(StoredItemModifiers);

            // --- Gas conduit input consumer ---
            ConduitConsumer consumer = go.AddOrGet<ConduitConsumer>();
            consumer.conduitType = ConduitType.Gas;
            consumer.consumptionRate = 1f;           // 1 kg/s gas intake rate
            consumer.capacityKG = 2f * consumer.consumptionRate;
            consumer.wrongElementResult = ConduitConsumer.WrongElementResult.Dump;
            consumer.forceAlwaysSatisfied = true;    // accept any gas element
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGetDef<PoweredActiveController.Def>();
            go.GetComponent<KPrefabID>().AddTag(GameTags.OverlayBehindConduits);
        }
    }
}
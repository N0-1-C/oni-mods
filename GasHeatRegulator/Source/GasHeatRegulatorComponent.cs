using System;
using System.Collections.Generic;
using KSerialization;
using UnityEngine;

namespace GasHeatRegulator
{
    /// <summary>
    /// Runtime behavior for the Gas Heat Regulator building.
    ///
    /// Phase B: rewritten after the official <c>AirConditioner</c> component
    /// (used by the game's Aquatuner "LiquidConditioner" and Thermo Regulator "AirConditioner")
    /// decompiled from Assembly-CSharp.dll:
    ///   - ConduitConsumer moves gas from the input pipe into this building's Storage.
    ///   - Every Sim200ms tick, gas in Storage is pushed back into the gas conduit
    ///     network at the building's output cell via
    ///     <c>Game.Instance.gasConduitFlow.AddElement(...)</c> with its temperature
    ///     set DIRECTLY to the player-set target (no rate limit: one pass through
    ///     the regulator is enough to reach the exact target temperature).
    ///   - The heat energy taken from / given to the gas is accounted against the
    ///     building's own thermal mass via <c>StructureTemperatures.ProduceEnergy</c>,
    ///     so the operation is heat-neutral towards the environment:
    ///     cooling gas warms the building, heating gas cools the building.
    /// </summary>
    [SerializationConfig(MemberSerialization.OptIn)]
    public class GasHeatRegulatorComponent : KMonoBehaviour, ISaveLoadable, ISim200ms
    {
        // --- Serialized state (persisted across saves) ---
        [Serialize] public float TargetTemperatureK = 293.15f;   // Default: 20 °C

        // --- Constants ---
        public const float MIN_TEMPERATURE_K = 1.0f;             // 1 K = -272.15 °C
        public const float MAX_TEMPERATURE_K = 2000.0f;          // 2000 K = 1726.85 °C
        private const float TEMPERATURE_EPSILON = 0.01f;

        // --- Required components (resolved automatically by the game at spawn) ---
        [MyCmpReq] private Storage storage;
        [MyCmpReq] private Operational operational;
        [MyCmpReq] private ConduitConsumer consumer;
        [MyCmpReq] private BuildingComplete building;

        // --- Runtime state ---
        private HandleVector<int>.Handle structureTemperature;
        private int outputCell = -1;
        private float lastInputTempK = float.NaN;
        private float lastOutputTempK = float.NaN;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            structureTemperature = GameComps.StructureTemperatures.GetHandle(base.gameObject);
            outputCell = building.GetUtilityOutputCell();
        }

        /// <summary>
        /// Called by the simulation every 200 ms. Mirrors AirConditioner.Sim200ms.
        /// </summary>
        public void Sim200ms(float dt)
        {
            if (operational != null && !operational.IsOperational)
            {
                operational.SetActive(false);
                return;
            }
            UpdateState(dt);
        }

        private void UpdateState(float dt)
        {
            bool active = consumer.IsSatisfied;

            List<GameObject> items = storage.items;
            for (int i = 0; i < items.Count; i++)
            {
                PrimaryElement pe = items[i].GetComponent<PrimaryElement>();
                if (pe == null || pe.Mass <= 0f || !pe.Element.IsGas)
                    continue;

                active = true;
                lastInputTempK = pe.Temperature;

                // 不限速：一次经过直接把气体温度设成面板设定的目标温度（只做安全范围钳制）
                float newTemp = Mathf.Clamp(TargetTemperatureK, MIN_TEMPERATURE_K, MAX_TEMPERATURE_K);

                // Push the regulated gas back into the gas conduit at the output cell.
                float moved = Game.Instance.gasConduitFlow.AddElement(
                    outputCell, pe.ElementID, pe.Mass, newTemp, pe.DiseaseIdx, pe.DiseaseCount);

                pe.KeepZeroMassObject = true;
                float ratio = (pe.Mass > 0f) ? moved / pe.Mass : 0f;
                int diseaseDelta = (int)(pe.DiseaseCount * ratio);
                pe.Mass -= moved;
                pe.ModifyDiseaseCount(-diseaseDelta, "GasHeatRegulator.UpdateState");

                // Heat energy (kJ) exchanged with the gas:
                //   negative heatKj -> gas was cooled  -> building absorbs the heat
                //   positive heatKj -> gas was heated  -> building supplies the heat
                float heatKj = (newTemp - pe.Temperature) * pe.Element.specificHeatCapacity * moved;
                GameComps.StructureTemperatures.ProduceEnergy(
                    structureTemperature, 0f - heatKj, "GasHeatRegulator", dt);

                lastOutputTempK = newTemp;
                break;
            }

            operational.SetActive(active);
        }

        // --- Public API for the UI side screen (Phase C) ---

        public float GetTargetTemperatureCelsius()
        {
            return TargetTemperatureK - 273.15f;
        }

        public void SetTargetTemperatureCelsius(float celsius)
        {
            TargetTemperatureK = Mathf.Clamp(celsius + 273.15f, MIN_TEMPERATURE_K, MAX_TEMPERATURE_K);
        }

        public float GetCurrentInputTemperatureCelsius()
        {
            return float.IsNaN(lastInputTempK) ? float.NaN : lastInputTempK - 273.15f;
        }

        public float GetCurrentOutputTemperatureCelsius()
        {
            return float.IsNaN(lastOutputTempK) ? float.NaN : lastOutputTempK - 273.15f;
        }

        public bool IsRegulating()
        {
            if (!operational.IsOperational || float.IsNaN(lastInputTempK))
                return false;
            return Math.Abs(TargetTemperatureK - lastInputTempK) >= TEMPERATURE_EPSILON;
        }
    }
}
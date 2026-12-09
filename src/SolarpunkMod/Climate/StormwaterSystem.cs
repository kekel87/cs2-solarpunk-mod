using System;
using System.Collections.Generic;
using Colossal.Entities;
using Game;
using Game.Areas;
using Game.Buildings;
using Game.Citizens;
using Game.Companies;
using Game.Economy;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using SolarpunkMod.Energy;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Transform = Game.Objects.Transform;

namespace SolarpunkMod.Climate
{
    /// <summary>
    /// Stormwater (plan 029). On the heat island grid, each cell's runoff is its sealed ground (roofs and
    /// street paving) less what its green soaks up (parks, tree canopy, green roofs), over its area. During
    /// heavy rain, a cell whose runoff passes the flood threshold floods, the threshold falling as the rain
    /// grows: each of its buildings floods once per storm (residents lose well-being, shops lose stock, the
    /// city pays the clean-up) and the player is told. Stormwater works soak up their share. The Swales and permeable streets policy
    /// takes most of its district's paving off the count. The game's own SoilWaterSystem never runs and
    /// only knows the map-wide disaster flood: this grid is ours, recomputed every pass and never saved.
    /// </summary>
    public partial class StormwaterSystem : GameSystemBase
    {
        private const int PassesPerDay = 16;
        // Its own notice, so a storm never replaces a drought's.
        private const string StormNotice = "SolarpunkStorm";
        // Rain the game calls heavy: SoilWaterSystem only counts rain above this.
        private const float StormPrecipitation = 0.5f;
        // A cell floods when its net sealed share reaches this: a dense, paved block.
        public const float FloodRunoff = 0.75f;
        // Balancing (Claude, 09/12/2026, seen in game: 30 % flooded two thirds of a small city's buildings):
        // runoff is full at 80 % of net sealed ground, a cell floods from 60 %, the densest blocks only.
        private const float FullRunoffSealedShare = 0.8f;
        // Balancing (Claude, 09/12/2026, to review): pumping, cleaning and repairs for one building.
        private const int CleanUpCostPerBuilding = 150;
        // In a downpour (rain 1), cells flood from this runoff: 48 % of net sealed ground.
        private const float DownpourFloodRunoff = 0.6f;
        // Balancing (Claude, 09/12/2026, to review): a flooded home's residents, out of 100 well-being,
        // which CitizenHappinessSystem brings back step by step.
        private const int WellBeingLoss = 10;
        // Share of a flooded shop's or company's stock spoilt.
        private const float StockLoss = 0.2f;

        private readonly float[] m_Paving = new float[HeatIslandSystem.GridSize * HeatIslandSystem.GridSize];
        private readonly float[] m_Runoff = new float[HeatIslandSystem.GridSize * HeatIslandSystem.GridSize];
        private ClimateSystem m_ClimateSystem;
        private CitySystem m_CitySystem;
        private HeatIslandSystem m_HeatIslandSystem;
        private PermeableStreetsPolicySystem m_PermeablePolicy;
        private EntityQuery m_RoadQuery;
        private EntityQuery m_BuildingQuery;
        private EntityQuery m_DistrictBuildingQuery;
        private readonly HashSet<Entity> m_Flooded = new HashSet<Entity>();
        private int m_NotifiedFloods;
        private StormwaterWorksSystem m_WorksSystem;
        private float m_PolicyStreetKilometres;
        private int m_PassesSinceLog;

        /// <summary>Share of buildings standing in a cell that floods in a storm, from the last pass.</summary>
        public float FloodProneShare { get; private set; }


        public override int GetUpdateInterval(SystemUpdatePhase phase) => TimeSystem.kTicksPerDay / PassesPerDay;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_ClimateSystem = World.GetOrCreateSystemManaged<ClimateSystem>();
            m_CitySystem = World.GetOrCreateSystemManaged<CitySystem>();
            m_HeatIslandSystem = World.GetOrCreateSystemManaged<HeatIslandSystem>();
            m_PermeablePolicy = World.GetOrCreateSystemManaged<PermeableStreetsPolicySystem>();
            m_WorksSystem = World.GetOrCreateSystemManaged<StormwaterWorksSystem>();
            m_RoadQuery = GetEntityQuery(ComponentType.ReadOnly<Road>(), ComponentType.ReadOnly<Edge>(), ComponentType.ReadOnly<Curve>(),
                ComponentType.ReadOnly<Composition>(), ComponentType.Exclude<Temp>(), ComponentType.Exclude<Deleted>());
            m_BuildingQuery = GetEntityQuery(ComponentType.ReadOnly<Building>(), ComponentType.ReadOnly<Transform>(),
                ComponentType.Exclude<Destroyed>(), ComponentType.Exclude<Temp>(), ComponentType.Exclude<Deleted>());
            m_DistrictBuildingQuery = GetEntityQuery(ComponentType.ReadOnly<Building>(), ComponentType.ReadOnly<CurrentDistrict>(),
                ComponentType.ReadOnly<PrefabRef>(), ComponentType.ReadOnly<Transform>(),
                ComponentType.Exclude<Destroyed>(), ComponentType.Exclude<Temp>(), ComponentType.Exclude<Deleted>());
            RequireForUpdate(m_BuildingQuery);
        }

        /// <summary>A new city starts dry.</summary>
        protected override void OnGameLoaded(Colossal.Serialization.Entities.Context serializationContext)
        {
            base.OnGameLoaded(serializationContext);
            Array.Clear(m_Runoff, 0, m_Runoff.Length);
            m_Flooded.Clear();
            m_NotifiedFloods = 0;
            FloodProneShare = 0f;
            m_PassesSinceLog = 0;
        }

        /// <summary>Runoff of a grid cell from the last pass, 0 (soaks it all) to 1 (floods first).</summary>
        public float RunoffOfCell(int cell) => m_Runoff[cell];

        protected override void OnUpdate()
        {
            ComputeRunoff();
            var rain = (float)m_ClimateSystem.precipitation;
            var storm = Mod.Settings.ClimateStorms && rain >= StormPrecipitation;
            if (!storm)
            {
                m_Flooded.Clear();
                m_NotifiedFloods = 0;
            }
            // The heavier the rain, the lower the runoff that floods a cell.
            var floodRunoff = math.lerp(FloodRunoff, DownpourFloodRunoff, math.saturate((rain - StormPrecipitation) / (1f - StormPrecipitation)));
            using var buildings = m_BuildingQuery.ToEntityArray(Allocator.Temp);
            using var transforms = m_BuildingQuery.ToComponentDataArray<Transform>(Allocator.Temp);
            var prone = 0;
            var newlyFlooded = 0;
            for (var index = 0; index < buildings.Length; index++)
            {
                var runoff = m_Runoff[HeatIslandSystem.CellOf(transforms[index].m_Position)];
                if (runoff >= FloodRunoff)
                    prone++;
                if (storm && runoff >= floodRunoff && m_Flooded.Add(buildings[index]))
                {
                    Flood(buildings[index]);
                    newlyFlooded++;
                }
            }
            FloodProneShare = buildings.Length > 0 ? (float)prone / buildings.Length : 0f;
            if (newlyFlooded > 0)
                ReportFloods(newlyFlooded, rain);
            PayPolicy();
            LogDaily();
        }

        /// <summary>Buildings flooded since the current storm began; 0 when it is dry.</summary>
        public int FloodedBuildingCount => m_Flooded.Count;

        /// <summary>
        /// A flooded building: its residents lose well-being (the game brings it back up by itself), its
        /// shops and companies lose part of their stock. Both are the game's own values: nothing of ours stays.
        /// </summary>
        private void Flood(Entity building)
        {
            if (!EntityManager.TryGetBuffer<Renter>(building, true, out var renters))
                return;
            for (var index = 0; index < renters.Length; index++)
            {
                var renter = renters[index].m_Renter;
                if (EntityManager.TryGetBuffer<HouseholdCitizen>(renter, true, out var members))
                {
                    foreach (var member in members)
                    {
                        if (!EntityManager.TryGetComponent<Citizen>(member.m_Citizen, out var citizen))
                            continue;
                        citizen.m_WellBeing = (byte)math.max(0, citizen.m_WellBeing - WellBeingLoss);
                        EntityManager.SetComponentData(member.m_Citizen, citizen);
                    }
                }
                else if (EntityManager.HasComponent<CompanyData>(renter) && EntityManager.TryGetBuffer<Resources>(renter, false, out var stock))
                {
                    for (var item = 0; item < stock.Length; item++)
                    {
                        var resource = stock[item];
                        if (resource.m_Resource == Resource.Money || resource.m_Amount <= 0)
                            continue;
                        resource.m_Amount -= (int)(resource.m_Amount * StockLoss);
                        stock[item] = resource;
                    }
                }
            }
        }

        /// <summary>The city pays the clean-up; the player is told when the storm starts and each time it doubles.</summary>
        private void ReportFloods(int newlyFlooded, float rain)
        {
            Pay(newlyFlooded * CleanUpCostPerBuilding);
            Mod.Log.Info($"Storm (rain {rain:F2}): {newlyFlooded} more buildings flooded, {m_Flooded.Count} in all, clean-up {newlyFlooded * CleanUpCostPerBuilding}");
            if (m_Flooded.Count < 2 * m_NotifiedFloods)
                return;
            m_NotifiedFloods = m_Flooded.Count;
            var cost = m_Flooded.Count * CleanUpCostPerBuilding;
            HardshipNotice.Show(World, StormNotice, "Storm", "Orage",
                $"Heavy rain: {m_Flooded.Count} buildings flooded in paved neighbourhoods. Residents are shaken, shops lose stock, the city pays {cost} to clean up. Trees, parks, permeable streets and stormwater works soak the rain up.",
                $"Forte pluie : {m_Flooded.Count} bâtiments inondés dans les quartiers imperméabilisés. Les habitants sont éprouvés, les commerces perdent du stock, la ville paie {cost} de nettoyage. Arbres, parcs, rues perméables et ouvrages d'eaux pluviales absorbent la pluie.");
        }

        private void ComputeRunoff()
        {
            Array.Clear(m_Paving, 0, m_Paving.Length);
            m_PolicyStreetKilometres = 0f;
            using var permeableDistricts = m_PermeablePolicy.GetActiveDistricts(Allocator.Temp);
            using var curves = m_RoadQuery.ToComponentDataArray<Curve>(Allocator.Temp);
            using var compositions = m_RoadQuery.ToComponentDataArray<Composition>(Allocator.Temp);
            using var roads = m_RoadQuery.ToEntityArray(Allocator.Temp);
            for (var index = 0; index < curves.Length; index++)
            {
                if (!EntityManager.TryGetComponent<NetCompositionData>(compositions[index].m_Edge, out var composition))
                    continue;
                var length = curves[index].m_Length;
                var paving = length * composition.m_Width;
                if (permeableDistricts.Count > 0 && EntityManager.TryGetComponent<BorderDistrict>(roads[index], out var border)
                    && (permeableDistricts.Contains(border.m_Left) || permeableDistricts.Contains(border.m_Right)))
                {
                    paving *= PermeableStreetsPolicySystem.PavingKept;
                    m_PolicyStreetKilometres += length / 1000f;
                }
                m_Paving[HeatIslandSystem.CellOf(curves[index].m_Bezier.a + (curves[index].m_Bezier.d - curves[index].m_Bezier.a) * 0.5f)] += paving;
            }
            CatchRunoff(permeableDistricts);
            for (var cell = 0; cell < m_Runoff.Length; cell++)
            {
                var sealedArea = m_HeatIslandSystem.SealedGroundOfCell(cell) + m_Paving[cell];
                m_Runoff[cell] = math.saturate(sealedArea / HeatIslandSystem.GridCellArea / FullRunoffSealedShare);
            }
        }

        /// <summary>
        /// Runoff the city catches: the swales take the downpipes of their district's roofs, and each
        /// stormwater work soaks up its sealed area in its own cell.
        /// </summary>
        private void CatchRunoff(NativeHashSet<Entity> permeableDistricts)
        {
            using var districts = m_DistrictBuildingQuery.ToComponentDataArray<CurrentDistrict>(Allocator.Temp);
            using var prefabs = m_DistrictBuildingQuery.ToComponentDataArray<PrefabRef>(Allocator.Temp);
            using var transforms = m_DistrictBuildingQuery.ToComponentDataArray<Transform>(Allocator.Temp);
            for (var index = 0; index < districts.Length; index++)
            {
                var cell = HeatIslandSystem.CellOf(transforms[index].m_Position);
                var prefab = prefabs[index].m_Prefab;
                m_Paving[cell] -= m_WorksSystem.AbsorbedAreaOf(prefab);
                if (permeableDistricts.Count > 0 && permeableDistricts.Contains(districts[index].m_District)
                    && EntityManager.TryGetComponent<ObjectGeometryData>(prefab, out var geometry))
                    m_Paving[cell] -= geometry.m_Size.x * geometry.m_Size.z * PermeableStreetsPolicySystem.RoofRunoffCaught;
            }
        }

        private void PayPolicy() =>
            Pay((int)(m_PolicyStreetKilometres * PermeableStreetsPolicySystem.CostPerKilometrePerDay / PassesPerDay));

        private void Pay(int amount) => CityMoney.Pay(EntityManager, m_CitySystem.City, amount);

        private void LogDaily()
        {
            if (++m_PassesSinceLog < PassesPerDay)
                return;
            m_PassesSinceLog = 0;
            Mod.Log.Info($"Stormwater: {FloodProneShare:P0} of buildings flood-prone, {m_PolicyStreetKilometres:F1} km of permeable streets, rain {(float)m_ClimateSystem.precipitation:F2}");
        }
    }
}

using System;
using Colossal.Entities;
using Game;
using Game.Areas;
using Game.Buildings;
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
    /// heavy rain, a cell whose runoff passes the flood threshold floods: the city pays the clean-up of each
    /// of its buildings, once per storm, and the player is told. The Swales and permeable streets policy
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

        private readonly float[] m_Paving = new float[HeatIslandSystem.GridSize * HeatIslandSystem.GridSize];
        private readonly float[] m_Runoff = new float[HeatIslandSystem.GridSize * HeatIslandSystem.GridSize];
        private ClimateSystem m_ClimateSystem;
        private CitySystem m_CitySystem;
        private HeatIslandSystem m_HeatIslandSystem;
        private PermeableStreetsPolicySystem m_PermeablePolicy;
        private EntityQuery m_RoadQuery;
        private EntityQuery m_BuildingQuery;
        private EntityQuery m_DistrictBuildingQuery;
        private bool m_StormOn;
        private float m_PolicyStreetKilometres;
        private int m_PassesSinceLog;

        /// <summary>Share of buildings standing in a cell that floods in a storm, from the last pass.</summary>
        public float FloodProneShare { get; private set; }

        /// <summary>Buildings flooded since the current storm began; 0 when it is dry.</summary>
        public int FloodedBuildingCount { get; private set; }

        public override int GetUpdateInterval(SystemUpdatePhase phase) => TimeSystem.kTicksPerDay / PassesPerDay;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_ClimateSystem = World.GetOrCreateSystemManaged<ClimateSystem>();
            m_CitySystem = World.GetOrCreateSystemManaged<CitySystem>();
            m_HeatIslandSystem = World.GetOrCreateSystemManaged<HeatIslandSystem>();
            m_PermeablePolicy = World.GetOrCreateSystemManaged<PermeableStreetsPolicySystem>();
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
            m_StormOn = false;
            FloodProneShare = 0f;
            FloodedBuildingCount = 0;
            m_PassesSinceLog = 0;
        }

        /// <summary>Runoff of a grid cell from the last pass, 0 (soaks it all) to 1 (floods first).</summary>
        public float RunoffOfCell(int cell) => m_Runoff[cell];

        protected override void OnUpdate()
        {
            ComputeRunoff();
            var storm = Mod.Settings.ClimateStorms && (float)m_ClimateSystem.precipitation >= StormPrecipitation;
            using var buildings = m_BuildingQuery.ToComponentDataArray<Transform>(Allocator.Temp);
            var prone = 0;
            foreach (var building in buildings)
            {
                if (m_Runoff[HeatIslandSystem.CellOf(building.m_Position)] >= FloodRunoff)
                    prone++;
            }
            FloodProneShare = buildings.Length > 0 ? (float)prone / buildings.Length : 0f;
            if (storm && !m_StormOn)
                StartStorm(prone);
            m_StormOn = storm;
            if (!storm)
                FloodedBuildingCount = 0;
            PayPolicy();
            LogDaily();
        }

        /// <summary>The flood-prone buildings flood when the storm starts: the city pays, the player is told.</summary>
        private void StartStorm(int floodedBuildings)
        {
            FloodedBuildingCount = floodedBuildings;
            Pay(floodedBuildings * CleanUpCostPerBuilding);
            Mod.Log.Info($"Storm: {floodedBuildings} buildings flooded, clean-up {floodedBuildings * CleanUpCostPerBuilding}");
            if (floodedBuildings == 0)
                return;
            HardshipNotice.Show(World, StormNotice, "Storm", "Orage",
                $"Heavy rain: {floodedBuildings} buildings flooded in paved neighbourhoods, the city pays {floodedBuildings * CleanUpCostPerBuilding} to clean up. Trees, parks and permeable streets soak the rain up.",
                $"Forte pluie : {floodedBuildings} bâtiments inondés dans les quartiers imperméabilisés, la ville paie {floodedBuildings * CleanUpCostPerBuilding} de nettoyage. Arbres, parcs et rues perméables absorbent la pluie.");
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
            if (permeableDistricts.Count > 0)
                CatchRoofRunoff(permeableDistricts);
            for (var cell = 0; cell < m_Runoff.Length; cell++)
            {
                var sealedArea = m_HeatIslandSystem.SealedGroundOfCell(cell) + m_Paving[cell];
                m_Runoff[cell] = math.saturate(sealedArea / HeatIslandSystem.GridCellArea / FullRunoffSealedShare);
            }
        }

        /// <summary>The swales also take the downpipes of the district's roofs: that share of the roofs no longer runs off.</summary>
        private void CatchRoofRunoff(NativeHashSet<Entity> permeableDistricts)
        {
            using var districts = m_DistrictBuildingQuery.ToComponentDataArray<CurrentDistrict>(Allocator.Temp);
            using var prefabs = m_DistrictBuildingQuery.ToComponentDataArray<PrefabRef>(Allocator.Temp);
            using var transforms = m_DistrictBuildingQuery.ToComponentDataArray<Transform>(Allocator.Temp);
            for (var index = 0; index < districts.Length; index++)
            {
                if (permeableDistricts.Contains(districts[index].m_District)
                    && EntityManager.TryGetComponent<ObjectGeometryData>(prefabs[index].m_Prefab, out var geometry))
                    m_Paving[HeatIslandSystem.CellOf(transforms[index].m_Position)] -= geometry.m_Size.x * geometry.m_Size.z * PermeableStreetsPolicySystem.RoofRunoffCaught;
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

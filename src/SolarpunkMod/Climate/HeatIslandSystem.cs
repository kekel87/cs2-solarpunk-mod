using System;
using System.Collections.Generic;
using System.Diagnostics;
using Colossal.Entities;
using Colossal.Serialization.Entities;
using Game;
using Game.Areas;
using Game.Buildings;
using Game.Citizens;
using Game.Common;
using Game.Events;
using Game.Objects;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;
using Transform = Game.Objects.Transform;

namespace SolarpunkMod.Climate
{
    /// <summary>
    /// Urban heat islands (plan 026, step 2). A coarse grid over the map: each building heats its cell
    /// by its roof area (its footprint, not its lot, which counts gardens), each tree and each park
    /// cools it. On hot days, residents of a hot cell may get
    /// heatstroke: the game's own sickness (AddHealthProblem event), so ambulances and hospitals take
    /// it from there. Old people are three times as exposed. Under the Biotope factor policy, part of
    /// each roof is green and counts as such in the grid; the Heatwave plan halves its residents' heatstrokes.
    /// The grid is recomputed every pass and never saved: removing the mod leaves nothing behind but
    /// the sick citizens the game itself heals.
    /// </summary>
    public partial class HeatIslandSystem : GameSystemBase
    {
        public const int GridSize = 64;
        private const int PassesPerDay = 16;
        private const float LotCellArea = 64f;
        // The ground a living tree shades, in m². Dead trees and stumps shade nothing.
        private const float TreeCanopyArea = 60f;
        // Green counts for more than the same area of roofs: shade and evaporation.
        private const float GreenCoolingFactor = 1.5f;
        // A cell is fully hot when its net roof share reaches this: a dense block.
        private const float FullHeatBuiltShare = 0.4f;
        public const float HotCellHeat = 0.5f;
        // Heatstroke starts at this temperature (°C) and peaks at 33 °C: the base exposure plus
        // (temperature - start) / HeatstrokeRampDegrees reaches 1 there.
        public const float HotDayTemperature = 27f;
        private const float HeatstrokeRampDegrees = 8f;
        // Exposure already reached at HotDayTemperature, so the first hot day is felt.
        private const float HeatstrokeBaseExposure = 0.25f;
        private const float HeatstrokeChancePerPass = 0.0005f;
        private const float ElderlyExposure = 3f;
        // Share of the other heatstrokes that need an ambulance, as vanilla sickness spares healthy
        // citizens (SicknessCheckSystem): the rest walk to the hospital. Old people always need one.
        private const float HeatstrokeTransportShare = 0.5f;

        private static readonly float CellArea = math.square((float)CellMapSystem<AirPollution>.kMapSize / GridSize);

        private readonly float[] m_Heat = new float[GridSize * GridSize];
        private readonly float[] m_Built = new float[GridSize * GridSize];
        private readonly float[] m_Green = new float[GridSize * GridSize];
        private ClimateSystem m_ClimateSystem;
        private BiotopeFactorPolicySystem m_BiotopeSystem;
        private HeatPlanPolicySystem m_HeatPlanSystem;
        private EndFrameBarrier m_EndFrameBarrier;
        private EntityQuery m_BuildingQuery;
        private EntityQuery m_TreeQuery;
        private EntityQuery m_HouseholdQuery;
        private EntityArchetype m_AddProblemArchetype;
        private Random m_Random;
        private int m_PassesSinceLog;
        private readonly Stopwatch m_PassTimer = new Stopwatch();

        /// <summary>Share of residents living in a hot cell, from the last pass.</summary>
        public float HotResidentShare { get; private set; }

        public int ResidentCount { get; private set; }

        /// <summary>
        /// The urban green network (idea « trame verte »): built cells with at least this share of their ground
        /// green (parks, tree canopy, green roofs) are green cells; neighbouring green cells make a corridor,
        /// along which wildlife crosses the city (Claude, 09/12/2026, to review).
        /// </summary>
        public const float GreenCellShare = 0.1f;

        /// <summary>Built cells green enough to count in the green network.</summary>
        public int GreenCellCount { get; private set; }

        /// <summary>Green cells in the largest corridor, side by side.</summary>
        public int LargestCorridorCellCount { get; private set; }

        private RiverCoolingSystem m_RiverCoolingSystem;
        private readonly List<int> m_CooledCells = new List<int>();
        private readonly bool[] m_Visited = new bool[GridSize * GridSize];
        private readonly Stack<int> m_Corridor = new Stack<int>();

        /// <summary>Residents of each district, and how many live in a hot cell, from the last pass.</summary>
        public IReadOnlyDictionary<Entity, (int Residents, int Hot)> DistrictResidents => m_DistrictResidents;
        private readonly Dictionary<Entity, (int Residents, int Hot)> m_DistrictResidents = new Dictionary<Entity, (int, int)>();

        /// <summary>Heatstrokes since the start of the current hot spell.</summary>
        public int HeatstrokeCount { get; private set; }

        public bool HotDay => Mod.Settings.ClimateHeatstroke && m_ClimateSystem.temperature >= HotDayTemperature;

        public override int GetUpdateInterval(SystemUpdatePhase phase) => TimeSystem.kTicksPerDay / PassesPerDay;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_ClimateSystem = World.GetOrCreateSystemManaged<ClimateSystem>();
            m_EndFrameBarrier = World.GetOrCreateSystemManaged<EndFrameBarrier>();
            m_BiotopeSystem = World.GetOrCreateSystemManaged<BiotopeFactorPolicySystem>();
            m_HeatPlanSystem = World.GetOrCreateSystemManaged<HeatPlanPolicySystem>();
            m_RiverCoolingSystem = World.GetOrCreateSystemManaged<RiverCoolingSystem>();
            m_BuildingQuery = GetEntityQuery(ComponentType.ReadOnly<Building>(), ComponentType.ReadOnly<Transform>(),
                ComponentType.ReadOnly<PrefabRef>(), ComponentType.Exclude<Destroyed>(), ComponentType.Exclude<Temp>(), ComponentType.Exclude<Deleted>());
            m_TreeQuery = GetEntityQuery(ComponentType.ReadOnly<Tree>(), ComponentType.ReadOnly<Transform>(),
                ComponentType.Exclude<Temp>(), ComponentType.Exclude<Deleted>());
            m_HouseholdQuery = GetEntityQuery(ComponentType.ReadOnly<Household>(), ComponentType.ReadOnly<PropertyRenter>(),
                ComponentType.ReadOnly<HouseholdCitizen>(), ComponentType.Exclude<TouristHousehold>(), ComponentType.Exclude<CommuterHousehold>(),
                ComponentType.Exclude<Game.Agents.MovingAway>(), ComponentType.Exclude<Temp>(), ComponentType.Exclude<Deleted>());
            m_AddProblemArchetype = EntityManager.CreateArchetype(ComponentType.ReadWrite<Game.Common.Event>(), ComponentType.ReadWrite<AddHealthProblem>());
            m_Random = Random.CreateFromIndex(0x48454154u);
            RequireForUpdate(m_BuildingQuery);
        }

        /// <summary>A new city starts cool: nothing of the previous one shows until the first pass.</summary>
        protected override void OnGameLoaded(Context serializationContext)
        {
            base.OnGameLoaded(serializationContext);
            Array.Clear(m_Heat, 0, m_Heat.Length);
            HotResidentShare = 0f;
            ResidentCount = 0;
            HeatstrokeCount = 0;
            GreenCellCount = 0;
            LargestCorridorCellCount = 0;
            m_DistrictResidents.Clear();
            m_PassesSinceLog = 0;
        }

        /// <summary>Heat of a grid cell (x + y * GridSize) from the last pass, 0 (cool) to 1 (hot).</summary>
        public float HeatOfCell(int cell) => m_Heat[cell];

        /// <summary>A cell's roofs less what its green offsets (parks, canopy, green roofs), m², from the last pass.</summary>
        public float SealedGroundOfCell(int cell) => m_Built[cell] - GreenCoolingFactor * m_Green[cell];

        /// <summary>The grid cell holding this position.</summary>
        public static int CellOf(float3 position) => CellIndex(position);

        /// <summary>Area of a grid cell, m².</summary>
        public static float GridCellArea => CellArea;

        /// <summary>Heat of the cell holding this position, 0 (cool) to 1 (hot).</summary>
        private float HeatAt(float3 position) => m_Heat[CellIndex(position)];

        protected override void OnUpdate()
        {
            m_PassTimer.Restart();
            ComputeHeat();
            var hotDay = HotDay;
            if (!hotDay)
                HeatstrokeCount = 0;
            var exposure = hotDay ? math.saturate((m_ClimateSystem.temperature - HotDayTemperature) / HeatstrokeRampDegrees + HeatstrokeBaseExposure) : 0f;
            CountResidents(exposure);
            m_PassTimer.Stop();
            LogDaily();
        }

        private void ComputeHeat()
        {
            Array.Clear(m_Built, 0, m_Built.Length);
            Array.Clear(m_Green, 0, m_Green.Length);
            m_CooledCells.Clear();
            var coolingPlant = m_RiverCoolingSystem.PrefabEntity;
            using (var buildings = m_BuildingQuery.ToEntityArray(Allocator.Temp))
            using (var transforms = m_BuildingQuery.ToComponentDataArray<Transform>(Allocator.Temp))
            using (var prefabs = m_BuildingQuery.ToComponentDataArray<PrefabRef>(Allocator.Temp))
            using (var biotopeDistricts = m_BiotopeSystem.GetActiveDistricts(Allocator.Temp))
            {
                for (var i = 0; i < transforms.Length; i++)
                {
                    var prefab = prefabs[i].m_Prefab;
                    var cell = CellIndex(transforms[i].m_Position);
                    if (prefab == coolingPlant && coolingPlant != Entity.Null)
                        m_CooledCells.Add(cell);
                    if (EntityManager.HasComponent<ParkData>(prefab))
                    {
                        if (EntityManager.TryGetComponent<BuildingData>(prefab, out var park))
                            m_Green[cell] += park.m_LotSize.x * park.m_LotSize.y * LotCellArea;
                    }
                    else if (EntityManager.TryGetComponent<ObjectGeometryData>(prefab, out var geometry))
                    {
                        var roof = geometry.m_Size.x * geometry.m_Size.z;
                        m_Built[cell] += roof;
                        if (biotopeDistricts.Count > 0 && EntityManager.TryGetComponent<CurrentDistrict>(buildings[i], out var district)
                            && biotopeDistricts.Contains(district.m_District))
                            m_Green[cell] += roof * BiotopeFactorPolicySystem.GreenRoofShare;
                    }
                }
            }
            using (var transforms = m_TreeQuery.ToComponentDataArray<Transform>(Allocator.Temp))
            using (var trees = m_TreeQuery.ToComponentDataArray<Tree>(Allocator.Temp))
            {
                for (var i = 0; i < trees.Length; i++)
                {
                    if ((trees[i].m_State & (TreeState.Dead | TreeState.Stump | TreeState.Collected)) == 0)
                        m_Green[CellIndex(transforms[i].m_Position)] += TreeCanopyArea;
                }
            }
            for (var cell = 0; cell < m_Heat.Length; cell++)
                m_Heat[cell] = math.saturate(SealedGroundOfCell(cell) / CellArea / FullHeatBuiltShare);
            foreach (var cell in m_CooledCells)
            {
                var x = cell % GridSize;
                var z = cell / GridSize;
                Cool(cell);
                if (x > 0) Cool(cell - 1);
                if (x < GridSize - 1) Cool(cell + 1);
                if (z > 0) Cool(cell - GridSize);
                if (z < GridSize - 1) Cool(cell + GridSize);
            }
            MeasureGreenNetwork();
        }

        private void Cool(int cell) => m_Heat[cell] = math.max(0f, m_Heat[cell] - RiverCoolingSystem.HeatReduction);

        private bool IsGreenCell(int cell) => m_Built[cell] > 0f && m_Green[cell] >= GreenCellShare * CellArea;

        /// <summary>Counts the green cells and the largest corridor of side-by-side green cells.</summary>
        private void MeasureGreenNetwork()
        {
            Array.Clear(m_Visited, 0, m_Visited.Length);
            var greenCells = 0;
            var largest = 0;
            for (var start = 0; start < m_Visited.Length; start++)
            {
                if (m_Visited[start] || !IsGreenCell(start))
                    continue;
                var size = 0;
                m_Visited[start] = true;
                m_Corridor.Push(start);
                while (m_Corridor.Count > 0)
                {
                    var cell = m_Corridor.Pop();
                    size++;
                    var x = cell % GridSize;
                    var z = cell / GridSize;
                    VisitNeighbour(x > 0, cell - 1);
                    VisitNeighbour(x < GridSize - 1, cell + 1);
                    VisitNeighbour(z > 0, cell - GridSize);
                    VisitNeighbour(z < GridSize - 1, cell + GridSize);
                }
                greenCells += size;
                largest = math.max(largest, size);
            }
            GreenCellCount = greenCells;
            LargestCorridorCellCount = largest;
        }

        private void VisitNeighbour(bool inside, int cell)
        {
            if (!inside || m_Visited[cell] || !IsGreenCell(cell))
                return;
            m_Visited[cell] = true;
            m_Corridor.Push(cell);
        }

        /// <summary>Counts residents in hot cells and, on a hot day, gives some of them heatstroke.</summary>
        private void CountResidents(float exposure)
        {
            var commandBuffer = exposure > 0f ? m_EndFrameBarrier.CreateCommandBuffer() : default;
            var residents = 0;
            var hotResidents = 0;
            m_DistrictResidents.Clear();
            using var households = m_HouseholdQuery.ToEntityArray(Allocator.Temp);
            using var heatPlanDistricts = m_HeatPlanSystem.GetActiveDistricts(Allocator.Temp);
            foreach (var household in households)
            {
                var home = EntityManager.GetComponentData<PropertyRenter>(household).m_Property;
                if (!EntityManager.TryGetComponent<Transform>(home, out var transform))
                    continue;
                var district = EntityManager.TryGetComponent<CurrentDistrict>(home, out var current) ? current.m_District : Entity.Null;
                var heat = HeatAt(transform.m_Position);
                var districtExposure = exposure * (heatPlanDistricts.Contains(district) ? HeatPlanPolicySystem.HeatstrokeFactor : 1f);
                var members = EntityManager.GetBuffer<HouseholdCitizen>(household, true);
                residents += members.Length;
                var hot = heat >= HotCellHeat;
                if (district != Entity.Null)
                {
                    m_DistrictResidents.TryGetValue(district, out var count);
                    m_DistrictResidents[district] = (count.Residents + members.Length, count.Hot + (hot ? members.Length : 0));
                }
                if (!hot)
                    continue;
                hotResidents += members.Length;
                if (exposure <= 0f)
                    continue;
                foreach (var member in members)
                {
                    var citizen = member.m_Citizen;
                    if (EntityManager.HasComponent<HealthProblem>(citizen) || !EntityManager.TryGetComponent<Citizen>(citizen, out var data))
                        continue;
                    var elderly = data.GetAge() == CitizenAge.Elderly;
                    var chance = HeatstrokeChancePerPass * heat * districtExposure * (elderly ? ElderlyExposure : 1f);
                    if (m_Random.NextFloat() >= chance)
                        continue;
                    var flags = HealthProblemFlags.Sick;
                    if (elderly || m_Random.NextFloat() < HeatstrokeTransportShare)
                        flags |= HealthProblemFlags.RequireTransport;
                    var problem = commandBuffer.CreateEntity(m_AddProblemArchetype);
                    commandBuffer.SetComponent(problem, new AddHealthProblem
                    {
                        m_Event = Entity.Null,
                        m_Target = citizen,
                        m_Flags = flags,
                    });
                    HeatstrokeCount++;
                }
            }
            ResidentCount = residents;
            HotResidentShare = residents > 0 ? (float)hotResidents / residents : 0f;
        }

        private void LogDaily()
        {
            if (++m_PassesSinceLog < PassesPerDay)
                return;
            m_PassesSinceLog = 0;
            var hotCells = 0;
            var warmCells = 0;
            foreach (var heat in m_Heat)
            {
                if (heat >= HotCellHeat)
                    hotCells++;
                else if (heat > 0f)
                    warmCells++;
            }
            Mod.Log.Info($"Heat islands: {hotCells} hot cells, {warmCells} warm, {HotResidentShare:P0} of {ResidentCount} residents in a hot cell, {m_ClimateSystem.temperature:F1} °C, {HeatstrokeCount} heatstrokes, pass {m_PassTimer.Elapsed.TotalMilliseconds:F1} ms");
        }

        private static int CellIndex(float3 position)
        {
            var cell = CellMapSystem<AirPollution>.GetCell(position, CellMapSystem<AirPollution>.kMapSize, GridSize);
            cell = math.clamp(cell, 0, GridSize - 1);
            return cell.x + cell.y * GridSize;
        }
    }
}

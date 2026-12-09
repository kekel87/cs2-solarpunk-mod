using Colossal.Serialization.Entities;
using Game;
using Game.Buildings;
using Game.Common;
using Game.Prefabs;
using EmergencyGenerator = Game.Buildings.EmergencyGenerator;
using Game.Simulation;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace SolarpunkMod.Energy
{
    /// <summary>
    /// The hard times the storages are for (plan 021), each switchable off in Options: a power plant
    /// trips for a few hours, a drought lowers the dams for a few days, a night goes without wind.
    /// They only start in a city with one of our storages, so a city that never built one plays on as
    /// before.
    /// Right after the game sets each plant's output (PowerPlantAISystem, same interval), it lowers
    /// the capacity of the affected plants' producer edges, the one value the electricity flow reads.
    /// A save made during a hard time keeps the lowered capacities, which the next pass of
    /// PowerPlantAISystem (128 frames at most) recomputes in full; the hard times themselves are not
    /// saved, so a load or removing the mod ends any in progress.
    /// </summary>
    public partial class EnergyHardshipSystem : GameSystemBase
    {
        private const float OutageChancePerDay = 0.15f;
        private const int OutageMinHours = 4;
        private const int OutageMaxHours = 12;
        private const float DroughtChancePerDay = 0.03f;
        private const int DroughtMinDays = 2;
        private const int DroughtMaxDays = 4;
        private const float DroughtOutput = 0.5f;
        // A city with a single producing plant would black out entirely.
        private const int MinProducingPlantsForOutage = 2;
        private const float WindlessChancePerNight = 0.25f;
        private const float NightStartHour = 20f;
        private const float NightHours = 10f;

        private SimulationSystem m_SimulationSystem;
        private TimeSystem m_TimeSystem;
        private PrefabSystem m_PrefabSystem;
        private EntityQuery m_PlantQuery;
        private EntityQuery m_StorageQuery;
        private Random m_Random;
        private uint m_LastDay;
        private Entity m_TrippedPlant;
        private uint m_OutageEnd;
        private uint m_DroughtEnd;
        private uint m_WindlessStart;
        private uint m_WindlessEnd;

        /// <summary>The plant down now, or Entity.Null; read by the city panel.</summary>
        public Entity TrippedPlant => Mod.Settings.EnergyPlantOutage ? m_TrippedPlant : Entity.Null;

        public bool DroughtOn => m_SimulationSystem.frameIndex < m_DroughtEnd && Mod.Settings.EnergyDrought;

        public bool WindlessOn => m_SimulationSystem.frameIndex >= m_WindlessStart && m_SimulationSystem.frameIndex < m_WindlessEnd
            && Mod.Settings.EnergyWindlessNight;

        public override int GetUpdateInterval(SystemUpdatePhase phase) => 128;

        public override int GetUpdateOffset(SystemUpdatePhase phase) => 0;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_SimulationSystem = World.GetOrCreateSystemManaged<SimulationSystem>();
            m_TimeSystem = World.GetOrCreateSystemManaged<TimeSystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            // Batteries and the upgrades that may carry one (the molten salt tank).
            m_StorageQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<PrefabRef>() },
                Any = new[] { ComponentType.ReadOnly<Game.Buildings.Battery>(), ComponentType.ReadOnly<Game.Buildings.ServiceUpgrade>() },
                None = new[] { ComponentType.ReadOnly<Temp>(), ComponentType.ReadOnly<Deleted>() },
            });
            m_PlantQuery = GetEntityQuery(ComponentType.ReadOnly<ElectricityProducer>(), ComponentType.ReadOnly<ElectricityBuildingConnection>(),
                ComponentType.ReadOnly<PrefabRef>(), ComponentType.Exclude<EmergencyGenerator>(),
                ComponentType.Exclude<Temp>(), ComponentType.Exclude<Deleted>());
            m_Random = new Random((uint)System.Environment.TickCount | 1u);
        }

        protected override void OnGameLoaded(Context serializationContext)
        {
            base.OnGameLoaded(serializationContext);
            // Frames and entities of the previous city mean nothing in this one; no draw on loading.
            m_LastDay = m_SimulationSystem.frameIndex / TimeSystem.kTicksPerDay;
            m_TrippedPlant = Entity.Null;
            m_OutageEnd = 0;
            m_DroughtEnd = 0;
            m_WindlessStart = 0;
            m_WindlessEnd = 0;
        }

        protected override void OnUpdate()
        {
            var frame = m_SimulationSystem.frameIndex;
            var day = frame / TimeSystem.kTicksPerDay;
            if (day != m_LastDay)
            {
                m_LastDay = day;
                RollHardTimes(frame);
            }

            if (m_TrippedPlant != Entity.Null && !EntityManager.Exists(m_TrippedPlant))
            {
                Mod.Log.Info($"Hard times: power plant {m_TrippedPlant.Index} demolished during its outage");
                m_TrippedPlant = Entity.Null;
            }
            if (m_TrippedPlant != Entity.Null && frame >= m_OutageEnd)
            {
                Mod.Log.Info($"Hard times: power plant {m_TrippedPlant.Index} back in service");
                m_TrippedPlant = Entity.Null;
            }
            var droughtOn = DroughtOn;
            var windlessOn = WindlessOn;
            var outageOn = TrippedPlant != Entity.Null;
            if (!droughtOn && !windlessOn && !outageOn)
                return;

            using var plants = m_PlantQuery.ToEntityArray(Allocator.Temp);
            foreach (var plant in plants)
            {
                var prefab = EntityManager.GetComponentData<PrefabRef>(plant).m_Prefab;
                var output = 1f;
                if (outageOn && plant == m_TrippedPlant)
                    output = 0f;
                if (windlessOn && EntityManager.HasComponent<WindPoweredData>(prefab))
                    output = 0f;
                if (droughtOn && EntityManager.HasComponent<WaterPoweredData>(prefab))
                    output = math.min(output, DroughtOutput);
                if (output < 1f)
                    LowerOutput(plant, output);
            }
        }

        private void RollHardTimes(uint frame)
        {
            if (!HasOurStorage())
                return;
            if (Mod.Settings.EnergyPlantOutage && m_TrippedPlant == Entity.Null && m_Random.NextFloat() < OutageChancePerDay)
            {
                using var producing = ProducingPlants();
                if (producing.Length >= MinProducingPlantsForOutage)
                {
                    m_TrippedPlant = producing[m_Random.NextInt(producing.Length)];
                    var hours = m_Random.NextInt(OutageMinHours, OutageMaxHours + 1);
                    m_OutageEnd = frame + (uint)(hours * TimeSystem.kTicksPerDay / 24);
                    Mod.Log.Info($"Hard times: power plant {m_TrippedPlant.Index} trips for {hours} h");
                    HardshipNotice.Show(World, $"A power plant has tripped for {hours} hours: your storages carry the grid.",
                        $"Une centrale a décroché pour {hours} heures : vos stockages portent le réseau.");
                }
            }
            if (Mod.Settings.EnergyDrought && frame >= m_DroughtEnd && m_Random.NextFloat() < DroughtChancePerDay)
            {
                var days = m_Random.NextInt(DroughtMinDays, DroughtMaxDays + 1);
                m_DroughtEnd = frame + (uint)(days * TimeSystem.kTicksPerDay);
                Mod.Log.Info($"Hard times: drought for {days} days, dams at {DroughtOutput:P0}");
                HardshipNotice.Show(World, $"Drought: for {days} days, dams run at {DroughtOutput:P0} of their power.",
                    $"Sécheresse : pendant {days} jours, les barrages tournent à {DroughtOutput:P0} de leur puissance.");
            }
            if (Mod.Settings.EnergyWindlessNight && frame >= m_WindlessEnd && m_Random.NextFloat() < WindlessChancePerNight)
            {
                var untilNight = math.frac(NightStartHour / 24f - m_TimeSystem.normalizedTime);
                m_WindlessStart = frame + (uint)(untilNight * TimeSystem.kTicksPerDay);
                m_WindlessEnd = m_WindlessStart + (uint)(NightHours * TimeSystem.kTicksPerDay / 24);
                Mod.Log.Info($"Hard times: no wind tonight, in {untilNight * 24f:F1} h");
                HardshipNotice.Show(World, "No wind tonight: wind turbines will stand still, store power before dark.",
                    "Pas de vent cette nuit : les éoliennes s'arrêteront, stockez de l'énergie avant la nuit.");
            }
        }

        private bool HasOurStorage()
        {
            using var prefabs = m_StorageQuery.ToComponentDataArray<PrefabRef>(Allocator.Temp);
            foreach (var prefabRef in prefabs)
            {
                if (EnergyStorageSystem.OurStorageNames.Contains(m_PrefabSystem.GetPrefabName(prefabRef.m_Prefab)))
                    return true;
            }
            return false;
        }

        /// <summary>Plants producing now: tripping a solar station at night would go unnoticed.</summary>
        private NativeList<Entity> ProducingPlants()
        {
            var producing = new NativeList<Entity>(8, Allocator.Temp);
            using var plants = m_PlantQuery.ToEntityArray(Allocator.Temp);
            foreach (var plant in plants)
            {
                if (EntityManager.GetComponentData<ElectricityProducer>(plant).m_LastProduction > 0)
                    producing.Add(plant);
            }
            return producing;
        }

        private void LowerOutput(Entity plant, float output)
        {
            var edgeEntity = EntityManager.GetComponentData<ElectricityBuildingConnection>(plant).m_ProducerEdge;
            if (edgeEntity == Entity.Null)
                return;
            var edge = EntityManager.GetComponentData<ElectricityFlowEdge>(edgeEntity);
            edge.m_Capacity = (int)(edge.m_Capacity * output);
            EntityManager.SetComponentData(edgeEntity, edge);
            var producer = EntityManager.GetComponentData<ElectricityProducer>(plant);
            producer.m_Capacity = edge.m_Capacity;
            EntityManager.SetComponentData(plant, producer);
        }
    }
}

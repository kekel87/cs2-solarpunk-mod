using System.Collections.Generic;
using Colossal.Serialization.Entities;
using Game;
using Game.Buildings;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using SolarpunkMod.Hub;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace SolarpunkMod.Waste
{
    /// <summary>
    /// The neighbourhood composter (plan 022, step 2): an extension of each Local Hub size. Households
    /// within the hub's cargo bike radius bring their kitchen waste; the composter takes it off their
    /// garbage, up to its daily capacity, shared in proportion to what each home holds. Nothing is
    /// stored: without the mod, garbage simply builds up as before.
    /// </summary>
    public partial class NeighbourhoodComposterSystem : GameSystemBase
    {
        public const string NameSuffix = "Composter";
        // Balancing (Claude, 08/12/2026, to review): a shared garden composter, about the kitchen waste
        // of a few dozen homes; a residential building makes a few hundred units a day.
        public const int CapacityPerDay = 3000;
        public const uint Cost = 15000;
        public const int Upkeep = 1000;
        private const string Icon = "Media/Game/Icons/Garbage.svg";
        private const int PassesPerDay = 16;

        private PrefabSystem m_PrefabSystem;
        private LocalHubBuildingSystem m_HubSystem;
        private readonly HashSet<Entity> m_ComposterPrefabs = new HashSet<Entity>();
        private EntityQuery m_HubQuery;
        private EntityQuery m_HomeQuery;
        private bool m_Built;
        // A day's summary in the log, like the hub's sales; in memory only.
        private long m_CompostedSinceLog;
        private int m_PassesSinceLog;

        public override int GetUpdateInterval(SystemUpdatePhase phase) => TimeSystem.kTicksPerDay / PassesPerDay;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_HubSystem = World.GetOrCreateSystemManaged<LocalHubBuildingSystem>();
            m_HubQuery = GetEntityQuery(
                ComponentType.ReadOnly<InstalledUpgrade>(),
                ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.ReadOnly<Transform>(),
                ComponentType.Exclude<Temp>(),
                ComponentType.Exclude<Deleted>());
            m_HomeQuery = GetEntityQuery(
                ComponentType.ReadWrite<GarbageProducer>(),
                ComponentType.ReadOnly<ResidentialProperty>(),
                ComponentType.ReadOnly<Transform>(),
                ComponentType.Exclude<Temp>(),
                ComponentType.Exclude<Deleted>());
            RequireForUpdate(m_HubQuery);
        }

        /// <summary>One composter per hub size, offered in the hub's extension panel.</summary>
        public static BuildingExtensionPrefab Build(BuildingPrefab hub)
        {
            var composter = PrefabBase.Create<BuildingExtensionPrefab>(hub.name + NameSuffix);
            var upgrade = composter.AddComponent<Game.Prefabs.ServiceUpgrade>();
            upgrade.m_Buildings = new[] { hub };
            upgrade.m_UpgradeCost = Cost;
            upgrade.m_XPReward = 20;
            composter.AddComponent<ServiceConsumption>().m_Upkeep = Upkeep;
            composter.AddComponent<UIObject>().m_Icon = Icon;
            return composter;
        }

        protected override void OnGameLoaded(Context serializationContext)
        {
            base.OnGameLoaded(serializationContext);
            if (m_Built)
                return;
            m_Built = true;
            foreach (var size in LocalHubBuildingSystem.Sizes)
            {
                if (m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingExtensionPrefab), size.PrefabName + NameSuffix), out var prefab))
                    m_ComposterPrefabs.Add(m_PrefabSystem.GetEntity(prefab));
            }
        }

        protected override void OnUpdate()
        {
            if (m_ComposterPrefabs.Count == 0)
                return;
            var radius = math.min(Mod.Settings.HubCargoBikeRadius, Mod.Settings.HubSmallVehicleRadius);
            using var hubs = m_HubQuery.ToEntityArray(Allocator.Temp);
            NativeArray<Entity> homes = default;
            NativeArray<Transform> homeTransforms = default;
            try
            {
                foreach (var hub in hubs)
                {
                    if (!m_HubSystem.IsHub(EntityManager.GetComponentData<PrefabRef>(hub).m_Prefab) || !HasComposter(hub))
                        continue;
                    if (!homes.IsCreated)
                    {
                        homes = m_HomeQuery.ToEntityArray(Allocator.Temp);
                        homeTransforms = m_HomeQuery.ToComponentDataArray<Transform>(Allocator.Temp);
                    }
                    m_CompostedSinceLog += Compost(EntityManager.GetComponentData<Transform>(hub).m_Position, radius, homes, homeTransforms);
                }
            }
            finally
            {
                if (homes.IsCreated)
                {
                    homes.Dispose();
                    homeTransforms.Dispose();
                }
            }
            if (++m_PassesSinceLog < PassesPerDay)
                return;
            if (m_CompostedSinceLog > 0)
                Mod.Log.Info($"Neighbourhood composters: {m_CompostedSinceLog} units of garbage composted today");
            m_CompostedSinceLog = 0;
            m_PassesSinceLog = 0;
        }

        private bool HasComposter(Entity hub)
        {
            foreach (var installed in EntityManager.GetBuffer<InstalledUpgrade>(hub, true))
            {
                if (BuildingUtils.CheckOption(installed, BuildingOption.Inactive))
                    continue;
                if (m_ComposterPrefabs.Contains(EntityManager.GetComponentData<PrefabRef>(installed.m_Upgrade).m_Prefab))
                    return true;
            }
            return false;
        }

        /// <summary>Takes up to a pass's capacity off the homes around one hub; returns what it took.</summary>
        private long Compost(float3 hubPosition, float radius, NativeArray<Entity> homes, NativeArray<Transform> homeTransforms)
        {
            var radiusSquared = radius * radius;
            var nearby = new NativeList<int>(64, Allocator.Temp);
            long total = 0;
            for (var index = 0; index < homes.Length; index++)
            {
                if (math.distancesq(homeTransforms[index].m_Position.xz, hubPosition.xz) > radiusSquared)
                    continue;
                nearby.Add(index);
                total += EntityManager.GetComponentData<GarbageProducer>(homes[index]).m_Garbage;
            }
            const int budget = CapacityPerDay / PassesPerDay;
            long composted = 0;
            if (total > 0)
            {
                var share = math.min(1f, budget / (float)total);
                foreach (var index in nearby)
                {
                    var producer = EntityManager.GetComponentData<GarbageProducer>(homes[index]);
                    var taken = math.min(producer.m_Garbage, (int)math.round(producer.m_Garbage * share));
                    producer.m_Garbage -= taken;
                    composted += taken;
                    EntityManager.SetComponentData(homes[index], producer);
                }
            }
            nearby.Dispose();
            return composted;
        }
    }
}

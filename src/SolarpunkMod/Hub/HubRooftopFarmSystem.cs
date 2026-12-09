using System.Collections.Generic;
using Colossal.Entities;
using Colossal.Serialization.Entities;
using Game;
using Game.Buildings;
using Game.Common;
using Game.Companies;
using Game.Economy;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// The Local Hub's productive roof (plan 024, module 21): a market garden on the hub's roof grows
    /// food that goes straight into the hub's stock, up to its limit per good, for the shops around:
    /// food the city no longer imports by truck. Nothing is saved: without the mod, the stock simply
    /// stays as it is.
    /// </summary>
    public partial class HubRooftopFarmSystem : GameSystemBase
    {
        public const string NameSuffix = "RooftopFarm";
        // Balancing (Claude, 09/12/2026, to review): a few hundred square metres of market garden.
        // The hub keeps tens of thousands of each good; this covers a share of a neighbourhood's
        // fresh food, not all of it.
        public const int FoodPerDay = 2000;
        public const uint Cost = 30000;
        public const int Upkeep = 2000;
        public const string Icon = "Media/Game/Resources/Vegetables.svg";

        private const int PassesPerDay = 16;

        private PrefabSystem m_PrefabSystem;
        private LocalHubBuildingSystem m_HubSystem;
        private readonly HashSet<Entity> m_FarmPrefabs = new HashSet<Entity>();
        private EntityQuery m_HubQuery;
        private bool m_Built;
        private long m_GrownSinceLog;
        private int m_PassesSinceLog;

        public override int GetUpdateInterval(SystemUpdatePhase phase) => TimeSystem.kTicksPerDay / PassesPerDay;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_HubSystem = World.GetOrCreateSystemManaged<LocalHubBuildingSystem>();
            m_HubQuery = GetEntityQuery(
                ComponentType.ReadOnly<InstalledUpgrade>(),
                ComponentType.ReadWrite<Resources>(),
                ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.Exclude<Temp>(),
                ComponentType.Exclude<Deleted>());
            RequireForUpdate(m_HubQuery);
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
                    m_FarmPrefabs.Add(m_PrefabSystem.GetEntity(prefab));
            }
        }

        protected override void OnUpdate()
        {
            if (m_FarmPrefabs.Count == 0)
                return;
            using var hubs = m_HubQuery.ToEntityArray(Allocator.Temp);
            foreach (var hub in hubs)
            {
                var prefab = EntityManager.GetComponentData<PrefabRef>(hub).m_Prefab;
                if (!m_HubSystem.IsHub(prefab) || !HasActiveFarm(hub))
                    continue;
                var resources = EntityManager.GetBuffer<Resources>(hub);
                var room = StockLimitPerGood(EntityManager, prefab) - EconomyUtils.GetResources(Resource.Food, resources);
                var grown = math.clamp(room, 0, FoodPerDay / PassesPerDay);
                if (grown == 0)
                    continue;
                EconomyUtils.AddResources(Resource.Food, grown, resources);
                m_GrownSinceLog += grown;
            }
            if (++m_PassesSinceLog < PassesPerDay)
                return;
            if (m_GrownSinceLog > 0)
                Mod.Log.Info($"Hub rooftop farms: {m_GrownSinceLog} units of food grown today");
            m_GrownSinceLog = 0;
            m_PassesSinceLog = 0;
        }

        private bool HasActiveFarm(Entity hub)
        {
            foreach (var installed in EntityManager.GetBuffer<InstalledUpgrade>(hub, true))
            {
                if (!BuildingUtils.CheckOption(installed, BuildingOption.Inactive)
                    && m_FarmPrefabs.Contains(EntityManager.GetComponentData<PrefabRef>(installed.m_Upgrade).m_Prefab))
                    return true;
            }
            return false;
        }

        /// <summary>The hub's storage limit shared between the goods it stores, as its info panel shows it.</summary>
        /// <summary>How much of one good a hub of this prefab holds at most: its storage limit, shared by the goods it stores.</summary>
        internal static int StockLimitPerGood(EntityManager entityManager, Entity prefab)
        {
            if (!entityManager.TryGetComponent<StorageLimitData>(prefab, out var limit))
                return 0;
            var stored = entityManager.TryGetComponent<StorageCompanyData>(prefab, out var storage) ? storage.m_StoredResources : Resource.NoResource;
            return limit.m_Limit / math.max(1, EconomyUtils.CountResources(stored));
        }
    }
}

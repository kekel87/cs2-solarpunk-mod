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
    /// food the city no longer imports by truck. The vertical farm (plan 024, step 3), a building of
    /// its own, does the same for the nearest hub within its reach, its crates carried by cargo bike.
    /// Nothing is saved: without the mod, the stock simply stays as it is.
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

        // Balancing (Claude, 09/12/2026, to review): five storeys of growing racks, three roofs' worth.
        public const string VerticalFarmName = "SolarpunkVerticalFarm";
        public const string VerticalFarmModelName = "SolarpunkVerticalFarm01";
        public const int VerticalFarmLotSize = 3;
        public const int VerticalFarmFoodPerDay = 6000;
        public const uint VerticalFarmCost = 120000;
        public const int VerticalFarmUpkeep = 8000;
        public const int VerticalFarmWorkplaces = 10;
        // Grow lights: as much as the urban hub, the largest one.
        public const int VerticalFarmElectricity = 3000;
        public const int VerticalFarmWater = 400;
        public const int VerticalFarmGarbage = 40;
        // A cargo bike round trip: beyond this, the farm supplies no hub.
        public const float VerticalFarmReach = 2000f;

        private const int PassesPerDay = 16;

        private PrefabSystem m_PrefabSystem;
        private LocalHubBuildingSystem m_HubSystem;
        private readonly HashSet<Entity> m_FarmPrefabs = new HashSet<Entity>();
        private Entity m_VerticalFarmPrefab;
        private EntityQuery m_HubQuery;
        private EntityQuery m_BuildingQuery;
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
            // Every vertical farm has workers: WorkProvider narrows the search to workplaces.
            m_BuildingQuery = GetEntityQuery(
                ComponentType.ReadOnly<Building>(),
                ComponentType.ReadOnly<WorkProvider>(),
                ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.ReadOnly<Game.Objects.Transform>(),
                ComponentType.Exclude<Destroyed>(),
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
            if (m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingPrefab), VerticalFarmName), out var farm))
                m_VerticalFarmPrefab = m_PrefabSystem.GetEntity(farm);
        }

        protected override void OnUpdate()
        {
            if (m_FarmPrefabs.Count == 0)
                return;
            using var hubs = m_HubQuery.ToEntityArray(Allocator.Temp);
            foreach (var hub in hubs)
            {
                if (m_HubSystem.IsHub(EntityManager.GetComponentData<PrefabRef>(hub).m_Prefab) && HasActiveFarm(hub))
                    Grow(hub, FoodPerDay / PassesPerDay);
            }
            SupplyFromVerticalFarms(hubs);
            if (++m_PassesSinceLog < PassesPerDay)
                return;
            if (m_GrownSinceLog > 0)
                Mod.Log.Info($"Rooftop and vertical farms: {m_GrownSinceLog} units of food grown today");
            m_GrownSinceLog = 0;
            m_PassesSinceLog = 0;
        }

        /// <summary>
        /// Each vertical farm the player has not switched off fills the nearest hub within its reach, as
        /// much as its efficiency allows: the game lowers it without power, water or staff.
        /// </summary>
        private void SupplyFromVerticalFarms(NativeArray<Entity> hubs)
        {
            if (m_VerticalFarmPrefab == Entity.Null)
                return;
            using var prefabs = m_BuildingQuery.ToComponentDataArray<PrefabRef>(Allocator.Temp);
            using var buildings = m_BuildingQuery.ToComponentDataArray<Building>(Allocator.Temp);
            using var transforms = m_BuildingQuery.ToComponentDataArray<Game.Objects.Transform>(Allocator.Temp);
            using var farms = m_BuildingQuery.ToEntityArray(Allocator.Temp);
            for (var index = 0; index < prefabs.Length; index++)
            {
                if (prefabs[index].m_Prefab != m_VerticalFarmPrefab || BuildingUtils.CheckOption(buildings[index], BuildingOption.Inactive))
                    continue;
                var position = transforms[index].m_Position;
                var nearest = Entity.Null;
                var nearestDistance = VerticalFarmReach;
                foreach (var hub in hubs)
                {
                    if (!m_HubSystem.IsHub(EntityManager.GetComponentData<PrefabRef>(hub).m_Prefab)
                        || !EntityManager.TryGetComponent<Game.Objects.Transform>(hub, out var hubTransform))
                        continue;
                    var distance = math.distance(position.xz, hubTransform.m_Position.xz);
                    if (distance < nearestDistance)
                    {
                        nearest = hub;
                        nearestDistance = distance;
                    }
                }
                if (nearest == Entity.Null)
                    continue;
                Grow(nearest, (int)(VerticalFarmFoodPerDay / PassesPerDay * EfficiencyOf(farms[index])));
            }
        }

        /// <summary>
        /// The product of the building's efficiency factors, as BuildingUtils.GetEfficiency computes it:
        /// that method cannot be called from here, one of its overloads takes a Span the mod's
        /// references do not have.
        /// </summary>
        private float EfficiencyOf(Entity building)
        {
            if (!EntityManager.HasBuffer<Efficiency>(building))
                return 1f;
            var efficiency = 1f;
            foreach (var factor in EntityManager.GetBuffer<Efficiency>(building, true))
                efficiency *= math.max(0f, factor.m_Efficiency);
            return efficiency;
        }

        /// <summary>
        /// Adds up to this much food to the hub's stock, never above the stock where the game starts
        /// exporting it by rail (StorageCompanySystem, station branch): free food must not leave the city.
        /// </summary>
        private void Grow(Entity hub, int amount)
        {
            var prefab = EntityManager.GetComponentData<PrefabRef>(hub).m_Prefab;
            var resources = EntityManager.GetBuffer<Resources>(hub);
            var limit = LocalHubBuildingSystem.StockLimitPerGood(EntityManager, prefab);
            var exportStart = (int)math.min(math.ceil(limit * 0.8f / 10000f) * 10000f, StorageCompanySystem.kStationExportStartAmount);
            var room = exportStart - EconomyUtils.GetResources(Resource.Food, resources);
            var grown = math.clamp(room, 0, amount);
            if (grown == 0)
                return;
            EconomyUtils.AddResources(Resource.Food, grown, resources);
            m_GrownSinceLog += grown;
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
    }
}

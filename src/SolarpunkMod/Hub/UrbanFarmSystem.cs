using Colossal.Entities;
using Game;
using Game.Areas;
using Game.Buildings;
using Game.City;
using Game.Common;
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
    /// Food grown in the city for the Local Hubs (plan 024, module 21). Under the Productive roofs
    /// policy, each home and shop of the district grows food by its roof area; the vertical farm, a
    /// building of its own, grows more as long as its efficiency allows. Both send it by cargo bike to
    /// the nearest hub within reach, into its stock for the shops around: food the city no longer
    /// imports by truck. Nothing is saved: without the mod, the stock simply stays as it is.
    /// </summary>
    public partial class UrbanFarmSystem : GameSystemBase
    {
        public const string Icon = "Media/Game/Resources/Vegetables.svg";

        // Balancing (Claude, 09/12/2026, to review): five storeys of growing racks.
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
        // A cargo bike round trip: beyond this, the food reaches no hub.
        public const float Reach = 2000f;

        private const int PassesPerDay = 16;

        private PrefabSystem m_PrefabSystem;
        private CitySystem m_CitySystem;
        private LocalHubBuildingSystem m_HubSystem;
        private ProductiveRoofsPolicySystem m_RoofsPolicy;
        private Entity m_VerticalFarmPrefab;
        private EntityQuery m_StorageQuery;
        private EntityQuery m_FarmQuery;
        private EntityQuery m_RoofQuery;
        private NativeList<Entity> m_Hubs;
        private NativeList<float3> m_HubPositions;
        private long m_GrownSinceLog;
        private long m_PaidSinceLog;
        private int m_PassesSinceLog;

        public override int GetUpdateInterval(SystemUpdatePhase phase) => TimeSystem.kTicksPerDay / PassesPerDay;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_CitySystem = World.GetOrCreateSystemManaged<CitySystem>();
            m_HubSystem = World.GetOrCreateSystemManaged<LocalHubBuildingSystem>();
            m_RoofsPolicy = World.GetOrCreateSystemManaged<ProductiveRoofsPolicySystem>();
            m_StorageQuery = GetEntityQuery(
                ComponentType.ReadWrite<Resources>(),
                ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.ReadOnly<Game.Objects.Transform>(),
                ComponentType.Exclude<Temp>(),
                ComponentType.Exclude<Deleted>());
            // Every vertical farm has workers: WorkProvider narrows the search to workplaces.
            m_FarmQuery = GetEntityQuery(
                ComponentType.ReadOnly<Building>(),
                ComponentType.ReadOnly<Game.Companies.WorkProvider>(),
                ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.ReadOnly<Game.Objects.Transform>(),
                ComponentType.Exclude<Destroyed>(),
                ComponentType.Exclude<Temp>(),
                ComponentType.Exclude<Deleted>());
            m_RoofQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<Building>(), ComponentType.ReadOnly<CurrentDistrict>(), ComponentType.ReadOnly<PrefabRef>(), ComponentType.ReadOnly<Game.Objects.Transform>() },
                Any = new[] { ComponentType.ReadOnly<ResidentialProperty>(), ComponentType.ReadOnly<CommercialProperty>() },
                None = new[] { ComponentType.ReadOnly<Destroyed>(), ComponentType.ReadOnly<Abandoned>(), ComponentType.ReadOnly<Temp>(), ComponentType.ReadOnly<Deleted>() },
            });
            m_Hubs = new NativeList<Entity>(8, Allocator.Persistent);
            m_HubPositions = new NativeList<float3>(8, Allocator.Persistent);
            RequireForUpdate(m_StorageQuery);
        }

        protected override void OnDestroy()
        {
            m_Hubs.Dispose();
            m_HubPositions.Dispose();
            base.OnDestroy();
        }

        protected override void OnUpdate()
        {
            if (!FindHubs())
                return;
            GrowOnRoofs();
            GrowInVerticalFarms();
            if (++m_PassesSinceLog < PassesPerDay)
                return;
            if (m_GrownSinceLog > 0 || m_PaidSinceLog > 0)
                Mod.Log.Info($"Urban farms: {m_GrownSinceLog} units of food grown today, {m_PaidSinceLog} paid for productive roofs");
            m_GrownSinceLog = 0;
            m_PaidSinceLog = 0;
            m_PassesSinceLog = 0;
        }

        private bool FindHubs()
        {
            m_Hubs.Clear();
            m_HubPositions.Clear();
            using var storages = m_StorageQuery.ToEntityArray(Allocator.Temp);
            using var prefabs = m_StorageQuery.ToComponentDataArray<PrefabRef>(Allocator.Temp);
            using var transforms = m_StorageQuery.ToComponentDataArray<Game.Objects.Transform>(Allocator.Temp);
            for (var index = 0; index < storages.Length; index++)
            {
                if (!m_HubSystem.IsHub(prefabs[index].m_Prefab))
                    continue;
                m_Hubs.Add(storages[index]);
                m_HubPositions.Add(transforms[index].m_Position);
            }
            return m_Hubs.Length > 0;
        }

        /// <summary>Each home and shop of a Productive roofs district grows food by its roof area; the city pays per building.</summary>
        private void GrowOnRoofs()
        {
            using var districts = m_RoofsPolicy.GetActiveDistricts(Allocator.Temp);
            if (districts.Count == 0)
                return;
            using var currentDistricts = m_RoofQuery.ToComponentDataArray<CurrentDistrict>(Allocator.Temp);
            using var prefabs = m_RoofQuery.ToComponentDataArray<PrefabRef>(Allocator.Temp);
            using var transforms = m_RoofQuery.ToComponentDataArray<Game.Objects.Transform>(Allocator.Temp);
            var gardens = 0;
            for (var index = 0; index < currentDistricts.Length; index++)
            {
                if (!districts.Contains(currentDistricts[index].m_District)
                    || !EntityManager.TryGetComponent<ObjectGeometryData>(prefabs[index].m_Prefab, out var geometry))
                    continue;
                gardens++;
                var hub = NearestHub(transforms[index].m_Position);
                if (hub != Entity.Null)
                    Grow(hub, (int)(geometry.m_Size.x * geometry.m_Size.z * ProductiveRoofsPolicySystem.FoodPerRoofSquareMetrePerDay / PassesPerDay));
            }
            Pay(gardens * ProductiveRoofsPolicySystem.CostPerBuildingPerDay / PassesPerDay);
        }

        /// <summary>
        /// Each vertical farm the player has not switched off fills the nearest hub within its reach, as
        /// much as its efficiency allows: the game lowers it without power, water or staff.
        /// </summary>
        private void GrowInVerticalFarms()
        {
            if (m_VerticalFarmPrefab == Entity.Null
                && m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingPrefab), VerticalFarmName), out var farm))
                m_VerticalFarmPrefab = m_PrefabSystem.GetEntity(farm);
            if (m_VerticalFarmPrefab == Entity.Null)
                return;
            using var prefabs = m_FarmQuery.ToComponentDataArray<PrefabRef>(Allocator.Temp);
            using var buildings = m_FarmQuery.ToComponentDataArray<Building>(Allocator.Temp);
            using var transforms = m_FarmQuery.ToComponentDataArray<Game.Objects.Transform>(Allocator.Temp);
            using var farms = m_FarmQuery.ToEntityArray(Allocator.Temp);
            for (var index = 0; index < prefabs.Length; index++)
            {
                if (prefabs[index].m_Prefab != m_VerticalFarmPrefab || BuildingUtils.CheckOption(buildings[index], BuildingOption.Inactive))
                    continue;
                var hub = NearestHub(transforms[index].m_Position);
                if (hub != Entity.Null)
                    Grow(hub, (int)(VerticalFarmFoodPerDay / PassesPerDay * EfficiencyOf(farms[index])));
            }
        }

        private Entity NearestHub(float3 position)
        {
            var nearest = Entity.Null;
            var nearestDistance = Reach;
            for (var index = 0; index < m_Hubs.Length; index++)
            {
                var distance = math.distance(position.xz, m_HubPositions[index].xz);
                if (distance < nearestDistance)
                {
                    nearest = m_Hubs[index];
                    nearestDistance = distance;
                }
            }
            return nearest;
        }

        /// <summary>Takes the productive roofs' upkeep from the city's money, as the game's own expenses do.</summary>
        private void Pay(int amount)
        {
            if (amount <= 0 || !EntityManager.TryGetComponent<PlayerMoney>(m_CitySystem.City, out var money))
                return;
            money.Subtract(amount);
            EntityManager.SetComponentData(m_CitySystem.City, money);
            m_PaidSinceLog += amount;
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

    }
}

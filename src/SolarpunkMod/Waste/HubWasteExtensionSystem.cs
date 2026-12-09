using System.Collections.Generic;
using Colossal.Serialization.Entities;
using Game;
using Game.Buildings;
using Game.Common;
using Game.Economy;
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
    /// The Local Hub's waste extensions (plan 022), one of each per hub size. Households within the
    /// hub's cargo bike radius bring part of their garbage: the extension takes it off their garbage,
    /// up to its daily capacity, shared in proportion to what each home holds. The neighbourhood
    /// composter turns it into compost for the gardens; the reuse centre repairs what can be and puts
    /// it back in the hub's stock as goods, which the shops around buy; the drop-off points put it in
    /// the hub's own garbage storage, which leaves by rail. Nothing is stored: without the
    /// mod, garbage simply builds up as before.
    /// </summary>
    public partial class HubWasteExtensionSystem : GameSystemBase
    {
        public sealed class Extension
        {
            public string NameSuffix;
            public int CapacityPerDay;
            public uint Cost;
            public int Upkeep;
            public string Icon;
            // Goods back in the hub's stock, one unit per GarbagePerGood units taken, in turn.
            public Resource[] Goods = { };
            public int GarbagePerGood = 1;
            // Vanilla props set beside the hub's front corner, so the extension shows (decision-009: reuse
            // the game's meshes). Side: -1 left, +1 right; offsets in metres along the side and back from the street.
            public string[] Props = { };
            public float Side = 1f;
            public float BackFromStreet;
        }

        // Balancing (Claude, 08/12/2026, reviewed by game-designer 09/12): the test city makes 520 000
        // units a day for 454 residential buildings, about 1 100 each. The composter and the reuse centre
        // each take about a twentieth of what the homes of the radius make; the reuse centre pays back in goods.
        public static readonly Extension Composter = new Extension
        {
            NameSuffix = "Composter", CapacityPerDay = 3000, Cost = 15000, Upkeep = 1000,
            Icon = ModIcons.Path("SolarpunkComposter"),
            Props = new[] { "GardenBed01WideLow", "GardenBed01WideLow", "GardenBed02WideLow" }, Side = -1f, BackFromStreet = 4f,
        };

        public static readonly Extension ReuseCentre = new Extension
        {
            NameSuffix = "ReuseCentre", CapacityPerDay = 3000, Cost = 40000, Upkeep = 3000,
            Icon = ModIcons.Path("SolarpunkReuseCentre"),
            Goods = new[] { Resource.Furniture, Resource.Textiles }, GarbagePerGood = 5,
            Props = new[] { "CratePile01", "CratePile02", "CratePile03" }, Side = 1f, BackFromStreet = 12f,
        };

        // Drop-off points (compost, glass, cardboard): households bring their sorted waste to the hub,
        // whose own garbage storage then leaves by rail like the rest. They fill no more than half of that
        // storage: a full one stops the hub's own garbage trucks (GarbageFacilityAISystem, availableSpace).
        public static readonly Extension DropOffPoints = new Extension
        {
            NameSuffix = "DropOffPoints", CapacityPerDay = 6000, Cost = 25000, Upkeep = 1500,
            Icon = ModIcons.Path("SolarpunkDropOffPoints"),
            Goods = new[] { Resource.Garbage }, GarbagePerGood = 1,
            Props = new[] { "BarrelPile01", "BarrelPile02", "BarrelPile03" }, Side = 1f, BackFromStreet = 3f,
        };

        // Deposit return (Germany's Pfand, idea 21): households bring back bottles and crates, which the hub's
        // cargo bikes already carry; washed and refilled, they go back into the hub's stock as drinks.
        public static readonly Extension DepositReturn = new Extension
        {
            NameSuffix = "DepositReturn", CapacityPerDay = 2000, Cost = 20000, Upkeep = 1500,
            Icon = ModIcons.Path("SolarpunkDepositReturn"),
            Goods = new[] { Resource.Beverages }, GarbagePerGood = 4,
            Props = new[] { "Barrel01", "Barrel01", "Barrel01" }, Side = -1f, BackFromStreet = 12f,
        };

        public static readonly Extension[] Extensions = { Composter, ReuseCentre, DropOffPoints, DepositReturn };

        private const int PassesPerDay = 16;
        private const float LotCellSize = 8f;
        // Just outside the lot, so the props never sink into the hub's model.
        private const float PropsBesideLot = 2f;
        private const float PropSpacing = 2.5f;
        // Drop-off points fill no more than this fraction (1 / share) of the hub's garbage storage.
        private const int DropOffStorageShare = 2;

        private PrefabSystem m_PrefabSystem;
        private LocalHubBuildingSystem m_HubSystem;
        private readonly Dictionary<Entity, Extension> m_ExtensionPrefabs = new Dictionary<Entity, Extension>();
        private EntityQuery m_HubQuery;
        private EntityQuery m_HomeQuery;
        private bool m_Built;
        // A day's summary in the log, like the hub's sales; in memory only.
        private readonly Dictionary<Extension, long> m_TakenSinceLog = new Dictionary<Extension, long>();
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

        /// <summary>One extension for one hub size, offered in the hub's extension panel.</summary>
        public static BuildingExtensionPrefab Build(PrefabSystem prefabSystem, BuildingPrefab hub, Extension extension)
        {
            var prefab = HubExtensionBuilder.Build(hub, extension.NameSuffix, extension.Cost, extension.Upkeep, extension.Icon);
            var props = new List<ObjectSubObjectInfo>();
            var x = extension.Side * (hub.m_LotWidth * LotCellSize / 2f + PropsBesideLot);
            for (var index = 0; index < extension.Props.Length; index++)
            {
                if (!prefabSystem.TryGetPrefab(new PrefabID(nameof(StaticObjectPrefab), extension.Props[index]), out var prop))
                {
                    Mod.Log.Warn($"{prefab.name}: no prop {extension.Props[index]}, left out");
                    continue;
                }
                props.Add(new ObjectSubObjectInfo
                {
                    m_Object = (ObjectPrefab)prop,
                    m_Position = new float3(x, 0f, hub.m_LotDepth * LotCellSize / 2f - extension.BackFromStreet - index * PropSpacing),
                    m_Rotation = quaternion.identity,
                    m_ParentMesh = -1,
                });
            }
            if (props.Count > 0)
                prefab.AddComponent<ObjectSubObjects>().m_SubObjects = props.ToArray();
            return prefab;
        }

        protected override void OnGameLoaded(Context serializationContext)
        {
            base.OnGameLoaded(serializationContext);
            if (m_Built)
                return;
            m_Built = true;
            foreach (var size in LocalHubBuildingSystem.Sizes)
            {
                foreach (var extension in Extensions)
                {
                    if (m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingExtensionPrefab), size.PrefabName + extension.NameSuffix), out var prefab))
                        m_ExtensionPrefabs[m_PrefabSystem.GetEntity(prefab)] = extension;
                }
            }
        }

        protected override void OnUpdate()
        {
            if (m_ExtensionPrefabs.Count == 0)
                return;
            var radius = LocalHubBuildingSystem.CargoBikeRadius;
            using var hubs = m_HubQuery.ToEntityArray(Allocator.Temp);
            NativeArray<Entity> homes = default;
            NativeArray<Transform> homeTransforms = default;
            try
            {
                foreach (var hub in hubs)
                {
                    if (!m_HubSystem.IsHub(EntityManager.GetComponentData<PrefabRef>(hub).m_Prefab))
                        continue;
                    foreach (var extension in ActiveExtensions(hub))
                    {
                        if (!homes.IsCreated)
                        {
                            homes = m_HomeQuery.ToEntityArray(Allocator.Temp);
                            homeTransforms = m_HomeQuery.ToComponentDataArray<Transform>(Allocator.Temp);
                        }
                        var taken = TakeGarbage(EntityManager.GetComponentData<Transform>(hub).m_Position, radius,
                            Budget(hub, extension), homes, homeTransforms);
                        StockGoods(hub, extension, taken);
                        m_TakenSinceLog[extension] = m_TakenSinceLog.TryGetValue(extension, out var before) ? before + taken : taken;
                    }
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
            foreach (var taken in m_TakenSinceLog)
            {
                if (taken.Value > 0)
                    Mod.Log.Info($"Hub {taken.Key.NameSuffix}s: {taken.Value} units of garbage taken today");
            }
            m_TakenSinceLog.Clear();
            m_PassesSinceLog = 0;
        }

        private List<Extension> ActiveExtensions(Entity hub)
        {
            var active = new List<Extension>();
            foreach (var installed in EntityManager.GetBuffer<InstalledUpgrade>(hub, true))
            {
                if (!BuildingUtils.CheckOption(installed, BuildingOption.Inactive)
                    && m_ExtensionPrefabs.TryGetValue(EntityManager.GetComponentData<PrefabRef>(installed.m_Upgrade).m_Prefab, out var extension))
                    active.Add(extension);
            }
            return active;
        }

        /// <summary>
        /// A pass's share of the daily capacity, no more than the hub's stock can take back as goods: what is
        /// taken off the homes is never lost.
        /// </summary>
        private int Budget(Entity hub, Extension extension)
        {
            var budget = extension.CapacityPerDay / PassesPerDay;
            if (extension.Goods.Length == 0)
                return budget;
            if (!EntityManager.HasBuffer<Resources>(hub))
                return 0;
            var resources = EntityManager.GetBuffer<Resources>(hub, true);
            long room = 0;
            foreach (var resource in extension.Goods)
                room += Room(hub, resource, resources);
            return (int)math.clamp(room * extension.GarbagePerGood, 0, budget);
        }

        /// <summary>
        /// Free stock for one good. Garbage fills no more than a share of the hub's garbage storage (the hub's
        /// extensions add none: the prefab's capacity is the hub's).
        /// </summary>
        private int Room(Entity hub, Resource resource, DynamicBuffer<Resources> resources)
        {
            var prefab = EntityManager.GetComponentData<PrefabRef>(hub).m_Prefab;
            var limit = LocalHubBuildingSystem.StockLimitPerGood(EntityManager, prefab);
            if (resource == Resource.Garbage)
            {
                if (!EntityManager.HasComponent<GarbageFacilityData>(prefab))
                    return 0;
                limit = math.min(limit, EntityManager.GetComponentData<GarbageFacilityData>(prefab).m_GarbageCapacity / DropOffStorageShare);
            }
            return math.max(0, limit - EconomyUtils.GetResources(resource, resources));
        }

        /// <summary>The goods made of what was taken, shared evenly between the extension's goods.</summary>
        private void StockGoods(Entity hub, Extension extension, long taken)
        {
            if (extension.Goods.Length == 0 || !EntityManager.HasBuffer<Resources>(hub))
                return;
            var resources = EntityManager.GetBuffer<Resources>(hub);
            var remaining = (int)(taken / extension.GarbagePerGood);
            for (var index = 0; index < extension.Goods.Length && remaining > 0; index++)
            {
                var resource = extension.Goods[index];
                var share = (remaining + extension.Goods.Length - index - 1) / (extension.Goods.Length - index);
                var goods = math.min(share, Room(hub, resource, resources));
                EconomyUtils.AddResources(resource, goods, resources);
                remaining -= goods;
            }
            // A good short of room leaves its share to the others: the budget fits the total room.
            foreach (var resource in extension.Goods)
            {
                var goods = math.min(remaining, Room(hub, resource, resources));
                EconomyUtils.AddResources(resource, goods, resources);
                remaining -= goods;
            }
        }

        /// <summary>Takes up to a pass's budget off the homes around one hub; returns what it took.</summary>
        private long TakeGarbage(float3 hubPosition, float radius, int budget, NativeArray<Entity> homes, NativeArray<Transform> homeTransforms)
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
            long taken = 0;
            if (total > 0)
            {
                var share = math.min(1f, budget / (float)total);
                foreach (var index in nearby)
                {
                    var producer = EntityManager.GetComponentData<GarbageProducer>(homes[index]);
                    var homeTaken = math.min(producer.m_Garbage, (int)math.round(producer.m_Garbage * share));
                    producer.m_Garbage -= homeTaken;
                    taken += homeTaken;
                    EntityManager.SetComponentData(homes[index], producer);
                }
            }
            nearby.Dispose();
            return taken;
        }
    }
}

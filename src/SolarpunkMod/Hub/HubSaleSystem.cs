using System.Collections.Generic;
using Colossal.Entities;
using Game;
using Game.Buildings;
using Game.Citizens;
using Game.Common;
using Game.Companies;
using Game.Economy;
using Game.Objects;
using Game.Pathfind;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using Game.Vehicles;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// Shops near a Local Hub buy from the hub while it has the goods. The game would sell them the
    /// hub's goods by truck only, so HubNoTruckSaleSystem takes hubs out of its seller search and this
    /// system makes the sale itself, the way ResourceBuyerSystem does with a storage seller, before the
    /// game starts looking for a seller: the shop pays, then fetches the goods with a real vehicle.
    /// Small vehicles replace the game's truck: closest, the hub sends the goods on cargo bikes, several
    /// to an order if needed (what they cannot carry is not sold: the shop orders it again later,
    /// smaller and more often); a bit farther, the shop's own van fetches them.
    /// A shop of the radius whose hub is short of a good it stores waits for it, a game day at most,
    /// five in a car-free district when the hub has its freight quay (ShouldWait); anything else (no hub in range, goods the hub does not store) is left to the game.
    /// </summary>
    public partial class HubSaleSystem : GameSystemBase
    {
        private const int TripPriority = 128;
        // One game day: how long a shop of the radius waits for its hub before buying elsewhere (plan 016).
        private const uint WaitForHubFrames = 262144;
        // Plan 023: in a car-free district, five game days, if the hub has a freight quay to be supplied by.
        private const uint CarFreeWaitForHubFrames = 5 * WaitForHubFrames;

        private LocalHubBuildingSystem m_BuildingSystem;
        private Policies.CarFreeDistrictPolicySystem m_CarFreePolicySystem;
        private Policies.NightDeliveryPolicySystem m_NightDeliveryPolicySystem;
        private TimeSystem m_TimeSystem;
        private PrefabSystem m_PrefabSystem;
        private readonly HashSet<Entity> m_FreightQuayPrefabs = new HashSet<Entity>();
        private ResourceSystem m_ResourceSystem;
        private SimulationSystem m_SimulationSystem;
        private HubDeliveryVehicles m_DeliveryVehicles;
        private EntityQuery m_HubQuery;
        private EntityQuery m_BuyerQuery;

        private ComponentLookup<Game.Vehicles.DeliveryTruck> m_DeliveryTruckLookup;
        private BufferLookup<GuestVehicle> m_GuestVehicleLookup;
        private BufferLookup<LayoutElement> m_LayoutElementLookup;
        private ComponentLookup<ResourceData> m_ResourceDataLookup;
        private ComponentLookup<PrefabRef> m_PrefabRefLookup;
        private ComponentLookup<StorageCompanyData> m_StorageCompanyDataLookup;

        private readonly List<Entity> m_Hubs = new List<Entity>();
        // Goods already sold this pass, not yet loaded on a vehicle the game can count.
        private readonly Dictionary<(Entity hub, Resource resource), int> m_SoldThisPass = new Dictionary<(Entity, Resource), int>();
        private readonly List<(DeliveryTruckSelectItem bike, int load)> m_CargoBikePlan = new List<(DeliveryTruckSelectItem, int)>();
        private int m_SalesSinceLog;
        private int m_SmallVehicleSalesSinceLog;
        // Since the city was loaded, in memory only: the hub's panel section reads them.
        private readonly Dictionary<Entity, HubSaleCount> m_SaleCounts = new Dictionary<Entity, HubSaleCount>();
        // Plan 016: since when a hub has had too little of a good for the shops of its radius, in memory only.
        private readonly Dictionary<(Entity hub, Resource resource), uint> m_ShortSince = new Dictionary<(Entity, Resource), uint>();
        private readonly List<(Entity hub, Resource resource)> m_GoneHubShortages = new List<(Entity, Resource)>();
        private readonly HashSet<Entity> m_ShortHubs = new HashSet<Entity>();
        // The panel stops showing a shortage once a tonne is back in stock, before a shop buys it again. Only a
        // sale ends the shortage itself: a hub restocked a drop at a time would otherwise restart the shops' wait
        // at every pass, and they would never buy elsewhere.
        private const int RestockedAmount = 1000;
        private int m_WaitsSinceLog;
        private int m_FallbacksSinceLog;

        public HubDeliveryVehicles DeliveryVehicles => m_DeliveryVehicles;

        /// <summary>Sales of one hub since the city was loaded; zero for a hub that sold nothing yet.</summary>
        public HubSaleCount SaleCountOf(Entity hub) => m_SaleCounts.TryGetValue(hub, out var count) ? count : default;

        /// <summary>Hubs of the city now, even before this system's first pass (it waits for a buyer).</summary>
        public int CountHubs()
        {
            FindHubs();
            return m_Hubs.Count;
        }

        /// <summary>Sales of every hub since the city was loaded.</summary>
        public HubSaleCount CitySaleCount()
        {
            var total = default(HubSaleCount);
            foreach (var count in m_SaleCounts.Values)
                total = total.Plus(count);
            return total;
        }

        /// <summary>Hubs short of at least one good for their shops.</summary>
        public int ShortHubCount()
        {
            m_ShortHubs.Clear();
            foreach (var (hub, _) in m_ShortSince.Keys)
                m_ShortHubs.Add(hub);
            return m_ShortHubs.Count;
        }

        /// <summary>The goods this hub is short of for its shops, as ShouldWait found them.</summary>
        public void ShortResourcesOf(Entity hub, List<Resource> shortResources)
        {
            if (!EntityManager.TryGetBuffer<Game.Economy.Resources>(hub, true, out var stock))
                return;
            foreach (var (shortHub, resource) in m_ShortSince.Keys)
            {
                if (shortHub == hub && EconomyUtils.GetResources(resource, stock) < RestockedAmount)
                    shortResources.Add(resource);
            }
        }

        // Ordered just before ResourceBuyerSystem, it inherits its pass: it sees every new buyer the game would.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 16;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_BuildingSystem = World.GetOrCreateSystemManaged<LocalHubBuildingSystem>();
            m_ResourceSystem = World.GetOrCreateSystemManaged<ResourceSystem>();
            m_SimulationSystem = World.GetOrCreateSystemManaged<SimulationSystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_CarFreePolicySystem = World.GetOrCreateSystemManaged<Policies.CarFreeDistrictPolicySystem>();
            m_NightDeliveryPolicySystem = World.GetOrCreateSystemManaged<Policies.NightDeliveryPolicySystem>();
            m_TimeSystem = World.GetOrCreateSystemManaged<TimeSystem>();
            m_DeliveryVehicles = new HubDeliveryVehicles(this);
            m_HubQuery = GetEntityQuery(
                ComponentType.ReadOnly<Building>(),
                ComponentType.ReadOnly<Game.Companies.StorageCompany>(),
                ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.Exclude<Deleted>(),
                ComponentType.Exclude<Temp>());
            // Shops that just decided to buy: the game has not started looking for a seller yet.
            m_BuyerQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<ResourceBuyer>(),
                    ComponentType.ReadOnly<TripNeeded>(),
                    ComponentType.ReadOnly<ServiceAvailable>(),
                    ComponentType.ReadOnly<BuyingCompany>(),
                    ComponentType.ReadOnly<PropertyRenter>(),
                    ComponentType.ReadOnly<Game.Economy.Resources>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<PathInformation>(),
                    ComponentType.ReadOnly<TravelPurpose>(),
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Temp>(),
                },
            });
            m_DeliveryTruckLookup = GetComponentLookup<Game.Vehicles.DeliveryTruck>(true);
            m_GuestVehicleLookup = GetBufferLookup<GuestVehicle>(true);
            m_LayoutElementLookup = GetBufferLookup<LayoutElement>(true);
            m_ResourceDataLookup = GetComponentLookup<ResourceData>(true);
            m_PrefabRefLookup = GetComponentLookup<PrefabRef>(true);
            m_StorageCompanyDataLookup = GetComponentLookup<StorageCompanyData>(true);
            RequireForUpdate(m_HubQuery);
            RequireForUpdate(m_BuyerQuery);
        }

        protected override void OnGameLoadingComplete(Colossal.Serialization.Entities.Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            // Counted per city: an entity index of the city before may be reused by this one.
            m_SaleCounts.Clear();
            m_ShortSince.Clear();
            if (mode.IsGame())
                m_DeliveryVehicles.Refresh();
        }

        protected override void OnUpdate()
        {
            if (!m_BuildingSystem.AnyHub || !FindHubs())
                return;

            // Stock, trucks and money below are written by simulation jobs.
            CompleteDependency();
            m_DeliveryTruckLookup.Update(this);
            m_GuestVehicleLookup.Update(this);
            m_LayoutElementLookup.Update(this);
            m_ResourceDataLookup.Update(this);
            m_PrefabRefLookup.Update(this);
            m_StorageCompanyDataLookup.Update(this);
            m_SoldThisPass.Clear();
            EndGoneHubShortages();

            var resourcePrefabs = m_ResourceSystem.GetPrefabs();
            var smallVehicleRadius = Mod.Settings.HubSmallVehicleRadius;
            var cargoBikeRadius = LocalHubBuildingSystem.CargoBikeRadius;
            var maxCargoBikes = Mod.Settings.HubMaxCargoBikesPerOrder;
            var random = new Unity.Mathematics.Random(math.max(1u, m_SimulationSystem.frameIndex));
            var commandBuffer = new EntityCommandBuffer(Allocator.Temp);

            using var carFreeDistricts = m_CarFreePolicySystem.GetActiveDistricts(Allocator.Temp);
            // By day, the shops of night-delivery districts wait for the night (they ask again later).
            using var dayQuietDistricts = Policies.NightDeliveryPolicySystem.IsNight(m_TimeSystem.normalizedTime)
                ? new NativeHashSet<Entity>(0, Allocator.Temp)
                : m_NightDeliveryPolicySystem.GetActiveDistricts(Allocator.Temp);
            using var buyers = m_BuyerQuery.ToEntityArray(Allocator.Temp);
            foreach (var buyer in buyers)
            {
                var request = EntityManager.GetComponentData<ResourceBuyer>(buyer);
                var resource = request.m_ResourceNeeded;
                // A station only sells imports, and weightless goods never travel.
                if ((request.m_Flags & SetupTargetFlags.Import) == 0)
                    continue;
                var weight = EconomyUtils.GetWeight(resource, resourcePrefabs, ref m_ResourceDataLookup);
                if (weight == 0f)
                    continue;

                // The game charges the payer, which is the shop itself for a company purchase.
                var payer = request.m_Payer != Entity.Null ? request.m_Payer : buyer;
                if (!EntityManager.HasBuffer<Game.Economy.Resources>(payer))
                    continue;

                var property = EntityManager.GetComponentData<PropertyRenter>(buyer).m_Property;
                if (!EntityManager.TryGetComponent<Game.Objects.Transform>(property, out var shopTransform))
                    continue;
                if (!dayQuietDistricts.IsEmpty && EntityManager.HasComponent<CommercialCompany>(buyer)
                    && EntityManager.TryGetComponent<Game.Areas.CurrentDistrict>(property, out var quietDistrict)
                    && dayQuietDistricts.Contains(quietDistrict.m_District))
                {
                    commandBuffer.RemoveComponent<ResourceBuyer>(buyer);
                    continue;
                }
                if (!TryPickHub(resource, request.m_AmountNeeded, shopTransform.m_Position, smallVehicleRadius, out var hub, out var available, out var distance))
                {
                    var carFree = EntityManager.TryGetComponent<Game.Areas.CurrentDistrict>(property, out var district)
                        && carFreeDistricts.Contains(district.m_District);
                    if (EntityManager.HasComponent<CommercialCompany>(buyer) && ShouldWait(resource, shopTransform.m_Position, smallVehicleRadius, carFree))
                        commandBuffer.RemoveComponent<ResourceBuyer>(buyer);
                    continue;
                }

                var amount = math.min(request.m_AmountNeeded, available);
                if (distance <= cargoBikeRadius && m_DeliveryVehicles.AnyCargoBike)
                {
                    var carried = m_DeliveryVehicles.PlanCargoBikes(resource, amount, maxCargoBikes, m_CargoBikePlan);
                    if (carried > 0)
                    {
                        SellByCargoBikes(commandBuffer, ref random, buyer, payer, hub, resource, carried, weight, distance, resourcePrefabs);
                        continue;
                    }
                }

                var van = default(DeliveryTruckSelectItem);
                var useVan = m_DeliveryVehicles.TryPickVan(resource, amount, out van);
                if (useVan)
                    amount = math.min(amount, van.m_Capacity);

                Sell(payer, hub, resource, amount, weight, distance, resourcePrefabs);
                // A vehicle loads the goods at the hub later: until then they only count as sold this pass.
                m_SoldThisPass.TryGetValue((hub, resource), out var sold);
                m_SoldThisPass[(hub, resource)] = sold + amount;

                commandBuffer.RemoveComponent<ResourceBuyer>(buyer);
                AddCurrentTrading(commandBuffer, buyer).Add(Trading(resource, amount));

                if (!EntityManager.HasComponent<Target>(buyer))
                    commandBuffer.AddComponent(buyer, new Target { m_Target = hub });

                if (useVan)
                {
                    m_DeliveryVehicles.SendToHub(commandBuffer, ref random, van, resource, amount, shopTransform, property, buyer, hub);
                    m_SmallVehicleSalesSinceLog++;
                    CountSale(hub, resource, HubSaleCount.Kind.SmallVehicle);
                }
                else
                {
                    CountSale(hub, resource, HubSaleCount.Kind.ShopTrip);
                    commandBuffer.AppendToBuffer(buyer, new TripNeeded
                    {
                        m_TargetAgent = hub,
                        m_Purpose = Game.Citizens.Purpose.CompanyShopping,
                        m_Data = amount,
                        m_Resource = resource,
                        m_Priority = TripPriority,
                    });
                }
                m_SalesSinceLog++;
            }

            commandBuffer.Playback(EntityManager);
            commandBuffer.Dispose();

            if (m_SalesSinceLog >= 20)
            {
                Mod.Log.Info($"Local Hub: {m_SalesSinceLog} sales to shops, {m_SmallVehicleSalesSinceLog} fetched by small vehicle");
                m_SalesSinceLog = 0;
                m_SmallVehicleSalesSinceLog = 0;
            }
            if (m_WaitsSinceLog + m_FallbacksSinceLog >= 50)
            {
                Mod.Log.Info($"Local Hub: {m_WaitsSinceLog} shop purchases waiting for the hub, {m_FallbacksSinceLog} bought elsewhere after a day without it");
                m_WaitsSinceLog = 0;
                m_FallbacksSinceLog = 0;
            }
        }

        /// <summary>
        /// One sale, delivered by the planned cargo bikes: the goods leave the hub now, and each bike
        /// gets its own trading line, which the game clears when that bike delivers (matched by amount).
        /// </summary>
        private void SellByCargoBikes(EntityCommandBuffer commandBuffer, ref Unity.Mathematics.Random random, Entity buyer, Entity payer,
            Entity hub, Resource resource, int amount, float weight, float distance, ResourcePrefabs resourcePrefabs)
        {
            Sell(payer, hub, resource, amount, weight, distance, resourcePrefabs);
            EconomyUtils.AddResources(resource, -amount, EntityManager.GetBuffer<Game.Economy.Resources>(hub));

            commandBuffer.RemoveComponent<ResourceBuyer>(buyer);
            var trading = AddCurrentTrading(commandBuffer, buyer);
            var hubTransform = EntityManager.GetComponentData<Game.Objects.Transform>(hub);
            foreach (var (bike, load) in m_CargoBikePlan)
            {
                trading.Add(Trading(resource, load));
                m_DeliveryVehicles.SendFromHub(commandBuffer, ref random, bike, resource, load, hubTransform, hub, buyer);
            }
            m_SmallVehicleSalesSinceLog++;
            m_SalesSinceLog++;
            CountSale(hub, resource, HubSaleCount.Kind.CargoBike);
        }

        private void EndGoneHubShortages()
        {
            m_GoneHubShortages.Clear();
            foreach (var key in m_ShortSince.Keys)
            {
                if (!EntityManager.HasBuffer<Game.Economy.Resources>(key.hub))
                    m_GoneHubShortages.Add(key);
            }
            foreach (var key in m_GoneHubShortages)
                m_ShortSince.Remove(key);
        }

        /// <summary>A sale also ends the hub's shortage of that good.</summary>
        private void CountSale(Entity hub, Resource resource, HubSaleCount.Kind kind)
        {
            m_ShortSince.Remove((hub, resource));
            Count(hub, kind);
        }

        private void Count(Entity hub, HubSaleCount.Kind kind)
        {
            m_SaleCounts.TryGetValue(hub, out var count);
            m_SaleCounts[hub] = count.With(kind);
        }

        /// <summary>Replaces the shop's trading lines, as ResourceBuyerSystem does when it sets up a purchase.</summary>
        private DynamicBuffer<CurrentTrading> AddCurrentTrading(EntityCommandBuffer commandBuffer, Entity buyer) =>
            EntityManager.HasBuffer<CurrentTrading>(buyer)
                ? commandBuffer.SetBuffer<CurrentTrading>(buyer)
                : commandBuffer.AddBuffer<CurrentTrading>(buyer);

        private CurrentTrading Trading(Resource resource, int amount) => new CurrentTrading
        {
            m_TradingResource = resource,
            m_TradingResourceAmount = amount,
            m_OutsideConnectionType = OutsideConnectionTransferType.None,
            m_TradingStartFrameIndex = m_SimulationSystem.frameIndex,
        };

        /// <summary>
        /// Plan 016, step 2: a shop of a hub's radius waits for the hub rather than buy elsewhere by truck,
        /// when the nearest hub storing the good has too little of it. Its request is dropped, as the game
        /// drops one with no seller, and the shop asks again at its own pace. After a game day without a
        /// sale of that good by that hub, the shop buys as the game would: a hub never supplied, or empty
        /// for a day, no longer holds its shops back. Plan 023: in a car-free district the shop waits five
        /// days if the hub has a freight quay (a hub without one is never supplied); after that, a truck may
        /// still come in, as the car-free rule is a cost, not a wall.
        /// </summary>
        private bool ShouldWait(Resource resource, float3 shopPosition, float radius, bool carFree)
        {
            var hub = Entity.Null;
            var nearest = radius;
            foreach (var candidate in m_Hubs)
            {
                var candidateDistance = math.distance(shopPosition, EntityManager.GetComponentData<Game.Objects.Transform>(candidate).m_Position);
                if (candidateDistance <= nearest && Stores(candidate, resource))
                {
                    hub = candidate;
                    nearest = candidateDistance;
                }
            }
            if (hub == Entity.Null)
                return false;

            var now = m_SimulationSystem.frameIndex;
            if (!m_ShortSince.TryGetValue((hub, resource), out var since))
                m_ShortSince[(hub, resource)] = since = now;
            var wait = carFree && HasFreightQuay(hub) ? CarFreeWaitForHubFrames : WaitForHubFrames;
            if (now - since < wait)
            {
                m_WaitsSinceLog++;
                Count(hub, HubSaleCount.Kind.ShopWaited);
                return true;
            }
            m_FallbacksSinceLog++;
            Count(hub, HubSaleCount.Kind.BoughtElsewhere);
            return false;
        }

        private bool HasFreightQuay(Entity hub)
        {
            if (m_FreightQuayPrefabs.Count == 0)
            {
                // The quay prefabs exist once the hubs are built, at the first game preload.
                foreach (var size in LocalHubBuildingSystem.Sizes)
                {
                    // A cargo tram quay supplies the hub as well as a rail quay.
                    foreach (var quayName in new[] { size.QuayPrefabName, size.PrefabName + LocalHubBuildingSystem.CargoTramQuaySuffix })
                    {
                        if (m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingExtensionPrefab), quayName), out var quay))
                            m_FreightQuayPrefabs.Add(m_PrefabSystem.GetEntity(quay));
                    }
                }
            }
            if (!EntityManager.TryGetBuffer<InstalledUpgrade>(hub, true, out var upgrades))
                return false;
            foreach (var upgrade in upgrades)
            {
                if (!BuildingUtils.CheckOption(upgrade, BuildingOption.Inactive)
                    && m_FreightQuayPrefabs.Contains(EntityManager.GetComponentData<PrefabRef>(upgrade.m_Upgrade).m_Prefab))
                    return true;
            }
            return false;
        }

        /// <summary>The list is kept from pass to pass, emptied rather than reallocated.</summary>
        private bool FindHubs()
        {
            m_Hubs.Clear();
            using var buildings = m_HubQuery.ToEntityArray(Allocator.Temp);
            foreach (var building in buildings)
            {
                if (m_BuildingSystem.IsHub(EntityManager.GetComponentData<PrefabRef>(building).m_Prefab))
                    m_Hubs.Add(building);
            }
            return m_Hubs.Count > 0;
        }

        /// <summary>
        /// The nearest hub within the radius that can serve at least half the request, as the game asks
        /// of any seller (ResourceBuyerSystem.ProcessResourceBuyer), net of goods already promised to
        /// vehicles on their way.
        /// </summary>
        private bool TryPickHub(Resource resource, int amountNeeded, float3 shopPosition, float radius,
            out Entity hub, out int available, out float distance)
        {
            hub = Entity.Null;
            available = 0;
            distance = radius;
            foreach (var candidate in m_Hubs)
            {
                var candidateDistance = math.distance(shopPosition, EntityManager.GetComponentData<Game.Objects.Transform>(candidate).m_Position);
                if (candidateDistance > distance || !Stores(candidate, resource))
                    continue;

                m_SoldThisPass.TryGetValue((candidate, resource), out var sold);
                var stock = EconomyUtils.GetResources(resource, EntityManager.GetBuffer<Game.Economy.Resources>(candidate, true))
                    - VehicleUtils.GetAllBuyingResourcesTrucks(candidate, resource, ref m_DeliveryTruckLookup, ref m_GuestVehicleLookup, ref m_LayoutElementLookup)
                    - sold;
                if (stock < math.max(amountNeeded / 2, 1))
                    continue;

                hub = candidate;
                available = stock;
                distance = candidateDistance;
            }
            return hub != Entity.Null;
        }

        private bool Stores(Entity hub, Resource resource)
        {
            var data = m_StorageCompanyDataLookup[m_PrefabRefLookup[hub].m_Prefab];
            if (EntityManager.HasBuffer<InstalledUpgrade>(hub))
                UpgradeUtils.CombineStats(ref data, EntityManager.GetBuffer<InstalledUpgrade>(hub, true), ref m_PrefabRefLookup, ref m_StorageCompanyDataLookup);
            return (data.m_StoredResources & resource) != Resource.NoResource;
        }

        /// <summary>
        /// The money side of a sale by a storage seller, as ResourceBuyerSystem.BuyJob does it: the shop
        /// pays the industrial price plus the hub's trade cost, both trade costs are updated, and the
        /// goods themselves leave the hub only when the vehicle loads them.
        /// </summary>
        private void Sell(Entity buyer, Entity hub, Resource resource, int amount, float weight, float distance, ResourcePrefabs resourcePrefabs)
        {
            var price = EconomyUtils.GetIndustrialPrice(resource, resourcePrefabs, ref m_ResourceDataLookup) * amount;
            if (EntityManager.TryGetBuffer<TradeCost>(hub, false, out var hubCosts))
            {
                var hubCost = EconomyUtils.GetTradeCost(resource, hubCosts);
                price += amount * hubCost.m_BuyCost;
                var transportCost = (float)EconomyUtils.GetTransportCost(distance, resource, amount, weight) / (1f + amount);
                var buyerHasCosts = EntityManager.TryGetBuffer<TradeCost>(buyer, false, out var buyerCosts);
                var buyerCost = buyerHasCosts ? EconomyUtils.GetTradeCost(resource, buyerCosts) : default;

                hubCost.m_SellCost = math.lerp(hubCost.m_SellCost, transportCost + buyerCost.m_SellCost, 0.5f);
                EconomyUtils.SetTradeCost(resource, hubCost, hubCosts, keepLastTime: true);

                if (buyerHasCosts)
                {
                    var deliveredCost = transportCost + hubCost.m_BuyCost;
                    buyerCost.m_BuyCost = deliveredCost < buyerCost.m_BuyCost
                        ? deliveredCost
                        : math.lerp(buyerCost.m_BuyCost, deliveredCost, 0.5f);
                    EconomyUtils.SetTradeCost(resource, buyerCost, buyerCosts, keepLastTime: true);
                }
            }

            EconomyUtils.AddResources(Resource.Money, -Mathf.RoundToInt(price), EntityManager.GetBuffer<Game.Economy.Resources>(buyer));

            if (EntityManager.TryGetComponent<BuyingCompany>(buyer, out var buyingCompany))
            {
                buyingCompany.m_LastTradePartner = hub;
                EntityManager.SetComponentData(buyer, buyingCompany);
            }

            if (EntityManager.TryGetComponent<CompanyStatisticData>(hub, out var hubStatistics))
            {
                hubStatistics.m_CurrentNumberOfCustomers++;
                EntityManager.SetComponentData(hub, hubStatistics);
            }
            if (EntityManager.TryGetComponent<CompanyStatisticData>(buyer, out var buyerStatistics))
            {
                buyerStatistics.m_CurrentCostOfBuyingResources += math.abs((int)price);
                EntityManager.SetComponentData(buyer, buyerStatistics);
            }
        }
    }
}

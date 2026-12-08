using Colossal.Entities;
using Game;
using Game.Common;
using Game.Companies;
using Game.Pathfind;
using Game.Prefabs;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// A Local Hub never sells by truck (plan 016). The game counts any cargo station with stock as a
    /// seller (ResourcePathfindSetup.SetupResourceSellerJob, Import flag) and accepts it once it has a
    /// PropertyRenter (ResourceBuyerSystem.cs:593-605), which the hub has so trains can serve it: any
    /// company of the city could send its delivery van to buy at the hub. The hub sells to its own
    /// neighbourhood by bike or small vehicle (HubSaleSystem), before any search. Here, once the game
    /// found a seller and before it pays (ResourceBuyerSystem), a purchase whose seller is a hub is
    /// dropped as the game drops one with a stale seller (ResourceBuyerSystem.cs:704-705): the request
    /// and its path are removed, nothing was paid yet, and the company asks again at its own pace.
    /// Structural changes on a few entities, on the main thread, every frame: a command buffer would
    /// play back after ResourceBuyerSystem has paid. Nothing is saved.
    /// </summary>
    public partial class HubNoTruckSaleSystem : GameSystemBase
    {
        private LocalHubBuildingSystem m_HubBuildingSystem;
        private EntityQuery m_FoundSellerQuery;
        private int m_Dropped;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_HubBuildingSystem = World.GetOrCreateSystemManaged<LocalHubBuildingSystem>();
            m_FoundSellerQuery = GetEntityQuery(
                ComponentType.ReadOnly<ResourceBuyer>(),
                ComponentType.ReadOnly<PathInformation>(),
                ComponentType.Exclude<Deleted>(),
                ComponentType.Exclude<Temp>());
            RequireForUpdate(m_FoundSellerQuery);
        }

        protected override void OnUpdate()
        {
            if (!m_HubBuildingSystem.AnyHub)
                return;

            using var buyers = m_FoundSellerQuery.ToEntityArray(Allocator.Temp);
            foreach (var buyer in buyers)
            {
                var path = EntityManager.GetComponentData<PathInformation>(buyer);
                if ((path.m_State & PathFlags.Pending) != 0
                    || !EntityManager.TryGetComponent<PrefabRef>(path.m_Destination, out var sellerPrefab)
                    || !m_HubBuildingSystem.IsHub(sellerPrefab.m_Prefab))
                    continue;
                EntityManager.RemoveComponent<ResourceBuyer>(buyer);
                EntityManager.RemoveComponent<PathInformation>(buyer);
                EntityManager.RemoveComponent<PathElement>(buyer);
                if (m_Dropped++ % 50 == 0)
                    Mod.Log.Info($"Local Hub: {m_Dropped} truck purchases at a hub dropped");
            }
        }
    }
}

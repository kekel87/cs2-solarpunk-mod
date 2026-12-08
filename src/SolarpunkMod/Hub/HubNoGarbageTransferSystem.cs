using Colossal.Entities;
using Game;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// Keeps the hub's garbage off the roads (plan 013). The hub is a garbage facility, so the game
    /// pairs it with other facilities that have trucks, both ways: they fetch its garbage or bring
    /// theirs (GarbageTransferDispatchSystem). The hub only takes its own trucks' garbage and sends it
    /// on by train, so its accept and deliver priorities are zeroed before each dispatch: other
    /// facilities look for a partner by these (GarbagePathfindSetup.SetupGarbageTransferJob) and skip
    /// it, and the dispatch rejects and deletes the hub's own transfer requests itself
    /// (GarbageTransferDispatchSystem.ValidateTarget). A plain component write, nothing structural.
    /// </summary>
    public partial class HubNoGarbageTransferSystem : GameSystemBase
    {
        private LocalHubBuildingSystem m_HubBuildingSystem;
        private EntityQuery m_HubQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_HubBuildingSystem = World.GetOrCreateSystemManaged<LocalHubBuildingSystem>();
            m_HubQuery = new EntityQueryBuilder(Unity.Collections.Allocator.Temp)
                .WithAllRW<Game.Buildings.GarbageFacility>()
                .WithAll<Game.Buildings.CargoTransportStation, PrefabRef>()
                .WithNone<Game.Tools.Temp, Game.Common.Deleted>()
                .Build(this);
            RequireForUpdate(m_HubQuery);
        }

        protected override void OnUpdate()
        {
            if (!m_HubBuildingSystem.AnyHub)
                return;

            using var facilities = m_HubQuery.ToEntityArray(Allocator.Temp);
            foreach (var facility in facilities)
            {
                if (!EntityManager.TryGetComponent<PrefabRef>(facility, out var prefabRef) || !m_HubBuildingSystem.IsHub(prefabRef.m_Prefab))
                    continue;
                var garbageFacility = EntityManager.GetComponentData<Game.Buildings.GarbageFacility>(facility);
                if (garbageFacility.m_AcceptGarbagePriority == 0f && garbageFacility.m_DeliverGarbagePriority == 0f)
                    continue;
                garbageFacility.m_AcceptGarbagePriority = 0f;
                garbageFacility.m_DeliverGarbagePriority = 0f;
                EntityManager.SetComponentData(facility, garbageFacility);
            }
        }
    }
}

using Colossal.Entities;
using Game;
using Game.Companies;
using Game.Economy;
using Game.Pathfind;
using Game.Prefabs;
using SolarpunkMod.Hub;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod.Waste
{
    /// <summary>
    /// Garbage goes one way by rail: a garbage facility offered our rail siding never sends it, a Local
    /// Hub never receives it and sends it only to such a facility, so it goes hub to facility, never back,
    /// never hub to hub, never to a yard by road (plan 014, lot A1).
    /// Other garbage storages (Tigon's yards) are left alone. The game balances every cargo station the same way
    /// (StorageCompanySystem.ProcessStorage): over 80 % of its limit it exports, under 50 % it imports.
    /// A facility also stocks what its own trucks bring, so it crossed the export line and sent its
    /// garbage back to a hub (seen in game: the train left the siding loaded). Just before the game
    /// turns a found path into a transfer (StorageTransferSystem), a garbage transfer that would make
    /// a facility send or a hub receive is dropped, as the game drops a transfer with no partner
    /// (StorageTransferSystem.cs:160-167). The other side then looks again at its next turn.
    /// Structural changes on a handful of entities, on the main thread; nothing is saved.
    /// </summary>
    public partial class GarbageOneWaySystem : GameSystemBase
    {
        private LocalHubBuildingSystem m_HubBuildingSystem;
        private RailSidingSystem m_RailSidingSystem;
        private EntityQuery m_TransferQuery;
        private int m_Dropped;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_HubBuildingSystem = World.GetOrCreateSystemManaged<LocalHubBuildingSystem>();
            m_RailSidingSystem = World.GetOrCreateSystemManaged<RailSidingSystem>();
            m_TransferQuery = GetEntityQuery(ComponentType.ReadOnly<StorageTransfer>(), ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.Exclude<Game.Tools.Temp>(), ComponentType.Exclude<Game.Common.Deleted>());
            RequireForUpdate(m_TransferQuery);
        }

        protected override void OnUpdate()
        {
            if (!m_HubBuildingSystem.AnyHub)
                return;

            using var storages = m_TransferQuery.ToEntityArray(Allocator.Temp);
            foreach (var storage in storages)
            {
                var transfer = EntityManager.GetComponentData<StorageTransfer>(storage);
                if (transfer.m_Resource != Resource.Garbage || !GoesTheWrongWay(storage, transfer))
                    continue;
                EntityManager.RemoveComponent<StorageTransfer>(storage);
                EntityManager.RemoveComponent<PathInformation>(storage);
                EntityManager.RemoveComponent<PathElement>(storage);
                if (m_Dropped++ % 50 == 0)
                    Mod.Log.Info($"Garbage one way: {m_Dropped} transfers dropped");
            }
        }

        /// <summary>
        /// True when the transfer goes the wrong way. A positive amount sends, a negative one receives;
        /// once its path is found, the partner is the path's other end (StorageTransferSystem.cs:156).
        /// </summary>
        private bool GoesTheWrongWay(Entity storage, StorageTransfer transfer)
        {
            var sends = transfer.m_Amount > 0;
            Entity sender, receiver;
            if (EntityManager.TryGetComponent<PathInformation>(storage, out var path) && (path.m_State & PathFlags.Pending) == 0)
            {
                sender = sends ? storage : path.m_Origin;
                receiver = sends ? path.m_Destination : storage;
            }
            else
            {
                sender = sends ? storage : Entity.Null;
                receiver = sends ? Entity.Null : storage;
            }
            if (sender != Entity.Null && IsSidingHost(sender))
                return true;
            if (receiver == Entity.Null)
                return false;
            // A hub feeds only a facility on our siding: never another hub, never a yard by road.
            return IsHub(receiver) || (sender != Entity.Null && IsHub(sender) && !IsSidingHost(receiver));
        }

        private bool IsHub(Entity building)
        {
            return EntityManager.TryGetComponent<PrefabRef>(building, out var prefabRef) && m_HubBuildingSystem.IsHub(prefabRef.m_Prefab);
        }

        private bool IsSidingHost(Entity building)
        {
            return EntityManager.TryGetComponent<PrefabRef>(building, out var prefabRef) && m_RailSidingSystem.IsSidingHost(prefabRef.m_Prefab);
        }
    }
}

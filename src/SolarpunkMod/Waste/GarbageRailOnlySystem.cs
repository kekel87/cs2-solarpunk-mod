using System.Collections;
using System.Reflection;
using Colossal.Entities;
using Game;
using Game.Economy;
using Game.Pathfind;
using Game.Prefabs;
using Game.Simulation;
using SolarpunkMod.Hub;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace SolarpunkMod.Waste
{
    /// <summary>
    /// Sends garbage traded between storages by rail only (plan 013). A storage transfer searches its
    /// path over roads and cargo lines alike (StorageTransferSystem, Road | CargoTransport |
    /// CargoLoading, in a Burst job), and roads cost about half a cargo line per metre
    /// (CarPathfind, TransportPathfind): garbage would always go by truck. The search waits in the
    /// pathfind setup queues until PathfindSetupSystem reads them, on the main thread: just before,
    /// the road is taken out of every garbage storage transfer a Local Hub or a facility with our rail
    /// siding asks for, so the path is a cargo line or none
    /// (the game then drops the transfer itself, StorageTransferSystem.cs:236-241).
    /// The queues are private: read by reflection, checked once; if the game changes them, the system
    /// logs it and stops, and garbage storages simply trade nothing. Nothing is saved.
    /// </summary>
    public partial class GarbageRailOnlySystem : GameSystemBase
    {
        private PathfindSetupSystem m_PathfindSetupSystem;
        private LocalHubBuildingSystem m_HubBuildingSystem;
        private RailSidingSystem m_RailSidingSystem;
        private FieldInfo m_ActiveQueuesField;
        private FieldInfo m_QueueDependenciesField;
        private FieldInfo m_QueueField;
        private FieldInfo m_SystemField;
        private bool m_LoggedRailOnly;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PathfindSetupSystem = World.GetOrCreateSystemManaged<PathfindSetupSystem>();
            m_HubBuildingSystem = World.GetOrCreateSystemManaged<LocalHubBuildingSystem>();
            m_RailSidingSystem = World.GetOrCreateSystemManaged<RailSidingSystem>();
            const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            var setupType = typeof(PathfindSetupSystem);
            m_ActiveQueuesField = setupType.GetField("m_ActiveQueues", PrivateInstance);
            m_QueueDependenciesField = setupType.GetField("m_QueueDependencies", PrivateInstance);
            var queueType = setupType.GetNestedType("SetupQueue", BindingFlags.NonPublic);
            m_QueueField = queueType?.GetField("m_Queue");
            m_SystemField = queueType?.GetField("m_System");
            if (m_ActiveQueuesField == null || m_QueueDependenciesField == null || m_QueueField == null || m_SystemField == null)
            {
                Mod.Log.Warn("Garbage by rail only: the game's pathfind queues changed, garbage storages will not trade");
                Enabled = false;
            }
        }

        protected override void OnUpdate()
        {
            if (m_ActiveQueuesField.GetValue(m_PathfindSetupSystem) is not IList queues || queues.Count == 0)
                return;
            ((JobHandle)m_QueueDependenciesField.GetValue(m_PathfindSetupSystem)).Complete();

            foreach (var setupQueue in queues)
            {
                if (m_SystemField.GetValue(setupQueue) is not StorageTransferSystem)
                    continue;
                // A NativeQueue copy shares its storage: draining and refilling it edits the game's queue.
                var queue = (NativeQueue<SetupQueueItem>)m_QueueField.GetValue(setupQueue);
                for (var remaining = queue.Count; remaining > 0; remaining--)
                {
                    var item = queue.Dequeue();
                    if ((IsGarbageTransfer(item.m_Origin) || IsGarbageTransfer(item.m_Destination)) && IsOurs(item.m_Owner))
                    {
                        item.m_Parameters.m_Methods &= ~PathMethod.Road;
                        item.m_Origin.m_Methods &= ~PathMethod.Road;
                        item.m_Destination.m_Methods &= ~PathMethod.Road;
                        if (!m_LoggedRailOnly)
                        {
                            m_LoggedRailOnly = true;
                            Mod.Log.Info("Garbage by rail only: first storage transfer search without roads");
                        }
                    }
                    queue.Enqueue(item);
                }
            }
        }

        /// <summary>A Local Hub or a facility offered our siding: other garbage storages (Tigon's yards) keep their trucks.</summary>
        private bool IsOurs(Entity storage)
        {
            return EntityManager.TryGetComponent<PrefabRef>(storage, out var prefabRef)
                && (m_HubBuildingSystem.IsHub(prefabRef.m_Prefab) || m_RailSidingSystem.IsSidingHost(prefabRef.m_Prefab));
        }

        private static bool IsGarbageTransfer(SetupQueueTarget target)
        {
            return target.m_Type == SetupTargetType.StorageTransfer && target.m_Resource == Resource.Garbage;
        }
    }
}

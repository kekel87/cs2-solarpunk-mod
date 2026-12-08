using Colossal.Serialization.Entities;
using Game;
using Game.Buildings;
using Game.Prefabs;
using Game.Areas;
using Game.Simulation;
using Game.Vehicles;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// Gives the hubs placed before plan 013 the garbage facility the hub prefab now has. The game
    /// builds a building's components from its prefab when it is placed and never again, so an older
    /// hub would keep no garbage trucks. Adds what GarbageFacility.GetArchetypeComponents adds to a
    /// city service with vehicles: nothing else changes, and the added data is saved like any hub's.
    /// Never updated: it only hooks the end of a load.
    /// </summary>
    public partial class HubGarbageMigrationSystem : GameSystemBase
    {
        private LocalHubBuildingSystem m_HubBuildingSystem;
        private EntityQuery m_OldHubQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_HubBuildingSystem = World.GetOrCreateSystemManaged<LocalHubBuildingSystem>();
            m_OldHubQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<Game.Buildings.CargoTransportStation>(), ComponentType.ReadOnly<Building>(), ComponentType.ReadOnly<PrefabRef>() },
                None = new[] { ComponentType.ReadOnly<Game.Buildings.GarbageFacility>() },
            });
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            if (!mode.IsGame() || !m_HubBuildingSystem.AnyHub)
                return;

            var migrated = 0;
            using var buildings = m_OldHubQuery.ToEntityArray(Allocator.Temp);
            foreach (var building in buildings)
            {
                if (!m_HubBuildingSystem.IsHub(EntityManager.GetComponentData<PrefabRef>(building).m_Prefab))
                    continue;
                EntityManager.AddComponent<Game.Buildings.GarbageFacility>(building);
                AddBufferIfMissing<OwnedVehicle>(building);
                AddBufferIfMissing<GuestVehicle>(building);
                AddBufferIfMissing<ServiceDispatch>(building);
                AddBufferIfMissing<ServiceDistrict>(building);
                migrated++;
            }
            if (migrated > 0)
                Mod.Log.Info($"Local Hub: garbage trucks given to {migrated} hubs placed before plan 013");
        }

        private void AddBufferIfMissing<T>(Entity entity) where T : unmanaged, IBufferElementData
        {
            if (!EntityManager.HasBuffer<T>(entity))
                EntityManager.AddBuffer<T>(entity);
        }
    }
}

using Colossal.Serialization.Entities;
using Game;
using Game.Economy;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod.Waste
{
    /// <summary>
    /// Keeps foreign garbage off the roads (plan 013). Our garbage storages (the Local Hub, the rail
    /// sidings) trade garbage like cargo, and a cargo storage low on a resource buys it from any seller,
    /// over roads as well as rails (StorageTransferSystem): road outside connections would send garbage
    /// trucks into the city. Sellers are picked by the resources their prefab stores
    /// (ResourcePathfindSetup.SetupStorageTransferJob), so road outside connections stop storing
    /// garbage. The game's own garbage transfers to the outside go through garbage facilities and are
    /// unaffected. Prefab data only, set again every launch: nothing is saved.
    /// Never updated: it only hooks the game preload.
    /// </summary>
    public partial class NoGarbageByRoadSystem : GameSystemBase
    {
        private EntityQuery m_OutsideConnectionQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_OutsideConnectionQuery = GetEntityQuery(ComponentType.ReadOnly<OutsideConnectionData>(), ComponentType.ReadWrite<StorageCompanyData>(), ComponentType.ReadOnly<PrefabData>());
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            var changed = 0;
            using var prefabs = m_OutsideConnectionQuery.ToEntityArray(Allocator.Temp);
            foreach (var prefab in prefabs)
            {
                var storage = EntityManager.GetComponentData<StorageCompanyData>(prefab);
                if ((EntityManager.GetComponentData<OutsideConnectionData>(prefab).m_Type & OutsideConnectionTransferType.Road) == 0
                    || (storage.m_StoredResources & Resource.Garbage) == Resource.NoResource)
                    continue;
                storage.m_StoredResources &= ~Resource.Garbage;
                EntityManager.SetComponentData(prefab, storage);
                changed++;
            }
            if (changed > 0)
                Mod.Log.Info($"Garbage no longer traded by {changed} road outside connections");
        }
    }
}

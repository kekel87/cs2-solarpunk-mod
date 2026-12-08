using Colossal.Entities;
using Game;
using Game.Buildings;
using Game.Companies;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod.Station
{
    /// <summary>
    /// Keeps the stock of our truckless storages (Local Hub, buildings with a rail siding) from
    /// vanishing. When a storage transfer finds its path by road, the game takes the goods out of the
    /// sender's stock at once and asks for a truck (CarStorageTransferRequestSystem.cs:72-90); a
    /// sender with no truck drops the trip (TripNeededSystem.cs:357-363) and the goods are lost.
    /// Just before, a road transfer sent by one of these storages is taken back, with its incoming
    /// half at the receiver, as the game itself does with stale transfers (StorageCompanySystem):
    /// they only trade by cargo line. Buffer edits only, nothing structural.
    /// </summary>
    public partial class NoRoadTransferFilterSystem : GameSystemBase
    {
        private EntityQuery m_StationQuery;
        private bool m_LoggedDrop;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_StationQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<Game.Buildings.CargoTransportStation, PrefabRef>()
                .WithAllRW<StorageTransferRequest>()
                .WithNone<Game.Tools.Temp, Game.Common.Deleted>()
                .Build(this);
            RequireForUpdate(m_StationQuery);
        }

        protected override void OnUpdate()
        {
            using var stations = m_StationQuery.ToEntityArray(Allocator.Temp);
            foreach (var station in stations)
            {
                if (!HasNoRoadVehicles(station))
                    continue;
                var requests = EntityManager.GetBuffer<StorageTransferRequest>(station);
                for (var index = requests.Length - 1; index >= 0; index--)
                {
                    var request = requests[index];
                    if ((request.m_Flags & StorageTransferFlags.Car) == 0 || (request.m_Flags & StorageTransferFlags.Incoming) != 0)
                        continue;
                    requests.RemoveAt(index);
                    RemoveIncomingHalf(request.m_Target, station, request);
                    if (!m_LoggedDrop)
                    {
                        m_LoggedDrop = true;
                        Mod.Log.Info("Truckless storages: first road transfer taken back");
                    }
                }
            }
        }

        /// <summary>No truck of its own: its prefab's count, plus its upgrades' (combined as the game does), is under one.</summary>
        private bool HasNoRoadVehicles(Entity building)
        {
            if (!EntityManager.TryGetComponent<PrefabRef>(building, out var prefabRef)
                || !EntityManager.TryGetComponent<TransportCompanyData>(prefabRef.m_Prefab, out var company)
                || company.m_MaxTransports >= 0)
                return false;
            var vehicles = company.m_MaxTransports;
            if (EntityManager.TryGetBuffer<InstalledUpgrade>(building, true, out var upgrades))
            {
                foreach (var upgrade in upgrades)
                {
                    if (EntityManager.TryGetComponent<PrefabRef>(upgrade.m_Upgrade, out var upgradePrefab)
                        && EntityManager.TryGetComponent<TransportCompanyData>(upgradePrefab.m_Prefab, out var upgradeCompany))
                        vehicles += upgradeCompany.m_MaxTransports;
                }
            }
            return vehicles < 1;
        }

        /// <summary>The game makes the incoming half with the outgoing flags plus Incoming (StorageTransferSystem.cs:587).</summary>
        private void RemoveIncomingHalf(Entity receiver, Entity sender, StorageTransferRequest outgoing)
        {
            if (!EntityManager.TryGetBuffer<StorageTransferRequest>(receiver, false, out var incoming))
                return;
            for (var index = 0; index < incoming.Length; index++)
            {
                var request = incoming[index];
                if (request.m_Flags == (outgoing.m_Flags | StorageTransferFlags.Incoming) && request.m_Target == sender && request.m_Resource == outgoing.m_Resource)
                {
                    incoming.RemoveAt(index);
                    return;
                }
            }
        }
    }
}

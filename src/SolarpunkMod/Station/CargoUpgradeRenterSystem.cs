using Game;
using Game.Buildings;
using Game.Common;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod.Station
{
    /// <summary>
    /// Makes a building that became a cargo station through one of our upgrades (rail siding, station
    /// freight platform) a full trade partner. The game makes every cargo station rent itself when it
    /// is built (CargoTransportStationInitializeSystem, on Created only), and drops trades with a
    /// storage that rents nothing (StorageTransferSystem, StorageCompanySystem). An upgrade adds the
    /// cargo station to a building already standing, which never gets it: trains to it run empty.
    /// Same component and value as the game's; kept by the save like a vanilla terminal's.
    /// </summary>
    public partial class CargoUpgradeRenterSystem : GameSystemBase
    {
        private EntityQuery m_NoRenterQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_NoRenterQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<Game.Buildings.CargoTransportStation>(), ComponentType.ReadOnly<Game.Economy.Resources>(), ComponentType.ReadOnly<Building>() },
                // Created: a station just built gets its own from the game this same frame.
                None = new[] { ComponentType.ReadOnly<PropertyRenter>(), ComponentType.ReadOnly<Created>(), ComponentType.ReadOnly<Temp>(), ComponentType.ReadOnly<Deleted>() },
            });
            RequireForUpdate(m_NoRenterQuery);
        }

        protected override void OnUpdate()
        {
            using var buildings = m_NoRenterQuery.ToEntityArray(Allocator.Temp);
            foreach (var building in buildings)
                EntityManager.AddComponentData(building, new PropertyRenter { m_Property = building });
            Mod.Log.Info($"Cargo stations from upgrades: {buildings.Length} made trade partners");
        }
    }
}

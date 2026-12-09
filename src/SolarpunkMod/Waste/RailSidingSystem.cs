using System.Collections.Generic;
using System.Linq;
using Colossal.Serialization.Entities;
using Game;
using Game.Prefabs;
using SolarpunkMod.Rail;
using SolarpunkMod.Station;
using Unity.Entities;

namespace SolarpunkMod.Waste
{
    /// <summary>
    /// The "Rail siding" upgrade of garbage facilities (incinerators, landfills, recycling centers,
    /// any building with a garbage facility and no cargo station of its own), plan 013: a train track
    /// along the back of the facility's lot and a cargo train stop (RailQuayBuilder), with a storage
    /// trading garbage only grafted onto the facility. A cargo train line from the Local Hub unloads
    /// its garbage there, into the facility's own garbage, which it processes like what its trucks
    /// bring. An extension is fixed to its host's lot, so there is one siding per lot size.
    /// Uninstalling: remove the sidings first. Without the mod, a placed siding loads as a missing
    /// object, but the facility it was grafted onto keeps the storage components while its vanilla
    /// prefab no longer carries the neutral cargo data, which the storage systems read unchecked: in a
    /// release build, a lookup with no safety checks may crash the game natively rather than throw.
    /// Never updated: it only hooks the game preload, so the prefabs exist before a save is read.
    /// </summary>
    public partial class RailSidingSystem : GameSystemBase
    {
        private const string RailSidingName = "SolarpunkWasteRailSiding";

        // Balancing: by the metre of track, as long as the game's terminal (the old price over 232 m).
        private const uint RailSidingCostPerMetre = 130;
        private const int RailSidingUpkeep = 2000;
        // Above the host's own garbage (game-designer, plan 013): it exports past 0.8 × limit, which its trucks must not reach,
        // and imports below 0.5 × limit, above the hub's import threshold, so garbage flows hub → facility.
        private const int SidingStorageLimit = 150000;
        private static readonly string RailSidingIcon = ModIcons.Path("SolarpunkRailSiding");
        // Behind the lot (a building's street side is +z), and past it on both sides so the player can connect the track.
        private const float TrackDistanceBehindLot = 6f;
        private const float LotCellSize = 8f;

        private PrefabSystem m_PrefabSystem;
        private CargoUpgradeCloner m_Cloner;
        private EntityQuery m_GarbageFacilityQuery;
        private bool m_Registered;
        private readonly HashSet<Entity> m_HostPrefabs = new HashSet<Entity>();
        private readonly HashSet<Entity> m_SidingPrefabs = new HashSet<Entity>();

        /// <summary>A garbage facility this mod offers its rail siding to (prefab entity).</summary>
        public bool IsSidingHost(Entity prefab) => m_HostPrefabs.Contains(prefab);

        /// <summary>One of this mod's rail sidings (prefab entity).</summary>
        public bool IsSiding(Entity prefab) => m_SidingPrefabs.Contains(prefab);

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_Cloner = new CargoUpgradeCloner(m_PrefabSystem, EntityManager);
            m_GarbageFacilityQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<GarbageFacilityData>(), ComponentType.ReadOnly<BuildingData>(), ComponentType.ReadOnly<PrefabData>() },
                None = new[] { ComponentType.ReadOnly<ServiceUpgradeData>(), ComponentType.ReadOnly<CargoTransportStationData>() },
            });
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            if (m_Registered)
                return;
            m_Registered = true;

            m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingExtensionPrefab), RailQuayBuilder.TerminalTracksName), out var terminalTracks);
            if (!m_Cloner.TryGetTemplate(out var terminal) || terminalTracks == null)
            {
                Mod.Log.Error($"Waste rail siding not available: no {CargoUpgradeCloner.TemplateName} or {RailQuayBuilder.TerminalTracksName} prefab");
                return;
            }
            var facilities = m_Cloner.FindHosts(m_GarbageFacilityQuery, _ => true);
            if (facilities.Length == 0)
            {
                Mod.Log.Warn("Waste rail siding not available: no garbage facility found");
                return;
            }

            // All built before any is registered: a registered siding needs its hosts' neutral cargo data.
            var built = new List<BuildingExtensionPrefab>();
            foreach (var lotSize in facilities.GroupBy(facility => (facility.m_LotWidth, facility.m_LotDepth)))
            {
                var siding = RailQuayBuilder.Build(terminal, terminalTracks, $"{RailSidingName}{lotSize.Key.m_LotWidth}x{lotSize.Key.m_LotDepth}",
                    lotSize.ToArray(), RailQuayBuilder.CostOf(RailQuayBuilder.TrainQuayHalfLength, RailSidingCostPerMetre), RailSidingUpkeep,
                    -lotSize.Key.m_LotDepth * LotCellSize / 2f - TrackDistanceBehindLot, RailQuayBuilder.TrainQuayHalfLength, RailSidingIcon);
                if (siding == null)
                    return;
                var station = siding.AddComponentFrom(terminal.GetComponent<CargoTransportStation>());
                station.transports = 0;
                CargoUpgradeCloner.TradeGarbageOnly(siding);
                siding.AddComponent<StorageLimit>().storageLimit = SidingStorageLimit;
                built.Add(siding);
            }

            m_Cloner.GiveNeutralCargoData(terminal, facilities);
            foreach (var facility in facilities)
                m_HostPrefabs.Add(m_PrefabSystem.GetEntity(facility));
            var sidings = new List<string>();
            foreach (var siding in built)
            {
                if (m_PrefabSystem.AddPrefab(siding))
                {
                    sidings.Add(siding.name);
                    m_SidingPrefabs.Add(m_PrefabSystem.GetEntity(siding));
                }
                else
                    Mod.Log.Error($"Could not register the {siding.name} upgrade");
            }
            RailSidingLocale.Register(sidings);
            Mod.Log.Info($"Rail sidings {string.Join(", ", sidings)} offered on {facilities.Length} garbage facilities: {string.Join(", ", facilities.Select(facility => facility.name))}");
        }
    }
}

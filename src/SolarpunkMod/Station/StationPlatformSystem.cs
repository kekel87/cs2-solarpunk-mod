using System.Collections.Generic;
using System.Linq;
using Colossal.Mathematics;
using Colossal.Serialization.Entities;
using Game;
using Game.Prefabs;
using SolarpunkMod.Rail;
using Unity.Entities;
using Unity.Mathematics;

namespace SolarpunkMod.Station
{
    /// <summary>
    /// The freight quay of passenger train stations (plan 015): a train track along the back of the
    /// station with a cargo train stop, built by RailQuayBuilder like the Local Hub's quay and the
    /// waste rail siding, one prefab per lot size. It grafts the cargo terminal's storage onto the
    /// station, so one station serves a passenger line and a cargo line, each on its own track.
    /// Uninstalling: remove the quays first. Without the mod, a placed quay loads as a missing object,
    /// but the station keeps the storage components while its vanilla prefab no longer carries the
    /// neutral cargo data, which the storage systems read unchecked.
    /// Never updated: it only hooks the game preload, so the prefabs exist before a save is read.
    /// </summary>
    public partial class StationPlatformSystem : GameSystemBase
    {
        public const string FreightQuayName = "SolarpunkFreightQuay";
        public const string PassengerQuayName = "SolarpunkPassengerQuay";
        public const string UndergroundFreightQuayName = "SolarpunkFreightQuayUnderground";
        private const uint UndergroundFreightQuayCostPerMetre = 390;
        private const int UndergroundFreightQuayUpkeep = 6000;
        // Under the station, as deep as the game's underground stations.
        private const float UndergroundTrackDepth = 20f;
        private const string PassengerStopName = "Integrated Passenger Train Stop";
        private const uint PassengerQuayCostPerMetre = 195;
        private const int PassengerQuayUpkeep = 3000;
        private static readonly string PassengerQuayIcon = ModIcons.Path("SolarpunkPassengerQuay");
        // Beyond the freight quay's track and docks, so both fit together.
        private const float PassengerTrackDistanceBehindLot = 16f;
        // Michaël, 09/12: travellers walk from the station's front to the quay behind it, along a path
        // past the side of the lot, then along the quay, between the passenger and freight tracks.
        private const string AccessPathName = "Pavement Path";
        private const float AccessPathBesideLot = 4f;
        private const float AccessPathFromTrack = 5f;

        // Balancing: priced by the metre of track (the old prices over 232 m); the station quays carry a storage.
        private const uint FreightQuayCostPerMetre = 260;
        private const int FreightQuayUpkeep = 4000;
        private static readonly string FreightQuayIcon = ModIcons.Path("SolarpunkFreightQuay");
        private static readonly string UndergroundFreightQuayIcon = ModIcons.Path("SolarpunkUndergroundFreightQuay");
        private const float TrackDistanceBehindLot = 6f;
        private const float LotCellSize = 8f;

        private PrefabSystem m_PrefabSystem;
        private CargoUpgradeCloner m_Cloner;
        private EntityQuery m_PassengerStationQuery;
        private bool m_Registered;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_Cloner = new CargoUpgradeCloner(m_PrefabSystem, EntityManager);
            m_PassengerStationQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<PublicTransportStationData>(), ComponentType.ReadOnly<BuildingData>(), ComponentType.ReadOnly<PrefabData>() },
                None = new[] { ComponentType.ReadOnly<ServiceUpgradeData>() },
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
                Mod.Log.Error($"Station freight quay not available: no {CargoUpgradeCloner.TemplateName} or {RailQuayBuilder.TerminalTracksName} prefab");
                return;
            }
            var stations = m_Cloner.FindHosts(m_PassengerStationQuery, station => TrainStops.Has(station, passengersOnly: true));
            if (stations.Length == 0)
            {
                Mod.Log.Warn("Station freight quay not available: no passenger train station found");
                return;
            }

            // All built before any is registered: a registered quay needs its hosts' neutral cargo data.
            var built = new List<BuildingExtensionPrefab>();
            foreach (var lotSize in stations.GroupBy(station => (station.m_LotWidth, station.m_LotDepth)))
            {
                var trackZ = -lotSize.Key.m_LotDepth * LotCellSize / 2f - TrackDistanceBehindLot;
                var trackHalfLength = RailQuayBuilder.TrainQuayHalfLength;
                var quay = RailQuayBuilder.Build(terminal, terminalTracks, $"{FreightQuayName}{lotSize.Key.m_LotWidth}x{lotSize.Key.m_LotDepth}",
                    lotSize.ToArray(), RailQuayBuilder.CostOf(trackHalfLength, FreightQuayCostPerMetre), FreightQuayUpkeep, trackZ, trackHalfLength, FreightQuayIcon);
                if (quay == null)
                    return;
                QuayDecor.Dress(EntityManager, m_PrefabSystem, quay, trackZ, trackHalfLength);
                built.Add(WithStorage(quay, terminal));

                var undergroundQuay = RailQuayBuilder.Build(terminal, terminalTracks,
                    $"{UndergroundFreightQuayName}{lotSize.Key.m_LotWidth}x{lotSize.Key.m_LotDepth}", lotSize.ToArray(),
                    RailQuayBuilder.CostOf(trackHalfLength, UndergroundFreightQuayCostPerMetre), UndergroundFreightQuayUpkeep, 0f, trackHalfLength, UndergroundFreightQuayIcon, UndergroundTrackDepth);
                if (undergroundQuay != null)
                    built.Add(WithStorage(undergroundQuay, terminal));
            }

            m_Cloner.GiveNeutralCargoData(terminal, stations);
            var quays = new List<string>();
            foreach (var quay in built)
            {
                if (m_PrefabSystem.AddPrefab(quay))
                    quays.Add(quay.name);
                else
                    Mod.Log.Error($"Could not register the {quay.name} upgrade");
            }
            StationPlatformLocale.Register(quays.Where(name => !name.StartsWith(UndergroundFreightQuayName)),
                StationPlatformLocale.FreightEnglish, StationPlatformLocale.FreightFrench);
            StationPlatformLocale.Register(quays.Where(name => name.StartsWith(UndergroundFreightQuayName)),
                StationPlatformLocale.UndergroundFreightEnglish, StationPlatformLocale.UndergroundFreightFrench);
            Mod.Log.Info($"Station freight quays {string.Join(", ", quays)} offered on {stations.Length} passenger train stations");
            RegisterPassengerQuays(terminal, terminalTracks, stations);
        }

        /// <summary>The cargo terminal's storage, grafted on the station through its quay.</summary>
        private static BuildingExtensionPrefab WithStorage(BuildingExtensionPrefab quay, PrefabBase terminal)
        {
            var station = quay.AddComponentFrom(terminal.GetComponent<CargoTransportStation>());
            station.transports = 0;
            quay.AddComponentFrom(terminal.GetComponent<StorageLimit>());
            return quay;
        }

        /// <summary>Plan 020: a second passenger track behind the station, without storage nor cargo marker.</summary>
        private void RegisterPassengerQuays(PrefabBase terminal, PrefabBase terminalTracks, BuildingPrefab[] stations)
        {
            if (!m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(MarkerObjectPrefab), PassengerStopName), out var stop))
            {
                Mod.Log.Warn($"Station passenger quay not available: no {PassengerStopName}");
                return;
            }
            var quays = new List<string>();
            foreach (var lotSize in stations.GroupBy(station => (station.m_LotWidth, station.m_LotDepth)))
            {
                var trackZ = -lotSize.Key.m_LotDepth * LotCellSize / 2f - PassengerTrackDistanceBehindLot;
                var trackHalfLength = RailQuayBuilder.TrainQuayHalfLength;
                var quay = RailQuayBuilder.Build(terminal, terminalTracks, $"{PassengerQuayName}{lotSize.Key.m_LotWidth}x{lotSize.Key.m_LotDepth}",
                    lotSize.ToArray(), RailQuayBuilder.CostOf(trackHalfLength, PassengerQuayCostPerMetre), PassengerQuayUpkeep, trackZ, trackHalfLength, PassengerQuayIcon,
                    passengerStop: (ObjectPrefab)stop);
                if (quay == null)
                    return;
                QuayDecor.Dress(EntityManager, m_PrefabSystem, quay, trackZ, trackHalfLength, withLoadingDocks: false);
                AddAccessPath(quay, lotSize.Key.m_LotWidth, lotSize.Key.m_LotDepth, trackZ);
                if (m_PrefabSystem.AddPrefab(quay))
                    quays.Add(quay.name);
                else
                    Mod.Log.Error($"Could not register the {quay.name} upgrade");
            }
            StationPlatformLocale.Register(quays, StationPlatformLocale.PassengerEnglish, StationPlatformLocale.PassengerFrench);
            Mod.Log.Info($"Station passenger quays {string.Join(", ", quays)} offered");
        }

        /// <summary>A footpath from the street in front of the station to the middle of the quay, beside the lot.</summary>
        private void AddAccessPath(BuildingExtensionPrefab quay, int lotWidth, int lotDepth, float trackZ)
        {
            if (!m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(PathwayPrefab), AccessPathName), out var path))
            {
                Mod.Log.Warn($"No access path to {quay.name}: no {AccessPathName}");
                return;
            }
            var x = lotWidth * LotCellSize / 2f + AccessPathBesideLot;
            var front = new float3(x, 0f, lotDepth * LotCellSize / 2f);
            var corner = new float3(x, 0f, trackZ + AccessPathFromTrack);
            var quayMiddle = new float3(0f, 0f, trackZ + AccessPathFromTrack);
            var subNets = quay.GetComponent<ObjectSubNets>();
            subNets.m_SubNets = subNets.m_SubNets.Concat(new[] { Segment((NetPrefab)path, front, corner), Segment((NetPrefab)path, corner, quayMiddle) }).ToArray();
        }

        private static ObjectSubNetInfo Segment(NetPrefab net, float3 start, float3 end) => new ObjectSubNetInfo
        {
            m_NetPrefab = net,
            m_BezierCurve = new Bezier4x3(start, math.lerp(start, end, 1f / 3f), math.lerp(start, end, 2f / 3f), end),
            m_ParentMesh = new int2(-1),
        };
    }
}

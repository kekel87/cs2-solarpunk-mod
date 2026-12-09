using System.Collections.Generic;
using System.Linq;
using Colossal.Mathematics;
using Game.Prefabs;
using Unity.Mathematics;

namespace SolarpunkMod.Rail
{
    /// <summary>
    /// Builds a rail quay extension: one train track and the vanilla integrated cargo train stop on it,
    /// both taken from the cargo terminal's extra tracks, and nothing else (no lot, no mesh, no station
    /// building), plus the terminal's cargo loading marker. A cargo train stopping there loads and
    /// unloads into the storage of the building it is added to (TransportTrainAISystem walks up the
    /// stop's owners to a storage company). The stop alone is no end for a storage transfer path: it
    /// takes no road type, so the pathfind never starts or ends there (PathfindTargetSeeker.cs:639-647).
    /// A terminal reaches its stops from cargo loading markers (a cargo spawn location for cars), which
    /// the game links to the stops of the same building (RoadConnectionSystem.cs:1055-1135): the quay
    /// takes one too, so a transfer can go by rail alone.
    /// Shared by the Local Hub's freight quay, its cargo tram quay (another track and stop) and the
    /// waste rail siding.
    /// </summary>
    internal static class RailQuayBuilder
    {
        public const string TerminalTracksName = "CargoTrainTerminal01 Extra Tracks";

        /// <summary>
        /// Half the track of the game's cargo train terminal (232 m): every train quay of ours is as long, so
        /// the game's trains fit whatever their model. The player leaves room for it, as for the terminal.
        /// </summary>
        public const float TrainQuayHalfLength = 116f;

        /// <summary>A quay's price, by the metre of track.</summary>
        public static uint CostOf(float trackHalfLength, uint costPerMetre) => (uint)(2f * trackHalfLength * costPerMetre);

        // Metres from the track towards the host building.
        private const float LoadingMarkerOffset = 6f;

        /// <summary>Names of the quays built this session, for RailQuayRefreshSystem.</summary>
        public static readonly HashSet<string> QuayNames = new HashSet<string>();

        /// <summary>
        /// The quay, or null when the template has no train track or stop. The track runs along x at
        /// <paramref name="trackZ"/>, from -<paramref name="trackHalfLength"/> to +<paramref name="trackHalfLength"/>,
        /// <paramref name="trackDepth"/> metres under the ground (a tunnel, as under the game's underground stations).
        /// <paramref name="track"/> and <paramref name="cargoStop"/> replace the terminal's train track and stop.
        /// A non-zero <paramref name="laneOffset"/> is for a two-way track with one lane each way: a stop
        /// serves the lane nearest to it (WaypointConnectionSystem.FindLane), so the quay takes one stop
        /// per lane, that far each side of the track, and a loading marker beside each.
        /// </summary>
        public static BuildingExtensionPrefab Build(PrefabBase terminal, PrefabBase terminalTracks, string name, BuildingPrefab[] hosts,
            uint cost, int upkeep, float trackZ, float trackHalfLength, string icon, float trackDepth = 0f, ObjectPrefab passengerStop = null,
            NetPrefab track = null, ObjectPrefab cargoStop = null, float laneOffset = 0f)
        {
            var templateTrack = terminalTracks.GetComponent<ObjectSubNets>().m_SubNets
                .FirstOrDefault(subNet => subNet.m_NetPrefab is TrackPrefab track && track.m_TrackType == Game.Net.TrackTypes.Train);
            var templateStop = terminalTracks.GetComponent<ObjectSubObjects>().m_SubObjects
                .FirstOrDefault(subObject => subObject.m_Object.Has<TransportStop>());
            var loadingMarker = FindCargoLoadingMarker(terminalTracks) ?? FindCargoLoadingMarker(terminal);
            if (templateTrack == null || templateStop == null || loadingMarker == null)
            {
                Mod.Log.Warn($"No {name}: no train track, stop or cargo loading marker in {terminalTracks.name} and {terminal.name}");
                return null;
            }

            var quay = PrefabBase.Create<BuildingExtensionPrefab>(name);

            var upgrade = quay.AddComponent<ServiceUpgrade>();
            upgrade.m_Buildings = hosts;
            upgrade.m_UpgradeCost = cost;
            upgrade.m_XPReward = 50;

            var consumption = quay.AddComponent<ServiceConsumption>();
            consumption.m_Upkeep = upkeep;
            consumption.m_ElectricityConsumption = 1000;
            consumption.m_GarbageAccumulation = 1;

            var workplace = quay.AddComponent<Workplace>();
            workplace.m_Workplaces = 2;
            workplace.m_Complexity = WorkplaceComplexity.Simple;

            // A parent mesh index (any, the quay has none) keeps the given height: without one the game
            // lays an owned net on the terrain (CourseSplitSystem) and drops a sub-object onto it
            // (SubObjectSystem), as the game's underground stations avoid with index 0.
            var parentMesh = trackDepth > 0f ? 0 : -1;
            var start = new float3(-trackHalfLength, -trackDepth, trackZ);
            var end = new float3(trackHalfLength, -trackDepth, trackZ);
            quay.AddComponent<ObjectSubNets>().m_SubNets = new[]
            {
                new ObjectSubNetInfo
                {
                    m_NetPrefab = track ?? templateTrack.m_NetPrefab,
                    m_Upgrades = track == null ? templateTrack.m_Upgrades : default,
                    m_BezierCurve = new Bezier4x3(start, math.lerp(start, end, 1f / 3f), math.lerp(start, end, 2f / 3f), end),
                    m_ParentMesh = new int2(parentMesh),
                },
            };

            // The stop keeps its offset from the template's track. A passenger quay takes no cargo marker.
            var stop = passengerStop ?? cargoStop ?? templateStop.m_Object;
            var stopY = templateStop.m_Position.y - trackDepth;
            var subObjects = new List<ObjectSubObjectInfo>();
            if (laneOffset > 0f)
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    subObjects.Add(StopAt(stop, new float3(0f, stopY, trackZ + side * laneOffset), templateStop, parentMesh));
                    subObjects.Add(LoadingMarkerAt(loadingMarker, trackZ + side * LoadingMarkerOffset));
                }
            }
            else
            {
                subObjects.Add(StopAt(stop, new float3(0f, stopY, trackZ + templateStop.m_Position.z - templateTrack.m_BezierCurve.a.z), templateStop, parentMesh));
                if (passengerStop == null)
                    subObjects.Add(LoadingMarkerAt(loadingMarker, trackZ + LoadingMarkerOffset));
            }
            quay.AddComponent<ObjectSubObjects>().m_SubObjects = subObjects.ToArray();

            quay.AddComponent<UIObject>().m_Icon = icon;
            QuayNames.Add(name);
            Mod.Log.Info($"{name} built, track {(track ?? templateTrack.m_NetPrefab).name} at z={trackZ} y={-trackDepth}, stop {stop.name}");
            return quay;
        }

        private static ObjectSubObjectInfo StopAt(ObjectPrefab stop, float3 position, ObjectSubObjectInfo templateStop, int parentMesh)
        {
            return new ObjectSubObjectInfo
            {
                m_Object = stop,
                m_Position = position,
                m_Rotation = templateStop.m_Rotation,
                m_ParentMesh = parentMesh,
            };
        }

        /// <summary>
        /// Beside the track, on the ground even over an underground track (the game pairs a marker with
        /// the nearest stop of its group, whatever the height), in the stop's group.
        /// </summary>
        private static ObjectSubObjectInfo LoadingMarkerAt(ObjectPrefab loadingMarker, float z)
        {
            return new ObjectSubObjectInfo
            {
                m_Object = loadingMarker,
                m_Position = new float3(0f, 0f, z),
                m_ParentMesh = -1,
            };
        }

        /// <summary>A cargo spawn location cars can use, among the template's sub-objects.</summary>
        internal static ObjectPrefab FindCargoLoadingMarker(PrefabBase template)
        {
            if (template == null || !template.TryGet<ObjectSubObjects>(out var subObjects))
                return null;
            return subObjects.m_SubObjects
                .Select(subObject => subObject.m_Object)
                .FirstOrDefault(subObject => subObject != null && subObject.TryGet<SpawnLocation>(out var spawnLocation)
                    && spawnLocation.m_ConnectionType == RouteConnectionType.Cargo
                    && (spawnLocation.m_RoadTypes & Game.Net.RoadTypes.Car) != 0);
        }
    }
}

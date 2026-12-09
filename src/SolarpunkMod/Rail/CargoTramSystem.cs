using Colossal.Serialization.Entities;
using Game;
using Game.Net;
using Game.Prefabs;
using EnergyTypes = Game.Vehicles.EnergyTypes;
using Unity.Entities;

namespace SolarpunkMod.Rail
{
    /// <summary>
    /// The cargo tram (plan 028, module 2): a freight line on tram tracks, run by the vanilla tram depot.
    /// The game picks rail vehicles for Train, Tram and Subway alike, by track type
    /// (TransportVehicleSelectData), and a depot sends cargo vehicles to a cargo line
    /// (TransportDepotAISystem): copies of the cargo locomotive and container wagon set on tram tracks,
    /// a copy of the cargo train stop and route set to Tram, are enough. At a stop the game swaps an
    /// empty wagon for any wagon carrying the goods, whatever its track (TransportTrainAISystem): ours
    /// are exact copies of the vanilla wagon, so a swap either way does not show.
    /// Never updated: it only hooks the game preload, so the prefabs exist before a save is read.
    /// </summary>
    public partial class CargoTramSystem : GameSystemBase
    {
        public const string LineName = "SolarpunkCargoTramLine";
        private const string StopName = "SolarpunkCargoTramStop";
        public const string EngineName = "SolarpunkCargoTramEngine";
        public const string WagonName = "SolarpunkCargoTramCar";
        public const string IconName = "SolarpunkCargoTram";
        private const string MarkerName = "SolarpunkCargoTramStopMarker";

        private const string EngineTemplate = "TrainCargoEngine01";
        private const string WagonTemplate = "TrainCargoCar01";
        private const string StopTemplate = "Integrated Cargo Train Stop";
        private const string MarkerTemplate = "Cargo Train Stop";
        private const string LineTemplate = "Cargo Train Route";
        private const string TramLineName = "Tram Line";
        private const string TramPathfindName = "Tram Pathfind";
        private const string TramFrontName = "TramEngine01";
        // A short convoy for city streets: a locomotive at each end, one wagon behind each.
        private const int EngineCount = 2;
        private const int WagonsPerEngine = 1;

        private PrefabSystem m_PrefabSystem;
        private bool m_Registered;

        /// <summary>The cargo tram stop, or null when it could not be built.</summary>
        public MarkerObjectPrefab Stop { get; private set; }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            EnsureRegistered();
        }

        /// <summary>
        /// Registers the prefabs once per session. Also called by the Local Hub, which needs the stop
        /// for its cargo tram quay whatever order the systems preload in.
        /// </summary>
        public void EnsureRegistered()
        {
            if (m_Registered)
                return;
            m_Registered = true;

            if (!TryGet(nameof(TrainEnginePrefab), EngineTemplate, out TrainEnginePrefab engineTemplate)
                || !TryGet(nameof(TrainCarPrefab), WagonTemplate, out TrainCarPrefab wagonTemplate)
                || !TryGet(nameof(MarkerObjectPrefab), StopTemplate, out MarkerObjectPrefab stopTemplate)
                || !TryGet(nameof(TransportLinePrefab), LineTemplate, out TransportLinePrefab lineTemplate)
                || !TryGet(nameof(TransportLinePrefab), TramLineName, out TransportLinePrefab tramLine)
                || !TryGet(nameof(PathfindPrefab), TramPathfindName, out PathfindPrefab tramPathfind)
                || !TryGet(nameof(MultipleUnitTrainFrontPrefab), TramFrontName, out TrainPrefab tramFront)
                || !TryGet(nameof(NotificationIconPrefab), MarkerTemplate, out NotificationIconPrefab markerTemplate))
                return;

            var wagon = (TrainCarPrefab)wagonTemplate.Clone(WagonName);
            SetOnTramTracks(wagon, tramFront);
            var engine = (TrainEnginePrefab)engineTemplate.Clone(EngineName);
            SetOnTramTracks(engine, tramFront);
            engine.m_MinEngineCount = engine.m_MaxEngineCount = EngineCount;
            engine.m_MinCarriagesPerEngine = engine.m_MaxCarriagesPerEngine = WagonsPerEngine;
            engine.m_Tender = null;

            var stop = (MarkerObjectPrefab)stopTemplate.Clone(StopName);
            stop.Remove<ObsoleteIdentifiers>();
            var transportStop = stop.GetComponent<TransportStop>();
            transportStop.m_TransportType = TransportType.Tram;
            transportStop.m_RouteTrackType = TrackTypes.Tram;

            // A freight stop shows the "B" marker of its transport type, and the line tool only picks a
            // marked stop (MarkerCreateSystem, RouteToolSystem): trams have no cargo marker of their own.
            var marker = (NotificationIconPrefab)markerTemplate.Clone(MarkerName);
            marker.Remove<ObsoleteIdentifiers>();
            marker.GetComponent<TransportStopMarker>().m_TransportType = TransportType.Tram;

            var line = (TransportLinePrefab)lineTemplate.Clone(LineName);
            line.Remove<ObsoleteIdentifiers>();
            line.m_TransportType = TransportType.Tram;
            line.m_RouteTrackType = TrackTypes.Tram;
            line.m_SizeClass = tramLine.m_SizeClass;
            line.m_PathfindPrefab = tramPathfind;
            var tramUi = tramLine.GetComponent<UIObject>();
            var lineUi = line.GetComponent<UIObject>();
            lineUi.m_Group = tramUi.m_Group;
            lineUi.m_Priority = tramUi.m_Priority + 10;
            lineUi.m_Icon = ModIcons.Path(IconName);

            if (!m_PrefabSystem.AddPrefab(wagon) || !m_PrefabSystem.AddPrefab(engine)
                || !m_PrefabSystem.AddPrefab(stop) || !m_PrefabSystem.AddPrefab(marker) || !m_PrefabSystem.AddPrefab(line))
            {
                Mod.Log.Error("Could not register the cargo tram prefabs");
                return;
            }
            Stop = stop;
            Mod.Log.Info($"Cargo tram built: {EngineName} on {EngineTemplate}, {WagonName} on {WagonTemplate} (capacity {wagon.GetComponent<CargoTransport>().m_CargoCapacity}), {LineName} in {tramUi.m_Group.name}");
        }

        /// <summary>Tram tracks, power and handling: a tram's speed and turns, not a mainline train's.</summary>
        private static void SetOnTramTracks(TrainPrefab vehicle, TrainPrefab tram)
        {
            vehicle.Remove<ObsoleteIdentifiers>();
            vehicle.m_TrackType = TrackTypes.Tram;
            // The tram depot only draws electric vehicles.
            vehicle.m_EnergyType = EnergyTypes.Electricity;
            vehicle.m_MaxSpeed = tram.m_MaxSpeed;
            vehicle.m_Acceleration = tram.m_Acceleration;
            vehicle.m_Braking = tram.m_Braking;
            vehicle.m_Turning = tram.m_Turning;
        }

        private bool TryGet<T>(string type, string name, out T prefab) where T : PrefabBase
        {
            prefab = m_PrefabSystem.TryGetPrefab(new PrefabID(type, name), out var found) ? found as T : null;
            if (prefab == null)
                Mod.Log.Warn($"No cargo tram: no {type} {name}");
            return prefab != null;
        }
    }
}

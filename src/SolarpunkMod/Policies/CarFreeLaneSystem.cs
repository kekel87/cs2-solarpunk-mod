using Colossal.Serialization.Entities;
using Game;
using Game.Areas;
using Game.Buildings;
using Game.Common;
using Game.Net;
using Game.Policies;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using CarLane = Game.Net.CarLane;

namespace SolarpunkMod.Policies
{
    /// <summary>
    /// Makes the streets of car-free districts public-transport-only for the pathfinder, without
    /// saving anything. Right before the game's LanesModifiedSystem reads the lanes it hands to the
    /// pathfinder (all of them after a load, else the created and updated ones), it flags the
    /// district's car lanes PublicOnly, which becomes the ForbidPrivateTraffic rule of their path edge
    /// (PathUtils.GetCarDriveSpecification), as on a bus lane; CarFreeLaneRestoreSystem takes the
    /// flag off right after. The pathfind graph is rebuilt at each load (PathfindQueueSystem.PreDeserialize),
    /// so removing the mod frees the streets. A street on a district border stays open unless both
    /// sides are car-free, the game's own rule for district traffic bans (LanesModifiedSystem.GetRuleFlags).
    /// The timed policies close streets the same way while their time lasts (TimedStreetClosures): the
    /// ciclovía the whole district, school streets the streets the district's schools stand on. When a
    /// time starts or ends, their districts' lanes go back to the pathfinder, as for a policy toggle.
    /// </summary>
    public partial class CarFreeLaneSystem : GameSystemBase
    {
        private CarFreeDistrictPolicySystem m_PolicySystem;
        private SchoolStreetPolicySystem m_SchoolStreetPolicy;
        private CicloviaPolicySystem m_CicloviaPolicy;
        private TimeSystem m_TimeSystem;
        private SimulationSystem m_SimulationSystem;
        private EntityQuery m_SchoolQuery;
        private bool m_SchoolRun;
        private bool m_Ciclovia;
        private EntityQuery m_AllLaneQuery;
        private EntityQuery m_ChangedLaneQuery;
        private EntityQuery m_PolicyEventQuery;
        private EntityQuery m_TimeDataQuery;
        private bool m_Loaded;

        /// <summary>Lanes flagged this frame, for CarFreeLaneRestoreSystem.</summary>
        internal NativeList<Entity> FlaggedLanes;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PolicySystem = World.GetOrCreateSystemManaged<CarFreeDistrictPolicySystem>();
            m_SchoolStreetPolicy = World.GetOrCreateSystemManaged<SchoolStreetPolicySystem>();
            m_CicloviaPolicy = World.GetOrCreateSystemManaged<CicloviaPolicySystem>();
            m_TimeSystem = World.GetOrCreateSystemManaged<TimeSystem>();
            m_SimulationSystem = World.GetOrCreateSystemManaged<SimulationSystem>();
            m_SchoolQuery = GetEntityQuery(ComponentType.ReadOnly<Game.Buildings.School>(), ComponentType.ReadOnly<Building>(),
                ComponentType.ReadOnly<CurrentDistrict>(), ComponentType.Exclude<Deleted>(), ComponentType.Exclude<Temp>());
            m_AllLaneQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadWrite<CarLane>(), ComponentType.ReadOnly<Owner>() },
                None = new[] { ComponentType.ReadOnly<SlaveLane>(), ComponentType.ReadOnly<Deleted>(), ComponentType.ReadOnly<Temp>() },
            });
            m_ChangedLaneQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadWrite<CarLane>(), ComponentType.ReadOnly<Owner>() },
                Any = new[] { ComponentType.ReadOnly<Created>(), ComponentType.ReadOnly<Updated>(), ComponentType.ReadOnly<PathfindUpdated>() },
                None = new[] { ComponentType.ReadOnly<SlaveLane>(), ComponentType.ReadOnly<Deleted>(), ComponentType.ReadOnly<Temp>() },
            });
            m_PolicyEventQuery = GetEntityQuery(ComponentType.ReadOnly<Event>(), ComponentType.ReadOnly<Modify>());
            m_TimeDataQuery = GetEntityQuery(ComponentType.ReadOnly<TimeData>());
            FlaggedLanes = new NativeList<Entity>(64, Allocator.Persistent);
        }

        protected override void OnDestroy()
        {
            FlaggedLanes.Dispose();
            base.OnDestroy();
        }

        protected override void OnGameLoaded(Context serializationContext)
        {
            base.OnGameLoaded(serializationContext);
            m_Loaded = true;
        }

        protected override void OnUpdate()
        {
            var loaded = m_Loaded;
            m_Loaded = false;
            var timeOfDay = m_TimeSystem.normalizedTime;
            var schoolRun = TimedStreetClosures.IsSchoolRun(timeOfDay);
            // The game's own day count, which turns at midnight like normalizedTime: a closure never straddles two days.
            var ciclovia = !m_TimeDataQuery.IsEmpty
                && TimedStreetClosures.IsCiclovia(TimeSystem.GetDay(m_SimulationSystem.frameIndex, m_TimeDataQuery.GetSingleton<TimeData>()), timeOfDay);
            using (var toggled = ToggledDistricts())
            {
                if (schoolRun != m_SchoolRun)
                    AddActiveDistricts(m_SchoolStreetPolicy, toggled);
                if (ciclovia != m_Ciclovia)
                    AddActiveDistricts(m_CicloviaPolicy, toggled);
                if (toggled.Count > 0)
                    MarkDistrictLanes(toggled);
            }
            m_SchoolRun = schoolRun;
            m_Ciclovia = ciclovia;
            var query = loaded ? m_AllLaneQuery : m_ChangedLaneQuery;
            if (query.IsEmpty)
                return;
            using var carFreeDistricts = m_PolicySystem.GetActiveDistricts(Allocator.Temp);
            if (ciclovia)
                AddActiveDistricts(m_CicloviaPolicy, carFreeDistricts);
            using var schoolStreets = schoolRun ? SchoolStreets() : new NativeHashSet<Entity>(0, Allocator.Temp);
            if (carFreeDistricts.IsEmpty && schoolStreets.IsEmpty)
                return;
            using var lanes = query.ToEntityArray(Allocator.Temp);
            foreach (var lane in lanes)
            {
                var carLane = EntityManager.GetComponentData<CarLane>(lane);
                if ((carLane.m_Flags & (CarLaneFlags.PublicOnly | CarLaneFlags.Highway)) != 0
                    || !(IsCarFree(lane, carFreeDistricts) || IsSchoolStreet(lane, schoolStreets)))
                    continue;
                carLane.m_Flags |= CarLaneFlags.PublicOnly;
                EntityManager.SetComponentData(lane, carLane);
                FlaggedLanes.Add(lane);
            }
        }

        /// <summary>Districts whose car-free, school street or ciclovía policy was switched on or off this frame.</summary>
        private NativeHashSet<Entity> ToggledDistricts()
        {
            var districts = new NativeHashSet<Entity>(2, Allocator.Temp);
            if (m_PolicyEventQuery.IsEmpty)
                return districts;
            var carFree = m_PolicySystem.PolicyEntity;
            var schoolStreets = m_SchoolStreetPolicy.PolicyEntity;
            var ciclovia = m_CicloviaPolicy.PolicyEntity;
            using var modifications = m_PolicyEventQuery.ToComponentDataArray<Modify>(Allocator.Temp);
            foreach (var modify in modifications)
            {
                var policy = modify.m_Policy;
                if (policy != Entity.Null && (policy == carFree || policy == schoolStreets || policy == ciclovia)
                    && EntityManager.HasComponent<District>(modify.m_Entity))
                    districts.Add(modify.m_Entity);
            }
            return districts;
        }

        private static void AddActiveDistricts(DistrictPolicySystemBase policy, NativeHashSet<Entity> districts)
        {
            using var active = policy.GetActiveDistricts(Allocator.Temp);
            foreach (var district in active)
                districts.Add(district);
        }

        /// <summary>The road edges the schools of school-street districts stand on.</summary>
        private NativeHashSet<Entity> SchoolStreets()
        {
            using var districts = m_SchoolStreetPolicy.GetActiveDistricts(Allocator.Temp);
            return SchoolStreetsOf(districts);
        }

        /// <summary>The road edges the schools of these districts stand on.</summary>
        private NativeHashSet<Entity> SchoolStreetsOf(NativeHashSet<Entity> districts)
        {
            var streets = new NativeHashSet<Entity>(8, Allocator.Temp);
            if (districts.IsEmpty)
                return streets;
            using var buildings = m_SchoolQuery.ToComponentDataArray<Building>(Allocator.Temp);
            using var schoolDistricts = m_SchoolQuery.ToComponentDataArray<CurrentDistrict>(Allocator.Temp);
            for (var index = 0; index < buildings.Length; index++)
            {
                if (districts.Contains(schoolDistricts[index].m_District) && buildings[index].m_RoadEdge != Entity.Null)
                    streets.Add(buildings[index].m_RoadEdge);
            }
            return streets;
        }

        private bool IsSchoolStreet(Entity lane, NativeHashSet<Entity> schoolStreets) =>
            !schoolStreets.IsEmpty && schoolStreets.Contains(EntityManager.GetComponentData<Owner>(lane).m_Owner) && TryGetBorder(lane, out _);

        /// <summary>
        /// Hands the toggled districts' lanes to the pathfinder again, so their rule follows the policy, with
        /// their schools' streets: a school's street may border other districts on both sides.
        /// </summary>
        private void MarkDistrictLanes(NativeHashSet<Entity> districts)
        {
            using var lanes = m_AllLaneQuery.ToEntityArray(Allocator.Temp);
            using var marked = new NativeList<Entity>(lanes.Length, Allocator.Temp);
            using var schoolStreets = SchoolStreetsOf(districts);
            foreach (var lane in lanes)
            {
                if ((TryGetBorder(lane, out var border) && (districts.Contains(border.m_Left) || districts.Contains(border.m_Right)))
                    || schoolStreets.Contains(EntityManager.GetComponentData<Owner>(lane).m_Owner))
                    marked.Add(lane);
            }
            EntityManager.AddComponent<PathfindUpdated>(marked.AsArray());
            Mod.Log.Info($"Car-free policy toggled: {marked.Length} lanes handed to the pathfinder again");
        }

        private bool IsCarFree(Entity lane, NativeHashSet<Entity> carFreeDistricts)
        {
            if (!TryGetBorder(lane, out var border))
                return false;
            var left = border.m_Left;
            var right = border.m_Right;
            if (!carFreeDistricts.Contains(left) && !carFreeDistricts.Contains(right))
                return false;
            return (left == Entity.Null || carFreeDistricts.Contains(left)) && (right == Entity.Null || carFreeDistricts.Contains(right));
        }

        private bool TryGetBorder(Entity lane, out BorderDistrict border)
        {
            border = default;
            var owner = EntityManager.GetComponentData<Owner>(lane).m_Owner;
            if (!EntityManager.HasComponent<BorderDistrict>(owner))
                return false;
            var prefab = EntityManager.GetComponentData<PrefabRef>(lane).m_Prefab;
            if (!EntityManager.HasComponent<CarLaneData>(prefab) || (EntityManager.GetComponentData<CarLaneData>(prefab).m_RoadTypes & RoadTypes.Car) == 0)
                return false;
            border = EntityManager.GetComponentData<BorderDistrict>(owner);
            return true;
        }
    }

    /// <summary>Takes back the PublicOnly flag CarFreeLaneSystem put on lanes, once the pathfinder has read them.</summary>
    public partial class CarFreeLaneRestoreSystem : GameSystemBase
    {
        private CarFreeLaneSystem m_FlagSystem;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_FlagSystem = World.GetOrCreateSystemManaged<CarFreeLaneSystem>();
        }

        protected override void OnUpdate()
        {
            var lanes = m_FlagSystem.FlaggedLanes;
            if (lanes.Length == 0)
                return;
            foreach (var lane in lanes)
            {
                if (!EntityManager.Exists(lane))
                    continue;
                var carLane = EntityManager.GetComponentData<CarLane>(lane);
                carLane.m_Flags &= ~CarLaneFlags.PublicOnly;
                EntityManager.SetComponentData(lane, carLane);
            }
            lanes.Clear();
        }
    }
}

using Colossal.Serialization.Entities;
using Game;
using Game.Areas;
using Game.Common;
using Game.Net;
using Game.Policies;
using Game.Prefabs;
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
    /// </summary>
    public partial class CarFreeLaneSystem : GameSystemBase
    {
        private CarFreeDistrictPolicySystem m_PolicySystem;
        private EntityQuery m_AllLaneQuery;
        private EntityQuery m_ChangedLaneQuery;
        private EntityQuery m_PolicyEventQuery;
        private bool m_Loaded;

        /// <summary>Lanes flagged this frame, for CarFreeLaneRestoreSystem.</summary>
        internal NativeList<Entity> FlaggedLanes;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PolicySystem = World.GetOrCreateSystemManaged<CarFreeDistrictPolicySystem>();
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
            using var carFreeDistricts = m_PolicySystem.GetCarFreeDistricts(Allocator.Temp);
            using (var toggled = ToggledDistricts())
            {
                if (toggled.Count > 0)
                    MarkDistrictLanes(toggled);
            }
            if (carFreeDistricts.IsEmpty)
                return;

            var query = loaded ? m_AllLaneQuery : m_ChangedLaneQuery;
            if (query.IsEmpty)
                return;
            using var lanes = query.ToEntityArray(Allocator.Temp);
            foreach (var lane in lanes)
            {
                var carLane = EntityManager.GetComponentData<CarLane>(lane);
                if ((carLane.m_Flags & (CarLaneFlags.PublicOnly | CarLaneFlags.Highway)) != 0 || !IsCarFree(lane, carFreeDistricts))
                    continue;
                carLane.m_Flags |= CarLaneFlags.PublicOnly;
                EntityManager.SetComponentData(lane, carLane);
                FlaggedLanes.Add(lane);
            }
        }

        /// <summary>Districts whose car-free policy was switched on or off this frame.</summary>
        private NativeHashSet<Entity> ToggledDistricts()
        {
            var districts = new NativeHashSet<Entity>(2, Allocator.Temp);
            var policy = m_PolicySystem.PolicyEntity;
            if (policy == Entity.Null || m_PolicyEventQuery.IsEmpty)
                return districts;
            using var modifications = m_PolicyEventQuery.ToComponentDataArray<Modify>(Allocator.Temp);
            foreach (var modify in modifications)
            {
                if (modify.m_Policy == policy && EntityManager.HasComponent<District>(modify.m_Entity))
                    districts.Add(modify.m_Entity);
            }
            return districts;
        }

        /// <summary>Hands the toggled districts' lanes to the pathfinder again, so their rule follows the policy.</summary>
        private void MarkDistrictLanes(NativeHashSet<Entity> districts)
        {
            using var lanes = m_AllLaneQuery.ToEntityArray(Allocator.Temp);
            var marked = 0;
            foreach (var lane in lanes)
            {
                if (!TryGetBorder(lane, out var border) || !(districts.Contains(border.m_Left) || districts.Contains(border.m_Right)))
                    continue;
                if (!EntityManager.HasComponent<PathfindUpdated>(lane))
                    EntityManager.AddComponent<PathfindUpdated>(lane);
                marked++;
            }
            Mod.Log.Info($"Car-free policy toggled: {marked} lanes handed to the pathfinder again");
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

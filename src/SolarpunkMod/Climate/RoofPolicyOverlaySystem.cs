using System.Collections.Generic;
using Colossal.Entities;
using Colossal.Mathematics;
using Game;
using Game.Areas;
using Game.Buildings;
using Game.Common;
using Game.Prefabs;
using Game.Rendering;
using Game.Tools;
using SolarpunkMod.Energy;
using SolarpunkMod.Hub;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Transform = Game.Objects.Transform;

namespace SolarpunkMod.Climate
{
    /// <summary>
    /// While the player has a district selected, shows the roofs its policies changed: market gardens
    /// in green under Productive roofs, solar panels in yellow under Citizen solar roofs (both: half and
    /// half). Drawn into the game's overlay buffer, flat just above each roof: no object is added, so
    /// nothing is saved and removing the mod leaves no missing asset.
    /// </summary>
    public partial class RoofPolicyOverlaySystem : GameSystemBase
    {
        private static readonly Color Garden = new Color(0.3f, 0.85f, 0.35f, 0.3f);
        private static readonly Color Solar = new Color(1f, 0.85f, 0.2f, 0.3f);
        private const int FramesBetweenRefreshes = 60;
        private const float RoofClearance = 0.5f;

        private ToolSystem m_ToolSystem;
        private OverlayRenderSystem m_OverlayRenderSystem;
        private ProductiveRoofsPolicySystem m_RoofsPolicy;
        private CitizenSolarPolicySystem m_SolarPolicy;
        private EntityQuery m_BuildingQuery;
        private readonly List<Roof> m_Roofs = new List<Roof>();
        private Entity m_CachedDistrict;
        private int m_FramesUntilRefresh;
        private bool m_Gardens;
        private bool m_Solar;

        private struct Roof
        {
            public float3 Centre;
            public float3 Forward;
            public float HalfDepth;
            public float Width;
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_ToolSystem = World.GetOrCreateSystemManaged<ToolSystem>();
            m_OverlayRenderSystem = World.GetOrCreateSystemManaged<OverlayRenderSystem>();
            m_RoofsPolicy = World.GetOrCreateSystemManaged<ProductiveRoofsPolicySystem>();
            m_SolarPolicy = World.GetOrCreateSystemManaged<CitizenSolarPolicySystem>();
            // The homes and shops UrbanFarmSystem counts.
            m_BuildingQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<Building>(), ComponentType.ReadOnly<CurrentDistrict>(), ComponentType.ReadOnly<PrefabRef>(), ComponentType.ReadOnly<Transform>() },
                Any = new[] { ComponentType.ReadOnly<ResidentialProperty>(), ComponentType.ReadOnly<CommercialProperty>() },
                None = new[] { ComponentType.ReadOnly<Destroyed>(), ComponentType.ReadOnly<Abandoned>(), ComponentType.ReadOnly<Temp>(), ComponentType.ReadOnly<Deleted>() },
            });
        }

        protected override void OnUpdate()
        {
            var district = m_ToolSystem.selected;
            if (district == Entity.Null || !EntityManager.HasComponent<District>(district))
            {
                m_Roofs.Clear();
                m_CachedDistrict = Entity.Null;
                return;
            }
            if (district != m_CachedDistrict || --m_FramesUntilRefresh <= 0)
                CacheRoofs(district);
            if (m_Roofs.Count == 0)
                return;
            var buffer = m_OverlayRenderSystem.GetBuffer(out var dependencies);
            dependencies.Complete();
            foreach (var roof in m_Roofs)
            {
                if (m_Gardens && m_Solar)
                {
                    // Gardens on the front half, panels on the back half.
                    Draw(buffer, Garden, roof.Centre + roof.Forward * roof.HalfDepth / 2f, roof.Forward, roof.HalfDepth / 2f, roof.Width);
                    Draw(buffer, Solar, roof.Centre - roof.Forward * roof.HalfDepth / 2f, roof.Forward, roof.HalfDepth / 2f, roof.Width);
                }
                else
                {
                    Draw(buffer, m_Gardens ? Garden : Solar, roof.Centre, roof.Forward, roof.HalfDepth, roof.Width);
                }
            }
        }

        /// <summary>The selected district's policies and roofs, kept for a second of frames: buildings rarely change.</summary>
        private void CacheRoofs(Entity district)
        {
            m_CachedDistrict = district;
            m_FramesUntilRefresh = FramesBetweenRefreshes;
            m_Roofs.Clear();
            using (var roofDistricts = m_RoofsPolicy.GetActiveDistricts(Allocator.Temp))
                m_Gardens = roofDistricts.Contains(district);
            using (var solarDistricts = m_SolarPolicy.GetActiveDistricts(Allocator.Temp))
                m_Solar = solarDistricts.Contains(district);
            if (!m_Gardens && !m_Solar)
                return;
            using var currentDistricts = m_BuildingQuery.ToComponentDataArray<CurrentDistrict>(Allocator.Temp);
            using var prefabs = m_BuildingQuery.ToComponentDataArray<PrefabRef>(Allocator.Temp);
            using var transforms = m_BuildingQuery.ToComponentDataArray<Transform>(Allocator.Temp);
            for (var index = 0; index < currentDistricts.Length; index++)
            {
                if (currentDistricts[index].m_District != district
                    || !EntityManager.TryGetComponent<ObjectGeometryData>(prefabs[index].m_Prefab, out var geometry))
                    continue;
                m_Roofs.Add(new Roof
                {
                    // Just above the roof, so it reads as painted on it.
                    Centre = transforms[index].m_Position + new float3(0f, geometry.m_Size.y + RoofClearance, 0f),
                    Forward = math.mul(transforms[index].m_Rotation, new float3(0f, 0f, 1f)),
                    HalfDepth = geometry.m_Size.z / 2f,
                    Width = geometry.m_Size.x,
                });
            }
        }

        private static void Draw(OverlayRenderSystem.Buffer buffer, Color color, float3 centre, float3 forward, float halfLength, float width)
        {
            var line = new Line3.Segment(centre - forward * halfLength, centre + forward * halfLength);
            buffer.DrawLine(color, color, 0f, 0, line, width, new float2(0f, 0f));
        }
    }
}

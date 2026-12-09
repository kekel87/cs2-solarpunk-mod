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
    /// half). Drawn into the game's overlay buffer, projected on the buildings: no object is added, so
    /// nothing is saved and removing the mod leaves no missing asset.
    /// </summary>
    public partial class RoofPolicyOverlaySystem : GameSystemBase
    {
        private static readonly Color Garden = new Color(0.3f, 0.85f, 0.35f, 0.45f);
        private static readonly Color Solar = new Color(1f, 0.85f, 0.2f, 0.45f);

        private ToolSystem m_ToolSystem;
        private OverlayRenderSystem m_OverlayRenderSystem;
        private ProductiveRoofsPolicySystem m_RoofsPolicy;
        private CitizenSolarPolicySystem m_SolarPolicy;
        private EntityQuery m_BuildingQuery;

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
                return;
            bool gardens, solar;
            using (var roofDistricts = m_RoofsPolicy.GetActiveDistricts(Allocator.Temp))
                gardens = roofDistricts.Contains(district);
            using (var solarDistricts = m_SolarPolicy.GetActiveDistricts(Allocator.Temp))
                solar = solarDistricts.Contains(district);
            if (!gardens && !solar)
                return;

            var buffer = m_OverlayRenderSystem.GetBuffer(out var dependencies);
            dependencies.Complete();
            using var currentDistricts = m_BuildingQuery.ToComponentDataArray<CurrentDistrict>(Allocator.Temp);
            using var prefabs = m_BuildingQuery.ToComponentDataArray<PrefabRef>(Allocator.Temp);
            using var transforms = m_BuildingQuery.ToComponentDataArray<Transform>(Allocator.Temp);
            for (var index = 0; index < currentDistricts.Length; index++)
            {
                if (currentDistricts[index].m_District != district
                    || !EntityManager.TryGetComponent<ObjectGeometryData>(prefabs[index].m_Prefab, out var geometry))
                    continue;
                var transform = transforms[index];
                var forward = math.mul(transform.m_Rotation, new float3(0f, 0f, 1f));
                var right = math.mul(transform.m_Rotation, new float3(1f, 0f, 0f));
                var halfDepth = geometry.m_Size.z / 2f;
                var width = geometry.m_Size.x;
                if (gardens && solar)
                {
                    // Gardens on the front half, panels on the back half.
                    Draw(buffer, Garden, transform.m_Position + forward * halfDepth / 2f, forward, halfDepth / 2f, width);
                    Draw(buffer, Solar, transform.m_Position - forward * halfDepth / 2f, forward, halfDepth / 2f, width);
                }
                else
                {
                    Draw(buffer, gardens ? Garden : Solar, transform.m_Position, forward, halfDepth, width);
                }
            }
        }

        private static void Draw(OverlayRenderSystem.Buffer buffer, Color color, float3 centre, float3 forward, float halfLength, float width)
        {
            var line = new Line3.Segment(centre - forward * halfLength, centre + forward * halfLength);
            buffer.DrawLine(color, color, 0f, OverlayRenderSystem.StyleFlags.Projected, line, width, new float2(0f, 0f));
        }
    }
}

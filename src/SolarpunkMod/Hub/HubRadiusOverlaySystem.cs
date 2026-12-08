using Colossal.Entities;
using Game;
using Game.Prefabs;
using Game.Rendering;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// While a Local Hub is selected, or previewed by the tool placing one, draws its two delivery radii
    /// on the ground: cargo bikes inside the inner circle, small vehicles inside the outer one (the mod's
    /// options). Drawn into the game's overlay buffer like its own guide lines (GuideLinesSystem),
    /// projected on the terrain.
    /// </summary>
    public partial class HubRadiusOverlaySystem : GameSystemBase
    {
        private static readonly Color SmallVehicleOutline = new Color(0.35f, 0.75f, 0.45f, 0.9f);
        private static readonly Color SmallVehicleFill = new Color(0.35f, 0.75f, 0.45f, 0.06f);
        private static readonly Color CargoBikeOutline = new Color(0.95f, 0.8f, 0.3f, 0.9f);
        private static readonly Color CargoBikeFill = new Color(0.95f, 0.8f, 0.3f, 0.06f);
        private const float OutlineWidth = 3f;

        private ToolSystem m_ToolSystem;
        private OverlayRenderSystem m_OverlayRenderSystem;
        private LocalHubBuildingSystem m_HubBuildingSystem;
        private PrefabSystem m_PrefabSystem;
        private EntityQuery m_PreviewQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_ToolSystem = World.GetOrCreateSystemManaged<ToolSystem>();
            m_OverlayRenderSystem = World.GetOrCreateSystemManaged<OverlayRenderSystem>();
            m_HubBuildingSystem = World.GetOrCreateSystemManaged<LocalHubBuildingSystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_PreviewQuery = GetEntityQuery(ComponentType.ReadOnly<Temp>(), ComponentType.ReadOnly<Game.Buildings.Building>(),
                ComponentType.ReadOnly<PrefabRef>(), ComponentType.ReadOnly<Game.Objects.Transform>(), ComponentType.Exclude<Game.Common.Deleted>());
        }

        protected override void OnUpdate()
        {
            if (!m_HubBuildingSystem.AnyHub)
                return;
            if (IsHub(m_ToolSystem.selected) && EntityManager.TryGetComponent<Game.Objects.Transform>(m_ToolSystem.selected, out var selectedTransform))
            {
                DrawRadii(selectedTransform.m_Position);
                return;
            }
            if (m_ToolSystem.activePrefab == null || !m_PrefabSystem.TryGetEntity(m_ToolSystem.activePrefab, out var activePrefab)
                || !m_HubBuildingSystem.IsHub(activePrefab))
                return;
            using var previews = m_PreviewQuery.ToEntityArray(Allocator.Temp);
            foreach (var preview in previews)
            {
                if (IsHub(preview))
                    DrawRadii(EntityManager.GetComponentData<Game.Objects.Transform>(preview).m_Position);
            }
        }

        private bool IsHub(Entity building) =>
            EntityManager.TryGetComponent<PrefabRef>(building, out var prefabRef) && m_HubBuildingSystem.IsHub(prefabRef.m_Prefab);

        private void DrawRadii(float3 position)
        {
            var smallVehicleRadius = Mod.Settings.HubSmallVehicleRadius;
            var cargoBikeRadius = math.min(Mod.Settings.HubCargoBikeRadius, smallVehicleRadius);
            var buffer = m_OverlayRenderSystem.GetBuffer(out var dependencies);
            dependencies.Complete();
            var flat = new float2(0f, 1f);
            buffer.DrawCircle(SmallVehicleOutline, SmallVehicleFill, OutlineWidth, OverlayRenderSystem.StyleFlags.Projected, flat, position, smallVehicleRadius * 2f);
            buffer.DrawCircle(CargoBikeOutline, CargoBikeFill, OutlineWidth, OverlayRenderSystem.StyleFlags.Projected, flat, position, cargoBikeRadius * 2f);
        }
    }
}

using Colossal.Entities;
using Game;
using Game.Prefabs;
using Game.Rendering;
using Game.Tools;
using Unity.Mathematics;
using UnityEngine;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// While a Local Hub is selected, draws its two delivery radii on the ground: cargo bikes inside the
    /// inner circle, small vehicles inside the outer one (the mod's options). Drawn into the game's
    /// overlay buffer like its own guide lines (GuideLinesSystem), projected on the terrain.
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

        protected override void OnCreate()
        {
            base.OnCreate();
            m_ToolSystem = World.GetOrCreateSystemManaged<ToolSystem>();
            m_OverlayRenderSystem = World.GetOrCreateSystemManaged<OverlayRenderSystem>();
            m_HubBuildingSystem = World.GetOrCreateSystemManaged<LocalHubBuildingSystem>();
        }

        protected override void OnUpdate()
        {
            var selected = m_ToolSystem.selected;
            if (!m_HubBuildingSystem.AnyHub
                || !EntityManager.TryGetComponent<PrefabRef>(selected, out var prefabRef)
                || !m_HubBuildingSystem.IsHub(prefabRef.m_Prefab)
                || !EntityManager.TryGetComponent<Game.Objects.Transform>(selected, out var transform))
                return;

            var smallVehicleRadius = Mod.Settings.HubSmallVehicleRadius;
            var cargoBikeRadius = math.min(Mod.Settings.HubCargoBikeRadius, smallVehicleRadius);
            var buffer = m_OverlayRenderSystem.GetBuffer(out var dependencies);
            dependencies.Complete();
            var flat = new float2(0f, 1f);
            buffer.DrawCircle(SmallVehicleOutline, SmallVehicleFill, OutlineWidth, OverlayRenderSystem.StyleFlags.Projected, flat, transform.m_Position, smallVehicleRadius * 2f);
            buffer.DrawCircle(CargoBikeOutline, CargoBikeFill, OutlineWidth, OverlayRenderSystem.StyleFlags.Projected, flat, transform.m_Position, cargoBikeRadius * 2f);
        }
    }
}

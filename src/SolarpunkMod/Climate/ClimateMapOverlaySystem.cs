using Colossal.Mathematics;
using Game;
using Game.Rendering;
using Game.Simulation;
using Unity.Mathematics;
using UnityEngine;

namespace SolarpunkMod.Climate
{
    /// <summary>
    /// The climate maps, shown one at a time from the city panel: the heat map tints warm cells of the
    /// grid orange and hot ones red (HeatIslandSystem); the flood map tints cells where rain runs off
    /// light blue and those that flood in a storm dark blue (StormwaterSystem). Projected on the terrain
    /// like the game's guide lines, drawn every frame from the last pass; nothing is saved.
    /// </summary>
    public partial class ClimateMapOverlaySystem : GameSystemBase
    {
        public enum Map
        {
            None,
            Heat,
            Flood,
        }

        private static readonly Color Warm = new Color(1f, 0.65f, 0.2f, 0.18f);
        private static readonly Color Hot = new Color(0.95f, 0.2f, 0.1f, 0.3f);
        private static readonly Color Runoff = new Color(0.4f, 0.7f, 1f, 0.18f);
        private static readonly Color Flooding = new Color(0.1f, 0.3f, 0.95f, 0.35f);
        // Rain that runs off below this soaks in somewhere nearby: not shown.
        private const float ShownRunoff = 0.2f;
        // A small gap between cells keeps the grid readable.
        private const float CellGap = 4f;

        private OverlayRenderSystem m_OverlayRenderSystem;
        private HeatIslandSystem m_HeatIslandSystem;
        private StormwaterSystem m_StormwaterSystem;

        public Map Shown { get; set; }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_OverlayRenderSystem = World.GetOrCreateSystemManaged<OverlayRenderSystem>();
            m_HeatIslandSystem = World.GetOrCreateSystemManaged<HeatIslandSystem>();
            m_StormwaterSystem = World.GetOrCreateSystemManaged<StormwaterSystem>();
        }

        protected override void OnUpdate()
        {
            if (Shown == Map.None)
                return;
            var buffer = m_OverlayRenderSystem.GetBuffer(out var dependencies);
            dependencies.Complete();
            var mapSize = (float)CellMapSystem<AirPollution>.kMapSize;
            var cellSize = mapSize / HeatIslandSystem.GridSize;
            var half = cellSize / 2f - CellGap;
            for (var y = 0; y < HeatIslandSystem.GridSize; y++)
            {
                for (var x = 0; x < HeatIslandSystem.GridSize; x++)
                {
                    if (!TryGetColor(x + y * HeatIslandSystem.GridSize, out var color))
                        continue;
                    var centreX = (x + 0.5f) * cellSize - mapSize / 2f;
                    var centreZ = (y + 0.5f) * cellSize - mapSize / 2f;
                    var line = new Line3.Segment(new float3(centreX - half, 0f, centreZ), new float3(centreX + half, 0f, centreZ));
                    buffer.DrawLine(color, color, 0f, OverlayRenderSystem.StyleFlags.Projected, line, 2f * half, new float2(0f, 0f));
                }
            }
        }

        private bool TryGetColor(int cell, out Color color)
        {
            if (Shown == Map.Heat)
            {
                var heat = m_HeatIslandSystem.HeatOfCell(cell);
                color = heat >= HeatIslandSystem.HotCellHeat ? Hot : Warm;
                return heat > 0f;
            }
            var runoff = m_StormwaterSystem.RunoffOfCell(cell);
            color = runoff >= StormwaterSystem.FloodRunoff ? Flooding : Runoff;
            return runoff >= ShownRunoff;
        }
    }
}

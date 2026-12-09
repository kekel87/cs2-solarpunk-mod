using Colossal.Mathematics;
using Game;
using Game.Rendering;
using Game.Simulation;
using Unity.Mathematics;
using UnityEngine;

namespace SolarpunkMod.Climate
{
    /// <summary>
    /// The heat map, shown from the city panel's heat section: each warm cell of the heat island grid
    /// tinted orange, each hot one red, projected on the terrain like the game's guide lines. Drawn every
    /// frame from the last pass of HeatIslandSystem; nothing is saved.
    /// </summary>
    public partial class HeatMapOverlaySystem : GameSystemBase
    {
        private static readonly Color Warm = new Color(1f, 0.65f, 0.2f, 0.18f);
        private static readonly Color Hot = new Color(0.95f, 0.2f, 0.1f, 0.3f);
        // A small gap between cells keeps the grid readable.
        private const float CellGap = 4f;

        private OverlayRenderSystem m_OverlayRenderSystem;
        private HeatIslandSystem m_HeatIslandSystem;

        public bool Visible { get; set; }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_OverlayRenderSystem = World.GetOrCreateSystemManaged<OverlayRenderSystem>();
            m_HeatIslandSystem = World.GetOrCreateSystemManaged<HeatIslandSystem>();
        }

        protected override void OnUpdate()
        {
            if (!Visible)
                return;
            var buffer = m_OverlayRenderSystem.GetBuffer(out var dependencies);
            dependencies.Complete();
            var mapSize = (float)CellMapSystem<AirPollution>.kMapSize;
            var cellSize = mapSize / HeatIslandSystem.GridSize;
            for (var y = 0; y < HeatIslandSystem.GridSize; y++)
            {
                for (var x = 0; x < HeatIslandSystem.GridSize; x++)
                {
                    var heat = m_HeatIslandSystem.HeatOfCell(x + y * HeatIslandSystem.GridSize);
                    if (heat <= 0f)
                        continue;
                    var color = heat >= HeatIslandSystem.HotCellHeat ? Hot : Warm;
                    var centreX = (x + 0.5f) * cellSize - mapSize / 2f;
                    var centreZ = (y + 0.5f) * cellSize - mapSize / 2f;
                    var half = cellSize / 2f - CellGap;
                    var line = new Line3.Segment(new float3(centreX - half, 0f, centreZ), new float3(centreX + half, 0f, centreZ));
                    buffer.DrawLine(color, color, 0f, OverlayRenderSystem.StyleFlags.Projected, line, 2f * half, new float2(0f, 0f));
                }
            }
        }
    }
}

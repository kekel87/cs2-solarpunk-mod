using System.Linq;
using Colossal.Mathematics;
using Game.Prefabs;
using Unity.Mathematics;

namespace SolarpunkMod.Energy
{
    /// <summary>
    /// A building joins the grid only through its own or its upgrades' power line markers
    /// (ElectricityBuildingGraphSystem.FindMarkerNodes): this is the low voltage one of the vanilla
    /// emergency battery station, to put on our producers and their upgrades.
    /// </summary>
    internal static class LowVoltageMarker
    {
        public const string TemplateName = "EmergencyBatteryStation01";

        /// <summary>The template's marker, or null if the battery station has none.</summary>
        public static ObjectSubNetInfo Find(PrefabBase template) =>
            template.GetComponent<ObjectSubNets>()?.m_SubNets
                .FirstOrDefault(subNet => subNet.m_NetPrefab is PowerLinePrefab && subNet.m_NodeIndex.x == subNet.m_NodeIndex.y && subNet.m_BezierCurve.a.z >= 0f);

        /// <summary>A copy of the marker at this point of the lot, as the given node of its net.</summary>
        public static ObjectSubNetInfo At(ObjectSubNetInfo marker, float3 position, int nodeIndex) => new ObjectSubNetInfo
        {
            m_NetPrefab = marker.m_NetPrefab,
            m_BezierCurve = new Bezier4x3(position, position, position, position),
            m_NodeIndex = new int2(nodeIndex, nodeIndex),
            m_ParentMesh = marker.m_ParentMesh,
            m_Upgrades = marker.m_Upgrades,
        };
    }
}

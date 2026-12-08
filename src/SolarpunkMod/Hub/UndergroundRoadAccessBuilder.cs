using Colossal.Mathematics;
using Game.Prefabs;
using Unity.Mathematics;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// Builds the hub's underground delivery access: a road in a tunnel under the lot, running past it
    /// on both sides so the player connects a tunnel road to either end, and a cargo loading marker
    /// beside it. A truck delivering to a building with spawn locations drives to them instead of the
    /// street front (PathfindTargetSeeker.AddBuildingTargets); the marker connects to the nearest lane
    /// in 3D (SpawnLocationConnectionSystem), the tunnel's.
    /// </summary>
    internal static class UndergroundRoadAccessBuilder
    {
        public const string RoadName = "Small Road";

        // Metres from the road's axis, towards the back of the lot.
        private const float LoadingMarkerOffset = 3f;

        public static BuildingExtensionPrefab Build(PrefabBase road, ObjectPrefab loadingMarker, string name, BuildingPrefab[] hosts,
            uint cost, int upkeep, float roadZ, float roadHalfLength, float roadDepth, string icon)
        {
            var access = PrefabBase.Create<BuildingExtensionPrefab>(name);

            var upgrade = access.AddComponent<ServiceUpgrade>();
            upgrade.m_Buildings = hosts;
            upgrade.m_UpgradeCost = cost;
            upgrade.m_XPReward = 50;

            var consumption = access.AddComponent<ServiceConsumption>();
            consumption.m_Upkeep = upkeep;
            consumption.m_ElectricityConsumption = 500;

            // Parent mesh index 0 keeps the depth, as for the underground freight quay (RailQuayBuilder).
            var start = new float3(-roadHalfLength, -roadDepth, roadZ);
            var end = new float3(roadHalfLength, -roadDepth, roadZ);
            access.AddComponent<ObjectSubNets>().m_SubNets = new[]
            {
                new ObjectSubNetInfo
                {
                    m_NetPrefab = (NetPrefab)road,
                    m_BezierCurve = new Bezier4x3(start, math.lerp(start, end, 1f / 3f), math.lerp(start, end, 2f / 3f), end),
                    m_ParentMesh = new int2(0),
                },
            };
            access.AddComponent<ObjectSubObjects>().m_SubObjects = new[]
            {
                new ObjectSubObjectInfo
                {
                    m_Object = loadingMarker,
                    m_Position = new float3(0f, -roadDepth, roadZ - LoadingMarkerOffset),
                    m_ParentMesh = 0,
                },
            };

            access.AddComponent<UIObject>().m_Icon = icon;
            Mod.Log.Info($"{name} built, road {road.name} at z={roadZ} y={-roadDepth}, loading marker {loadingMarker.name}");
            return access;
        }
    }
}

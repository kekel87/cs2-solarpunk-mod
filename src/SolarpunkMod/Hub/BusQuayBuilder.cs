using Game.Prefabs;
using Unity.Mathematics;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// Builds the hub's bus quay: the integrated bus stop of the game's bus stations as a sub-object on
    /// the pavement in front of the lot. Its waypoint connects to the street's car lane and sidewalk
    /// nearby (WaypointConnectionSystem.FindLane), so the bus line tool takes the hub as a stop. The
    /// street stop ("Bus Stop") cannot serve: it is a net object, attached to a road edge by the tool.
    /// </summary>
    internal static class BusQuayBuilder
    {
        public const string StopName = "Integrated Bus Stop";

        // Metres beyond the lot's front edge (local +Z), on the pavement.
        private const float PavementOffset = 1.5f;

        public static BuildingExtensionPrefab Build(ObjectPrefab stop, string name, BuildingPrefab[] hosts, uint cost, int upkeep,
            int lotDepth, string icon)
        {
            var quay = PrefabBase.Create<BuildingExtensionPrefab>(name);

            var upgrade = quay.AddComponent<ServiceUpgrade>();
            upgrade.m_Buildings = hosts;
            upgrade.m_UpgradeCost = cost;
            upgrade.m_XPReward = 20;

            quay.AddComponent<ServiceConsumption>().m_Upkeep = upkeep;

            var frontZ = lotDepth * 4f;
            quay.AddComponent<ObjectSubObjects>().m_SubObjects = new[]
            {
                new ObjectSubObjectInfo
                {
                    m_Object = stop,
                    m_Position = new float3(0f, 0f, frontZ + PavementOffset),
                    m_Rotation = quaternion.identity,
                    m_ParentMesh = -1,
                },
            };
            quay.AddComponent<UIObject>().m_Icon = icon;
            Mod.Log.Info($"{name} built, stop {stop.name} at z={frontZ + PavementOffset}");
            return quay;
        }
    }
}

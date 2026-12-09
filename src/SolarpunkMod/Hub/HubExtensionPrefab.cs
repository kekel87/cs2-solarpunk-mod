using Game.Prefabs;

namespace SolarpunkMod.Hub
{
    /// <summary>A modelless extension of one hub size, offered in the hub's extension panel.</summary>
    public static class HubExtensionPrefab
    {
        public static BuildingExtensionPrefab Build(BuildingPrefab hub, string nameSuffix, uint cost, int upkeep, string icon)
        {
            var prefab = PrefabBase.Create<BuildingExtensionPrefab>(hub.name + nameSuffix);
            var upgrade = prefab.AddComponent<Game.Prefabs.ServiceUpgrade>();
            upgrade.m_Buildings = new[] { hub };
            upgrade.m_UpgradeCost = cost;
            upgrade.m_XPReward = 20;
            prefab.AddComponent<ServiceConsumption>().m_Upkeep = upkeep;
            prefab.AddComponent<UIObject>().m_Icon = icon;
            return prefab;
        }
    }
}

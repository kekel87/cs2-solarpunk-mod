using System.Collections.Generic;
using System.Linq;
using Colossal.Localization;
using Colossal.Serialization.Entities;
using Game;
using Game.Prefabs;
using Game.SceneFlow;
using Unity.Entities;

namespace SolarpunkMod.Climate
{
    /// <summary>
    /// The river cooling plant (idea 22, Paris's cooling network fed by the Seine): a clone of the vanilla
    /// water pumping station, placed on the shore the same way. River water cools the buildings around
    /// instead of their air conditioners: the power those no longer draw counts as the plant's production,
    /// and the cells around it cool down on the heat map (HeatIslandSystem). It still sends a share of the
    /// water it draws to the network. Nothing but the building is saved.
    /// </summary>
    public partial class RiverCoolingSystem : GameSystemBase
    {
        public const string PrefabName = "SolarpunkRiverCooling";
        private const string TemplateName = "WaterPumpingStation01";

        // Balancing (Claude, 09/12/2026, to review): 3 MW of air conditioning saved (game unit: 100 W); heat taken
        // off its heat map cell and the four next to it, on the 0-1 scale where 0.5 is a heat island.
        public const int CoolingPower = 30000;
        public const float HeatReduction = 0.3f;
        private const int WaterCapacityShare = 4;
        private const uint ConstructionCost = 60000;
        private const int Upkeep = 4000;

        private PrefabSystem m_PrefabSystem;
        private PrefabBase m_Prefab;

        /// <summary>The plant's prefab entity, or Entity.Null when it could not be built.</summary>
        public Entity PrefabEntity => m_Prefab != null && m_PrefabSystem.TryGetEntity(m_Prefab, out var entity) ? entity : Entity.Null;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
        }

        protected override void OnUpdate()
        {
        }

        /// <summary>
        /// A pumping station only draws power, by its road: to feed the grid, the plant needs a power line
        /// marker, a metre inside the front of its lot, by the street.
        /// </summary>
        private void AddGridMarker(BuildingPrefab prefab)
        {
            if (!m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingPrefab), Energy.LowVoltageMarker.TemplateName), out var battery)
                || !(Energy.LowVoltageMarker.Find(battery) is ObjectSubNetInfo marker))
            {
                Mod.Log.Warn($"{PrefabName}: no low voltage marker found, it feeds only itself");
                return;
            }
            var subNets = prefab.GetComponent<ObjectSubNets>() ?? prefab.AddComponent<ObjectSubNets>();
            var existing = subNets.m_SubNets ?? new ObjectSubNetInfo[0];
            var nodeIndex = 0;
            foreach (var subNet in existing)
                nodeIndex = System.Math.Max(nodeIndex, System.Math.Max(subNet.m_NodeIndex.x, subNet.m_NodeIndex.y) + 1);
            var position = new Unity.Mathematics.float3(0f, 0f, prefab.m_LotDepth * 4f - 1f);
            subNets.m_SubNets = existing.Append(Energy.LowVoltageMarker.At(marker, position, nodeIndex)).ToArray();
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            if (m_Prefab != null)
                return;
            if (!m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingPrefab), TemplateName), out var template))
            {
                Mod.Log.Warn($"No river cooling plant: {TemplateName} not found");
                return;
            }
            var prefab = template.Clone(PrefabName);
            prefab.Remove<ObsoleteIdentifiers>();
            var pump = prefab.GetComponent<WaterPumpingStation>();
            if (pump != null)
                pump.m_Capacity /= WaterCapacityShare;
            var plant = prefab.GetComponent<PowerPlant>() ?? prefab.AddComponent<PowerPlant>();
            plant.m_ElectricityProduction = CoolingPower;
            var placeable = prefab.GetComponent<PlaceableObject>();
            var consumption = prefab.GetComponent<ServiceConsumption>();
            var uiObject = prefab.GetComponent<UIObject>();
            if (placeable == null || consumption == null || uiObject == null)
            {
                Mod.Log.Warn($"No river cooling plant: {TemplateName} lacks its cost, upkeep or menu entry");
                return;
            }
            placeable.m_ConstructionCost = ConstructionCost;
            consumption.m_Upkeep = Upkeep;
            // Its own icon: the template's thumbnail would make it look like a second water pump in the menu.
            uiObject.m_Icon = ModIcons.Path(PrefabName);
            AddGridMarker((BuildingPrefab)prefab);
            if (!m_PrefabSystem.AddPrefab(prefab))
            {
                Mod.Log.Error($"Could not register {PrefabName}");
                return;
            }
            m_Prefab = prefab;
            RegisterTexts();
            Mod.Log.Info($"River cooling plant built from {TemplateName}");
        }

        private static void RegisterTexts()
        {
            var name = $"Assets.NAME[{PrefabName}]";
            var description = $"Assets.DESCRIPTION[{PrefabName}]";
            var megawatts = $"{CoolingPower / 10000f:0.#}";
            var localization = GameManager.instance.localizationManager;
            localization.AddSource("en-US", new MemorySource(new Dictionary<string, string>
            {
                [name] = "River cooling plant",
                [description] = $"Draws cool river water through a network of pipes, as Paris does with the Seine: the buildings around cool without air conditioners. {megawatts} MW of air conditioning the grid no longer supplies, cooler streets on the heat map around it, and a quarter of a pumping station's water for the network.",
            }));
            localization.AddSource("fr-FR", new MemorySource(new Dictionary<string, string>
            {
                [name] = "Centrale de froid fluvial",
                [description] = $"Puise l'eau fraîche de la rivière dans un réseau de tuyaux, comme Paris avec la Seine : les bâtiments alentour se rafraîchissent sans climatiseurs. {megawatts} MW de climatisation que le réseau n'a plus à fournir, des rues plus fraîches sur la carte de chaleur autour d'elle, et le quart de l'eau d'une station de pompage pour le réseau.",
            }));
        }
    }
}

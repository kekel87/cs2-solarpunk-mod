using System.Linq;
using Colossal.Serialization.Entities;
using Game;
using Game.Companies;
using Game.Economy;
using Game.Prefabs;
using SolarpunkMod.Rail;
using SolarpunkMod.Station;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// The Local Hub, a building of our own (plan 012): our model with only the components of a
    /// neighbourhood cargo station, in a "Solarpunk" tab of the Transportation menu. Rail is an
    /// extension added from its panel, the freight quay: a track along the back of the lot and a cargo
    /// train stop, loading into the hub's storage. Built from vanilla prefabs only; without our asset
    /// pack there is no hub, and placed hubs load as missing objects.
    /// Never updated: it only hooks the game preload, so the prefabs exist before a save is read.
    /// </summary>
    public partial class LocalHubBuildingSystem : GameSystemBase
    {
        public const string PrefabName = "SolarpunkLocalHub";
        public const string FreightQuayPrefabName = "SolarpunkLocalHubFreightQuay";
        public const string CategoryName = "SolarpunkCategory";

        private const string ModelName = "SolarpunkLocalHub01";
        private const string HubIcon = "Media/Game/Icons/DeliveryVan.svg";
        private const string FreightQuayIcon = "Media/Game/Icons/CargoTrain.svg";
        private const string CategoryIcon = "Media/Game/Icons/Trees.svg";

        // Lot of our model, street side on +z; the quay runs along the back (assets/buildings/README.md).
        private const int LotWidth = 4;
        private const int LotDepth = 5;
        private const float TrackZ = -14f;
        // Past the lot on both sides, so the player can connect the track.
        private const float TrackHalfLength = 20f;
        private const uint FreightQuayCost = 25000;
        private const int FreightQuayUpkeep = 2500;

        // Balancing from plan 012 (game-designer, 01/12/2026): goods shops sell, no mail, no raw materials.
        private static readonly ResourceInEditor[] ShopGoods =
        {
            ResourceInEditor.ConvenienceFood, ResourceInEditor.Food, ResourceInEditor.Beverages,
            ResourceInEditor.Textiles, ResourceInEditor.Paper, ResourceInEditor.Furniture,
            ResourceInEditor.Electronics, ResourceInEditor.Pharmaceuticals, ResourceInEditor.Plastics,
            ResourceInEditor.Chemicals,
        };

        // Plan 013: the hub's own garbage trucks collect the neighbourhood and empty at the hub, trains take
        // the garbage on to a facility with a rail siding. Nothing processed here.
        private const int GarbageTrucks = 3;
        private const int GarbageCapacity = 200000;
        private const int StoragePerResource = 120000;

        private PrefabSystem m_PrefabSystem;
        private PrefabBase m_Hub;
        // Built once per session, even when a step failed: a retry would register the same names again.
        private bool m_Attempted;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
        }

        protected override void OnUpdate()
        {
        }

        /// <summary>Whether a building prefab is the Local Hub.</summary>
        public bool IsHub(Entity prefab)
        {
            return m_Hub != null && m_PrefabSystem.TryGetEntity(m_Hub, out var entity) && entity == prefab;
        }

        public bool AnyHub => m_Hub != null;

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            if (m_Attempted)
                return;
            m_Attempted = true;

            var model = FindBuilding(ModelName);
            m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingPrefab), CargoUpgradeCloner.TemplateName), out var terminal);
            m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingExtensionPrefab), RailQuayBuilder.TerminalTracksName), out var terminalTracks);
            if (model == null || terminal == null || terminalTracks == null)
            {
                Mod.Log.Info($"Local Hub not available, missing: {(model == null ? $"{ModelName} (Solarpunk asset pack) " : "")}" +
                    $"{(terminal == null ? CargoUpgradeCloner.TemplateName + " " : "")}{(terminalTracks == null ? RailQuayBuilder.TerminalTracksName : "")}");
                return;
            }

            if (terminal.GetComponent<UIObject>()?.m_Group is not UIAssetCategoryPrefab terminalCategory)
            {
                Mod.Log.Warn($"Local Hub not available: {CargoUpgradeCloner.TemplateName} is in no menu tab");
                return;
            }
            var category = BuildCategory(terminalCategory);
            if (!Register(category))
                return;
            var hub = BuildHub((BuildingPrefab)model, terminal, category);
            if (!Register(hub))
                return;
            // The cargo station only gives prefabs with trucks a vehicle count; the hub needs one too.
            EntityManager.AddComponentData(m_PrefabSystem.GetEntity(hub), new TransportCompanyData { m_MaxTransports = CargoUpgradeCloner.NoRoadVehicles });
            m_Hub = hub;
            var freightQuay = RailQuayBuilder.Build(terminal, terminalTracks, FreightQuayPrefabName, new[] { hub }, FreightQuayCost, FreightQuayUpkeep, TrackZ, TrackHalfLength, FreightQuayIcon);
            if (freightQuay != null)
                Register(freightQuay);
        }

        /// <summary>Imported assets cannot be found by PrefabID, which also compares their asset hash.</summary>
        private PrefabBase FindBuilding(string name)
        {
            using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BuildingData>(), ComponentType.ReadOnly<PrefabData>());
            using var entities = query.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                if (m_PrefabSystem.GetPrefabName(entity) == name)
                    return m_PrefabSystem.GetPrefab<PrefabBase>(entity);
            }
            return null;
        }

        /// <summary>Our tab in the Transportation menu, next to the cargo terminal's.</summary>
        private static UIAssetCategoryPrefab BuildCategory(UIAssetCategoryPrefab terminalCategory)
        {
            var category = PrefabBase.Create<UIAssetCategoryPrefab>(CategoryName);
            category.m_Menu = terminalCategory.m_Menu;
            var uiObject = category.AddComponent<UIObject>();
            uiObject.m_Icon = CategoryIcon;
            uiObject.m_Priority = terminalCategory.GetComponent<UIObject>().m_Priority + 1;
            return category;
        }

        /// <summary>
        /// A new prefab with our model's meshes and lot, and only the components a neighbourhood cargo
        /// station needs: no track (the freight quay brings it), no markers or areas (pedestrians and
        /// trucks use the street front, like a shop), no company renting it.
        /// </summary>
        private static BuildingPrefab BuildHub(BuildingPrefab model, PrefabBase terminal, UIGroupPrefab category)
        {
            var hub = PrefabBase.Create<BuildingPrefab>(PrefabName);
            hub.m_Meshes = model.m_Meshes;
            hub.m_LotWidth = LotWidth;
            hub.m_LotDepth = LotDepth;

            hub.AddComponentFrom(terminal.GetComponent<ServiceObject>());
            hub.AddComponentFrom(terminal.GetComponent<CityServiceBuilding>());

            var placeable = hub.AddComponent<PlaceableObject>();
            placeable.m_ConstructionCost = 60000;
            placeable.m_XPReward = 120;

            var consumption = hub.AddComponent<ServiceConsumption>();
            consumption.m_Upkeep = 6000;
            consumption.m_ElectricityConsumption = 2000;
            consumption.m_WaterConsumption = 200;
            consumption.m_GarbageAccumulation = 100;

            var workplace = hub.AddComponent<Workplace>();
            workplace.m_Workplaces = 8;
            workplace.m_Complexity = WorkplaceComplexity.Simple;
            workplace.m_EveningShiftProbability = 0.25f;
            workplace.m_NightShiftProbability = 0f;

            var station = hub.AddComponentFrom(terminal.GetComponent<CargoTransportStation>());
            station.m_TradedResources = ShopGoods.Append(ResourceInEditor.Garbage).ToArray();
            // No trucks of its own: goods arrive by train or by the senders' trucks (vehicle count set after registering).
            station.transports = 0;

            hub.AddComponent<StorageLimit>().storageLimit = StoragePerResource * station.m_TradedResources.Length;

            // After the cargo station: both set the update frame, the garbage facility's must win, as on Tigon's garbage yards.
            var garbage = hub.AddComponent<GarbageFacility>();
            garbage.m_VehicleCapacity = GarbageTrucks;
            garbage.m_GarbageCapacity = GarbageCapacity;
            garbage.m_ProcessingSpeed = 0;
            garbage.m_TransportCapacity = 0;
            garbage.m_LongTermStorage = false;
            garbage.m_IndustrialWasteOnly = false;

            var uiObject = hub.AddComponent<UIObject>();
            uiObject.m_Group = category;
            uiObject.m_Icon = HubIcon;
            Mod.Log.Info($"Local Hub: {PrefabName} built on {ModelName}, components: {string.Join(", ", hub.components.Select(component => component.GetType().Name))}");
            return hub;
        }

        private bool Register(PrefabBase prefab)
        {
            if (m_PrefabSystem.AddPrefab(prefab))
                return true;
            Mod.Log.Error($"Could not register the {prefab.name} prefab");
            return false;
        }
    }
}

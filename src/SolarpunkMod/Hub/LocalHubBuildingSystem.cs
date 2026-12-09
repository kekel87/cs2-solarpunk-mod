using System.Collections.Generic;
using System.Linq;
using Colossal.Entities;
using Colossal.Serialization.Entities;
using Game;
using Game.Companies;
using Game.Economy;
using Game.Prefabs;
using SolarpunkMod.Rail;
using SolarpunkMod.Station;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// The Local Hubs, buildings of our own (plan 012), one per size (plan 018): our model with only the
    /// components of a neighbourhood cargo station, in a "Solarpunk" tab of the Transportation menu.
    /// Rail is an extension added from its panel, the freight quay: a track and a cargo train stop,
    /// along the back of the lot or in a tunnel under it, loading into the hub's storage. Two more
    /// extensions (plan 019): a bus quay on the pavement, and an underground delivery access for trucks. Built from
    /// vanilla prefabs only; a size whose model is missing is skipped, and its placed hubs load as
    /// missing objects.
    /// Never updated: it only hooks the game preload, so the prefabs exist before a save is read.
    /// </summary>
    public partial class LocalHubBuildingSystem : GameSystemBase
    {
        public const string CategoryName = "SolarpunkCategory";

        private static readonly string FreightQuayIcon = ModIcons.Path("SolarpunkFreightQuay");
        private static readonly string RoadAccessIcon = ModIcons.Path("SolarpunkHubRoadAccess");
        private const string BusQuayIcon = "Media/Game/Icons/BusStop.svg";
        private const uint BusQuayCost = 5000;
        private const int BusQuayUpkeep = 300;
        public const string CargoTramQuaySuffix = "CargoTramQuay";
        private const string TrainTrackBuiltRequirement = "Train Track Built Req";
        private const string TrainDevTreeNode = "TrainNode";

        /// <summary>The cargo bikes' reach in metres: within the small vehicles' radius, whatever the settings say.</summary>
        public static int CargoBikeRadius => Unity.Mathematics.math.min(Mod.Settings.HubCargoBikeRadius, Mod.Settings.HubSmallVehicleRadius);
        private static readonly string CargoTramQuayIcon = ModIcons.Path(Rail.CargoTramSystem.IconName);
        // Balancing (Claude, 09/12/2026, to review): a stop and a loading bay, less than the rail quay.
        // Balancing (Claude, 09/12/2026): quays priced by the metre of track (game-designer), all as long as the
        // game's terminal; a tunnel costs nearly twice a surface track.
        private const uint SurfaceQuayCostPerMetre = 110;
        private const uint UndergroundQuayCostPerMetre = 200;
        // The underground road access keeps its own length.
        private const float RoadAccessHalfLength = 30f;
        private const uint CargoTramQuayCostPerMetre = 150;
        // A cargo tram is about 80 m long: its quay is no longer.
        private const float CargoTramQuayHalfLength = 40f;
        private const int CargoTramQuayUpkeep = 1500;
        private const string CargoTramTrackName = "Double Tram Track";
        // Metres from the back of the lot to the track, and beyond each side of the lot, to connect it.
        private const float CargoTramTrackBehindLot = 6f;
        // Metres from the double tram track's centre to each of its two lanes (1.45 measured in game, rounded: a stop takes the nearest lane).
        private const float CargoTramLaneOffset = 1.5f;
        // Balancing (game-designer, 08/12/2026): a short tunnel and a loading bay, 80 % of a surface quay.
        private const uint RoadAccessCost = 20000;
        private const int RoadAccessUpkeep = 1500;
        private static readonly string CategoryIcon = ModIcons.Path("SolarpunkHubCategory");
        // Experience for placing one of our buildings, as a small vanilla service building.
        private const int XPReward = 120;

        // Balancing from plan 012 (game-designer, 01/12/2026): goods shops sell, no mail, no raw materials.
        private static readonly ResourceInEditor[] ShopGoods =
        {
            ResourceInEditor.ConvenienceFood, ResourceInEditor.Food, ResourceInEditor.Beverages,
            ResourceInEditor.Textiles, ResourceInEditor.Paper, ResourceInEditor.Furniture,
            ResourceInEditor.Electronics, ResourceInEditor.Pharmaceuticals, ResourceInEditor.Plastics,
            ResourceInEditor.Chemicals,
        };

        /// <summary>
        /// One size of hub. Lot of its model, street side on +z (assets/buildings/README.md); the quay's
        /// track runs along x at TrackZ, past the lot on both sides so the player can connect it,
        /// TrackDepth metres under the ground. Plan 013: the hub's own garbage trucks collect the
        /// neighbourhood and empty at the hub, trains take the garbage on to a facility with a rail
        /// siding; nothing processed here.
        /// </summary>
        public sealed class HubSize
        {
            public string PrefabName;
            public string ModelName;
            public int LotWidth;
            public int LotDepth;
            public uint ConstructionCost;
            public int Upkeep;
            public int Workplaces;
            public int ElectricityConsumption;
            public int WaterConsumption;
            public int GarbageAccumulation;
            public int GarbageTrucks;
            public int GarbageCapacity;
            public int StoragePerResource;
            public string QuayPrefabName;
            public float TrackZ;
            public float TrackDepth;
            public uint QuayCostPerMetre;
            public int QuayUpkeep;
            public string RoadAccessPrefabName;
            public string BusQuayPrefabName;
            public bool DressedQuay;
            public float RoadZ;
            public float RoadDepth;
        }

        // Balancing: plan 012 (Local Hub), plan 018 (Urban Local Hub, ×1.5), game-designer.
        public static readonly HubSize LocalHub = new HubSize
        {
            PrefabName = "SolarpunkLocalHub", BusQuayPrefabName = "SolarpunkLocalHubBusQuay", ModelName = "SolarpunkLocalHub01", LotWidth = 4, LotDepth = 5,
            ConstructionCost = 60000, Upkeep = 6000, Workplaces = 8,
            ElectricityConsumption = 2000, WaterConsumption = 200, GarbageAccumulation = 100, GarbageTrucks = 3, GarbageCapacity = 200000,
            StoragePerResource = 120000,
            QuayPrefabName = "SolarpunkLocalHubFreightQuay", TrackZ = -14f, TrackDepth = 0f,
            QuayCostPerMetre = SurfaceQuayCostPerMetre, QuayUpkeep = 2500,
            RoadAccessPrefabName = "SolarpunkLocalHubRoadAccess", RoadZ = 8f, RoadDepth = 10f,
        };

        public static readonly HubSize UrbanLocalHub = new HubSize
        {
            PrefabName = "SolarpunkLocalHubLarge", BusQuayPrefabName = "SolarpunkLocalHubLargeBusQuay", ModelName = "SolarpunkLocalHubLarge01", LotWidth = 4, LotDepth = 4,
            ConstructionCost = 90000, Upkeep = 9000, Workplaces = 12,
            ElectricityConsumption = 3000, WaterConsumption = 300, GarbageAccumulation = 150, GarbageTrucks = 5, GarbageCapacity = 300000,
            StoragePerResource = 180000,
            QuayPrefabName = "SolarpunkLocalHubLargeFreightQuay", TrackZ = 0f, TrackDepth = 20f,
            QuayCostPerMetre = UndergroundQuayCostPerMetre, QuayUpkeep = 3500,
            RoadAccessPrefabName = "SolarpunkLocalHubLargeRoadAccess", RoadZ = 6f, RoadDepth = 10f,
        };

        // Plan 019: between the two others, a pavilion over an underground quay; fewer garbage trucks (small forecourt).
        public static readonly HubSize UndergroundLocalHub = new HubSize
        {
            PrefabName = "SolarpunkLocalHubUnderground", BusQuayPrefabName = "SolarpunkLocalHubUndergroundBusQuay", ModelName = "SolarpunkLocalHubUnderground01", LotWidth = 3, LotDepth = 4,
            ConstructionCost = 80000, Upkeep = 8000, Workplaces = 10,
            ElectricityConsumption = 2500, WaterConsumption = 250, GarbageAccumulation = 125, GarbageTrucks = 3, GarbageCapacity = 250000,
            StoragePerResource = 150000,
            QuayPrefabName = "SolarpunkLocalHubUndergroundFreightQuay", TrackZ = 0f, TrackDepth = 20f,
            QuayCostPerMetre = UndergroundQuayCostPerMetre, QuayUpkeep = 3500,
            RoadAccessPrefabName = "SolarpunkLocalHubUndergroundRoadAccess", RoadZ = 6f, RoadDepth = 10f,
        };

        // Plan 019: the smallest, for a few streets: a short siding behind the lot, no underground access.
        // 100 000 per resource: under it a station re-exports what it imports (decision-034).
        public static readonly HubSize Relay = new HubSize
        {
            PrefabName = "SolarpunkLocalHubRelay", BusQuayPrefabName = "SolarpunkLocalHubRelayBusQuay", ModelName = "SolarpunkLocalHubRelay01", LotWidth = 2, LotDepth = 3,
            ConstructionCost = 30000, Upkeep = 3000, Workplaces = 4,
            ElectricityConsumption = 800, WaterConsumption = 80, GarbageAccumulation = 50, GarbageTrucks = 1, GarbageCapacity = 100000,
            StoragePerResource = 100000,
            QuayPrefabName = "SolarpunkLocalHubRelayFreightQuay", TrackZ = -18f, TrackDepth = 0f,
            DressedQuay = true,
            QuayCostPerMetre = SurfaceQuayCostPerMetre, QuayUpkeep = 2000,
        };

        public static readonly HubSize[] Sizes = { LocalHub, UrbanLocalHub, UndergroundLocalHub, Relay };

        /// <summary>How much of one good a hub of this prefab holds at most: its storage limit, shared by the goods it stores.</summary>
        internal static int StockLimitPerGood(EntityManager entityManager, Entity prefab)
        {
            if (!entityManager.TryGetComponent<StorageLimitData>(prefab, out var limit))
                return 0;
            var stored = entityManager.TryGetComponent<StorageCompanyData>(prefab, out var storage) ? storage.m_StoredResources : Resource.NoResource;
            return limit.m_Limit / math.max(1, EconomyUtils.CountResources(stored));
        }

        private PrefabSystem m_PrefabSystem;
        private readonly HashSet<Entity> m_HubPrefabs = new HashSet<Entity>();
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

        /// <summary>Whether a building prefab is a Local Hub, of any size.</summary>
        public bool IsHub(Entity prefab) => m_HubPrefabs.Contains(prefab);

        public bool AnyHub => m_HubPrefabs.Count > 0;

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            if (m_Attempted)
                return;
            m_Attempted = true;

            m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingPrefab), CargoUpgradeCloner.TemplateName), out var terminal);
            m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingExtensionPrefab), RailQuayBuilder.TerminalTracksName), out var terminalTracks);
            if (terminal == null || terminalTracks == null)
            {
                Mod.Log.Warn($"Local Hub not available, missing: {(terminal == null ? CargoUpgradeCloner.TemplateName + " " : "")}{(terminalTracks == null ? RailQuayBuilder.TerminalTracksName : "")}");
                return;
            }
            if (terminal.GetComponent<UIObject>()?.m_Group is not UIAssetCategoryPrefab terminalCategory)
            {
                Mod.Log.Warn($"Local Hub not available: {CargoUpgradeCloner.TemplateName} is in no menu tab");
                return;
            }
            // Models first: without any, no empty tab.
            var models = new Dictionary<HubSize, BuildingPrefab>();
            foreach (var size in Sizes)
            {
                if (ImportedAssets.Find(EntityManager, m_PrefabSystem, size.ModelName) is BuildingPrefab model)
                    models[size] = model;
                else
                    Mod.Log.Info($"{size.PrefabName} not available, missing {size.ModelName} (Solarpunk asset pack)");
            }
            if (models.Count == 0)
                return;
            var category = BuildCategory(terminalCategory);
            if (!Register(category))
                return;
            foreach (var sizeAndModel in models)
                BuildSize(sizeAndModel.Key, sizeAndModel.Value, terminal, terminalTracks, category);
            if (ImportedAssets.Find(EntityManager, m_PrefabSystem, UrbanFarmSystem.VerticalFarmModelName) is BuildingPrefab farmModel)
                Register(WithUnlock(BuildVerticalFarm(farmModel, terminal, category), FirstHubUnlocks()));
            else
                Mod.Log.Info($"{UrbanFarmSystem.VerticalFarmName} not available, missing {UrbanFarmSystem.VerticalFarmModelName} (Solarpunk asset pack)");
        }

        private void BuildSize(HubSize size, BuildingPrefab model, PrefabBase terminal, PrefabBase terminalTracks, UIGroupPrefab category)
        {
            // The large ones come with the game's cargo train terminal, the small ones with the first freight trains.
            var hub = WithUnlock(BuildHub(size, model, terminal, category),
                size.TrackDepth > 0f ? FirstHubUnlocks().Append(terminal) : FirstHubUnlocks());
            if (!Register(hub))
                return;
            var hubPrefab = m_PrefabSystem.GetEntity(hub);
            // The cargo station only gives prefabs with trucks a vehicle count; the hub needs one too.
            EntityManager.AddComponentData(hubPrefab, new TransportCompanyData { m_MaxTransports = CargoUpgradeCloner.NoRoadVehicles });
            m_HubPrefabs.Add(hubPrefab);
            if (m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(MarkerObjectPrefab), BusQuayBuilder.StopName), out var busStop))
                Register(BusQuayBuilder.Build((ObjectPrefab)busStop, size.BusQuayPrefabName, new[] { hub }, BusQuayCost, BusQuayUpkeep,
                    size.LotDepth, BusQuayIcon));
            else
                Mod.Log.Warn($"No {size.BusQuayPrefabName}: missing {BusQuayBuilder.StopName}");
            BuildCargoTramQuay(size, hub, terminal, terminalTracks);
            foreach (var extension in Waste.HubWasteExtensionSystem.Extensions)
                Register(Waste.HubWasteExtensionSystem.Build(m_PrefabSystem, hub, extension));
            var freightQuay = RailQuayBuilder.Build(terminal, terminalTracks, size.QuayPrefabName, new[] { hub },
                RailQuayBuilder.CostOf(RailQuayBuilder.TrainQuayHalfLength, size.QuayCostPerMetre), size.QuayUpkeep,
                size.TrackZ, RailQuayBuilder.TrainQuayHalfLength, FreightQuayIcon, size.TrackDepth);
            if (freightQuay != null)
            {
                // The Local Hub's model has its own covered quay; the relay's surface track gets the platform modules.
                if (size.DressedQuay)
                    QuayDecor.Dress(EntityManager, m_PrefabSystem, freightQuay, size.TrackZ, RailQuayBuilder.TrainQuayHalfLength);
                Register(freightQuay);
            }

            if (size.RoadAccessPrefabName == null)
                return;
            var loadingMarker = RailQuayBuilder.FindCargoLoadingMarker(terminalTracks) ?? RailQuayBuilder.FindCargoLoadingMarker(terminal);
            if (!m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(RoadPrefab), UndergroundRoadAccessBuilder.RoadName), out var road) || loadingMarker == null)
            {
                Mod.Log.Warn($"No {size.RoadAccessPrefabName}: missing {UndergroundRoadAccessBuilder.RoadName} or a cargo loading marker");
                return;
            }
            Register(UndergroundRoadAccessBuilder.Build((NetPrefab)road, loadingMarker, size.RoadAccessPrefabName, new[] { hub }, RoadAccessCost, RoadAccessUpkeep,
                size.RoadZ, RoadAccessHalfLength, size.RoadDepth, RoadAccessIcon));
        }

        /// <summary>
        /// The cargo tram quay (plan 028): a double tram track just behind the lot with our cargo tram
        /// stop, built like the rail quay. A stop of a building only takes lanes from its own tracks (it
        /// is not attached to the street: Game.Routes.ValidationHelpers.ValidateStop), so the quay brings
        /// its track, which the player connects to the tram network.
        /// </summary>
        private void BuildCargoTramQuay(HubSize size, BuildingPrefab hub, PrefabBase terminal, PrefabBase terminalTracks)
        {
            var cargoTram = World.GetOrCreateSystemManaged<CargoTramSystem>();
            cargoTram.EnsureRegistered();
            var name = size.PrefabName + CargoTramQuaySuffix;
            if (cargoTram.Stop == null || !m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(TrackPrefab), CargoTramTrackName), out var track))
            {
                Mod.Log.Warn($"No {name}: no cargo tram stop or {CargoTramTrackName}");
                return;
            }
            Register(RailQuayBuilder.Build(terminal, terminalTracks, name, new[] { hub },
                RailQuayBuilder.CostOf(CargoTramQuayHalfLength, CargoTramQuayCostPerMetre), CargoTramQuayUpkeep,
                -size.LotDepth * 4f - CargoTramTrackBehindLot, CargoTramQuayHalfLength, CargoTramQuayIcon,
                track: (NetPrefab)track, cargoStop: cargoTram.Stop, laneOffset: CargoTramLaneOffset));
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
        private static BuildingPrefab BuildHub(HubSize size, BuildingPrefab model, PrefabBase terminal, UIGroupPrefab category)
        {
            var hub = PrefabBase.Create<BuildingPrefab>(size.PrefabName);
            hub.m_Meshes = model.m_Meshes;
            hub.m_LotWidth = size.LotWidth;
            hub.m_LotDepth = size.LotDepth;

            hub.AddComponentFrom(terminal.GetComponent<ServiceObject>());
            hub.AddComponentFrom(terminal.GetComponent<CityServiceBuilding>());

            var placeable = hub.AddComponent<PlaceableObject>();
            placeable.m_ConstructionCost = size.ConstructionCost;
            placeable.m_XPReward = XPReward;

            var consumption = hub.AddComponent<ServiceConsumption>();
            consumption.m_Upkeep = size.Upkeep;
            consumption.m_ElectricityConsumption = size.ElectricityConsumption;
            consumption.m_WaterConsumption = size.WaterConsumption;
            consumption.m_GarbageAccumulation = size.GarbageAccumulation;

            var workplace = hub.AddComponent<Workplace>();
            workplace.m_Workplaces = size.Workplaces;
            workplace.m_Complexity = WorkplaceComplexity.Simple;
            workplace.m_EveningShiftProbability = 0.25f;
            workplace.m_NightShiftProbability = 0f;

            var station = hub.AddComponentFrom(terminal.GetComponent<CargoTransportStation>());
            station.m_TradedResources = ShopGoods.Append(ResourceInEditor.Garbage).ToArray();
            // No trucks of its own: goods arrive by train or by the senders' trucks (vehicle count set after registering).
            station.transports = 0;

            hub.AddComponent<StorageLimit>().storageLimit = size.StoragePerResource * station.m_TradedResources.Length;

            // After the cargo station: both set the update frame, the garbage facility's must win, as on Tigon's garbage yards.
            var garbage = hub.AddComponent<GarbageFacility>();
            garbage.m_VehicleCapacity = size.GarbageTrucks;
            garbage.m_GarbageCapacity = size.GarbageCapacity;
            garbage.m_ProcessingSpeed = 0;
            garbage.m_TransportCapacity = 0;
            garbage.m_LongTermStorage = false;
            garbage.m_IndustrialWasteOnly = false;

            var uiObject = hub.AddComponent<UIObject>();
            uiObject.m_Group = category;
            // Each size its own icon, named after its prefab.
            uiObject.m_Icon = ModIcons.Path(size.PrefabName);
            Mod.Log.Info($"Local Hub: {size.PrefabName} built on {size.ModelName}, components: {string.Join(", ", hub.components.Select(component => component.GetType().Name))}");
            return hub;
        }

        /// <summary>
        /// The vertical farm (plan 024, step 3): our model, a city service building with workers, power
        /// and water, and nothing else; UrbanFarmSystem delivers its food to the nearest hub.
        /// </summary>
        private static BuildingPrefab BuildVerticalFarm(BuildingPrefab model, PrefabBase terminal, UIGroupPrefab category)
        {
            var farm = PrefabBase.Create<BuildingPrefab>(UrbanFarmSystem.VerticalFarmName);
            farm.m_Meshes = model.m_Meshes;
            farm.m_LotWidth = UrbanFarmSystem.VerticalFarmLotSize;
            farm.m_LotDepth = UrbanFarmSystem.VerticalFarmLotSize;
            farm.AddComponentFrom(terminal.GetComponent<ServiceObject>());
            farm.AddComponentFrom(terminal.GetComponent<CityServiceBuilding>());
            // Gives the farm an Efficiency buffer, which the game fills for power, water and staff.
            farm.AddComponent<BuildingEfficiency>();
            var placeable = farm.AddComponent<PlaceableObject>();
            placeable.m_ConstructionCost = UrbanFarmSystem.VerticalFarmCost;
            placeable.m_XPReward = XPReward;
            var consumption = farm.AddComponent<ServiceConsumption>();
            consumption.m_Upkeep = UrbanFarmSystem.VerticalFarmUpkeep;
            consumption.m_ElectricityConsumption = UrbanFarmSystem.VerticalFarmElectricity;
            consumption.m_WaterConsumption = UrbanFarmSystem.VerticalFarmWater;
            consumption.m_GarbageAccumulation = UrbanFarmSystem.VerticalFarmGarbage;
            var workplace = farm.AddComponent<Workplace>();
            workplace.m_Workplaces = UrbanFarmSystem.VerticalFarmWorkplaces;
            workplace.m_Complexity = WorkplaceComplexity.Simple;
            workplace.m_EveningShiftProbability = 0.25f;
            workplace.m_NightShiftProbability = 0f;
            var uiObject = farm.AddComponent<UIObject>();
            uiObject.m_Group = category;
            uiObject.m_Icon = UrbanFarmSystem.Icon;
            return farm;
        }

        /// <summary>
        /// What the first hubs wait for in the game's progression: a train track built and the trains of the
        /// development tree, as the game's cargo terminal (which also waits for a rail yard). One missing is
        /// left out: the hubs then come earlier rather than never.
        /// </summary>
        private IEnumerable<PrefabBase> FirstHubUnlocks()
        {
            foreach (var (type, name) in new[] { (nameof(ObjectBuiltRequirementPrefab), TrainTrackBuiltRequirement), (nameof(DevTreeNodePrefab), TrainDevTreeNode) })
            {
                if (m_PrefabSystem.TryGetPrefab(new PrefabID(type, name), out var requirement))
                    yield return requirement;
                else
                    Mod.Log.Warn($"No {name} in the game: the hubs do not wait for it");
            }
        }

        private static T WithUnlock<T>(T prefab, IEnumerable<PrefabBase> requirements) where T : PrefabBase
        {
            if (prefab != null)
                prefab.AddComponent<Unlockable>().m_RequireAll = requirements.ToArray();
            return prefab;
        }

        /// <summary>A null prefab (a builder short of its template, already logged) is skipped.</summary>
        private bool Register(PrefabBase prefab)
        {
            if (prefab == null)
                return false;
            if (m_PrefabSystem.AddPrefab(prefab))
                return true;
            Mod.Log.Error($"Could not register the {prefab.name} prefab");
            return false;
        }
    }
}

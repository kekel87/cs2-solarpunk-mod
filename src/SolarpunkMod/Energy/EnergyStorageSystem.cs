using System.Collections.Generic;
using System.Linq;
using Colossal.Mathematics;
using Colossal.Serialization.Entities;
using Game;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace SolarpunkMod.Energy
{
    /// <summary>
    /// The energy storages (plan 021, module 16): copies of the game's emergency battery station, each
    /// with its own power, duration and cost, in the Electricity menu. The game discharges batteries
    /// only on a shortfall and charges them only on a surplus, after the producers
    /// (ElectricityFlowJob.cs:133-161, 232-240); capacity is in hours at full power ×85 ticks
    /// (BatteryData.capacityTicks). The short ones take our battery yard model on a smaller lot; the
    /// others keep the vanilla model until ours are made.
    /// Uninstalling: a placed storage loads as a missing object.
    /// Never updated: it only hooks the game preload, so the prefabs exist before a save is read.
    /// </summary>
    public partial class EnergyStorageSystem : GameSystemBase
    {
        private const string TemplateName = "EmergencyBatteryStation01";
        // Battery cabinets, side by side on the front of the host's lot, beside the power marker: vanilla props
        // of the battery station.
        private static readonly string[] CabinetProps = { "CommercialACMachineRoof05", "ElectricalBox01", "CommercialACMachineRoof05" };
        private const float CabinetSpacing = 2.5f;
        private const float CabinetSetback = 3f;

        /// <summary>The storages and battery upgrades of the mod, by prefab name, once registered.</summary>
        public static readonly HashSet<string> OurStorageNames = new HashSet<string>();

        /// <summary>
        /// Prefab name (a save identifier: never rename), power, hours at full power, cost, monthly
        /// upkeep, which of our models it takes (null: the vanilla one), and its menu icon (a clone has none: the
        /// game would try a live thumbnail of the model and show an empty picture).
        /// </summary>
        private static readonly (string name, int power, float hours, uint cost, int upkeep, string model, string icon)[] Storages =
        {
            ("SolarpunkFlywheelStorage", 2000000, 0.25f, 45000, 3000, BatteryYard, ModIcons.Path("SolarpunkFlywheelStorage")),
            ("SolarpunkSodiumBattery", 2000000, 4f, 200000, 20000, BatteryYard, ModIcons.Path("SolarpunkSodiumBattery")),
            ("SolarpunkGravityTower", 1500000, 6f, 360000, 25000, GravityTower, ModIcons.Path("SolarpunkGravityTower")),
            ("SolarpunkSandBattery", 500000, 24f, 120000, 8000, BatteryYard, ModIcons.Path("SolarpunkSandBattery")),
            ("SolarpunkPumpedHydro", 2500000, 10f, 560000, 38000, null, ModIcons.Path("SolarpunkPumpedHydro")),
            ("SolarpunkCompressedAir", 2000000, 12f, 400000, 27000, TankYard, ModIcons.Path("SolarpunkCompressedAir")),
            ("SolarpunkGreenHydrogen", 500000, 48f, 270000, 20000, TankYard, ModIcons.Path("SolarpunkGreenHydrogen")),
        };

        /// <summary>
        /// The game computes a battery's ticks as 85 × capacity in 32-bit integers
        /// (BatteryData.capacityTicks): above this, it overflows and the battery breaks. Upgrades add
        /// up with their host's own battery.
        /// </summary>
        private const int MaxCapacity = int.MaxValue / 85;

        private const string BatteryYard = "SolarpunkBatteryYard01";
        private const string GravityTower = "SolarpunkGravityTower01";
        private const string TankYard = "SolarpunkTankYard01";

        /// <summary>
        /// Our models' lots, in cells, and where their transformer stands (the high voltage marker),
        /// in game space (the street is at +z).
        /// </summary>
        private static readonly Dictionary<string, (int width, int depth, float3 transformer)> ModelLots = new Dictionary<string, (int, int, float3)>
        {
            [BatteryYard] = (6, 4, new float3(-18f, 0f, -12f)),
            [GravityTower] = (4, 4, new float3(-10.5f, 0f, -12f)),
            [TankYard] = (6, 4, new float3(-18f, 0f, -12f)),
        };

        /// <summary>The molten salt tank, an upgrade of the solar power stations: it carries their output into the night.</summary>
        private const string MoltenSaltName = "SolarpunkMoltenSalt";
        private const int MoltenSaltPower = 1000000;
        private const float MoltenSaltHours = 8f;
        private const uint MoltenSaltCost = 90000;
        private const int MoltenSaltUpkeep = 6000;
        private static readonly string MoltenSaltIcon = ModIcons.Path(MoltenSaltName);

        /// <summary>
        /// Battery upgrades of buildings without power line markers of their own: one upgrade per host,
        /// named name + host name (a save identifier, never rename). The game gives the host a battery (Battery.GetUpgradeComponents); the upgrade
        /// brings the marker it joins the grid by. Second-life batteries: the worn packs of the electric
        /// buses and trams, kept at the depot. Neighbourhood battery: the hub's electric cargo bikes and
        /// vans, plugged in overnight, give their charge back to the grid (bidirectional charging, Utrecht).
        /// </summary>
        private static readonly (string name, string[] hosts, int power, float hours, uint cost, int upkeep, string icon)[] MarkedBatteryUpgrades =
        {
            ("SolarpunkDepotBatteries", new[] { "BusDepot01", "TramDepot01" }, 1000000, 4f, 70000, 4000, ModIcons.Path("SolarpunkDepotBatteries")),
            ("SolarpunkHubFleetBattery", Hub.LocalHubBuildingSystem.Sizes.Select(size => size.PrefabName).ToArray(), 500000, 2f, 30000, 2000,
                ModIcons.Path("SolarpunkHubFleetBattery")),
        };

        // Balancing (Claude, 09/12/2026, to review): 1.5 MW of electric heating saved (game unit: 100 W), about
        // three times what the station itself draws.
        public const string MetroHeatRecoveryName = "SolarpunkMetroHeatRecovery";
        private static readonly string[] MetroHeatRecoveryHosts = { "SubwayStation01", "SubwayStation02", "SubwayStation03" };
        public const int MetroHeatRecoveryPower = 15000;
        private const uint MetroHeatRecoveryCost = 25000;
        private const string MetroHeatRecoveryIcon = "Media/Game/Icons/Heating.svg";
        private const int MetroHeatRecoveryUpkeep = 1000;

        private PrefabSystem m_PrefabSystem;
        private EntityQuery m_SolarStationQuery;
        private bool m_Registered;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_SolarStationQuery = GetEntityQuery(ComponentType.ReadOnly<SolarPoweredData>(), ComponentType.ReadOnly<BuildingData>(),
                ComponentType.ReadOnly<PrefabData>());
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            if (m_Registered)
                return;
            m_Registered = true;

            if (!m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingPrefab), TemplateName), out var template))
            {
                Mod.Log.Warn($"No energy storages: no {TemplateName} prefab");
                return;
            }
            var models = new Dictionary<string, BuildingPrefab>();
            foreach (var name in ModelLots.Keys)
            {
                if (ImportedAssets.Find(EntityManager, m_PrefabSystem, name) is BuildingPrefab model)
                    models[name] = model;
                else
                    Mod.Log.Info($"No {name} (Solarpunk asset pack): its storages keep the vanilla model");
            }
            var built = new List<string>();
            foreach (var storage in Storages)
            {
                var prefab = (BuildingPrefab)template.Clone(storage.name);
                prefab.Remove<ObsoleteIdentifiers>();
                if (storage.model != null && models.TryGetValue(storage.model, out var storageModel))
                    UseModel(prefab, storageModel, ModelLots[storage.model]);
                var battery = prefab.GetComponent<Battery>();
                battery.m_PowerOutput = storage.power;
                battery.m_Capacity = Capacity(storage.name, storage.power, storage.hours);
                prefab.GetComponent<PlaceableObject>().m_ConstructionCost = storage.cost;
                prefab.GetComponent<ServiceConsumption>().m_Upkeep = storage.upkeep;
                prefab.GetComponent<UIObject>().m_Icon = storage.icon;
                if (m_PrefabSystem.AddPrefab(prefab))
                    built.Add(storage.name);
                else
                    Mod.Log.Error($"Could not register the {storage.name} prefab");
            }
            RegisterMoltenSalt(built);
            foreach (var upgrade in MarkedBatteryUpgrades)
                RegisterMarkedUpgrades(upgrade.name, upgrade.hosts, (BuildingPrefab)template, built,
                    (name, hosts) => CreateBatteryUpgrade(name, hosts, upgrade.power, upgrade.hours, upgrade.cost, upgrade.upkeep, upgrade.icon));
            RegisterMarkedUpgrades(MetroHeatRecoveryName, MetroHeatRecoveryHosts, (BuildingPrefab)template, built, CreateMetroHeatRecovery);
            OurStorageNames.UnionWith(built);
            EnergyStorageLocale.Register(built);
            Mod.Log.Info($"Energy storages built on {TemplateName}: {string.Join(", ", built)}");
        }

        private static int Capacity(string name, int power, float hours)
        {
            var capacity = (long)(power * (double)hours);
            if (capacity <= MaxCapacity)
                return (int)capacity;
            Mod.Log.Warn($"{name}: {capacity} Wh is above the game's battery limit, capped at {MaxCapacity}");
            return MaxCapacity;
        }

        /// <summary>
        /// Our model on its own lot. The vanilla sub-objects, paths and terraforming fit the vanilla lot
        /// only; of its sub-nets, only the power line markers stay, moved onto our lot: a battery joins
        /// the grid through them (ElectricityBuildingGraphSystem.FindMarkerNodes), not through its road.
        /// </summary>
        private static void UseModel(BuildingPrefab prefab, BuildingPrefab model, (int width, int depth, float3 transformer) lot)
        {
            prefab.m_Meshes = model.m_Meshes;
            prefab.m_LotWidth = lot.width;
            prefab.m_LotDepth = lot.depth;
            prefab.Remove<ObjectSubObjects>();
            prefab.Remove<ObjectSubAreas>();
            var subNets = prefab.GetComponent<ObjectSubNets>();
            var markers = subNets.m_SubNets.Where(subNet => subNet.m_NetPrefab is PowerLinePrefab && subNet.m_NodeIndex.x == subNet.m_NodeIndex.y).ToArray();
            for (var index = 0; index < markers.Length; index++)
            {
                // High voltage at the back by the transformer, low voltage at the front by the street.
                var position = markers[index].m_BezierCurve.a.z < 0f
                    ? lot.transformer
                    : new float3(index % 2 == 0 ? -4f : 4f, 0f, lot.depth * 4f - 1f);
                markers[index].m_BezierCurve = new Bezier4x3(position, position, position, position);
                markers[index].m_NodeIndex = new int2(index, index);
            }
            subNets.m_SubNets = markers;
            prefab.Remove<ObjectSubLanes>();
            prefab.Remove<BuildingTerraformOverride>();
            prefab.Remove<EffectSource>();
        }

        private void RegisterMoltenSalt(List<string> built)
        {
            var hosts = new List<BuildingPrefab>();
            using (var entities = m_SolarStationQuery.ToEntityArray(Allocator.Temp))
            {
                foreach (var entity in entities)
                {
                    if (m_PrefabSystem.GetPrefab<PrefabBase>(entity) is BuildingPrefab host)
                        hosts.Add(host);
                }
            }
            if (hosts.Count == 0)
            {
                Mod.Log.Warn($"No {MoltenSaltName}: no solar power station found");
                return;
            }
            AddUpgrade(CreateBatteryUpgrade(MoltenSaltName, hosts, MoltenSaltPower, MoltenSaltHours, MoltenSaltCost, MoltenSaltUpkeep, MoltenSaltIcon), hosts, built);
        }

        private void RegisterMarkedUpgrades(string upgradeName, string[] hostNames, BuildingPrefab template, List<string> built,
            System.Func<string, List<BuildingPrefab>, BuildingExtensionPrefab> create)
        {
            // A building joins the grid only through its own or its upgrades' power line markers
            // (ElectricityBuildingGraphSystem.FindMarkerNodes): each upgrade brings a low voltage one of the
            // vanilla battery station, a metre inside the front of its host's lot, by the street, as on our
            // battery yard. One upgrade per host, as the hosts' lots differ in depth.
            var lowVoltageMarker = template.GetComponent<ObjectSubNets>()?.m_SubNets
                .FirstOrDefault(subNet => subNet.m_NetPrefab is PowerLinePrefab && subNet.m_NodeIndex.x == subNet.m_NodeIndex.y && subNet.m_BezierCurve.a.z >= 0f);
            if (lowVoltageMarker == null)
            {
                Mod.Log.Error($"No {upgradeName}: no low voltage marker on {TemplateName}");
                return;
            }
            var cabinets = new List<ObjectPrefab>();
            foreach (var propName in CabinetProps)
            {
                if (m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(StaticObjectPrefab), propName), out var prop) && prop is ObjectPrefab cabinet)
                    cabinets.Add(cabinet);
                else
                    Mod.Log.Warn($"{upgradeName}: prop {propName} not found, no cabinet in its place");
            }
            foreach (var hostName in hostNames)
            {
                if (!m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingPrefab), hostName), out var prefab) || !(prefab is BuildingPrefab host))
                {
                    Mod.Log.Warn($"No {upgradeName} on {hostName}: prefab not found");
                    continue;
                }
                var hosts = new List<BuildingPrefab> { host };
                var extension = create(upgradeName + hostName, hosts);
                var position = new float3(0f, 0f, host.m_LotDepth * 4f - 1f);
                if (cabinets.Count > 0)
                    extension.AddComponent<ObjectSubObjects>().m_SubObjects = Cabinets(cabinets, host.m_LotDepth * 4f - CabinetSetback);
                extension.AddComponent<ObjectSubNets>().m_SubNets = new[]
                {
                    new ObjectSubNetInfo
                    {
                        m_NetPrefab = lowVoltageMarker.m_NetPrefab,
                        m_BezierCurve = new Bezier4x3(position, position, position, position),
                        m_NodeIndex = new int2(0, 0),
                        m_ParentMesh = lowVoltageMarker.m_ParentMesh,
                        m_Upgrades = lowVoltageMarker.m_Upgrades,
                    },
                };
                AddUpgrade(extension, hosts, built);
            }
        }

        private static ObjectSubObjectInfo[] Cabinets(List<ObjectPrefab> cabinets, float z)
        {
            var infos = new ObjectSubObjectInfo[cabinets.Count];
            for (var index = 0; index < cabinets.Count; index++)
            {
                infos[index] = new ObjectSubObjectInfo
                {
                    m_Object = cabinets[index],
                    m_Position = new float3((index - (cabinets.Count - 1) / 2f) * CabinetSpacing + CabinetSpacing * 2f, 0f, z),
                    m_Rotation = quaternion.identity,
                    m_ParentMesh = -1,
                };
            }
            return infos;
        }

        /// <summary>
        /// Heat recovered from the metro's tunnels (London's Bunhill 2): heat pumps in the station's ventilation
        /// warm the homes around, which no longer heat with electricity. The game has no heat network, so the
        /// saved power counts as the station's own production on the grid.
        /// </summary>
        private static BuildingExtensionPrefab CreateMetroHeatRecovery(string name, List<BuildingPrefab> hosts)
        {
            var extension = PrefabBase.Create<BuildingExtensionPrefab>(name);
            var upgrade = extension.AddComponent<ServiceUpgrade>();
            upgrade.m_Buildings = hosts.ToArray();
            upgrade.m_UpgradeCost = MetroHeatRecoveryCost;
            upgrade.m_XPReward = 20;
            extension.AddComponent<ServiceConsumption>().m_Upkeep = MetroHeatRecoveryUpkeep;
            extension.AddComponent<PowerPlant>().m_ElectricityProduction = MetroHeatRecoveryPower;
            extension.AddComponent<UIObject>().m_Icon = MetroHeatRecoveryIcon;
            return extension;
        }

        private BuildingExtensionPrefab CreateBatteryUpgrade(string name, List<BuildingPrefab> hosts, int power, float hours, uint cost, int upkeep, string icon)
        {
            var extension = PrefabBase.Create<BuildingExtensionPrefab>(name);
            var upgrade = extension.AddComponent<ServiceUpgrade>();
            upgrade.m_Buildings = hosts.ToArray();
            upgrade.m_UpgradeCost = cost;
            upgrade.m_XPReward = 20;
            extension.AddComponent<ServiceConsumption>().m_Upkeep = upkeep;
            var battery = extension.AddComponent<Battery>();
            battery.m_PowerOutput = power;
            battery.m_Capacity = Capacity(name, power, hours);
            extension.AddComponent<UIObject>().m_Icon = icon;
            return extension;
        }

        private void AddUpgrade(BuildingExtensionPrefab extension, List<BuildingPrefab> hosts, List<string> built)
        {
            if (m_PrefabSystem.AddPrefab(extension))
            {
                built.Add(extension.name);
                Mod.Log.Info($"{extension.name} offered on {string.Join(", ", hosts.ConvertAll(host => host.name))}");
            }
            else
                Mod.Log.Error($"Could not register the {extension.name} upgrade");
        }
    }
}

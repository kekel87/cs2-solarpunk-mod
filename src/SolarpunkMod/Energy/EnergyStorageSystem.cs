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
        public const string TemplateName = "EmergencyBatteryStation01";

        /// <summary>
        /// Prefab name (a save identifier: never rename), power, hours at full power, cost, monthly
        /// upkeep, whether it takes our battery yard model, and its menu icon (a clone has none: the
        /// game would try a live thumbnail of the model and show an empty picture).
        /// </summary>
        public static readonly (string name, int power, float hours, uint cost, int upkeep, bool batteryYard, string icon)[] Storages =
        {
            ("SolarpunkFlywheelStorage", 2000000, 0.25f, 45000, 3000, true, "Media/Game/Icons/AdvancedRotorSystem.svg"),
            ("SolarpunkSodiumBattery", 2000000, 4f, 200000, 20000, true, "Media/Game/Icons/Electricity.svg"),
            ("SolarpunkGravityTower", 1500000, 6f, 360000, 25000, false, "Media/Game/Icons/BuildingLevel.svg"),
            ("SolarpunkSandBattery", 500000, 24f, 120000, 8000, true, "Media/Game/Icons/Heating.svg"),
            ("SolarpunkPumpedHydro", 2500000, 10f, 560000, 38000, false, "Media/Game/Icons/Dam.svg"),
            ("SolarpunkCompressedAir", 2000000, 12f, 400000, 27000, false, "Media/Game/Icons/AdvancedAirRecycling.svg"),
            ("SolarpunkGreenHydrogen", 500000, 48f, 270000, 20000, false, "Media/Game/Icons/AdvancedElectricity.svg"),
        };

        /// <summary>
        /// The game computes a battery's ticks as 85 × capacity in 32-bit integers
        /// (BatteryData.capacityTicks): above this, it overflows and the battery breaks. Upgrades add
        /// up with their host's own battery.
        /// </summary>
        public const int MaxCapacity = int.MaxValue / 85;

        public const string BatteryYardModelName = "SolarpunkBatteryYard01";
        private const int BatteryYardLotWidth = 6;
        private const int BatteryYardLotDepth = 4;

        /// <summary>The molten salt tank, an upgrade of the solar power stations: it carries their output into the night.</summary>
        public const string MoltenSaltName = "SolarpunkMoltenSalt";
        private const int MoltenSaltPower = 1000000;
        private const float MoltenSaltHours = 8f;
        private const uint MoltenSaltCost = 90000;
        private const int MoltenSaltUpkeep = 6000;
        private const string MoltenSaltIcon = "Media/Game/Icons/Electricity.svg";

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
            var batteryYard = ImportedAssets.Find(EntityManager, m_PrefabSystem, BatteryYardModelName) as BuildingPrefab;
            if (batteryYard == null)
                Mod.Log.Info($"No {BatteryYardModelName} (Solarpunk asset pack): the short storages keep the vanilla model");
            var built = new List<string>();
            foreach (var storage in Storages)
            {
                var prefab = (BuildingPrefab)template.Clone(storage.name);
                prefab.Remove<ObsoleteIdentifiers>();
                if (storage.batteryYard && batteryYard != null)
                    UseBatteryYard(prefab, batteryYard);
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
            RegisterMoltenSalt();
            EnergyStorageLocale.Register();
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
        private static void UseBatteryYard(BuildingPrefab prefab, BuildingPrefab model)
        {
            prefab.m_Meshes = model.m_Meshes;
            prefab.m_LotWidth = BatteryYardLotWidth;
            prefab.m_LotDepth = BatteryYardLotDepth;
            prefab.Remove<ObjectSubObjects>();
            prefab.Remove<ObjectSubAreas>();
            var subNets = prefab.GetComponent<ObjectSubNets>();
            var markers = subNets.m_SubNets.Where(subNet => subNet.m_NetPrefab is PowerLinePrefab && subNet.m_NodeIndex.x == subNet.m_NodeIndex.y).ToArray();
            for (var index = 0; index < markers.Length; index++)
            {
                // High voltage at the back by the transformer, low voltage at the front by the street.
                var position = markers[index].m_BezierCurve.a.z < 0f
                    ? new float3(-18f, 0f, -12f)
                    : new float3(index % 2 == 0 ? -4f : 4f, 0f, BatteryYardLotDepth * 4f - 1f);
                markers[index].m_BezierCurve = new Bezier4x3(position, position, position, position);
                markers[index].m_NodeIndex = new int2(index, index);
            }
            subNets.m_SubNets = markers;
            prefab.Remove<ObjectSubLanes>();
            prefab.Remove<BuildingTerraformOverride>();
            prefab.Remove<EffectSource>();
        }

        private void RegisterMoltenSalt()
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
            var tank = PrefabBase.Create<BuildingExtensionPrefab>(MoltenSaltName);
            var upgrade = tank.AddComponent<ServiceUpgrade>();
            upgrade.m_Buildings = hosts.ToArray();
            upgrade.m_UpgradeCost = MoltenSaltCost;
            upgrade.m_XPReward = 20;
            tank.AddComponent<ServiceConsumption>().m_Upkeep = MoltenSaltUpkeep;
            var battery = tank.AddComponent<Battery>();
            battery.m_PowerOutput = MoltenSaltPower;
            battery.m_Capacity = Capacity(MoltenSaltName, MoltenSaltPower, MoltenSaltHours);
            tank.AddComponent<UIObject>().m_Icon = MoltenSaltIcon;
            if (m_PrefabSystem.AddPrefab(tank))
                Mod.Log.Info($"{MoltenSaltName} offered on {string.Join(", ", hosts.ConvertAll(host => host.name))}");
            else
                Mod.Log.Error($"Could not register the {MoltenSaltName} upgrade");
        }
    }
}

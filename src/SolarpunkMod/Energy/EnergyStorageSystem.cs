using System.Collections.Generic;
using Colossal.Serialization.Entities;
using Game;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod.Energy
{
    /// <summary>
    /// The energy storages (plan 021, module 16): copies of the game's emergency battery station, each
    /// with its own power, duration and cost, in the Electricity menu. The game discharges batteries
    /// only on a shortfall and charges them only on a surplus, after the producers
    /// (ElectricityFlowJob.cs:133-161, 232-240); capacity is in hours at full power ×85 ticks
    /// (BatteryData.capacityTicks). They keep the vanilla model until ours are made.
    /// Uninstalling: a placed storage loads as a missing object.
    /// Never updated: it only hooks the game preload, so the prefabs exist before a save is read.
    /// </summary>
    public partial class EnergyStorageSystem : GameSystemBase
    {
        public const string TemplateName = "EmergencyBatteryStation01";

        /// <summary>Prefab name (a save identifier: never rename), power, hours at full power, cost, monthly upkeep.</summary>
        public static readonly (string name, int power, float hours, uint cost, int upkeep)[] Storages =
        {
            ("SolarpunkFlywheelStorage", 1000000, 0.25f, 60000, 8000),
            ("SolarpunkSodiumBattery", 2000000, 4f, 200000, 20000),
            ("SolarpunkGravityTower", 1500000, 6f, 220000, 15000),
            ("SolarpunkSandBattery", 500000, 24f, 120000, 8000),
            ("SolarpunkPumpedHydro", 4000000, 10f, 900000, 60000),
            ("SolarpunkCompressedAir", 3000000, 12f, 600000, 40000),
            ("SolarpunkGreenHydrogen", 1500000, 72f, 800000, 70000),
        };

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
            var built = new List<string>();
            foreach (var storage in Storages)
            {
                var prefab = template.Clone(storage.name);
                prefab.Remove<ObsoleteIdentifiers>();
                var battery = prefab.GetComponent<Battery>();
                battery.m_PowerOutput = storage.power;
                battery.m_Capacity = (int)(storage.power * storage.hours);
                prefab.GetComponent<PlaceableObject>().m_ConstructionCost = storage.cost;
                prefab.GetComponent<ServiceConsumption>().m_Upkeep = storage.upkeep;
                if (m_PrefabSystem.AddPrefab(prefab))
                    built.Add(storage.name);
                else
                    Mod.Log.Error($"Could not register the {storage.name} prefab");
            }
            RegisterMoltenSalt();
            EnergyStorageLocale.Register();
            Mod.Log.Info($"Energy storages built on {TemplateName}: {string.Join(", ", built)}");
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
            battery.m_Capacity = (int)(MoltenSaltPower * MoltenSaltHours);
            tank.AddComponent<UIObject>().m_Icon = MoltenSaltIcon;
            if (m_PrefabSystem.AddPrefab(tank))
                Mod.Log.Info($"{MoltenSaltName} offered on {string.Join(", ", hosts.ConvertAll(host => host.name))}");
            else
                Mod.Log.Error($"Could not register the {MoltenSaltName} upgrade");
        }
    }
}

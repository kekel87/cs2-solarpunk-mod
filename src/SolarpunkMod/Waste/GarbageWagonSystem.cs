using Colossal.Serialization.Entities;
using Game;
using Game.Economy;
using Game.Prefabs;
using Unity.Entities;

namespace SolarpunkMod.Waste
{
    /// <summary>
    /// Our garbage wagon (plan 013), so cargo trains carry garbage without Tigon: a copy of the vanilla
    /// container wagon that only takes garbage. A cargo train never lists its wagons by resource: at a
    /// stop, each empty wagon is swapped for any unlocked wagon prefab carrying the resource to load
    /// (TransportTrainCarriageSelectData), so registering the prefab is enough. Without a garbage
    /// wagon, the garbage a train should load is dropped without a word. Never Food: depots ask for a
    /// Food wagon when building a cargo train.
    /// Uninstalling: a wagon of ours on the rails keeps its cargo components while its prefab is gone;
    /// whether the game removes it is unverified (plan 013, to check before publishing).
    /// Never updated: it only hooks the game preload, so the prefab exists before a save is read.
    /// </summary>
    public partial class GarbageWagonSystem : GameSystemBase
    {
        public const string WagonName = "SolarpunkGarbageCar";

        private const string TemplateName = "TrainCargoCar01";

        private PrefabSystem m_PrefabSystem;
        private bool m_Registered;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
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

            if (!m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(TrainCarPrefab), TemplateName), out var template))
            {
                Mod.Log.Warn($"No garbage wagon: no {TemplateName} prefab, garbage stays off the rails");
                return;
            }

            var wagon = template.Clone(WagonName);
            wagon.Remove<ObsoleteIdentifiers>();
            var cargo = wagon.GetComponent<CargoTransport>();
            cargo.m_TransportedResources = new[] { ResourceInEditor.Garbage };
            cargo.m_MaxResourceCount = 1;
            if (!m_PrefabSystem.AddPrefab(wagon))
            {
                Mod.Log.Error($"Could not register the {WagonName} prefab");
                return;
            }
            RailSidingLocale.RegisterWagon(WagonName);
            Mod.Log.Info($"{WagonName} built on {TemplateName}, capacity {cargo.m_CargoCapacity}, components: {string.Join(", ", wagon.components.ConvertAll(component => component.GetType().Name))}");
        }
    }
}

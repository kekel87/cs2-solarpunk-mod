using System.Collections.Generic;
using Colossal.Entities;
using Colossal.UI.Binding;
using Game.Buildings;
using Game.Companies;
using Game.Economy;
using Game.Prefabs;
using Game.UI.InGame;
using Unity.Entities;

namespace SolarpunkMod.Waste
{
    /// <summary>
    /// "Rail siding" section of a garbage facility's info panel once our siding is installed (plan 017):
    /// the garbage Local Hubs are sending it by train and how many deliveries are under way, read from
    /// the facility's incoming transfer requests (StorageTransferSystem.AddCargoPathSection; only hubs
    /// send garbage to a siding, GarbageOneWaySystem). What already arrived is not counted: trains
    /// unload in a Burst job of the game (TransportBoardingHelpers).
    /// Read on each panel refresh; nothing kept.
    /// </summary>
    public partial class SolarpunkSidingSection : InfoSectionBase
    {
        private RailSidingSystem m_RailSidingSystem;

        private int m_ExpectedGarbage;
        private int m_Deliveries;
        private readonly HashSet<Entity> m_SendingHubs = new HashSet<Entity>();

        // The UI finds the section by its full type name (UI/src/waste/siding-section.tsx): renaming or
        // moving this class breaks it silently.
        protected override string group => $"{Mod.Id}.{nameof(SolarpunkSidingSection)}";

        protected override void OnCreate()
        {
            base.OnCreate();
            m_RailSidingSystem = World.GetOrCreateSystemManaged<RailSidingSystem>();
        }

        protected override void OnUpdate()
        {
            visible = EntityManager.TryGetComponent<PrefabRef>(selectedEntity, out var prefabRef)
                && m_RailSidingSystem.IsSidingHost(prefabRef.m_Prefab)
                && HasSiding(selectedEntity);
        }

        private bool HasSiding(Entity facility)
        {
            if (!EntityManager.TryGetBuffer<InstalledUpgrade>(facility, true, out var upgrades))
                return false;
            foreach (var upgrade in upgrades)
            {
                if (EntityManager.TryGetComponent<PrefabRef>(upgrade.m_Upgrade, out var upgradePrefab) && m_RailSidingSystem.IsSiding(upgradePrefab.m_Prefab))
                    return true;
            }
            return false;
        }

        protected override void Reset()
        {
            m_ExpectedGarbage = 0;
            m_Deliveries = 0;
            m_SendingHubs.Clear();
        }

        protected override void OnProcess()
        {
            if (!EntityManager.TryGetBuffer<StorageTransferRequest>(selectedEntity, true, out var transfers))
                return;
            foreach (var transfer in transfers)
            {
                if ((transfer.m_Flags & StorageTransferFlags.Incoming) == 0 || transfer.m_Resource != Resource.Garbage)
                    continue;
                m_ExpectedGarbage += transfer.m_Amount;
                m_Deliveries++;
                m_SendingHubs.Add(transfer.m_Target);
            }
        }

        public override void OnWriteProperties(IJsonWriter writer)
        {
            writer.PropertyName("expectedGarbage");
            writer.Write(m_ExpectedGarbage);
            writer.PropertyName("deliveries");
            writer.Write(m_Deliveries);
            writer.PropertyName("sendingHubs");
            writer.Write(m_SendingHubs.Count);
        }
    }
}

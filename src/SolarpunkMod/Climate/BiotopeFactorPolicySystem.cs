using Colossal.Mathematics;
using Colossal.Serialization.Entities;
using Game;
using Game.Areas;
using Game.Common;
using Game.Policies;
using Game.Prefabs;
using Game.Tools;
using SolarpunkMod.Policies;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace SolarpunkMod.Climate
{
    /// <summary>
    /// The "Biotope factor" district policy (plan 026, module 22, after Berlin's BAF): every plot keeps a
    /// share of green and permeable ground, green roofs and facades. The district stays cooler, so its
    /// buildings need less power for cooling, and its residents live better. Both through the game's
    /// own district modifiers: EnergyConsumptionAwareness (AdjustElectricityConsumptionSystem) and
    /// Wellbeing (CitizenHappinessSystem). HeatIslandSystem also cools its heat islands. Never updated:
    /// it only hooks the game preload, so the prefab
    /// exists before a save's policy references are resolved.
    /// </summary>
    public partial class BiotopeFactorPolicySystem : GameSystemBase
    {
        public const string PolicyName = "SolarpunkBiotopeFactor";

        private const string Icon = "Media/Game/Policies/PreferParks.svg";
        // Balancing (Claude, 09/12/2026, to review): green roofs cut cooling needs by a tenth; wellbeing
        // runs around 50, so +5 is felt without beating a park next door.
        public const float ElectricityConsumptionChange = -0.10f;
        public const float WellbeingBonus = 5f;
        // Green roofs and permeable ground take a third off the district's heat.
        public const float HeatFactor = 0.7f;

        private PrefabSystem m_PrefabSystem;
        private PolicyTogglePrefab m_Prefab;
        private EntityQuery m_DistrictQuery;

        public Entity PolicyEntity =>
            m_Prefab != null && m_PrefabSystem.TryGetEntity(m_Prefab, out var entity) ? entity : Entity.Null;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_DistrictQuery = GetEntityQuery(ComponentType.ReadOnly<District>(), ComponentType.ReadOnly<Policy>(),
                ComponentType.Exclude<Deleted>(), ComponentType.Exclude<Temp>());
        }

        /// <summary>Districts where the policy is active.</summary>
        public NativeHashSet<Entity> GetActiveDistricts(Allocator allocator) =>
            PolicyDistricts.GetActive(EntityManager, m_DistrictQuery, PolicyEntity, allocator);

        protected override void OnUpdate()
        {
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            if (m_Prefab != null)
                return;

            var prefab = ScriptableObject.CreateInstance<PolicyTogglePrefab>();
            prefab.name = PolicyName;
            prefab.m_Category = PolicyCategory.Services;
            prefab.AddComponent<UIObject>().m_Icon = Icon;
            prefab.AddComponent<DistrictModifiers>().m_Modifiers = new[]
            {
                new DistrictModifierInfo
                {
                    m_Type = DistrictModifierType.EnergyConsumptionAwareness,
                    m_Mode = ModifierValueMode.Relative,
                    m_Range = new Bounds1(ElectricityConsumptionChange, ElectricityConsumptionChange),
                },
                new DistrictModifierInfo
                {
                    m_Type = DistrictModifierType.Wellbeing,
                    m_Mode = ModifierValueMode.Absolute,
                    m_Range = new Bounds1(WellbeingBonus, WellbeingBonus),
                },
            };
            if (!m_PrefabSystem.AddPrefab(prefab))
            {
                Mod.Log.Error($"Could not register the {PolicyName} policy prefab");
                return;
            }
            m_Prefab = prefab;
        }
    }
}

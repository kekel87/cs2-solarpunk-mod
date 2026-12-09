using Colossal.Mathematics;
using Colossal.Serialization.Entities;
using Game;
using Game.Areas;
using Game.Policies;
using Game.Prefabs;
using UnityEngine;

namespace SolarpunkMod.Energy
{
    /// <summary>
    /// The "Citizen solar roofs" district policy (plan 027, module 7): residents and shops put solar
    /// panels on their roofs and balconies as a cooperative and use their own power first. Through the
    /// game's own district modifiers: EnergyConsumptionAwareness (AdjustElectricityConsumptionSystem)
    /// for the power they no longer draw from the grid, Wellbeing (CitizenHappinessSystem) for the lower
    /// bill. Never updated: it only hooks the game preload, so the prefab exists before a save's policy
    /// references are resolved.
    /// </summary>
    public partial class CitizenSolarPolicySystem : GameSystemBase
    {
        public const string PolicyName = "SolarpunkCitizenSolar";

        // Balancing (Claude, 09/12/2026, to review): rooftop panels cover a share of a home's yearly
        // consumption, not all of it; less wellbeing than the biotope factor, which brings greenery.
        public const float ElectricityConsumptionChange = -0.20f;
        public const float WellbeingBonus = 2f;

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

            var prefab = ScriptableObject.CreateInstance<PolicyTogglePrefab>();
            prefab.name = PolicyName;
            prefab.m_Category = PolicyCategory.Services;
            prefab.AddComponent<UIObject>().m_Icon = ModIcons.Path(PolicyName);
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
                Mod.Log.Error($"Could not register the {PolicyName} policy prefab");
        }
    }
}

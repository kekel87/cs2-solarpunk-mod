using Colossal.Mathematics;
using Colossal.Serialization.Entities;
using Game;
using Game.Areas;
using Game.Prefabs;
using UnityEngine;

namespace SolarpunkMod.Climate
{
    /// <summary>
    /// The "Biotope factor" district policy (plan 026, module 22, after Berlin's BAF): every plot keeps a
    /// share of green and permeable ground, green roofs and facades. The district stays cooler, so its
    /// buildings need less power for cooling, and its residents live better. Both through the game's
    /// own district modifiers: EnergyConsumptionAwareness (AdjustElectricityConsumptionSystem) and
    /// Wellbeing (CitizenHappinessSystem). Never updated: it only hooks the game preload, so the prefab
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
                Mod.Log.Error($"Could not register the {PolicyName} policy prefab");
        }
    }
}

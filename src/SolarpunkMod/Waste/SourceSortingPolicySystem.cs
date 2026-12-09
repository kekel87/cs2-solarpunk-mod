using Colossal.Mathematics;
using Colossal.Serialization.Entities;
using Game;
using Game.Areas;
using Game.Prefabs;
using UnityEngine;

namespace SolarpunkMod.Waste
{
    /// <summary>
    /// The "Source sorting" district policy (plan 022, module 14): households and businesses sort
    /// their waste, so the district leaves less garbage to collect. The game applies the district's
    /// GarbageProduction modifier to every building's garbage (GarbageAccumulationSystem.GetGarbageAccumulation).
    /// Never updated: it only hooks the game preload, so the prefab exists before a save's policy
    /// references are resolved. Uninstalling: the policy leaves the district's list, but its modifier
    /// stays in the saved district until another of its policies changes (to check, plan 022).
    /// </summary>
    public partial class SourceSortingPolicySystem : GameSystemBase
    {
        public const string PolicyName = "SolarpunkSourceSorting";

        private const string Icon = "Media/Game/Policies/Recycling.svg";
        // Glass, paper and packaging leave the residual bin; the composter and the reuse centre (plan 022)
        // take more on top, so sorting alone stays at a quarter.
        public const float GarbageProductionChange = -0.25f;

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
                    m_Type = DistrictModifierType.GarbageProduction,
                    m_Mode = ModifierValueMode.Relative,
                    m_Range = new Bounds1(GarbageProductionChange, GarbageProductionChange),
                },
            };
            if (!m_PrefabSystem.AddPrefab(prefab))
                Mod.Log.Error($"Could not register the {PolicyName} policy prefab");
        }
    }
}

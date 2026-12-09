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
    /// The "Heatwave plan" district policy (plan 026, step 3, after the cooling centres of Paris and
    /// Barcelona's climate shelters): on hot days the district's public buildings open air-conditioned
    /// rooms and neighbours check on old people. HeatIslandSystem halves the heatstroke chance of its
    /// residents. Never updated: it only hooks the game preload, so the prefab exists before a save's
    /// policy references are resolved.
    /// </summary>
    public partial class HeatPlanPolicySystem : GameSystemBase
    {
        public const string PolicyName = "SolarpunkHeatPlan";

        // Balancing (Claude, 09/12/2026, to review): half the heatstrokes, as climate shelters within a
        // short walk of most homes.
        public const float HeatstrokeFactor = 0.5f;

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
            prefab.AddComponent<UIObject>().m_Icon = ModIcons.Path(PolicyName);
            if (!m_PrefabSystem.AddPrefab(prefab))
            {
                Mod.Log.Error($"Could not register the {PolicyName} policy prefab");
                return;
            }
            m_Prefab = prefab;
        }

        /// <summary>Districts where the policy is active.</summary>
        public NativeHashSet<Entity> GetActiveDistricts(Allocator allocator) =>
            PolicyDistricts.GetActive(EntityManager, m_DistrictQuery, PolicyEntity, allocator);
    }
}

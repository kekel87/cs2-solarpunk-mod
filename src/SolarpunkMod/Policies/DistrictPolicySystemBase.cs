using Colossal.Mathematics;
using Colossal.Serialization.Entities;
using Game;
using Game.Areas;
using Game.Common;
using Game.Policies;
using Game.Prefabs;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace SolarpunkMod.Policies
{
    /// <summary>
    /// A district policy of ours: registers its prefab and tells which districts have it. Never updated:
    /// it only hooks the game preload, so the prefab exists before a save's policy references are resolved.
    /// Uninstalling: the policy leaves the district's list, but a modifier stays in the saved district
    /// until another of its policies changes.
    /// </summary>
    public abstract partial class DistrictPolicySystemBase : GameSystemBase
    {
        private PrefabSystem m_PrefabSystem;
        private PolicyTogglePrefab m_Prefab;
        private EntityQuery m_DistrictQuery;

        protected abstract string Name { get; }
        protected abstract PolicyCategory Category { get; }
        protected abstract string Icon { get; }
        /// <summary>The game's district modifiers the policy turns on, or none.</summary>
        protected virtual DistrictModifierInfo[] Modifiers => null;

        public Entity PolicyEntity =>
            m_Prefab != null && m_PrefabSystem.TryGetEntity(m_Prefab, out var entity) ? entity : Entity.Null;

        /// <summary>Districts where the policy is active.</summary>
        public NativeHashSet<Entity> GetActiveDistricts(Allocator allocator) =>
            PolicyDistricts.GetActive(EntityManager, m_DistrictQuery, PolicyEntity, allocator);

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
            prefab.name = Name;
            prefab.m_Category = Category;
            prefab.AddComponent<UIObject>().m_Icon = Icon;
            var modifiers = Modifiers;
            if (modifiers != null)
                prefab.AddComponent<DistrictModifiers>().m_Modifiers = modifiers;
            if (!m_PrefabSystem.AddPrefab(prefab))
            {
                Mod.Log.Error($"Could not register the {Name} policy prefab");
                return;
            }
            m_Prefab = prefab;
        }

        protected static DistrictModifierInfo Modifier(DistrictModifierType type, ModifierValueMode mode, float value) =>
            new DistrictModifierInfo { m_Type = type, m_Mode = mode, m_Range = new Bounds1(value, value) };
    }
}

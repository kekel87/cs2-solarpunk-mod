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
    /// Registers the "Car-free district" policy (plan 023) and tells which districts have it. Its
    /// streets become like bus lanes for the pathfinder: private cars and trucks avoid them, public
    /// transport, services, bicycles and pedestrians do not (CarFreeLaneSystem).
    /// Never updated: it only hooks the game preload, so the prefab exists before a save's policy
    /// references are resolved.
    /// </summary>
    public partial class CarFreeDistrictPolicySystem : GameSystemBase
    {
        public const string PolicyName = "SolarpunkCarFreeDistrict";

        private const string Icon = "Media/Game/Policies/EncourageBiking.svg";

        private PrefabSystem m_PrefabSystem;
        private PolicyTogglePrefab m_Prefab;
        private EntityQuery m_DistrictQuery;

        public Entity PolicyEntity =>
            m_Prefab != null && m_PrefabSystem.TryGetEntity(m_Prefab, out var entity) ? entity : Entity.Null;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_DistrictQuery = GetEntityQuery(
                ComponentType.ReadOnly<District>(),
                ComponentType.ReadOnly<Policy>(),
                ComponentType.Exclude<Deleted>(),
                ComponentType.Exclude<Temp>());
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
            prefab.m_Category = PolicyCategory.Traffic;
            prefab.AddComponent<UIObject>().m_Icon = Icon;
            if (!m_PrefabSystem.AddPrefab(prefab))
            {
                Mod.Log.Error($"Could not register the {PolicyName} policy prefab");
                return;
            }
            m_Prefab = prefab;
        }

        /// <summary>Districts where the policy is active.</summary>
        public NativeHashSet<Entity> GetCarFreeDistricts(Allocator allocator) =>
            PolicyDistricts.GetActive(EntityManager, m_DistrictQuery, PolicyEntity, allocator);
    }
}

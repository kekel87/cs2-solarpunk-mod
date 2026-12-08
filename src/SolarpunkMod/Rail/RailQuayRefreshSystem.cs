using Colossal.Serialization.Entities;
using Game;
using Game.Buildings;
using Game.Common;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod.Rail
{
    /// <summary>
    /// Gives the quays placed before a change of their sub-objects the current ones (the cargo loading
    /// marker, plan 013). The game builds a placed object's sub-objects from its prefab when it is
    /// created or updated, never on load: marking each quay updated once after a load makes the game
    /// rebuild them as for any edited building (SubObjectSystem). Nothing else is written.
    /// Never updated: it only hooks the end of a load.
    /// </summary>
    public partial class RailQuayRefreshSystem : GameSystemBase
    {
        private PrefabSystem m_PrefabSystem;
        private EntityQuery m_ExtensionQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_ExtensionQuery = GetEntityQuery(ComponentType.ReadOnly<Extension>(), ComponentType.ReadOnly<PrefabRef>());
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            if (!mode.IsGame() || RailQuayBuilder.QuayNames.Count == 0)
                return;

            var refreshed = 0;
            using var extensions = m_ExtensionQuery.ToEntityArray(Allocator.Temp);
            foreach (var extension in extensions)
            {
                var prefab = EntityManager.GetComponentData<PrefabRef>(extension).m_Prefab;
                if (!m_PrefabSystem.TryGetPrefab<PrefabBase>(prefab, out var quay) || !RailQuayBuilder.QuayNames.Contains(quay.name))
                    continue;
                EntityManager.AddComponent<Updated>(extension);
                refreshed++;
            }
            if (refreshed > 0)
                Mod.Log.Info($"Rail quays: {refreshed} rebuilt with the current sub-objects");
        }
    }
}

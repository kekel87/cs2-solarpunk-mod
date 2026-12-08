using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod
{
    /// <summary>The models of the Solarpunk asset pack, imported through the game's editor.</summary>
    internal static class ImportedAssets
    {
        /// <summary>Imported assets cannot be found by PrefabID, which also compares their asset hash.</summary>
        public static ObjectPrefab Find(EntityManager entityManager, PrefabSystem prefabSystem, string name)
        {
            using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<ObjectGeometryData>(), ComponentType.ReadOnly<PrefabData>());
            using var entities = query.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                if (prefabSystem.GetPrefabName(entity) == name)
                    return prefabSystem.GetPrefab<ObjectPrefab>(entity);
            }
            return null;
        }
    }
}

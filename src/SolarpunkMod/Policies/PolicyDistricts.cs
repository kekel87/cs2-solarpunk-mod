using Game.Policies;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod.Policies
{
    /// <summary>The districts where a district policy of ours is active.</summary>
    internal static class PolicyDistricts
    {
        public static NativeHashSet<Entity> GetActive(EntityManager entityManager, EntityQuery districtQuery, Entity policy, Allocator allocator)
        {
            var districts = new NativeHashSet<Entity>(4, allocator);
            if (policy == Entity.Null)
                return districts;

            using var entities = districtQuery.ToEntityArray(Allocator.Temp);
            foreach (var district in entities)
            {
                foreach (var districtPolicy in entityManager.GetBuffer<Policy>(district, true))
                {
                    if (districtPolicy.m_Policy == policy && (districtPolicy.m_Flags & PolicyFlags.Active) != 0)
                        districts.Add(district);
                }
            }
            return districts;
        }
    }
}

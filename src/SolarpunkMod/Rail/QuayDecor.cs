using System.Linq;
using Game.Prefabs;
using Unity.Entities;
using Unity.Mathematics;

namespace SolarpunkMod.Rail
{
    /// <summary>
    /// Dresses a surface quay (plan 020): every 8 m along the track on the host's side, in the gap
    /// between the track and the lot, our platform modules, alternating with truck loading docks on a
    /// freight quay.
    /// Imported static objects of the Solarpunk asset pack; without them the quay stays bare.
    /// </summary>
    internal static class QuayDecor
    {
        private const string PlatformModuleName = "SolarpunkPlatformModule01";
        private const string LoadingDockName = "SolarpunkLoadingDock01";

        private const float ModuleLength = 8f;
        // From the track's axis to the module's centre, towards the host (the models' track side faces -Z).
        private const float PlatformOffset = 4f;
        private const float LoadingDockOffset = 4.5f;

        /// <summary>Appends the modules to the quay's sub-objects; leaves the quay bare when a model is missing.</summary>
        public static void Dress(EntityManager entityManager, PrefabSystem prefabSystem, BuildingExtensionPrefab quay,
            float trackZ, float trackHalfLength, bool withLoadingDocks = true)
        {
            var platform = ImportedAssets.Find(entityManager, prefabSystem, PlatformModuleName);
            var dock = ImportedAssets.Find(entityManager, prefabSystem, LoadingDockName);
            if (platform == null || dock == null)
                return;

            var turnedToTrack = quaternion.RotateY(math.PI);
            var count = (int)math.floor(2f * trackHalfLength / ModuleLength) - 1;
            var modules = Enumerable.Range(0, count).Select(index =>
            {
                var isDock = withLoadingDocks && index % 2 == 0;
                return new ObjectSubObjectInfo
                {
                    m_Object = isDock ? dock : platform,
                    m_Position = new float3((index - (count - 1) / 2f) * ModuleLength, 0f,
                        trackZ + (isDock ? LoadingDockOffset : PlatformOffset)),
                    m_Rotation = turnedToTrack,
                    m_ParentMesh = -1,
                };
            });
            var subObjects = quay.GetComponent<ObjectSubObjects>();
            subObjects.m_SubObjects = subObjects.m_SubObjects.Concat(modules).ToArray();
        }
    }
}

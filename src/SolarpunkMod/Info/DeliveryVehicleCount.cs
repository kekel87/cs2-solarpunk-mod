using System;
using Colossal.Entities;
using Game.Vehicles;
using SolarpunkMod.Hub;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod.Info
{
    /// <summary>
    /// Delivery vehicles on the move, split into trucks and the small vehicles of the Local Hub (our
    /// cargo bikes, trikes and kei trucks), with the goods each kind carries outward (a returning
    /// vehicle carries none). A semi-trailer's goods ride in its trailer (DeliveryTruckAISystem walks
    /// the LayoutElement buffer), which has no CarCurrentLane: they are added to its tractor. Shared by
    /// the city panel and the district section. The query needs DeliveryTruck, CarCurrentLane and PrefabRef.
    /// </summary>
    internal readonly struct DeliveryVehicleCount
    {
        public readonly int Trucks;
        public readonly int SmallVehicles;
        public readonly long TruckLoad;
        public readonly long SmallVehicleLoad;

        private DeliveryVehicleCount(int trucks, int smallVehicles, long truckLoad, long smallVehicleLoad)
        {
            Trucks = trucks;
            SmallVehicles = smallVehicles;
            TruckLoad = truckLoad;
            SmallVehicleLoad = smallVehicleLoad;
        }

        /// <param name="isLaneCounted">Which lanes count (a district), or null for the whole city.</param>
        public static DeliveryVehicleCount Of(EntityManager entityManager, EntityQuery query, HubDeliveryVehicles hubVehicles, Func<Entity, bool> isLaneCounted)
        {
            using var entities = query.ToEntityArray(Allocator.Temp);
            using var trucks = query.ToComponentDataArray<DeliveryTruck>(Allocator.Temp);
            using var lanes = query.ToComponentDataArray<CarCurrentLane>(Allocator.Temp);
            using var prefabs = query.ToComponentDataArray<Game.Prefabs.PrefabRef>(Allocator.Temp);
            int truckCount = 0, smallCount = 0;
            long truckLoad = 0, smallLoad = 0;
            for (var i = 0; i < trucks.Length; i++)
            {
                if ((trucks[i].m_State & DeliveryTruckFlags.DummyTraffic) != 0
                    || (isLaneCounted != null && !isLaneCounted(lanes[i].m_Lane)))
                    continue;
                var load = (trucks[i].m_State & DeliveryTruckFlags.Returning) != 0 ? 0 : Load(entityManager, entities[i], trucks[i]);
                if (hubVehicles.IsSmallVehicle(prefabs[i].m_Prefab))
                {
                    smallCount++;
                    smallLoad += load;
                }
                else
                {
                    truckCount++;
                    truckLoad += load;
                }
            }
            return new DeliveryVehicleCount(truckCount, smallCount, truckLoad, smallLoad);
        }

        private static int Load(EntityManager entityManager, Entity vehicle, DeliveryTruck truck)
        {
            var load = truck.m_Amount;
            if (!entityManager.TryGetBuffer<LayoutElement>(vehicle, true, out var layout))
                return load;
            foreach (var element in layout)
            {
                if (element.m_Vehicle != vehicle && entityManager.TryGetComponent<DeliveryTruck>(element.m_Vehicle, out var trailer))
                    load += trailer.m_Amount;
            }
            return load;
        }
    }
}

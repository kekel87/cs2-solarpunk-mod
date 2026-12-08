using System.Collections.Generic;
using Colossal.Entities;
using Colossal.UI.Binding;
using Game.Companies;
using Game.Economy;
using Game.Prefabs;
using Game.UI.InGame;
using Game.Vehicles;
using Unity.Entities;
using Unity.Mathematics;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// "Local Hub" section of a selected hub's info panel: what it delivers to its neighbourhood since
    /// the city was loaded (sales by cargo bike, small vehicle or the shop's own trip, the first two
    /// shown as truck trips avoided, an estimate), the goods it is short of and its shops that waited
    /// or went elsewhere (plan 016), its delivery radii, its own vehicles, and its stock against its
    /// limit per resource. Read on each panel refresh; nothing kept.
    /// </summary>
    public partial class SolarpunkHubSection : InfoSectionBase
    {
        private LocalHubBuildingSystem m_HubBuildingSystem;
        private HubSaleSystem m_HubSaleSystem;

        private HubSaleCount m_Sales;
        private int m_OwnVehicles;
        private int m_StockLimitPerResource;
        private readonly List<(string name, int amount)> m_Stock = new List<(string, int)>();
        private readonly List<Resource> m_ShortResources = new List<Resource>();
        private int m_IncomingTransfers;
        private int m_OutgoingTransfers;

        // Prefixed like any binding group of the mod. The UI finds the section by its full type name
        // (UI/src/hub/hub-section.tsx): renaming or moving this class breaks it silently.
        protected override string group => $"{Mod.Id}.{nameof(SolarpunkHubSection)}";

        protected override void OnCreate()
        {
            base.OnCreate();
            m_HubBuildingSystem = World.GetOrCreateSystemManaged<LocalHubBuildingSystem>();
            m_HubSaleSystem = World.GetOrCreateSystemManaged<HubSaleSystem>();
        }

        protected override void OnUpdate()
        {
            visible = m_HubBuildingSystem.AnyHub
                && EntityManager.TryGetComponent<PrefabRef>(selectedEntity, out var prefabRef)
                && m_HubBuildingSystem.IsHub(prefabRef.m_Prefab);
        }

        protected override void Reset()
        {
            m_Stock.Clear();
            m_ShortResources.Clear();
        }

        protected override void OnProcess()
        {
            m_Sales = m_HubSaleSystem.SaleCountOf(selectedEntity);
            m_HubSaleSystem.ShortResourcesOf(selectedEntity, m_ShortResources);
            m_OwnVehicles = EntityManager.TryGetBuffer<OwnedVehicle>(selectedEntity, true, out var vehicles) ? vehicles.Length : 0;

            var prefab = EntityManager.GetComponentData<PrefabRef>(selectedEntity).m_Prefab;
            var storedResources = EntityManager.TryGetComponent<StorageCompanyData>(prefab, out var storage) ? storage.m_StoredResources : Resource.NoResource;
            var resourceCount = math.max(1, EconomyUtils.CountResources(storedResources));
            m_StockLimitPerResource = EntityManager.TryGetComponent<StorageLimitData>(prefab, out var limit) ? limit.m_Limit / resourceCount : 0;
            if (EntityManager.TryGetBuffer<Resources>(selectedEntity, true, out var resources))
            {
                foreach (var resource in resources)
                {
                    if (resource.m_Resource != Resource.Money && (storedResources & resource.m_Resource) != Resource.NoResource)
                        m_Stock.Add((resource.m_Resource.ToString(), resource.m_Amount));
                }
            }
            m_Stock.Sort((left, right) => right.amount.CompareTo(left.amount));

            m_IncomingTransfers = 0;
            m_OutgoingTransfers = 0;
            if (EntityManager.TryGetBuffer<StorageTransferRequest>(selectedEntity, true, out var transfers))
            {
                foreach (var transfer in transfers)
                {
                    if ((transfer.m_Flags & StorageTransferFlags.Incoming) != 0)
                        m_IncomingTransfers++;
                    else
                        m_OutgoingTransfers++;
                }
            }
        }

        public override void OnWriteProperties(IJsonWriter writer)
        {
            writer.PropertyName("truckTripsAvoided");
            writer.Write(m_Sales.TruckTripsAvoided);
            writer.PropertyName("cargoBikeSales");
            writer.Write(m_Sales.CargoBikeSales);
            writer.PropertyName("smallVehicleSales");
            writer.Write(m_Sales.SmallVehicleSales);
            writer.PropertyName("shopTripSales");
            writer.Write(m_Sales.ShopTripSales);
            writer.PropertyName("shopsWaited");
            writer.Write(m_Sales.ShopsWaited);
            writer.PropertyName("boughtElsewhere");
            writer.Write(m_Sales.BoughtElsewhere);
            writer.PropertyName("shortResources");
            writer.ArrayBegin(m_ShortResources.Count);
            foreach (var resource in m_ShortResources)
                writer.Write(resource.ToString());
            writer.ArrayEnd();
            writer.PropertyName("cargoBikeRadius");
            writer.Write(math.min(Mod.Settings.HubCargoBikeRadius, Mod.Settings.HubSmallVehicleRadius));
            writer.PropertyName("smallVehicleRadius");
            writer.Write(Mod.Settings.HubSmallVehicleRadius);
            writer.PropertyName("ownVehicles");
            writer.Write(m_OwnVehicles);
            writer.PropertyName("incomingTransfers");
            writer.Write(m_IncomingTransfers);
            writer.PropertyName("outgoingTransfers");
            writer.Write(m_OutgoingTransfers);
            writer.PropertyName("stockLimit");
            writer.Write(m_StockLimitPerResource);
            writer.PropertyName("stock");
            writer.ArrayBegin(m_Stock.Count);
            foreach (var (name, amount) in m_Stock)
            {
                writer.TypeBegin("StockLine");
                writer.PropertyName("resource");
                writer.Write(name);
                writer.PropertyName("amount");
                writer.Write(amount);
                writer.TypeEnd();
            }
            writer.ArrayEnd();
        }
    }
}

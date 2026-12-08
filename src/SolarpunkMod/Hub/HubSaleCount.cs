namespace SolarpunkMod.Hub
{
    /// <summary>
    /// What one Local Hub sold since the city was loaded, by how the goods reached the shop. A sale by
    /// cargo bike or small vehicle is a delivery truck trip the shop did not make: shown as "truck
    /// trips avoided", an estimate. A shop trip is the shop's own vehicle fetching at the hub. Also
    /// counted: purchases of its shops that waited for it, short of a good, and those that went
    /// elsewhere after a day of shortage (plan 016).
    /// </summary>
    public readonly struct HubSaleCount
    {
        public enum Kind
        {
            CargoBike,
            SmallVehicle,
            ShopTrip,
            ShopWaited,
            BoughtElsewhere,
        }

        public readonly int CargoBikeSales;
        public readonly int SmallVehicleSales;
        public readonly int ShopTripSales;
        public readonly int ShopsWaited;
        public readonly int BoughtElsewhere;

        private HubSaleCount(int cargoBikeSales, int smallVehicleSales, int shopTripSales, int shopsWaited, int boughtElsewhere)
        {
            CargoBikeSales = cargoBikeSales;
            SmallVehicleSales = smallVehicleSales;
            ShopTripSales = shopTripSales;
            ShopsWaited = shopsWaited;
            BoughtElsewhere = boughtElsewhere;
        }

        public int TruckTripsAvoided => CargoBikeSales + SmallVehicleSales;

        public HubSaleCount With(Kind kind) => new HubSaleCount(
            CargoBikeSales + (kind == Kind.CargoBike ? 1 : 0),
            SmallVehicleSales + (kind == Kind.SmallVehicle ? 1 : 0),
            ShopTripSales + (kind == Kind.ShopTrip ? 1 : 0),
            ShopsWaited + (kind == Kind.ShopWaited ? 1 : 0),
            BoughtElsewhere + (kind == Kind.BoughtElsewhere ? 1 : 0));

        public HubSaleCount Plus(HubSaleCount other) => new HubSaleCount(
            CargoBikeSales + other.CargoBikeSales,
            SmallVehicleSales + other.SmallVehicleSales,
            ShopTripSales + other.ShopTripSales,
            ShopsWaited + other.ShopsWaited,
            BoughtElsewhere + other.BoughtElsewhere);
    }
}

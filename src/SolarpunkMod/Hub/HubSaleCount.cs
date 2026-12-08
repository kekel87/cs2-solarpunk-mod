namespace SolarpunkMod.Hub
{
    /// <summary>
    /// What one Local Hub sold since the city was loaded, by how the goods reached the shop. A sale by
    /// cargo bike or small vehicle is a delivery truck trip the shop did not make: shown as "truck
    /// trips avoided", an estimate. A shop trip is the shop's own vehicle fetching at the hub.
    /// </summary>
    public readonly struct HubSaleCount
    {
        public enum Kind
        {
            CargoBike,
            SmallVehicle,
            ShopTrip,
        }

        public readonly int CargoBikeSales;
        public readonly int SmallVehicleSales;
        public readonly int ShopTripSales;

        private HubSaleCount(int cargoBikeSales, int smallVehicleSales, int shopTripSales)
        {
            CargoBikeSales = cargoBikeSales;
            SmallVehicleSales = smallVehicleSales;
            ShopTripSales = shopTripSales;
        }

        public int TruckTripsAvoided => CargoBikeSales + SmallVehicleSales;

        public HubSaleCount With(Kind kind) => new HubSaleCount(
            CargoBikeSales + (kind == Kind.CargoBike ? 1 : 0),
            SmallVehicleSales + (kind == Kind.SmallVehicle ? 1 : 0),
            ShopTripSales + (kind == Kind.ShopTrip ? 1 : 0));
    }
}

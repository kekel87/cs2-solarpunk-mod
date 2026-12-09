using Game.Prefabs;
using SolarpunkMod.Policies;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// The "Productive roofs" district policy (decision of 09/12/2026, replaces the hub's roof extension):
    /// homes and shops of the district grow vegetables on their roofs, as much as their roof area allows,
    /// and the crates go to the nearest Local Hub (UrbanFarmSystem). The city pays a little per building.
    /// </summary>
    public partial class ProductiveRoofsPolicySystem : DistrictPolicySystemBase
    {
        public const string PolicyName = "SolarpunkProductiveRoofs";

        // Balancing (Claude, 09/12/2026, to review): the hub's old roof (about 1 300 m²) grew 2 000 a day,
        // about 1.5 per m²; ordinary roofs are less suited (shade, access), a third of that.
        public const float FoodPerRoofSquareMetrePerDay = 0.5f;
        // Gardeners, soil and maintenance, paid by the city: a small sum per building and per day.
        public const int CostPerBuildingPerDay = 15;

        protected override string Name => PolicyName;
        protected override PolicyCategory Category => PolicyCategory.Services;
        protected override string Icon => "Media/Game/Resources/Vegetables.svg";
    }
}

using Game.Prefabs;
using SolarpunkMod.Policies;

namespace SolarpunkMod.Climate
{
    /// <summary>
    /// The "Swales and permeable streets" district policy (plan 029): grassed swales along the streets
    /// and permeable paving let the rain soak in, so the district's streets count for less in the
    /// stormwater grid (StormwaterSystem). The city pays a little per kilometre of street.
    /// </summary>
    public partial class PermeableStreetsPolicySystem : DistrictPolicySystemBase
    {
        public const string PolicyName = "SolarpunkPermeableStreets";

        // Balancing (Claude, 09/12/2026, to review): swales and permeable paving absorb most of a street's rain.
        public const float PavingKept = 0.3f;
        public const int CostPerKilometrePerDay = 40;

        protected override string Name => PolicyName;
        protected override PolicyCategory Category => PolicyCategory.Services;
        protected override string Icon => "Media/Game/Icons/Water.svg";
    }
}

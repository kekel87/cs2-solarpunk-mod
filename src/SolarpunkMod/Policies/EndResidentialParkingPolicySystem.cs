using Game.Areas;
using Game.Prefabs;

namespace SolarpunkMod.Policies
{
    /// <summary>
    /// The "End residential parking" district policy: fewer households take the car (CarReserveProbability).
    /// ImpoundSystem and StreetParkingClosureSystem do the rest.
    /// </summary>
    public partial class EndResidentialParkingPolicySystem : DistrictPolicySystemBase
    {
        public const string PolicyName = "SolarpunkEndResidentialParking";

        private const float CarReserveProbabilityChange = -0.5f;

        protected override string Name => PolicyName;
        protected override PolicyCategory Category => PolicyCategory.Traffic;
        protected override string Icon => "Media/Game/Policies/ParkingFee.svg";

        protected override DistrictModifierInfo[] Modifiers => new[]
        {
            Modifier(DistrictModifierType.CarReserveProbability, ModifierValueMode.Relative, CarReserveProbabilityChange),
            // No effect (+0, and fees only apply under Paid Parking): its presence makes the
            // game's LanePoliciesSystem refresh the district's parking lanes when the policy toggles.
            Modifier(DistrictModifierType.ParkingFee, ModifierValueMode.Absolute, 0f),
        };
    }
}

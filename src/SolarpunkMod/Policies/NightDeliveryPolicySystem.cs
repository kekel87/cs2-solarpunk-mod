using Game.Areas;
using Game.Prefabs;

namespace SolarpunkMod.Policies
{
    /// <summary>
    /// The "Quiet night deliveries" district policy: the Local Hub delivers the district's shops at night
    /// only, with its quiet electric vehicles (HubSaleSystem), so the day streets carry no delivery; the
    /// district's residents mind noise less (the game's NoiseSensitivity modifier).
    /// </summary>
    public partial class NightDeliveryPolicySystem : DistrictPolicySystemBase
    {
        public const string PolicyName = "SolarpunkNightDeliveries";

        // Balancing (Claude, 09/12/2026, to review).
        public const float NoiseSensitivityChange = -0.2f;

        protected override string Name => PolicyName;
        protected override PolicyCategory Category => PolicyCategory.Traffic;
        protected override string Icon => "Media/Game/Icons/DeliveryVan.svg";

        protected override DistrictModifierInfo[] Modifiers => new[]
        {
            Modifier(DistrictModifierType.NoiseSensitivity, ModifierValueMode.Relative, NoiseSensitivityChange),
        };
    }
}

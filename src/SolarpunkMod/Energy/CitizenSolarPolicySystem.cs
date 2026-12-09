using Game.Areas;
using Game.Prefabs;
using SolarpunkMod.Policies;

namespace SolarpunkMod.Energy
{
    /// <summary>
    /// The "Citizen solar roofs" district policy (plan 027, module 7): residents and shops put solar
    /// panels on their roofs and balconies as a cooperative and use their own power first. Through the
    /// game's own district modifiers: EnergyConsumptionAwareness (AdjustElectricityConsumptionSystem)
    /// for the power they no longer draw from the grid, Wellbeing (CitizenHappinessSystem) for the lower
    /// bill.
    /// </summary>
    public partial class CitizenSolarPolicySystem : DistrictPolicySystemBase
    {
        public const string PolicyName = "SolarpunkCitizenSolar";

        // Balancing (Claude, 09/12/2026, to review): rooftop panels cover a share of a home's yearly
        // consumption, not all of it; less wellbeing than the biotope factor, which brings greenery.
        public const float ElectricityConsumptionChange = -0.20f;
        public const float WellbeingBonus = 2f;

        protected override string Name => PolicyName;
        protected override PolicyCategory Category => PolicyCategory.Services;
        protected override string Icon => ModIcons.Path(PolicyName);

        protected override DistrictModifierInfo[] Modifiers => new[]
        {
            Modifier(DistrictModifierType.EnergyConsumptionAwareness, ModifierValueMode.Relative, ElectricityConsumptionChange),
            Modifier(DistrictModifierType.Wellbeing, ModifierValueMode.Absolute, WellbeingBonus),
        };
    }
}

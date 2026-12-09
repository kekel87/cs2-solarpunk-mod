using Game.Areas;
using Game.Prefabs;
using SolarpunkMod.Policies;

namespace SolarpunkMod.Climate
{
    /// <summary>
    /// The "Biotope factor" district policy (plan 026, module 22, after Berlin's BAF): every plot keeps a
    /// share of green and permeable ground, green roofs and facades. The district stays cooler, so its
    /// buildings need less power for cooling, and its residents live better. Both through the game's
    /// own district modifiers: EnergyConsumptionAwareness (AdjustElectricityConsumptionSystem) and
    /// Wellbeing (CitizenHappinessSystem). HeatIslandSystem also cools its heat islands.
    /// </summary>
    public partial class BiotopeFactorPolicySystem : DistrictPolicySystemBase
    {
        public const string PolicyName = "SolarpunkBiotopeFactor";

        // Balancing (Claude, 09/12/2026, to review): green roofs cut cooling needs by a tenth; wellbeing
        // runs around 50, so +5 is felt without beating a park next door.
        public const float ElectricityConsumptionChange = -0.10f;
        public const float WellbeingBonus = 5f;
        // Green roofs and permeable ground take a third off the district's heat.
        public const float HeatFactor = 0.7f;

        protected override string Name => PolicyName;
        protected override PolicyCategory Category => PolicyCategory.Services;
        protected override string Icon => "Media/Game/Policies/PreferParks.svg";

        protected override DistrictModifierInfo[] Modifiers => new[]
        {
            Modifier(DistrictModifierType.EnergyConsumptionAwareness, ModifierValueMode.Relative, ElectricityConsumptionChange),
            Modifier(DistrictModifierType.Wellbeing, ModifierValueMode.Absolute, WellbeingBonus),
        };
    }
}

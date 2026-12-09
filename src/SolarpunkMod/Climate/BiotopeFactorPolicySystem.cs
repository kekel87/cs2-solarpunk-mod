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
    /// Wellbeing (CitizenHappinessSystem). HeatIslandSystem counts part of each roof as green.
    /// </summary>
    public partial class BiotopeFactorPolicySystem : DistrictPolicySystemBase
    {
        public const string PolicyName = "SolarpunkBiotopeFactor";

        // Balancing (Claude, 09/12/2026, to review): green roofs cut cooling needs by a tenth; wellbeing
        // runs around 50, so +5 is felt without beating a park next door.
        public const float ElectricityConsumptionChange = -0.10f;
        public const float WellbeingBonus = 5f;
        // Share of each roof that is green (roofs, facades, permeable yard): counted as green in the heat
        // grid, so the district cools by what it actually builds. With green worth 1.5 times a roof, a
        // block of nothing but buildings loses three quarters of its net heat.
        public const float GreenRoofShare = 0.5f;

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

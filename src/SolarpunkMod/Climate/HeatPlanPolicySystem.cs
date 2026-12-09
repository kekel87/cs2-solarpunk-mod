using Game.Prefabs;
using SolarpunkMod.Policies;

namespace SolarpunkMod.Climate
{
    /// <summary>
    /// The "Heatwave plan" district policy (plan 026, step 3, after the cooling centres of Paris and
    /// Barcelona's climate shelters): on hot days the district's public buildings open air-conditioned
    /// rooms and neighbours check on old people. HeatIslandSystem halves the heatstroke chance of its
    /// residents.
    /// </summary>
    public partial class HeatPlanPolicySystem : DistrictPolicySystemBase
    {
        public const string PolicyName = "SolarpunkHeatPlan";

        // Balancing (Claude, 09/12/2026, to review): half the heatstrokes, as climate shelters within a
        // short walk of most homes.
        public const float HeatstrokeFactor = 0.5f;

        protected override string Name => PolicyName;
        protected override PolicyCategory Category => PolicyCategory.Services;
        protected override string Icon => ModIcons.Path(PolicyName);
    }
}

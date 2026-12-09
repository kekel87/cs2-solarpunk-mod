using Game.Areas;
using Game.Prefabs;
using SolarpunkMod.Policies;

namespace SolarpunkMod.Waste
{
    /// <summary>
    /// The "Source sorting" district policy (plan 022, module 14): households and businesses sort
    /// their waste, so the district leaves less garbage to collect. The game applies the district's
    /// GarbageProduction modifier to every building's garbage (GarbageAccumulationSystem.GetGarbageAccumulation).
    /// </summary>
    public partial class SourceSortingPolicySystem : DistrictPolicySystemBase
    {
        public const string PolicyName = "SolarpunkSourceSorting";

        // Glass, paper and packaging leave the residual bin; the composter and the reuse centre (plan 022)
        // take more on top, so sorting alone stays at a quarter.
        public const float GarbageProductionChange = -0.25f;

        protected override string Name => PolicyName;
        protected override PolicyCategory Category => PolicyCategory.Services;
        protected override string Icon => "Media/Game/Policies/Recycling.svg";

        protected override DistrictModifierInfo[] Modifiers => new[]
        {
            Modifier(DistrictModifierType.GarbageProduction, ModifierValueMode.Relative, GarbageProductionChange),
        };
    }
}

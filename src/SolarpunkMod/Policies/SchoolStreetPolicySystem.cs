using Game.Prefabs;

namespace SolarpunkMod.Policies
{
    /// <summary>
    /// The "School streets" district policy: the streets that serve the district's schools close to cars
    /// at drop-off and pick-up times, as in Paris or London (CarFreeLaneSystem, TimedStreetClosures).
    /// </summary>
    public partial class SchoolStreetPolicySystem : DistrictPolicySystemBase
    {
        public const string PolicyName = "SolarpunkSchoolStreets";

        protected override string Name => PolicyName;
        protected override PolicyCategory Category => PolicyCategory.Traffic;
        protected override string Icon => "Media/Game/Icons/Education.svg";
    }
}

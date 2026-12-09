using Game.Prefabs;

namespace SolarpunkMod.Policies
{
    /// <summary>
    /// The "Ciclovía" district policy: one day in seven, in the morning, the district's streets close to
    /// cars and open to bicycles and walkers, as in Bogotá (CarFreeLaneSystem, TimedStreetClosures).
    /// </summary>
    public partial class CicloviaPolicySystem : DistrictPolicySystemBase
    {
        public const string PolicyName = "SolarpunkCiclovia";

        protected override string Name => PolicyName;
        protected override PolicyCategory Category => PolicyCategory.Traffic;
        protected override string Icon => "Media/Game/Policies/EncourageBiking.svg";
    }
}

using Game.Prefabs;

namespace SolarpunkMod.Policies
{
    /// <summary>
    /// The "Car-free district" policy (plan 023): its
    /// streets become like bus lanes for the pathfinder: private cars and trucks avoid them, public
    /// transport, services, bicycles and pedestrians do not (CarFreeLaneSystem).
    /// </summary>
    public partial class CarFreeDistrictPolicySystem : DistrictPolicySystemBase
    {
        public const string PolicyName = "SolarpunkCarFreeDistrict";

        protected override string Name => PolicyName;
        protected override PolicyCategory Category => PolicyCategory.Traffic;
        protected override string Icon => "Media/Game/Policies/EncourageBiking.svg";
    }
}

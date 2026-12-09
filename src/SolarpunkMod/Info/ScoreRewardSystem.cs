using Game;
using Game.Common;
using Game.Prefabs;
using Game.Simulation;
using SolarpunkMod.Climate;
using SolarpunkMod.Energy;
using Unity.Entities;

namespace SolarpunkMod.Info
{
    /// <summary>
    /// Rewards of the score tiers (plan 031): while the city holds a tier, it receives a daily green-city
    /// grant; reaching a tier unlocks its buildings for good, through the game's own manual unlock (the
    /// tutorial's). Nothing of ours is saved: the grant follows the current score, and an unlocked prefab
    /// is the game's own state. The tier is read from the score of the city panel (SolarpunkInfoUISystem).
    /// </summary>
    public partial class ScoreRewardSystem : GameSystemBase
    {
        private const int PassesPerDay = 16;
        private const string TierNotice = "SolarpunkTier";

        // Lowest score of each tier: in transition, green city, solarpunk city (city-info-panel.tsx).
        public static readonly float[] TierScores = { 0.25f, 0.5f, 0.75f };
        // Balancing (Claude, 09/12/2026, to review): green-city grants, per day, for tiers 1 to 3.
        public static readonly int[] GrantPerDay = { 500, 1500, 3000 };

        private static readonly string[] EnglishTiers = { "City in transition", "Green city", "Solarpunk city" };
        private static readonly string[] FrenchTiers = { "Ville en transition", "Ville verte", "Ville solarpunk" };

        private SolarpunkInfoUISystem m_InfoSystem;
        private StormwaterWorksSystem m_WorksSystem;
        private PrefabSystem m_PrefabSystem;
        private CitySystem m_CitySystem;
        private int m_Tier = -1;

        /// <summary>The tier the city holds, 0 (carbon city) to 3.</summary>
        public int Tier => m_Tier < 0 ? 0 : m_Tier;

        public override int GetUpdateInterval(SystemUpdatePhase phase) => TimeSystem.kTicksPerDay / PassesPerDay;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_InfoSystem = World.GetOrCreateSystemManaged<SolarpunkInfoUISystem>();
            m_WorksSystem = World.GetOrCreateSystemManaged<StormwaterWorksSystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_CitySystem = World.GetOrCreateSystemManaged<CitySystem>();
        }

        /// <summary>The tier is read again from the loaded city: no notice for a tier it already held.</summary>
        protected override void OnGameLoaded(Colossal.Serialization.Entities.Context serializationContext)
        {
            base.OnGameLoaded(serializationContext);
            m_Tier = -1;
        }

        protected override void OnUpdate()
        {
            var score = m_InfoSystem.Score;
            var tier = 0;
            while (tier < TierScores.Length && score >= TierScores[tier])
                tier++;
            if (tier > 0)
                CityMoney.Receive(EntityManager, m_CitySystem.City, GrantPerDay[tier - 1] / PassesPerDay);
            // The score is 0 until the panel's first measures: a loaded city starts from its real tier.
            if (score <= 0f)
                return;
            if (m_Tier >= 0 && tier > m_Tier)
                Announce(tier);
            m_Tier = tier;
            Unlock(tier);
        }

        private void Unlock(int tier)
        {
            foreach (var (prefab, unlockTier, _, _) in m_WorksSystem.RewardUnlocks)
            {
                var entity = m_PrefabSystem.GetEntity(prefab);
                if (unlockTier > tier || !EntityManager.IsComponentEnabled<Locked>(entity))
                    continue;
                var unlock = EntityManager.CreateEntity();
                EntityManager.AddComponent<Event>(unlock);
                EntityManager.AddComponentData(unlock, new Unlock(entity));
                Mod.Log.Info($"Score tier {tier}: {prefab.name} unlocked");
            }
        }

        private void Announce(int tier)
        {
            var english = $"The city earns {GrantPerDay[tier - 1]} a day in green-city grants.";
            var french = $"La ville reçoit {GrantPerDay[tier - 1]} par jour de subventions vertes.";
            foreach (var (_, unlockTier, englishName, frenchName) in m_WorksSystem.RewardUnlocks)
            {
                if (unlockTier != tier)
                    continue;
                english = string.Concat(english, " Unlocked: ", englishName, ".");
                french = string.Concat(french, " Débloqué : ", frenchName, ".");
            }
            Mod.Log.Info($"Score tier {tier} reached");
            HardshipNotice.Show(World, TierNotice, EnglishTiers[tier - 1], FrenchTiers[tier - 1], english, french);
        }
    }
}

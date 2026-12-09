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
        // Best tier held since the city was loaded: a score wavering on a threshold is announced once.
        private int m_BestTier = -1;
        // The part of a grant smaller than one coin, carried to the next pass.
        private float m_GrantRemainder;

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
            m_BestTier = -1;
            m_GrantRemainder = 0f;
        }

        protected override void OnUpdate()
        {
            // Until the score has measured the loaded city, it says nothing of it: no grant, no unlock.
            if (!m_InfoSystem.ScoreSettled)
                return;
            var score = m_InfoSystem.Score;
            var tier = 0;
            while (tier < TierScores.Length && score >= TierScores[tier])
                tier++;
            if (tier > 0)
            {
                m_GrantRemainder += (float)GrantPerDay[tier - 1] / PassesPerDay;
                var grant = (int)m_GrantRemainder;
                m_GrantRemainder -= grant;
                CityMoney.Receive(EntityManager, m_CitySystem.City, grant);
            }
            // The first settled pass reads the tier the loaded city already holds: no notice for it.
            if (m_BestTier >= 0 && tier > m_BestTier)
                Announce(tier);
            if (tier > m_BestTier)
                m_BestTier = tier;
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

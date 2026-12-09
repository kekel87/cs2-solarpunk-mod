using System.Collections.Generic;
using Colossal.Localization;
using Colossal.Serialization.Entities;
using Game;
using Game.Prefabs;
using Game.SceneFlow;
using Unity.Entities;

namespace SolarpunkMod.Climate
{
    /// <summary>
    /// The stormwater works (plan 029): a rain garden, a retention pond and a water square, cloned from
    /// vanilla parks so they keep the parks' models, leisure and green. Each also soaks up the runoff of
    /// a given sealed area in its stormwater cell (StormwaterSystem). Nothing but the buildings is saved:
    /// without the mod they become missing assets, like any asset mod's.
    /// </summary>
    public partial class StormwaterWorksSystem : GameSystemBase
    {
        private const string CategoryName = "SolarpunkStormwaterCategory";
        private static readonly string CategoryIcon = ModIcons.Path(CategoryName);

        private sealed class Work
        {
            public string Name;
            public string Template;
            // Sealed ground whose rain it takes in, m²: a cell floods from about 480 000 m² of it.
            public float AbsorbedArea;
            // Score tier that unlocks it (ScoreRewardSystem); 0 for no lock beyond its park's.
            public int UnlockTier;
            public string EnglishName;
            public string EnglishDescription;
            public string FrenchName;
            public string FrenchDescription;
        }

        // Balancing (Claude, 09/12/2026, to review): a rain garden takes a block's roofs, a pond a neighbourhood's.
        // Templates: vanilla city parks by lot size (2×3, 6×6, 8×8); the duck pond and fountain plaza are not in every install.
        private static readonly Work[] Works =
        {
            new Work
            {
                Name = "SolarpunkRainGarden", Template = "CityPark05", AbsorbedArea = 15000f,
                EnglishName = "Rain garden",
                EnglishDescription = "A planted hollow that takes the rain of the roofs and streets around it and lets it soak in. Soaks up the runoff of 15 000 m² of sealed ground in its area of the flood map.",
                FrenchName = "Jardin de pluie",
                FrenchDescription = "Un creux planté qui recueille la pluie des toits et des rues alentour et la laisse s'infiltrer. Absorbe le ruissellement de 15 000 m² de sol imperméable dans sa zone de la carte des inondations.",
            },
            new Work
            {
                Name = "SolarpunkWaterSquare", Template = "CityPark02", AbsorbedArea = 40000f, UnlockTier = 2,
                EnglishName = "Water square",
                EnglishDescription = "A square that is a playground when dry and a basin in a storm, as in Rotterdam. Soaks up the runoff of 40 000 m² of sealed ground in its area of the flood map.",
                FrenchName = "Place-bassin",
                FrenchDescription = "Une place qui sert de terrain de jeu par temps sec et de bassin pendant l'orage, comme à Rotterdam. Absorbe le ruissellement de 40 000 m² de sol imperméable dans sa zone de la carte des inondations.",
            },
            new Work
            {
                Name = "SolarpunkRetentionPond", Template = "CityPark08", AbsorbedArea = 100000f, UnlockTier = 3,
                EnglishName = "Retention pond",
                EnglishDescription = "A pond that holds a neighbourhood's storm water and lets it go slowly. Soaks up the runoff of 100 000 m² of sealed ground in its area of the flood map.",
                FrenchName = "Bassin de rétention",
                FrenchDescription = "Une mare qui retient l'eau d'orage d'un quartier et la relâche lentement. Absorbe le ruissellement de 100 000 m² de sol imperméable dans sa zone de la carte des inondations.",
            },
        };

        private readonly Dictionary<Entity, float> m_AbsorbedAreaByPrefab = new Dictionary<Entity, float>();
        private readonly List<(PrefabBase Prefab, float AbsorbedArea)> m_Registered = new List<(PrefabBase, float)>();
        private readonly List<(PrefabBase Prefab, int Tier, string EnglishName, string FrenchName)> m_RewardUnlocks = new List<(PrefabBase, int, string, string)>();
        private PrefabSystem m_PrefabSystem;

        /// <summary>The works a score tier unlocks, with that tier (1 to 3).</summary>
        public IReadOnlyList<(PrefabBase Prefab, int Tier, string EnglishName, string FrenchName)> RewardUnlocks => m_RewardUnlocks;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            if (m_Registered.Count > 0)
                return;
            var english = new Dictionary<string, string>
            {
                [$"SubServices.NAME[{CategoryName}]"] = "Stormwater",
                [$"Assets.SUB_SERVICE_DESCRIPTION[{CategoryName}]"] = "Works of the Solarpunk mod that soak up storm water: see the flood map in the city panel.",
            };
            var french = new Dictionary<string, string>
            {
                [$"SubServices.NAME[{CategoryName}]"] = "Eaux pluviales",
                [$"Assets.SUB_SERVICE_DESCRIPTION[{CategoryName}]"] = "Les ouvrages du mod Solarpunk qui absorbent l'eau d'orage : voir la carte des inondations dans le panneau de ville.",
            };
            UIAssetCategoryPrefab category = null;
            foreach (var work in Works)
            {
                if (!m_PrefabSystem.TryGetPrefab(new PrefabID(nameof(BuildingPrefab), work.Template), out var template))
                {
                    Mod.Log.Warn($"No {work.Name}: no park {work.Template}");
                    continue;
                }
                var prefab = template.Clone(work.Name);
                prefab.Remove<ObsoleteIdentifiers>();
                // Our own tab, next to the parks the works are cloned from.
                var uiObject = prefab.GetComponent<UIObject>();
                if (uiObject?.m_Group is UIAssetCategoryPrefab parkCategory)
                {
                    category ??= BuildCategory(parkCategory);
                    if (category != null)
                        uiObject.m_Group = category;
                }
                if (work.UnlockTier > 0)
                {
                    // Stays locked until the score reaches its tier (TutorialSystem.ManualUnlock's way).
                    prefab.Remove<Unlockable>();
                    prefab.AddComponent<ManualUnlockable>();
                }
                if (!m_PrefabSystem.AddPrefab(prefab))
                {
                    Mod.Log.Error($"Could not register {work.Name}");
                    continue;
                }
                if (work.UnlockTier > 0)
                    m_RewardUnlocks.Add((prefab, work.UnlockTier, work.EnglishName, work.FrenchName));
                m_Registered.Add((prefab, work.AbsorbedArea));
                english[$"Assets.NAME[{work.Name}]"] = work.EnglishName;
                english[$"Assets.DESCRIPTION[{work.Name}]"] = work.EnglishDescription;
                french[$"Assets.NAME[{work.Name}]"] = work.FrenchName;
                french[$"Assets.DESCRIPTION[{work.Name}]"] = work.FrenchDescription;
            }
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource("en-US", new MemorySource(english));
            localizationManager.AddSource("fr-FR", new MemorySource(french));
            Mod.Log.Info($"Stormwater works built: {m_Registered.Count} of {Works.Length}");
        }

        private UIAssetCategoryPrefab BuildCategory(UIAssetCategoryPrefab parkCategory)
        {
            var category = PrefabBase.Create<UIAssetCategoryPrefab>(CategoryName);
            category.m_Menu = parkCategory.m_Menu;
            var uiObject = category.AddComponent<UIObject>();
            uiObject.m_Icon = CategoryIcon;
            uiObject.m_Priority = parkCategory.GetComponent<UIObject>().m_Priority + 1;
            if (m_PrefabSystem.AddPrefab(category))
                return category;
            Mod.Log.Error($"Could not register {CategoryName}");
            return null;
        }

        /// <summary>Sealed area this building prefab soaks up, m²; 0 when it is not one of our works.</summary>
        public float AbsorbedAreaOf(Entity prefab)
        {
            if (m_AbsorbedAreaByPrefab.Count == 0)
            {
                foreach (var (registered, absorbedArea) in m_Registered)
                    m_AbsorbedAreaByPrefab[m_PrefabSystem.GetEntity(registered)] = absorbedArea;
            }
            return m_AbsorbedAreaByPrefab.TryGetValue(prefab, out var area) ? area : 0f;
        }
    }
}

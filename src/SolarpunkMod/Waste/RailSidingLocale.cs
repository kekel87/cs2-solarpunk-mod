using System.Collections.Generic;
using Colossal.Localization;
using Game.SceneFlow;

namespace SolarpunkMod.Waste
{
    /// <summary>
    /// Name and description of the waste rail sidings, one prefab per lot size, under the game's own
    /// keys for assets (an upgrade is titled by Assets.UPGRADE_NAME in the upgrade menu).
    /// </summary>
    public static class RailSidingLocale
    {
        private const string EnglishName = "Rail siding";
        private const string EnglishDescription = "A train track along the back of the facility with a cargo train stop. Connect the track and add the facility to a cargo train line from a Local Hub: its garbage trains unload here, and the facility processes it like what its trucks bring.";
        private const string FrenchName = "Embranchement ferroviaire";
        private const string FrenchDescription = "Une voie ferrée à l'arrière de l'installation avec un arrêt de train de marchandises. Raccordez la voie et ajoutez l'installation à une ligne de train cargo venant d'un Local Hub : ses trains de déchets y déchargent, et l'installation les traite comme ceux de ses bennes.";

        public static void Register(IEnumerable<string> prefabNames)
        {
            var english = new Dictionary<string, string>();
            var french = new Dictionary<string, string>();
            foreach (var prefabName in prefabNames)
            {
                foreach (var key in new[] { "NAME", "UPGRADE_NAME" })
                {
                    english[$"Assets.{key}[{prefabName}]"] = EnglishName;
                    french[$"Assets.{key}[{prefabName}]"] = FrenchName;
                }
                foreach (var key in new[] { "DESCRIPTION", "UPGRADE_DESCRIPTION" })
                {
                    english[$"Assets.{key}[{prefabName}]"] = EnglishDescription;
                    french[$"Assets.{key}[{prefabName}]"] = FrenchDescription;
                }
            }
            Add(english, french);
        }

        /// <summary>The name of our garbage wagon, shown in the vehicle's panel.</summary>
        public static void RegisterWagon(string prefabName)
        {
            Add(new Dictionary<string, string> { [$"Assets.NAME[{prefabName}]"] = "Garbage wagon" },
                new Dictionary<string, string> { [$"Assets.NAME[{prefabName}]"] = "Wagon à déchets" });
        }

        private static void Add(Dictionary<string, string> english, Dictionary<string, string> french)
        {
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource("en-US", new MemorySource(english));
            localizationManager.AddSource("fr-FR", new MemorySource(french));
        }
    }
}

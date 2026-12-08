using System.Collections.Generic;
using Colossal.Localization;
using Game.SceneFlow;

namespace SolarpunkMod.Station
{
    /// <summary>
    /// Name and description of the passenger stations' freight quays, one prefab per lot size, under
    /// the game's own keys for assets (an upgrade is titled by Assets.UPGRADE_NAME in the upgrade menu).
    /// </summary>
    public static class StationPlatformLocale
    {
        private const string EnglishName = "Freight quay";
        private const string EnglishDescription = "A train track along the back of the passenger station with a cargo train stop and its own storage. Connect the track and add the station to a cargo train line: it then serves a passenger line and a cargo line, each on its own track.";
        private const string FrenchName = "Quai fret";
        private const string FrenchDescription = "Une voie ferrée à l'arrière de la gare voyageurs avec un arrêt de train de marchandises et son propre stockage. Raccordez la voie et ajoutez la gare à une ligne de train cargo : elle accueille alors une ligne voyageurs et une ligne de marchandises, chacune sur sa voie.";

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
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource("en-US", new MemorySource(english));
            localizationManager.AddSource("fr-FR", new MemorySource(french));
        }
    }
}

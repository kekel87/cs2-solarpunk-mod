using System.Collections.Generic;
using Colossal.Localization;
using Game.SceneFlow;

namespace SolarpunkMod.Station
{
    /// <summary>
    /// Names and descriptions of the passenger stations' freight and passenger quays, one prefab per lot size, under
    /// the game's own keys for assets (an upgrade is titled by Assets.UPGRADE_NAME in the upgrade menu).
    /// </summary>
    public static class StationPlatformLocale
    {
        public static readonly (string name, string description) FreightEnglish = ("Freight quay",
            "A train track along the back of the passenger station with a cargo train stop and its own storage, its quay lined with truck loading docks. Connect the track and add the station to a cargo train line: it then serves a passenger line and a cargo line, each on its own track.");
        public static readonly (string name, string description) FreightFrench = ("Quai fret",
            "Une voie ferrée à l'arrière de la gare voyageurs avec un arrêt de train de marchandises et son propre stockage, son quai bordé de quais de chargement camion. Raccordez la voie et ajoutez la gare à une ligne de train cargo : elle accueille alors une ligne voyageurs et une ligne de marchandises, chacune sur sa voie.");
        public static readonly (string name, string description) UndergroundFreightEnglish = ("Underground freight quay",
            "A train track in a tunnel 20 m under the passenger station with a cargo train stop and its own storage. Connect it with a train tunnel and add the station to a cargo train line: freight serves the station without a track on the surface.");
        public static readonly (string name, string description) UndergroundFreightFrench = ("Quai fret souterrain",
            "Une voie ferrée en tunnel à 20 m sous la gare voyageurs avec un arrêt de train de marchandises et son propre stockage. Raccordez-la par un tunnel ferroviaire et ajoutez la gare à une ligne de train cargo : le fret dessert la gare sans voie en surface.");
        public static readonly (string name, string description) PassengerEnglish = ("Passenger quay",
            "One more train track behind the passenger station, beyond the freight quay's place, with a passenger stop and a platform under solar canopies. Connect the track and add the station to a second passenger train line without a bigger station.");
        public static readonly (string name, string description) PassengerFrench = ("Quai voyageurs",
            "Une voie de plus derrière la gare voyageurs, au-delà de la place du quai fret, avec un arrêt voyageurs et un quai sous marquises solaires. Raccordez la voie et ajoutez la gare à une seconde ligne de train voyageurs sans agrandir la gare.");

        public static void Register(IEnumerable<string> prefabNames, (string name, string description) englishText,
            (string name, string description) frenchText)
        {
            var english = new Dictionary<string, string>();
            var french = new Dictionary<string, string>();
            foreach (var prefabName in prefabNames)
            {
                foreach (var key in new[] { "NAME", "UPGRADE_NAME" })
                {
                    english[$"Assets.{key}[{prefabName}]"] = englishText.name;
                    french[$"Assets.{key}[{prefabName}]"] = frenchText.name;
                }
                foreach (var key in new[] { "DESCRIPTION", "UPGRADE_DESCRIPTION" })
                {
                    english[$"Assets.{key}[{prefabName}]"] = englishText.description;
                    french[$"Assets.{key}[{prefabName}]"] = frenchText.description;
                }
            }
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource("en-US", new MemorySource(english));
            localizationManager.AddSource("fr-FR", new MemorySource(french));
        }
    }
}

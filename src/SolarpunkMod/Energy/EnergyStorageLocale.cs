using System;
using System.Collections.Generic;
using System.Linq;
using Colossal.Localization;
using Game.SceneFlow;

namespace SolarpunkMod.Energy
{
    /// <summary>Names and descriptions of the energy storages, under the game's own asset keys.</summary>
    public static class EnergyStorageLocale
    {
        private static readonly (string prefabName, (string name, string description) english, (string name, string description) french)[] Texts =
        {
            ("SolarpunkFlywheelStorage",
                ("Flywheel storage", "Steel rotors spinning in a vacuum: a quarter of an hour at full power, released in an instant. It smooths the gaps when a cloud passes or a plant trips, never a whole night."),
                ("Volant d'inertie", "Des rotors d'acier qui tournent sous vide : un quart d'heure à pleine puissance, rendu en un instant. Il lisse les creux quand un nuage passe ou qu'une centrale décroche, jamais une nuit entière.")),
            ("SolarpunkMoltenSalt",
                ("Molten salt tank", "Salt heated by the station's surplus during the day, its heat turned back into power after sunset: eight hours of solar power at night."),
                ("Réservoir de sels fondus", "Du sel chauffé par le surplus de la centrale en journée, sa chaleur rendue en électricité après le coucher du soleil : huit heures d'énergie solaire la nuit.")),
            ("SolarpunkDepotBatteries",
                ("Second-life batteries", "The packs of worn-out electric buses and trams, too tired to drive but still holding most of their charge, racked in the depot: four hours of storage for the grid."),
                ("Batteries de seconde vie", "Les batteries des bus et trams électriques usés, trop fatiguées pour rouler mais qui gardent l'essentiel de leur charge, rangées au dépôt : quatre heures de stockage pour le réseau.")),
            (EnergyStorageSystem.MetroHeatRecoveryName,
                ("Metro heat recovery", $"Heat pumps in the station's ventilation recover the warmth of the tunnels and heat the homes around, as at Bunhill in London: {EnergyStorageSystem.MetroHeatRecoveryPower / 10000f:0.#} MW of electric heating the grid no longer supplies."),
                ("Chaleur du métro récupérée", $"Des pompes à chaleur dans la ventilation de la station récupèrent la chaleur des tunnels et chauffent les logements alentour, comme à Bunhill à Londres : {EnergyStorageSystem.MetroHeatRecoveryPower / 10000f:0.#} MW de chauffage électrique que le réseau n'a plus à fournir.")),
            ("SolarpunkHubFleetBattery",
                ("Neighbourhood battery", "The hub's electric cargo bikes and vans, plugged in overnight, give their charge back to the grid when it runs short: two hours of storage for the neighbourhood."),
                ("Batterie de quartier", "Les vélos-cargo et utilitaires électriques du hub, branchés la nuit, rendent leur charge au réseau quand il manque : deux heures de stockage pour le quartier.")),
            ("SolarpunkSodiumBattery",
                ("Sodium battery", "Sodium-ion cells, without lithium nor cobalt: four hours at full power, enough to carry the evening peak after sunset."),
                ("Batterie sodium", "Des cellules sodium-ion, sans lithium ni cobalt : quatre heures à pleine puissance, de quoi passer le pic du soir après le coucher du soleil.")),
            ("SolarpunkGravityTower",
                ("Gravity tower", "Cranes lift concrete blocks with the surplus and lower them at night to drive generators: six hours, almost without wear."),
                ("Tour de gravité", "Des grues hissent des blocs de béton avec le surplus et les redescendent la nuit pour entraîner des générateurs : six heures, presque sans usure.")),
            ("SolarpunkSandBattery",
                ("Sand battery", "A silo of sand heated to 500 °C by the surplus wind and sun: a day of slow, steady power."),
                ("Batterie de sable", "Un silo de sable chauffé à 500 °C par le surplus de vent et de soleil : une journée de puissance lente et régulière.")),
            ("SolarpunkPumpedHydro",
                ("Pumped hydro", "Water pumped up to a high basin with the surplus, turbined back down on demand: the most powerful storage, ten hours at full power."),
                ("STEP (pompage-turbinage)", "L'eau remontée vers un bassin haut avec le surplus, turbinée à la demande : le stockage le plus puissant, dix heures à pleine puissance.")),
            ("SolarpunkCompressedAir",
                ("Compressed air storage", "Air compressed into an underground cavern, released through turbines: twelve hours, for windless nights."),
                ("Air comprimé", "De l'air comprimé dans une caverne souterraine, relâché dans des turbines : douze heures, pour les nuits sans vent.")),
            ("SolarpunkGreenHydrogen",
                ("Green hydrogen", "Electrolysers turn the surplus into hydrogen, stored in tanks and burnt in fuel cells: two days of slow output, to cross a dry spell or a long plant outage."),
                ("Hydrogène vert", "Des électrolyseurs changent le surplus en hydrogène, stocké en réservoirs et rendu par des piles à combustible : deux jours de puissance lente, pour traverser une sécheresse ou une longue panne de centrale.")),
        };

        /// <summary>Texts for the prefabs built, each found by its name or, for an upgrade made per host, its name's start.</summary>
        public static void Register(IEnumerable<string> prefabNames)
        {
            var english = new Dictionary<string, string>();
            var french = new Dictionary<string, string>();
            foreach (var prefabName in prefabNames)
            {
                var text = Texts.FirstOrDefault(candidate => prefabName.StartsWith(candidate.prefabName, StringComparison.Ordinal));
                if (text.prefabName == null)
                    continue;
                // An upgrade is titled by the UPGRADE_ keys in the upgrade menu.
                foreach (var prefix in new[] { "", "UPGRADE_" })
                {
                    english[$"Assets.{prefix}NAME[{prefabName}]"] = text.english.name;
                    english[$"Assets.{prefix}DESCRIPTION[{prefabName}]"] = text.english.description;
                    french[$"Assets.{prefix}NAME[{prefabName}]"] = text.french.name;
                    french[$"Assets.{prefix}DESCRIPTION[{prefabName}]"] = text.french.description;
                }
            }
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource("en-US", new MemorySource(english));
            localizationManager.AddSource("fr-FR", new MemorySource(french));
        }
    }
}

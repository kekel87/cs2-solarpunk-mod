using System.Collections.Generic;
using Colossal.Localization;
using Game.SceneFlow;

namespace SolarpunkMod.Hub
{
    /// <summary>
    /// Names and descriptions of the Local Hubs, their extensions (freight quay, bus quay, underground
    /// delivery access), our toolbar tab and the hub's
    /// vehicles, under the game's own keys (an upgrade is titled by Assets.UPGRADE_NAME, a tab by
    /// SubServices.NAME).
    /// </summary>
    public static class LocalHubLocale
    {
        /// <summary>The hub's own delivery vehicles, imported assets named after their prefab.</summary>
        private static readonly (string prefabName, string english, string french)[] VehicleNames =
        {
            ("SolarpunkCargoBikeBox01", "Box cargo bike", "Vélo-cargo à caisse"),
            ("SolarpunkCargoBikePallet01", "Cargo bike with pallet trailer", "Vélo à remorque palette"),
            ("SolarpunkCoveredCargoBike01", "Covered cargo bike", "Vélo-cargo couvert"),
            ("SolarpunkElectricTrike01", "Electric delivery trike", "Triporteur électrique"),
            ("SolarpunkKeiTruck01", "Electric kei truck", "Kei truck électrique"),
        };

        public static void Register()
        {
            var english = new Dictionary<string, string>
            {
                [$"SubServices.NAME[{LocalHubBuildingSystem.CategoryName}]"] = "Solarpunk",
                [$"Assets.SUB_SERVICE_DESCRIPTION[{LocalHubBuildingSystem.CategoryName}]"] = "Buildings of the Solarpunk mod: a city without cars or trucks.",
            };
            var french = new Dictionary<string, string>
            {
                [$"SubServices.NAME[{LocalHubBuildingSystem.CategoryName}]"] = "Solarpunk",
                [$"Assets.SUB_SERVICE_DESCRIPTION[{LocalHubBuildingSystem.CategoryName}]"] = "Les bâtiments du mod Solarpunk : une ville sans voiture ni camion.",
            };

            var quayEnglish = ("Freight quay", "A 232 m train track along the back of the hub, as long as the cargo terminal's, with a cargo train stop: leave room for it, connect the track and add the hub to a cargo train line to fill its stock by rail.");
            var quayFrench = ("Quai fret", "Une voie ferrée de 232 m à l'arrière du hub, aussi longue que celle du terminal de fret, avec un arrêt de train de marchandises : prévoyez la place, raccordez la voie et ajoutez le hub à une ligne de train cargo pour remplir son stock par le rail.");
            var undergroundQuayEnglish = ("Underground freight quay", "A 232 m train track in a tunnel 20 m under the hub with a cargo train stop: connect it with a train tunnel and add the hub to a cargo train line to fill its stock by rail.");
            var undergroundQuayFrench = ("Quai fret souterrain", "Une voie ferrée de 232 m en tunnel à 20 m sous le hub avec un arrêt de train de marchandises : raccordez-la par un tunnel ferroviaire et ajoutez le hub à une ligne de train cargo pour remplir son stock par le rail.");

            Add(english, french, LocalHubBuildingSystem.LocalHub.PrefabName,
                ("Local Hub", "A neighbourhood cargo station. Shops nearby buy their goods here as long as it has them in stock, with short trips instead of crossing the city, delivered by cargo bikes and small electric vehicles. Goods come by the senders' trucks, or by train once it has its freight quay. Its garbage trucks collect the neighbourhood; trains take the garbage on to a facility with a rail siding."),
                ("Local Hub", "Une gare de marchandises de quartier. Les commerces proches s'y approvisionnent tant qu'il a la marchandise en stock, par de courts trajets au lieu de traverser la ville, livrés en vélo-cargo et petits véhicules électriques. Les marchandises arrivent par les camions des expéditeurs, ou par le train une fois son quai fret construit. Ses bennes collectent le quartier ; les trains emportent les déchets vers une installation dotée d'un embranchement ferroviaire."));
            AddUpgrade(english, french, LocalHubBuildingSystem.LocalHub.QuayPrefabName,
                quayEnglish,
                quayFrench);
            Add(english, french, LocalHubBuildingSystem.UrbanLocalHub.PrefabName,
                ("Urban Local Hub", "A neighbourhood cargo station built into a city block: more stock and more garbage trucks than the Local Hub, the same service. Shops nearby buy their goods here, delivered by cargo bikes and small electric vehicles. Goods come by the senders' trucks, or by train through its underground freight quay. Its garbage trucks collect the neighbourhood; trains take the garbage on to a facility with a rail siding."),
                ("Local Hub urbain", "Une gare de marchandises de quartier insérée dans un îlot : plus de stock et de bennes que le Local Hub, le même service. Les commerces proches s'y approvisionnent, livrés en vélo-cargo et petits véhicules électriques. Les marchandises arrivent par les camions des expéditeurs, ou par le train grâce à son quai fret souterrain. Ses bennes collectent le quartier ; les trains emportent les déchets vers une installation dotée d'un embranchement ferroviaire."));
            AddUpgrade(english, french, LocalHubBuildingSystem.UrbanLocalHub.QuayPrefabName,
                undergroundQuayEnglish,
                undergroundQuayFrench);

            Add(english, french, LocalHubBuildingSystem.UndergroundLocalHub.PrefabName,
                ("Underground Local Hub", "A neighbourhood cargo station almost entirely underground: on the street, only a glass pavilion with two goods lifts for cargo bikes and trikes. Shops nearby buy their goods here, delivered by cargo bikes and small electric vehicles. Goods come by train through its underground freight quay, or by truck through an underground delivery access. Its garbage trucks collect the neighbourhood; trains take the garbage on to a facility with a rail siding."),
                ("Local Hub souterrain", "Une gare de marchandises de quartier presque entièrement sous terre : sur la rue, seulement un pavillon vitré et deux monte-charges pour les vélos-cargo et triporteurs. Les commerces proches s'y approvisionnent, livrés en vélo-cargo et petits véhicules électriques. Les marchandises arrivent par le train grâce à son quai fret souterrain, ou par camion grâce à un accès livraison souterrain. Ses bennes collectent le quartier ; les trains emportent les déchets vers une installation dotée d'un embranchement ferroviaire."));
            AddUpgrade(english, french, LocalHubBuildingSystem.UndergroundLocalHub.QuayPrefabName,
                undergroundQuayEnglish,
                undergroundQuayFrench);

            Add(english, french, LocalHubBuildingSystem.Relay.PrefabName,
                ("Neighbourhood Relay", "The smallest neighbourhood cargo station, for a few streets: its short freight quay behind the lot takes a cargo train line. Shops nearby buy their goods here, delivered by cargo bikes and small electric vehicles. Its garbage truck collects the streets around."),
                ("Relais de quartier", "La plus petite gare de marchandises de quartier, pour quelques rues : son court quai fret derrière le lot accueille une ligne de train cargo. Les commerces proches s'y approvisionnent, livrés en vélo-cargo et petits véhicules électriques. Sa benne collecte les rues alentour."));

            AddUpgrade(english, french, LocalHubBuildingSystem.Relay.QuayPrefabName,
                quayEnglish,
                quayFrench);

            foreach (var size in LocalHubBuildingSystem.Sizes)
            {
                AddUpgrade(english, french, size.PrefabName + Waste.HubWasteExtensionSystem.Composter.NameSuffix,
                    ("Neighbourhood composter", $"Shared compost bins in the hub's yard: households around bring their kitchen waste, up to {Waste.HubWasteExtensionSystem.Composter.CapacityPerDay} units a day that the garbage trucks no longer collect. The compost goes to the parks and gardens nearby."),
                    ("Composteur de quartier", $"Des bacs à compost partagés dans la cour du hub : les ménages alentour y apportent leurs déchets de cuisine, jusqu'à {Waste.HubWasteExtensionSystem.Composter.CapacityPerDay} unités par jour que les bennes n'ont plus à collecter. Le compost part dans les parcs et jardins voisins."));
                AddUpgrade(english, french, size.PrefabName + Waste.HubWasteExtensionSystem.ReuseCentre.NameSuffix,
                    ("Reuse centre", $"A repair workshop and second-hand shop in the hub: households around bring what they no longer use, up to {Waste.HubWasteExtensionSystem.ReuseCentre.CapacityPerDay} units of garbage a day. Repaired furniture and clothes go back into the hub's stock, for the shops around."),
                    ("Ressourcerie", $"Un atelier de réparation et une boutique de seconde main dans le hub : les ménages alentour y déposent ce qui ne leur sert plus, jusqu'à {Waste.HubWasteExtensionSystem.ReuseCentre.CapacityPerDay} unités de déchets par jour. Meubles et vêtements réparés retournent dans le stock du hub, pour les commerces alentour."));
                AddUpgrade(english, french, size.PrefabName + Waste.HubWasteExtensionSystem.DropOffPoints.NameSuffix,
                    ("Drop-off points", $"Sorted waste containers (compost, glass, cardboard) at the hub: households around bring up to {Waste.HubWasteExtensionSystem.DropOffPoints.CapacityPerDay} units of garbage a day, which leave by rail with the hub's own, while the hub has room for it."),
                    ("Points d'apport", $"Des conteneurs de tri (compost, verre, carton) au hub : les ménages alentour y apportent jusqu'à {Waste.HubWasteExtensionSystem.DropOffPoints.CapacityPerDay} unités de déchets par jour, qui partent par le rail avec ceux du hub, tant qu'il a de la place."));
                AddUpgrade(english, french, size.PrefabName + Waste.HubWasteExtensionSystem.DepositReturn.NameSuffix,
                    ("Deposit return", $"A deposit counter at the hub: households around bring back bottles and crates, up to {Waste.HubWasteExtensionSystem.DepositReturn.CapacityPerDay} units of garbage a day, on the cargo bikes' way back. Washed and refilled, they go back into the hub's stock as drinks, for the shops around."),
                    ("Consigne", $"Un comptoir de consigne au hub : les ménages alentour rapportent bouteilles et caisses, jusqu'à {Waste.HubWasteExtensionSystem.DepositReturn.CapacityPerDay} unités de déchets par jour, au retour des vélos-cargos. Lavées et remplies, elles retournent dans le stock du hub en boissons, pour les commerces alentour."));
                AddUpgrade(english, french, size.BusQuayPrefabName,
                    ("Bus quay", "A bus stop on the pavement in front of the hub: add it to a bus line so people reach the hub and the streets around without a car."),
                    ("Quai bus", "Un arrêt de bus sur le trottoir devant le hub : ajoutez-le à une ligne de bus pour que l'on rejoigne le hub et les rues alentour sans voiture."));
                AddUpgrade(english, french, size.PrefabName + LocalHubBuildingSystem.CargoTramQuaySuffix,
                    ("Cargo tram quay", "A double tram track behind the hub with a cargo tram stop each way and a loading bay: connect both ends of the track to the tram network (trams do not turn back), add the stop on the trams' side to a cargo tram line, and freight trams carry goods between the hub and the other hubs of the line, without a truck."),
                    ("Quai tram fret", "Une double voie de tram derrière le hub, avec un arrêt de tram de fret par sens et un quai de chargement : raccordez les deux bouts de la voie au réseau de tram (le tram ne fait pas demi-tour), ajoutez l'arrêt du côté où passe le tram à une ligne de tram de fret, et des trams de marchandises font circuler les biens entre ce hub et les autres hubs de la ligne, sans camion."));
                if (size.RoadAccessPrefabName != null)
                    AddUpgrade(english, french, size.RoadAccessPrefabName,
                        ("Underground delivery access", "A road in a tunnel 10 m under the hub with a loading bay: connect it with a tunnel road and the trucks delivering the hub drive underground instead of stopping in the street."),
                        ("Accès livraison souterrain", "Une route en tunnel à 10 m sous le hub avec un quai de chargement : raccordez-la par une route en tunnel et les camions qui livrent le hub passent sous terre au lieu de s'arrêter dans la rue."));
            }

            Add(english, french, Rail.CargoTramSystem.LineName,
                ("Cargo tram line", "A freight line on tram tracks: draw it between the cargo tram quays of Local Hubs. The tram depot sends electric freight trams that load and unload in the hubs' stock."),
                ("Ligne de tram de fret", "Une ligne de marchandises sur rails de tram : tracez-la entre les quais tram fret des Local Hubs. Le dépôt de tram envoie des trams de fret électriques qui chargent et déchargent dans le stock des hubs."));
            english[$"Assets.NAME[{Rail.CargoTramSystem.EngineName}]"] = "Freight tram";
            french[$"Assets.NAME[{Rail.CargoTramSystem.EngineName}]"] = "Tram de fret";
            english[$"Assets.NAME[{Rail.CargoTramSystem.WagonName}]"] = "Freight tram wagon";
            french[$"Assets.NAME[{Rail.CargoTramSystem.WagonName}]"] = "Wagon de tram de fret";
            Add(english, french, UrbanFarmSystem.VerticalFarmName,
                ("Vertical farm", $"Five storeys of growing racks under grow lights, a greenhouse on the roof and a farm shop on the street: up to {UrbanFarmSystem.VerticalFarmFoodPerDay} units of food a day go by cargo bike to the nearest Local Hub within {UrbanFarmSystem.Reach / 1000f:0.#} km, for the shops around. Build it near a hub."),
                ("Ferme verticale", $"Cinq étages de cultures sous lampes, une serre sur le toit et une boutique sur la rue : jusqu'à {UrbanFarmSystem.VerticalFarmFoodPerDay} unités de nourriture par jour partent en vélo-cargo vers le Local Hub le plus proche à moins de {UrbanFarmSystem.Reach / 1000f:0.#} km, pour les commerces alentour. À construire près d'un hub."));

            foreach (var vehicle in VehicleNames)
            {
                english[$"Assets.NAME[{vehicle.prefabName}]"] = vehicle.english;
                french[$"Assets.NAME[{vehicle.prefabName}]"] = vehicle.french;
            }

            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource("en-US", new MemorySource(english));
            localizationManager.AddSource("fr-FR", new MemorySource(french));
        }

        private static void Add(Dictionary<string, string> english, Dictionary<string, string> french, string prefabName,
            (string name, string description) englishText, (string name, string description) frenchText)
        {
            english[$"Assets.NAME[{prefabName}]"] = englishText.name;
            english[$"Assets.DESCRIPTION[{prefabName}]"] = englishText.description;
            french[$"Assets.NAME[{prefabName}]"] = frenchText.name;
            french[$"Assets.DESCRIPTION[{prefabName}]"] = frenchText.description;
        }

        /// <summary>An upgrade is titled by its UPGRADE keys in the upgrade menu, by its NAME keys in tooltips and lists.</summary>
        private static void AddUpgrade(Dictionary<string, string> english, Dictionary<string, string> french, string prefabName,
            (string name, string description) englishText, (string name, string description) frenchText)
        {
            Add(english, french, prefabName, englishText, frenchText);
            english[$"Assets.UPGRADE_NAME[{prefabName}]"] = englishText.name;
            english[$"Assets.UPGRADE_DESCRIPTION[{prefabName}]"] = englishText.description;
            french[$"Assets.UPGRADE_NAME[{prefabName}]"] = frenchText.name;
            french[$"Assets.UPGRADE_DESCRIPTION[{prefabName}]"] = frenchText.description;
        }
    }
}

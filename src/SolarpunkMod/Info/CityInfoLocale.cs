using System.Collections.Generic;
using Colossal.Localization;
using Game.SceneFlow;

namespace SolarpunkMod.Info
{
    /// <summary>
    /// Texts of the Solarpunk info panel, read by the UI through the game's localization.
    /// </summary>
    public static class CityInfoLocale
    {
        private const string KeyPrefix = Mod.Id + ".Info.";

        public static void Register()
        {
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource("en-US", new MemorySource(Prefixed(English)));
            localizationManager.AddSource("fr-FR", new MemorySource(Prefixed(French)));
        }

        private static Dictionary<string, string> Prefixed(Dictionary<string, string> entries)
        {
            var prefixed = new Dictionary<string, string>();
            foreach (var entry in entries)
                prefixed[KeyPrefix + entry.Key] = entry.Value;
            return prefixed;
        }

        private static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            ["TITLE"] = "Solarpunk city",
            ["SCORE"] = "Solarpunk score",
            ["SCORE_TOOLTIP"] = "Five shares, each 100 % at best, weighted: trips not made by car (25 %), goods delivered by small vehicle rather than truck (25 %), renewable power (20 %), storages able to carry the city's consumption for 2 hours (15 %), residents living outside a heat island (15 %). Steps: carbon city, in transition from 25 %, green city from 50 %, solarpunk city from 75 %.",
            ["SCORE_TIER_CARBON"] = "Carbon city",
            ["SCORE_TIER_TRANSITION"] = "City in transition",
            ["SCORE_TIER_GREEN"] = "Green city",
            ["SCORE_TIER_SOLARPUNK"] = "Solarpunk city",
            ["SCORE_PART_CAR_FREE"] = "Trips without a car",
            ["SCORE_PART_SMALL_DELIVERY"] = "Deliveries without a truck",
            ["SCORE_PART_RENEWABLE"] = "Renewable power",
            ["SCORE_PART_STORAGE"] = "Energy storage",
            ["SCORE_PART_COOL_HOMES"] = "Homes out of heat islands",
            ["SCORE_NEXT"] = "{TIER}: {POINTS} % to go, best lever: {LEVER}",
            ["TRIPS"] = "Trips under way",
            ["TRIPS_TOOLTIP"] = "Who is travelling right now, averaged over the last few in-game moments. Varies with the time of day.",
            ["CAR"] = "Car",
            ["BICYCLE"] = "Bicycle",
            ["PUBLIC_TRANSPORT"] = "Public transport",
            ["WALKING"] = "Walking",
            ["VEHICLES"] = "Vehicles on the move",
            ["PERSONAL_CARS"] = "Cars on the move",
            ["DELIVERY_TRUCKS"] = "Delivery trucks",
            ["GARBAGE_TRUCKS"] = "Garbage trucks",
            ["CARGO_TRAINS"] = "Cargo trains",
            ["GARBAGE_TRAINS"] = "Garbage trains",
            ["GARBAGE_ON_TRAINS"] = "Garbage",
            ["GARBAGE_ABOARD"] = "Aboard",
            ["GARBAGE_ON_TRAINS_TOOLTIP"] = "Garbage trucks on the move, and the garbage aboard cargo trains right now, through traffic excluded.",
            ["ELECTRICITY"] = "Electricity",
            ["RENEWABLE_SHARE"] = "Renewable share",
            ["RENEWABLE_TOOLTIP"] = "Wind, solar and hydro share of the city's available power plant capacity, as in the electricity info view. Imports not included.",
            ["DISTRICT_TITLE"] = "Solarpunk",
            ["DISTRICT_TOOLTIP"] = "Traffic in the district right now, roads on its border included. Car share: green up to 20 %, red above 40 %. Delivery trucks: green under 0.1 per km of road, red from 0.5. Bars: history since the district was selected.",
            ["NOT_ENOUGH_DATA"] = "Not enough data",
            ["SMALL_DELIVERY_VEHICLES"] = "Small delivery vehicles",
            ["HUB_TITLE"] = "Local Hub",
            ["HUB_TOOLTIP"] = "Deliveries to the shops of the neighbourhood since the city was loaded. A delivery by cargo bike or small vehicle is a delivery truck trip the shop did not make: an estimate. Circles on the ground: cargo bike radius (yellow) and small vehicle radius (green).",
            ["TRUCK_TRIPS_AVOIDED"] = "Truck trips avoided",
            ["BY_CARGO_BIKE"] = "By cargo bike",
            ["BY_SMALL_VEHICLE"] = "By small vehicle",
            ["BY_SHOP_TRIP"] = "Fetched by the shop",
            ["HUB_STATUS"] = "Status",
            ["HUB_SUPPLIED"] = "Supplied",
            ["HUB_SHORT_OF"] = "Short of",
            ["SHOPS_WAITED"] = "Shop orders put off for the hub",
            ["BOUGHT_ELSEWHERE"] = "Orders placed elsewhere after a day",
            ["RADII"] = "Delivery radius",
            ["OWN_VEHICLES"] = "Hub vehicles on duty",
            ["TRANSFERS"] = "Rail transfers (in / out)",
            ["STOCK"] = "Stock",
            ["HUBS"] = "Freight and hubs",
            ["HUBS_TOOLTIP"] = "Delivery vehicles and cargo trains on the move, then the Local Hubs of the city and what they did since the city was loaded.",
            ["HUB_COUNT"] = "Local Hubs",
            ["SHORT_HUBS"] = "Hubs short of goods",
            ["SIDING_TITLE"] = "Rail siding",
            ["SIDING_TOOLTIP"] = "Garbage the Local Hubs are sending here by cargo train, not yet unloaded.",
            ["SIDING_EXPECTED"] = "Garbage on its way by train",
            ["SIDING_DELIVERIES"] = "Deliveries under way",
            ["SIDING_HUBS"] = "Hubs sending",
            ["ENERGY_24H"] = "Electricity, last 24 hours",
            ["ENERGY_24H_TOOLTIP"] = "City production, consumption and charge of all storages, read every 45 game minutes since the city was loaded. Oldest reading on the left.",
            ["ENERGY_PRODUCTION"] = "Production",
            ["ENERGY_CONSUMPTION"] = "Consumption",
            ["ENERGY_STORAGE"] = "Storage charge",
            ["HARD_TIMES_OUTAGE"] = "Plant down: {PLANT}",
            ["HARD_TIMES_DROUGHT"] = "Drought: dams at half output",
            ["HARD_TIMES_WINDLESS"] = "Windless night: wind turbines stopped",
            ["HARD_TIMES_TOOLTIP"] = "A hard time the storages are there for. Each one can be switched off in the mod's options.",
            ["HEAT"] = "Urban heat",
            ["HEAT_MAP"] = "Heat map (orange: warm, red: hot)",
            ["HEAT_MAP_SHOW"] = "Show",
            ["HEAT_MAP_HIDE"] = "Hide",
            ["HEAT_TOOLTIP"] = $"Built-up land stores heat; trees and parks cool it. Residents of a hot neighbourhood can get heatstroke on days above {Climate.HeatIslandSystem.HotDayTemperature} °C, old people most of all. Plant trees and parks near homes, or switch heatstroke off in the mod's options.",
            ["HOT_RESIDENTS"] = "Residents in a heat island",
            ["HEATWAVE"] = "Heatwave: {COUNT} heatstrokes",
        };

        private static readonly Dictionary<string, string> French = new Dictionary<string, string>
        {
            ["TITLE"] = "Ville solarpunk",
            ["SCORE"] = "Score solarpunk",
            ["SCORE_TOOLTIP"] = "Cinq parts, chacune à 100 % au mieux, pondérées : déplacements faits sans voiture (25 %), marchandises livrées en petit véhicule plutôt qu'en camion (25 %), électricité renouvelable (20 %), stockages capables de couvrir 2 heures de consommation de la ville (15 %), habitants hors des îlots de chaleur (15 %). Paliers : ville carbonée, en transition dès 25 %, ville verte dès 50 %, ville solarpunk dès 75 %.",
            ["SCORE_TIER_CARBON"] = "Ville carbonée",
            ["SCORE_TIER_TRANSITION"] = "Ville en transition",
            ["SCORE_TIER_GREEN"] = "Ville verte",
            ["SCORE_TIER_SOLARPUNK"] = "Ville solarpunk",
            ["SCORE_PART_CAR_FREE"] = "Déplacements sans voiture",
            ["SCORE_PART_SMALL_DELIVERY"] = "Livraisons sans camion",
            ["SCORE_PART_RENEWABLE"] = "Électricité renouvelable",
            ["SCORE_PART_STORAGE"] = "Stockage d'énergie",
            ["SCORE_PART_COOL_HOMES"] = "Logements hors îlot de chaleur",
            ["SCORE_NEXT"] = "{TIER} : encore {POINTS} %, meilleur levier : {LEVER}",
            ["TRIPS"] = "Déplacements en cours",
            ["TRIPS_TOOLTIP"] = "Qui se déplace en ce moment, moyenné sur les derniers instants de jeu. Varie selon l'heure.",
            ["CAR"] = "Voiture",
            ["BICYCLE"] = "Vélo",
            ["PUBLIC_TRANSPORT"] = "Transports en commun",
            ["WALKING"] = "À pied",
            ["VEHICLES"] = "Véhicules en circulation",
            ["PERSONAL_CARS"] = "Voitures en circulation",
            ["DELIVERY_TRUCKS"] = "Camions de livraison",
            ["GARBAGE_TRUCKS"] = "Bennes à ordures",
            ["CARGO_TRAINS"] = "Trains de marchandises",
            ["GARBAGE_TRAINS"] = "Trains-poubelle",
            ["GARBAGE_ON_TRAINS"] = "Déchets",
            ["GARBAGE_ABOARD"] = "À bord",
            ["GARBAGE_ON_TRAINS_TOOLTIP"] = "Bennes en circulation, et déchets à bord des trains de marchandises en ce moment, trafic de transit exclu.",
            ["ELECTRICITY"] = "Électricité",
            ["RENEWABLE_SHARE"] = "Part renouvelable",
            ["RENEWABLE_TOOLTIP"] = "Part de l'éolien, du solaire et de l'hydraulique dans la capacité disponible des centrales de la ville, comme dans la vue électricité. Importations non comptées.",
            ["DISTRICT_TITLE"] = "Solarpunk",
            ["DISTRICT_TOOLTIP"] = "Circulation dans le district en ce moment, routes de bordure comprises. Part voiture : vert jusqu'à 20 %, rouge au-delà de 40 %. Camions de livraison : vert sous 0,1 par km de route, rouge dès 0,5. Barres : historique depuis la sélection du district.",
            ["NOT_ENOUGH_DATA"] = "Pas assez de données",
            ["SMALL_DELIVERY_VEHICLES"] = "Petits véhicules de livraison",
            ["HUB_TITLE"] = "Local Hub",
            ["HUB_TOOLTIP"] = "Livraisons aux commerces du quartier depuis le chargement de la ville. Une livraison à vélo-cargo ou en petit véhicule est un trajet de camion que le commerce n'a pas fait : une estimation. Cercles au sol : rayon des vélos-cargos (jaune) et des petits véhicules (vert).",
            ["TRUCK_TRIPS_AVOIDED"] = "Trajets de camion évités",
            ["BY_CARGO_BIKE"] = "À vélo-cargo",
            ["BY_SMALL_VEHICLE"] = "En petit véhicule",
            ["BY_SHOP_TRIP"] = "Retirés par le commerce",
            ["HUB_STATUS"] = "État",
            ["HUB_SUPPLIED"] = "Approvisionné",
            ["HUB_SHORT_OF"] = "En pénurie de",
            ["SHOPS_WAITED"] = "Commandes reportées pour le hub",
            ["BOUGHT_ELSEWHERE"] = "Commandes passées ailleurs après un jour",
            ["RADII"] = "Rayon de livraison",
            ["OWN_VEHICLES"] = "Véhicules du hub en service",
            ["TRANSFERS"] = "Transferts par rail (entrée / sortie)",
            ["STOCK"] = "Stock",
            ["HUBS"] = "Fret et hubs",
            ["HUBS_TOOLTIP"] = "Véhicules de livraison et trains de marchandises en circulation, puis les Local Hubs de la ville et ce qu'ils ont fait depuis le chargement de la ville.",
            ["HUB_COUNT"] = "Local Hubs",
            ["SHORT_HUBS"] = "Hubs en pénurie",
            ["SIDING_TITLE"] = "Embranchement ferroviaire",
            ["SIDING_TOOLTIP"] = "Déchets que les Local Hubs envoient ici par train de marchandises, pas encore déchargés.",
            ["SIDING_EXPECTED"] = "Déchets en route par train",
            ["SIDING_DELIVERIES"] = "Livraisons en cours",
            ["SIDING_HUBS"] = "Hubs expéditeurs",
            ["ENERGY_24H"] = "Électricité, dernières 24 h",
            ["ENERGY_24H_TOOLTIP"] = "Production et consommation de la ville et charge de tous les stockages, relevées toutes les 45 minutes de jeu depuis le chargement. Le relevé le plus ancien à gauche.",
            ["ENERGY_PRODUCTION"] = "Production",
            ["ENERGY_CONSUMPTION"] = "Consommation",
            ["ENERGY_STORAGE"] = "Charge des stockages",
            ["HARD_TIMES_OUTAGE"] = "Centrale en panne : {PLANT}",
            ["HARD_TIMES_DROUGHT"] = "Sécheresse : barrages à moitié",
            ["HARD_TIMES_WINDLESS"] = "Nuit sans vent : éoliennes à l'arrêt",
            ["HARD_TIMES_TOOLTIP"] = "Un coup dur, ce pour quoi les stockages existent. Chacun se désactive dans les options du mod.",
            ["HEAT"] = "Chaleur urbaine",
            ["HEAT_MAP"] = "Carte de chaleur (orange : tiède, rouge : chaud)",
            ["HEAT_MAP_SHOW"] = "Afficher",
            ["HEAT_MAP_HIDE"] = "Masquer",
            ["HEAT_TOOLTIP"] = $"Le bâti stocke la chaleur ; arbres et parcs rafraîchissent. Les habitants d'un quartier chaud peuvent faire un coup de chaleur les jours à plus de {Climate.HeatIslandSystem.HotDayTemperature} °C, les personnes âgées surtout. Plantez des arbres et des parcs près des logements, ou désactivez les coups de chaleur dans les options du mod.",
            ["HOT_RESIDENTS"] = "Habitants en îlot de chaleur",
            ["HEATWAVE"] = "Canicule : {COUNT} coups de chaleur",
        };
    }
}

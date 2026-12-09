using System.Collections.Generic;
using Colossal.IO.AssetDatabase;
using Colossal.Localization;
using Game.Modding;
using Game.Settings;
using Game.SceneFlow;

namespace SolarpunkMod
{
    /// <summary>
    /// The mod's page in Options. Stored in the player's settings, never in a save.
    /// </summary>
    [FileLocation(Mod.Id)]
    public class ModSettings : ModSetting
    {
        // The game never calls SetDefaults for a mod's settings: a fresh install relies on this.
        public ModSettings(IMod mod) : base(mod)
        {
            SetDefaults();
        }

        /// <summary>Train depots only send electric trains, when every use of trains has an electric model.</summary>
        public bool ElectricTrainsOnly { get; set; }

        /// <summary>Shops this close to their district's Local Hub, in metres, fetch goods with a small vehicle.</summary>
        [SettingsUISlider(min = 100, max = 2000, step = 50)]
        public int HubSmallVehicleRadius { get; set; }

        /// <summary>Shops this close to their Local Hub, in metres, are delivered by cargo bikes from the hub.</summary>
        [SettingsUISlider(min = 100, max = 1000, step = 50)]
        public int HubCargoBikeRadius { get; set; }

        /// <summary>The most cargo bikes one order is split between; what they cannot carry is ordered again later.</summary>
        [SettingsUISlider(min = 1, max = 8, step = 1)]
        public int HubMaxCargoBikesPerOrder { get; set; }

        /// <summary>Now and then a power plant trips for a few hours.</summary>
        public bool EnergyPlantOutage { get; set; }

        /// <summary>Now and then a drought lowers the dams for a few days.</summary>
        public bool EnergyDrought { get; set; }

        /// <summary>Now and then a night goes without wind.</summary>
        public bool EnergyWindlessNight { get; set; }

        /// <summary>On hot days, residents of heat islands can get heatstroke.</summary>
        public bool ClimateHeatstroke { get; set; }

        /// <summary>Heavy rain floods the paved neighbourhoods; the city pays the clean-up.</summary>
        public bool ClimateStorms { get; set; }

        public override void SetDefaults()
        {
            EnergyPlantOutage = true;
            EnergyDrought = true;
            EnergyWindlessNight = true;
            ClimateHeatstroke = true;
            ClimateStorms = true;
            ElectricTrainsOnly = false;
            HubSmallVehicleRadius = 600;
            HubCargoBikeRadius = 300;
            HubMaxCargoBikesPerOrder = 4;
        }

        public void RegisterLocale()
        {
            var title = GetSettingsLocaleID();
            var label = GetOptionLabelLocaleID(nameof(ElectricTrainsOnly));
            var description = GetOptionDescLocaleID(nameof(ElectricTrainsOnly));
            var radiusLabel = GetOptionLabelLocaleID(nameof(HubSmallVehicleRadius));
            var radiusDescription = GetOptionDescLocaleID(nameof(HubSmallVehicleRadius));
            var bikeRadiusLabel = GetOptionLabelLocaleID(nameof(HubCargoBikeRadius));
            var bikeRadiusDescription = GetOptionDescLocaleID(nameof(HubCargoBikeRadius));
            var maxBikesLabel = GetOptionLabelLocaleID(nameof(HubMaxCargoBikesPerOrder));
            var maxBikesDescription = GetOptionDescLocaleID(nameof(HubMaxCargoBikesPerOrder));

            var outageLabel = GetOptionLabelLocaleID(nameof(EnergyPlantOutage));
            var outageDescription = GetOptionDescLocaleID(nameof(EnergyPlantOutage));
            var droughtLabel = GetOptionLabelLocaleID(nameof(EnergyDrought));
            var droughtDescription = GetOptionDescLocaleID(nameof(EnergyDrought));
            var windlessLabel = GetOptionLabelLocaleID(nameof(EnergyWindlessNight));
            var windlessDescription = GetOptionDescLocaleID(nameof(EnergyWindlessNight));
            var heatstrokeLabel = GetOptionLabelLocaleID(nameof(ClimateHeatstroke));
            var heatstrokeDescription = GetOptionDescLocaleID(nameof(ClimateHeatstroke));
            var stormsLabel = GetOptionLabelLocaleID(nameof(ClimateStorms));
            var stormsDescription = GetOptionDescLocaleID(nameof(ClimateStorms));

            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource("en-US", new MemorySource(new Dictionary<string, string>
            {
                [title] = "Solarpunk Mod",
                [label] = "Electric trains only",
                [description] = "Train depots stop sending diesel trains, including lines set to a diesel model. Applied only if passengers, freight and garbage each have an electric model in the game; otherwise nothing changes and the log says why.",
                [radiusLabel] = "Local Hub small vehicle range (m)",
                [radiusDescription] = "Shops within this distance of a Local Hub buy their goods there and fetch them with a small delivery vehicle; farther ones keep buying from the rest of the city.",
                [bikeRadiusLabel] = "Local Hub cargo bike range (m)",
                [bikeRadiusDescription] = "Shops within this distance of their Local Hub are delivered by cargo bikes sent from the hub, several to an order if needed. Never more than the small vehicle range.",
                [maxBikesLabel] = "Cargo bikes per order",
                [maxBikesDescription] = "The most cargo bikes one order is split between. What they cannot carry is not sold: the shop orders it again later, in smaller and more frequent orders.",
                [outageLabel] = "Hard times: power plant outages",
                [outageDescription] = "Once the city has one of the mod's energy storages: now and then a producing power plant trips for 4 to 12 hours (never the only one).",
                [droughtLabel] = "Hard times: droughts",
                [droughtDescription] = "Once the city has one of the mod's energy storages: now and then a drought lowers the dams, hydroelectric plants produce half for 2 to 4 days.",
                [windlessLabel] = "Hard times: windless nights",
                [windlessDescription] = "Once the city has one of the mod's energy storages: now and then a night goes without wind, wind turbines produce nothing from 8 pm to 6 am.",
                [heatstrokeLabel] = "Heat islands: heatstroke",
                [heatstrokeDescription] = $"On days above {Climate.HeatIslandSystem.HotDayTemperature} °C, residents of a neighbourhood with many buildings and few trees or parks can get heatstroke, old people most of all; the city's healthcare takes them in.",
                [stormsLabel] = "Stormwater: floods",
                [stormsDescription] = "During heavy rain, paved neighbourhoods with few trees, parks or permeable streets flood; the city pays the clean-up of each flooded building.",
            }));
            localizationManager.AddSource("fr-FR", new MemorySource(new Dictionary<string, string>
            {
                [title] = "Solarpunk Mod",
                [label] = "Trains électriques seulement",
                [description] = "Les dépôts de train n'envoient plus de trains diesel, y compris sur les lignes réglées sur un modèle diesel. Appliqué seulement si voyageurs, fret et déchets ont chacun un modèle électrique dans le jeu ; sinon rien ne change et le journal dit pourquoi.",
                [radiusLabel] = "Portée des petits véhicules du Local Hub (m)",
                [radiusDescription] = "Les commerces situés à moins de cette distance d'un Local Hub s'y approvisionnent et vont chercher leurs marchandises avec un petit véhicule de livraison ; les plus éloignés continuent d'acheter au reste de la ville.",
                [bikeRadiusLabel] = "Portée des vélos-cargo du Local Hub (m)",
                [bikeRadiusDescription] = "Les commerces à moins de cette distance de leur Local Hub sont livrés par des vélos-cargo envoyés par le hub, plusieurs par commande si besoin. Jamais plus que la portée des petits véhicules.",
                [maxBikesLabel] = "Vélos-cargo par commande",
                [maxBikesDescription] = "Le nombre maximal de vélos-cargo entre lesquels une commande est répartie. Ce qu'ils ne peuvent pas porter n'est pas vendu : le commerce le recommande plus tard, en commandes plus petites et plus fréquentes.",
                [outageLabel] = "Coups durs : pannes de centrale",
                [outageDescription] = "Dès que la ville a un stockage d'énergie du mod : de temps en temps, une centrale en production décroche pendant 4 à 12 heures (jamais la seule).",
                [droughtLabel] = "Coups durs : sécheresses",
                [droughtDescription] = "Dès que la ville a un stockage d'énergie du mod : de temps en temps, une sécheresse fait baisser les barrages, les centrales hydroélectriques produisent moitié moins pendant 2 à 4 jours.",
                [windlessLabel] = "Coups durs : nuits sans vent",
                [windlessDescription] = "Dès que la ville a un stockage d'énergie du mod : de temps en temps, une nuit passe sans vent, les éoliennes ne produisent rien de 20 h à 6 h.",
                [heatstrokeLabel] = "Îlots de chaleur : coups de chaleur",
                [heatstrokeDescription] = $"Les jours à plus de {Climate.HeatIslandSystem.HotDayTemperature} °C, les habitants d'un quartier très bâti, avec peu d'arbres ou de parcs, peuvent faire un coup de chaleur, les personnes âgées surtout ; les services de santé de la ville les prennent en charge.",
                [stormsLabel] = "Eaux pluviales : inondations",
                [stormsDescription] = "Par forte pluie, les quartiers très imperméabilisés, avec peu d'arbres, de parcs ou de rues perméables, sont inondés ; la ville paie le nettoyage de chaque bâtiment inondé.",
            }));
        }
    }
}

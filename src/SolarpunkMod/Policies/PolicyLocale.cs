using System.Collections.Generic;
using Colossal.Localization;
using Game.SceneFlow;

namespace SolarpunkMod.Policies
{
    /// <summary>
    /// Names and descriptions of our policies, under the game's own policy keys.
    /// </summary>
    public static class PolicyLocale
    {
        private const string Title = "Policy.TITLE[" + EndResidentialParkingPolicySystem.PolicyName + "]";
        private const string Description = "Policy.DESCRIPTION[" + EndResidentialParkingPolicySystem.PolicyName + "]";
        private const string CarFreeTitle = "Policy.TITLE[" + CarFreeDistrictPolicySystem.PolicyName + "]";
        private const string CarFreeDescription = "Policy.DESCRIPTION[" + CarFreeDistrictPolicySystem.PolicyName + "]";
        private const string SortingTitle = "Policy.TITLE[" + Waste.SourceSortingPolicySystem.PolicyName + "]";
        private const string SortingDescription = "Policy.DESCRIPTION[" + Waste.SourceSortingPolicySystem.PolicyName + "]";
        private const string BiotopeTitle = "Policy.TITLE[" + Climate.BiotopeFactorPolicySystem.PolicyName + "]";
        private const string BiotopeDescription = "Policy.DESCRIPTION[" + Climate.BiotopeFactorPolicySystem.PolicyName + "]";
        private const string HeatPlanTitle = "Policy.TITLE[" + Climate.HeatPlanPolicySystem.PolicyName + "]";
        private const string HeatPlanDescription = "Policy.DESCRIPTION[" + Climate.HeatPlanPolicySystem.PolicyName + "]";
        private const string RoofsTitle = "Policy.TITLE[" + Hub.ProductiveRoofsPolicySystem.PolicyName + "]";
        private const string RoofsDescription = "Policy.DESCRIPTION[" + Hub.ProductiveRoofsPolicySystem.PolicyName + "]";
        private const string PermeableTitle = "Policy.TITLE[" + Climate.PermeableStreetsPolicySystem.PolicyName + "]";
        private const string PermeableDescription = "Policy.DESCRIPTION[" + Climate.PermeableStreetsPolicySystem.PolicyName + "]";
        private const string CitizenSolarTitle = "Policy.TITLE[" + Energy.CitizenSolarPolicySystem.PolicyName + "]";
        private const string CitizenSolarDescription = "Policy.DESCRIPTION[" + Energy.CitizenSolarPolicySystem.PolicyName + "]";

        public static void Register()
        {
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource("en-US", new MemorySource(new Dictionary<string, string>
            {
                [Title] = "End Residential Parking",
                [Description] = $"Private cars may no longer park on the district's streets. Cars still parked there after a {ImpoundSystem.GracePeriodHours}-hour notice are towed away. Off-street parking and bike racks remain available. Fewer residents take the household car to work or school.",
                [CarFreeTitle] = "Car-free District",
                [CarFreeDescription] = "The district's streets are kept for public transport, services, bicycles and pedestrians, like bus lanes: private cars and trucks go around it. Streets on the district's border stay open unless the neighbouring district is car-free too.",
                [SortingTitle] = "Source Sorting",
                [SortingDescription] = $"Households and businesses sort their waste: compost, glass, paper and packaging leave the residual bin. The district produces {Percent(-Waste.SourceSortingPolicySystem.GarbageProductionChange)} % less garbage to collect.",
                [BiotopeTitle] = "Biotope Factor",
                [BiotopeDescription] = $"Every plot keeps a share of green and permeable ground, green roofs and green facades. The district stays cooler: its buildings use {Percent(-Climate.BiotopeFactorPolicySystem.ElectricityConsumptionChange)} % less electricity, its residents' wellbeing rises by {Climate.BiotopeFactorPolicySystem.WellbeingBonus} and {Percent(Climate.BiotopeFactorPolicySystem.GreenRoofShare)} % of each roof counts as green on the heat map, so its heat islands cool down.",
                [HeatPlanTitle] = "Heatwave Plan",
                [HeatPlanDescription] = $"On days above {Climate.HeatIslandSystem.HotDayTemperature} °C, the district's public buildings open air-conditioned rooms to everyone and neighbours check on old people: {Percent(1f - Climate.HeatPlanPolicySystem.HeatstrokeFactor)} % fewer heatstrokes.",
                [RoofsTitle] = "Productive Roofs",
                [RoofsDescription] = $"Homes and shops of the district grow vegetables on their roofs, about {Hub.ProductiveRoofsPolicySystem.FoodPerRoofSquareMetrePerDay} units of food a day per m² of roof. Cargo bikes take the crates to the nearest Local Hub within {Hub.UrbanFarmSystem.Reach / 1000f:0.#} km, for the shops around. The city pays {Hub.ProductiveRoofsPolicySystem.CostPerBuildingPerDay} a day per building for gardeners and soil.",
                [PermeableTitle] = "Swales and Permeable Streets",
                [PermeableDescription] = $"Grassed swales along the streets and permeable paving let the rain soak in: the district's streets keep only {Percent(Climate.PermeableStreetsPolicySystem.PavingKept)} % of their runoff and the swales take in {Percent(Climate.PermeableStreetsPolicySystem.RoofRunoffCaught)} % of the roofs' rain, and its paved blocks flood less in a storm. The city pays {Climate.PermeableStreetsPolicySystem.CostPerKilometrePerDay} a day per kilometre of street.",
                [CitizenSolarTitle] = "Citizen Solar Roofs",
                [CitizenSolarDescription] = $"Residents and shops put solar panels on their roofs and balconies as a cooperative and use their own power first: the district's buildings draw {Percent(-Energy.CitizenSolarPolicySystem.ElectricityConsumptionChange)} % less electricity from the grid, and residents' wellbeing rises by {Energy.CitizenSolarPolicySystem.WellbeingBonus}.",
            }));
            localizationManager.AddSource("fr-FR", new MemorySource(new Dictionary<string, string>
            {
                [Title] = "Fin du stationnement résidentiel",
                [Description] = $"Les voitures particulières ne peuvent plus se garer dans les rues du district. Celles encore garées après un préavis de {ImpoundSystem.GracePeriodHours} heures partent à la fourrière. Les parkings hors voirie et les arceaux vélo restent ouverts. Moins d'habitants prennent la voiture du ménage pour aller au travail ou à l'école.",
                [CarFreeTitle] = "Quartier sans voiture",
                [CarFreeDescription] = "Les rues du district sont réservées aux transports en commun, aux services, aux vélos et aux piétons, comme des voies de bus : les voitures particulières et les camions le contournent. Les rues en bordure restent ouvertes, sauf si le district voisin est aussi sans voiture.",
                [SortingTitle] = "Tri à la source",
                [SortingDescription] = $"Les ménages et les entreprises trient leurs déchets : compost, verre, papier et emballages quittent la poubelle d'ordures ménagères. Le district produit {Percent(-Waste.SourceSortingPolicySystem.GarbageProductionChange)} % de déchets en moins à collecter.",
                [BiotopeTitle] = "Coefficient de biotope",
                [BiotopeDescription] = $"Chaque parcelle garde une part de sol vert et perméable, de toitures et de façades végétalisées. Le district reste plus frais : ses bâtiments consomment {Percent(-Climate.BiotopeFactorPolicySystem.ElectricityConsumptionChange)} % d'électricité en moins, le bien-être de ses habitants gagne {Climate.BiotopeFactorPolicySystem.WellbeingBonus} points et {Percent(Climate.BiotopeFactorPolicySystem.GreenRoofShare)} % de chaque toit compte comme verdure sur la carte de chaleur : ses îlots de chaleur se rafraîchissent.",
                [HeatPlanTitle] = "Plan canicule",
                [HeatPlanDescription] = $"Les jours à plus de {Climate.HeatIslandSystem.HotDayTemperature} °C, les bâtiments publics du district ouvrent des salles climatisées à tous et les voisins veillent sur les personnes âgées : {Percent(1f - Climate.HeatPlanPolicySystem.HeatstrokeFactor)} % de coups de chaleur en moins.",
                [RoofsTitle] = "Toits productifs",
                [RoofsDescription] = $"Les logements et commerces du district cultivent des légumes sur leurs toits, environ {Hub.ProductiveRoofsPolicySystem.FoodPerRoofSquareMetrePerDay} unité de nourriture par jour et par m² de toit. Des vélos-cargo portent les cagettes au Local Hub le plus proche à moins de {Hub.UrbanFarmSystem.Reach / 1000f:0.#} km, pour les commerces alentour. La ville paie {Hub.ProductiveRoofsPolicySystem.CostPerBuildingPerDay} par jour et par immeuble pour les jardiniers et la terre.",
                [PermeableTitle] = "Noues et sols perméables",
                [PermeableDescription] = $"Des noues enherbées le long des rues et des revêtements perméables laissent la pluie s'infiltrer : les rues du district ne gardent que {Percent(Climate.PermeableStreetsPolicySystem.PavingKept)} % de leur ruissellement et les noues recueillent {Percent(Climate.PermeableStreetsPolicySystem.RoofRunoffCaught)} % de la pluie des toits, et ses îlots imperméabilisés sont moins inondés par les orages. La ville paie {Climate.PermeableStreetsPolicySystem.CostPerKilometrePerDay} par jour et par kilomètre de rue.",
                [CitizenSolarTitle] = "Toits solaires citoyens",
                [CitizenSolarDescription] = $"Habitants et commerces posent des panneaux solaires sur leurs toits et balcons, en coopérative, et consomment d'abord leur propre production : les bâtiments du district tirent {Percent(-Energy.CitizenSolarPolicySystem.ElectricityConsumptionChange)} % d'électricité en moins sur le réseau, et le bien-être de leurs habitants gagne {Energy.CitizenSolarPolicySystem.WellbeingBonus} points.",
            }));
        }

        private static int Percent(float fraction) => (int)System.Math.Round(fraction * 100f);
    }
}

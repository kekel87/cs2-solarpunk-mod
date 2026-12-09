using System.IO;
using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Modding;
using Game.Pathfind;
using Game.Rendering;
using Game.SceneFlow;
using Game.Simulation;
using Game.UI.InGame;
using SolarpunkMod.Energy;
using SolarpunkMod.Hub;
using SolarpunkMod.Info;
using SolarpunkMod.Policies;
using SolarpunkMod.Rail;
using SolarpunkMod.Station;
using SolarpunkMod.Waste;

namespace SolarpunkMod
{
    public class Mod : IMod
    {
        /// <summary>Mod identity shared with the UI module (UI/mod.json "id"): binding group and locale key prefix.</summary>
        public const string Id = nameof(SolarpunkMod);

        public static readonly ILog Log = LogManager.GetLogger($"{nameof(SolarpunkMod)}.{nameof(Mod)}").SetShowsErrorsInUI(false);

        public static ModSettings Settings { get; private set; }

        public void OnLoad(UpdateSystem updateSystem)
        {
            Log.Info(nameof(OnLoad));

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                Log.Info($"Current mod asset at {asset.path}");
                RailTabIcons.Compose(Path.GetDirectoryName(asset.path));
            }
            // Prefabs (policy, Local Hub, platforms, rail tab) are registered on game preload.
            if (GameManager.instance.gameMode.IsGameOrEditor())
                Log.Warn("Enabled in a loaded city: the mod's buildings, policy and toolbar tab appear after the next load");

            Settings = new ModSettings(this);
            Settings.RegisterLocale();
            Settings.RegisterInOptionsUI();
            AssetDatabase.global.LoadSettings(Id, Settings, new ModSettings(this));

            CityInfoLocale.Register();
            updateSystem.UpdateAt<SolarpunkInfoUISystem>(SystemUpdatePhase.UIUpdate);
            updateSystem.UpdateAt<Info.ScoreRewardSystem>(SystemUpdatePhase.GameSimulation);
            // Updated by the game's selected info panel, like its own sections.
            var selectedInfo = updateSystem.World.GetOrCreateSystemManaged<SelectedInfoUISystem>();
            selectedInfo.AddMiddleSection(updateSystem.World.GetOrCreateSystemManaged<SolarpunkDistrictSection>());
            selectedInfo.AddMiddleSection(updateSystem.World.GetOrCreateSystemManaged<SolarpunkHubSection>());
            selectedInfo.AddMiddleSection(updateSystem.World.GetOrCreateSystemManaged<SolarpunkSidingSection>());
            // Drawn into the overlay buffer before the game renders it, as its own guide lines are.
            updateSystem.UpdateBefore<HubRadiusOverlaySystem, OverlayRenderSystem>(SystemUpdatePhase.Rendering);
            updateSystem.UpdateBefore<Climate.ClimateMapOverlaySystem, OverlayRenderSystem>(SystemUpdatePhase.Rendering);
            updateSystem.UpdateBefore<Climate.RoofPolicyOverlaySystem, OverlayRenderSystem>(SystemUpdatePhase.Rendering);

            PolicyLocale.Register();
            // No phase: it only registers the policy prefab on game preload.
            updateSystem.World.GetOrCreateSystemManaged<EndResidentialParkingPolicySystem>();
            updateSystem.UpdateAfter<StreetParkingClosureSystem, ParkingLaneDataSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateAt<ImpoundSystem>(SystemUpdatePhase.GameSimulation);
            // No phase: it only registers the policy prefab on game preload.
            updateSystem.World.GetOrCreateSystemManaged<CarFreeDistrictPolicySystem>();
            updateSystem.World.GetOrCreateSystemManaged<SchoolStreetPolicySystem>();
            updateSystem.World.GetOrCreateSystemManaged<CicloviaPolicySystem>();
            updateSystem.World.GetOrCreateSystemManaged<NightDeliveryPolicySystem>();
            // Around the game's hand-over of lanes to the pathfinder: the flag only lives in between.
            updateSystem.UpdateBefore<CarFreeLaneSystem, LanesModifiedSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateAfter<CarFreeLaneRestoreSystem, LanesModifiedSystem>(SystemUpdatePhase.ModificationEnd);
            // Same phase as the game's ModifiedSystem, which reads the same policy events.
            updateSystem.UpdateAt<ParkingBanToggleSystem>(SystemUpdatePhase.Modification4);

            // No phase: both only react to game loads (and to the option).
            updateSystem.World.GetOrCreateSystemManaged<HideNonElectricRailSystem>();
            updateSystem.World.GetOrCreateSystemManaged<ElectricTrainsOnlySystem>();

            LocalHubLocale.Register();
            // No phase: it only registers the Local Hub prefab on game preload.
            updateSystem.World.GetOrCreateSystemManaged<LocalHubBuildingSystem>();
            // No phase: it only reacts to the end of a load.
            updateSystem.World.GetOrCreateSystemManaged<HubGarbageMigrationSystem>();
            // Before the game pairs garbage transfer requests, so the hub's never reach it.
            updateSystem.UpdateBefore<HubNoGarbageTransferSystem, GarbageTransferDispatchSystem>(SystemUpdatePhase.GameSimulation);
            // Just before the game's seller search, so a shop's purchase is caught first.
            updateSystem.UpdateBefore<HubSaleSystem, ResourceBuyerSystem>(SystemUpdatePhase.GameSimulation);
            // No phase: it only takes the hubs out of the game's seller search, once.
            updateSystem.World.GetOrCreateSystemManaged<HubNoTruckSaleSystem>();
            // Asks the cargo bikes' bicycle path before the game asks a road one, in both phases where the game runs it.
            updateSystem.UpdateBefore<CargoBikeSystem, DeliveryTruckAISystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateBefore<CargoBikeSystem, DeliveryTruckAISystem>(SystemUpdatePhase.LoadSimulation);

            // No phase: it only registers the station platform upgrades on game preload.
            updateSystem.World.GetOrCreateSystemManaged<StationPlatformSystem>();
            // Right after the game's own cargo station setup, for the stations our upgrades add.
            updateSystem.UpdateAfter<CargoUpgradeRenterSystem, Game.Buildings.CargoTransportStationInitializeSystem>(SystemUpdatePhase.Modification5);
            // Before the game turns a road transfer into a truck trip, which empties the stock of a truckless sender.
            updateSystem.UpdateBefore<NoRoadTransferFilterSystem, CarStorageTransferRequestSystem>(SystemUpdatePhase.GameSimulation);
            // Before the game reads the queued path searches, so garbage storage transfers search rail only.
            updateSystem.UpdateBefore<GarbageRailOnlySystem, PathfindSetupSystem>(SystemUpdatePhase.MainLoop);
            // Before the game turns a found path into a storage transfer, so garbage only goes hub to facility.
            updateSystem.UpdateBefore<GarbageOneWaySystem, StorageTransferSystem>(SystemUpdatePhase.GameSimulation);
            // No phase: it only reacts to the end of a load.
            updateSystem.World.GetOrCreateSystemManaged<RailQuayRefreshSystem>();

            // No phase: it only registers the sidings and their names on game preload.
            updateSystem.World.GetOrCreateSystemManaged<RailSidingSystem>();
            updateSystem.World.GetOrCreateSystemManaged<GarbageWagonSystem>();
            updateSystem.World.GetOrCreateSystemManaged<CargoTramSystem>();
            updateSystem.World.GetOrCreateSystemManaged<NoGarbageByRoadSystem>();

            // No phase: it only registers the policy prefab on game preload.
            updateSystem.World.GetOrCreateSystemManaged<SourceSortingPolicySystem>();
            updateSystem.World.GetOrCreateSystemManaged<Climate.BiotopeFactorPolicySystem>();
            updateSystem.World.GetOrCreateSystemManaged<Climate.HeatPlanPolicySystem>();
            updateSystem.World.GetOrCreateSystemManaged<Energy.CitizenSolarPolicySystem>();
            updateSystem.World.GetOrCreateSystemManaged<ProductiveRoofsPolicySystem>();
            updateSystem.World.GetOrCreateSystemManaged<Climate.PermeableStreetsPolicySystem>();
            updateSystem.World.GetOrCreateSystemManaged<Climate.StormwaterWorksSystem>();
            updateSystem.World.GetOrCreateSystemManaged<Climate.RiverCoolingSystem>();
            // After the game adds the day's garbage to each building, so the hub's extensions take their share of it.
            updateSystem.UpdateAfter<HubWasteExtensionSystem, GarbageAccumulationSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateAt<UrbanFarmSystem>(SystemUpdatePhase.GameSimulation);

            // No phase: it only registers the energy storages on game preload.
            updateSystem.World.GetOrCreateSystemManaged<EnergyStorageSystem>();
            // Right after the game sets each plant's output, which it does again on its next pass.
            updateSystem.UpdateAfter<EnergyHardshipSystem, PowerPlantAISystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateAt<EnergyHistorySystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateAt<Climate.HeatIslandSystem>(SystemUpdatePhase.GameSimulation);
            // After the heat islands, whose roofs and green it reads.
            updateSystem.UpdateAfter<Climate.StormwaterSystem, Climate.HeatIslandSystem>(SystemUpdatePhase.GameSimulation);
        }

        public void OnDispose()
        {
            Log.Info(nameof(OnDispose));
            Settings?.UnregisterInOptionsUI();
            Settings = null;
        }
    }
}

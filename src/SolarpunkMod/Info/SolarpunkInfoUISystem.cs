using System;
using System.Collections.Generic;
using Colossal.Entities;
using Colossal.UI.Binding;
using Game;
using Game.Buildings;
using Game.Common;
using Game.Creatures;
using Game.Economy;
using Game.Tools;
using Game.UI;
using Game.Vehicles;
using SolarpunkMod.Climate;
using SolarpunkMod.Energy;
using SolarpunkMod.Hub;
using SolarpunkMod.Policies;
using Unity.Collections;
using Unity.Entities;

namespace SolarpunkMod.Info
{
    /// <summary>
    /// Read-only city snapshot for the Solarpunk info panel. Recomputed every few simulation seconds
    /// while the panel is open, pushed to the UI through one value binding per figure.
    /// </summary>
    public partial class SolarpunkInfoUISystem : UISystemBase
    {
        private const int UpdateIntervalInSimulationFrames = 128;
        // With the panel closed, one update in this many: about 1/256 of a day.
        private const int ClosedPanelUpdateStride = 8;
        private const int ModalShareSampleCount = 10;
        // Hours of the city's consumption its storages should hold to count as fully backed up.
        private const float StorageHoursTarget = 2f;
        // Score weights (game-designer, 09/12/2026, to calibrate on a vanilla save): mobility and freight
        // first, as in the vision; storage last, the hardest share to fill.
        private const float CarFreeWeight = 0.25f;
        private const float SmallDeliveryWeight = 0.25f;
        private const float RenewableWeight = 0.20f;
        private const float StorageWeight = 0.15f;
        private const float CoolHomesWeight = 0.15f;

        private UIUpdateState m_UpdateState;
        private readonly List<EventBindingBase> m_ValueBindings = new List<EventBindingBase>();

        private EntityQuery m_ResidentQuery;
        private EntityQuery m_PersonalCarQuery;
        private EntityQuery m_DeliveryTruckQuery;
        private EntityQuery m_GarbageTruckQuery;
        private EntityQuery m_CargoTrainQuery;
        private EntityQuery m_ElectricityProducerQuery;
        private EntityQuery m_RenewableElectricityProducerQuery;
        private EntityQuery m_OtherElectricityProducerQuery;
        private RiverCoolingSystem m_RiverCoolingSystem;
        private Game.Prefabs.PrefabSystem m_PrefabSystem;

        private TravelModeClassifier m_TravelModeClassifier;
        private HubSaleSystem m_HubSaleSystem;
        private EnergyHistorySystem m_EnergyHistorySystem;

        private ValueBinding<float> m_CarShareBinding;
        private ValueBinding<float> m_BicycleShareBinding;
        private ValueBinding<float> m_PublicTransportShareBinding;
        private ValueBinding<float> m_WalkingShareBinding;
        private ValueBinding<int> m_PersonalCarCountBinding;
        private ValueBinding<int> m_DeliveryTruckCountBinding;
        private ValueBinding<int> m_SmallDeliveryVehicleCountBinding;
        private ValueBinding<int> m_GarbageTruckCountBinding;
        private ValueBinding<int> m_CargoTrainCountBinding;
        private ValueBinding<int> m_GarbageTrainCountBinding;
        private ValueBinding<int> m_GarbageOnTrainsBinding;
        private ValueBinding<float> m_RenewableElectricityShareBinding;
        private ValueBinding<int> m_HubCountBinding;
        private ValueBinding<int> m_HubTruckTripsAvoidedBinding;
        private ValueBinding<float> m_Co2AvoidedBinding;
        // A delivery truck round trip in town, about 8 km at 0.9 kg of CO2 a km (Claude, 09/12/2026, to review).
        public const float TruckTripCo2Kilograms = 7f;
        private ValueBinding<int> m_HubShopsWaitedBinding;
        private ValueBinding<int> m_ShortHubCountBinding;
        private RawValueBinding m_EnergyHistoryBinding;
        private RawValueBinding m_HardTimesBinding;
        private RawValueBinding m_ScorePartsBinding;
        private RawValueBinding m_ScenarioBinding;
        private RawValueBinding m_FreeTransitBinding;
        private RawValueBinding m_DistrictHeatBinding;
        private NameSystem m_NameSystem;
        private const int DistrictHeatRows = 5;
        private readonly List<(Entity District, float HotShare, int Residents)> m_DistrictHeat = new List<(Entity, float, int)>();
        private readonly FreeTransitShift m_FreeTransit = new FreeTransitShift();
        private EntityQuery m_TransportLineQuery;
        private readonly ScenarioObjectives m_Scenario = new ScenarioObjectives();
        private CarFreeDistrictPolicySystem m_CarFreePolicy;
        private readonly (string Key, float Weight, float Share)[] m_ScoreParts = new (string, float, float)[5];
        private EnergyHardshipSystem m_EnergyHardshipSystem;
        private HeatIslandSystem m_HeatIslandSystem;
        private ValueBinding<float> m_HotResidentShareBinding;
        private ValueBinding<int> m_GreenCellCountBinding;
        private ValueBinding<float> m_GreenConnectivityBinding;
        private ValueBinding<bool> m_HeatwaveBinding;
        private ValueBinding<int> m_HeatstrokeCountBinding;
        private ValueBinding<int> m_ClimateMapBinding;
        private ClimateMapOverlaySystem m_ClimateMapOverlaySystem;
        private StormwaterSystem m_StormwaterSystem;
        private ValueBinding<float> m_FloodProneShareBinding;
        private ValueBinding<int> m_FloodedBuildingCountBinding;
        private ValueBinding<float> m_ScoreBinding;
        private int m_ClosedPanelUpdates;

        /// <summary>The solarpunk score from the last update, 0 to 1 (0 until the first one).</summary>
        public float Score => m_ScoreBinding.value;

        /// <summary>
        /// True once the score has a full window of samples from the loaded city: before that, it is 0 or
        /// still diluted by an empty window, and must not pay a reward (ScoreRewardSystem).
        /// </summary>
        public bool ScoreSettled => m_ScoreMeasuresSinceLoad >= ModalShareSampleCount;
        private int m_ScoreMeasuresSinceLoad;
        private Game.Simulation.ElectricityStatisticsSystem m_ElectricityStatisticsSystem;

        private BufferLookup<LayoutElement> m_LayoutLookup;
        private BufferLookup<Resources> m_ResourcesLookup;

        private readonly ModalCounts[] m_ModalSamples = new ModalCounts[ModalShareSampleCount];
        private int m_ModalSampleIndex;
        private readonly DeliveryVehicleCount[] m_DeliverySamples = new DeliveryVehicleCount[ModalShareSampleCount];
        private int m_DeliverySampleIndex;
        private bool m_HasTravellers;

        public override GameMode gameMode => GameMode.Game;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_UpdateState = UIUpdateState.Create(World, UpdateIntervalInSimulationFrames);

            m_ResidentQuery = LiveQuery(ComponentType.ReadOnly<Resident>());
            m_PersonalCarQuery = LiveQuery(
                ComponentType.ReadOnly<PersonalCar>(),
                ComponentType.ReadOnly<CarCurrentLane>(),
                ComponentType.Exclude<Bicycle>(),
                ComponentType.Exclude<ParkedCar>());
            m_DeliveryTruckQuery = LiveQuery(
                ComponentType.ReadOnly<DeliveryTruck>(),
                ComponentType.ReadOnly<CarCurrentLane>(),
                ComponentType.ReadOnly<Game.Prefabs.PrefabRef>(),
                ComponentType.Exclude<ParkedCar>());
            m_GarbageTruckQuery = LiveQuery(
                ComponentType.ReadOnly<GarbageTruck>(),
                ComponentType.ReadOnly<CarCurrentLane>(),
                ComponentType.Exclude<ParkedCar>());
            m_CargoTrainQuery = LiveQuery(
                ComponentType.ReadOnly<CargoTransport>(),
                ComponentType.ReadOnly<Train>(),
                ComponentType.ReadOnly<TrainCurrentLane>(),
                ComponentType.ReadOnly<Controller>(),
                ComponentType.Exclude<ParkedTrain>());
            m_ElectricityProducerQuery = LiveQuery(ComponentType.ReadOnly<ElectricityProducer>());
            m_RenewableElectricityProducerQuery = LiveQuery(
                ComponentType.ReadOnly<ElectricityProducer>(),
                ComponentType.ReadOnly<RenewableElectricityProduction>());
            m_OtherElectricityProducerQuery = LiveQuery(
                ComponentType.ReadOnly<ElectricityProducer>(),
                ComponentType.ReadOnly<Game.Prefabs.PrefabRef>(),
                ComponentType.Exclude<RenewableElectricityProduction>());
            m_RiverCoolingSystem = World.GetOrCreateSystemManaged<RiverCoolingSystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<Game.Prefabs.PrefabSystem>();

            m_TravelModeClassifier = new TravelModeClassifier(this);
            m_HubSaleSystem = World.GetOrCreateSystemManaged<HubSaleSystem>();
            m_EnergyHistorySystem = World.GetOrCreateSystemManaged<EnergyHistorySystem>();
            m_EnergyHardshipSystem = World.GetOrCreateSystemManaged<EnergyHardshipSystem>();
            m_HeatIslandSystem = World.GetOrCreateSystemManaged<HeatIslandSystem>();
            m_NameSystem = World.GetOrCreateSystemManaged<NameSystem>();
            m_ElectricityStatisticsSystem = World.GetOrCreateSystemManaged<Game.Simulation.ElectricityStatisticsSystem>();
            m_LayoutLookup = GetBufferLookup<LayoutElement>(true);
            m_ResourcesLookup = GetBufferLookup<Resources>(true);

            m_CarShareBinding = Bind("carShare", 0f);
            m_BicycleShareBinding = Bind("bicycleShare", 0f);
            m_PublicTransportShareBinding = Bind("publicTransportShare", 0f);
            m_WalkingShareBinding = Bind("walkingShare", 0f);
            m_PersonalCarCountBinding = Bind("personalCarCount", 0);
            m_DeliveryTruckCountBinding = Bind("deliveryTruckCount", 0);
            m_SmallDeliveryVehicleCountBinding = Bind("smallDeliveryVehicleCount", 0);
            m_GarbageTruckCountBinding = Bind("garbageTruckCount", 0);
            m_CargoTrainCountBinding = Bind("cargoTrainCount", 0);
            m_GarbageTrainCountBinding = Bind("garbageTrainCount", 0);
            m_GarbageOnTrainsBinding = Bind("garbageOnTrains", 0);
            m_RenewableElectricityShareBinding = Bind("renewableElectricityShare", 0f);
            m_HubCountBinding = Bind("hubCount", 0);
            m_HubTruckTripsAvoidedBinding = Bind("hubTruckTripsAvoided", 0);
            m_Co2AvoidedBinding = Bind("co2AvoidedTonnes", 0f);
            m_HubShopsWaitedBinding = Bind("hubShopsWaited", 0);
            m_ShortHubCountBinding = Bind("shortHubCount", 0);
            m_ScoreBinding = Bind("solarpunkScore", 0f);
            m_HotResidentShareBinding = Bind("hotResidentShare", 0f);
            m_GreenCellCountBinding = Bind("greenCellCount", 0);
            m_GreenConnectivityBinding = Bind("greenConnectivity", 0f);
            m_HeatwaveBinding = Bind("heatwave", false);
            m_HeatstrokeCountBinding = Bind("heatstrokeCount", 0);
            m_StormwaterSystem = World.GetOrCreateSystemManaged<StormwaterSystem>();
            m_FloodProneShareBinding = Bind("floodProneShare", 0f);
            m_FloodedBuildingCountBinding = Bind("floodedBuildingCount", 0);
            m_ClimateMapOverlaySystem = World.GetOrCreateSystemManaged<ClimateMapOverlaySystem>();
            m_ClimateMapBinding = new ValueBinding<int>(Mod.Id, "climateMap", 0);
            AddBinding(m_ClimateMapBinding);
            AddBinding(new TriggerBinding<int>(Mod.Id, "toggleClimateMap", ToggleClimateMap));
            m_EnergyHistoryBinding = new RawValueBinding(Mod.Id, "energyHistory", WriteEnergyHistory);
            AddBinding(m_EnergyHistoryBinding);
            m_ValueBindings.Add(m_EnergyHistoryBinding);
            m_ScorePartsBinding = new RawValueBinding(Mod.Id, "scoreParts", WriteScoreParts);
            AddBinding(m_ScorePartsBinding);
            m_ValueBindings.Add(m_ScorePartsBinding);
            m_CarFreePolicy = World.GetOrCreateSystemManaged<CarFreeDistrictPolicySystem>();
            m_ScenarioBinding = new RawValueBinding(Mod.Id, "scenarioObjectives", m_Scenario.Write);
            AddBinding(m_ScenarioBinding);
            m_ValueBindings.Add(m_ScenarioBinding);
            m_DistrictHeatBinding = new RawValueBinding(Mod.Id, "districtHeat", WriteDistrictHeat);
            AddBinding(m_DistrictHeatBinding);
            m_ValueBindings.Add(m_DistrictHeatBinding);
            m_FreeTransitBinding = new RawValueBinding(Mod.Id, "freeTransitShift", m_FreeTransit.Write);
            AddBinding(m_FreeTransitBinding);
            m_ValueBindings.Add(m_FreeTransitBinding);
            m_TransportLineQuery = LiveQuery(ComponentType.ReadOnly<Game.Routes.TransportLine>(), ComponentType.ReadOnly<Game.Prefabs.PrefabRef>());
            m_HardTimesBinding = new RawValueBinding(Mod.Id, "hardTimes", WriteHardTimes);
            AddBinding(m_HardTimesBinding);
            m_ValueBindings.Add(m_HardTimesBinding);
        }

        /// <summary>Another city: the samples and the score of the previous one must not carry over.</summary>
        protected override void OnGameLoaded(Colossal.Serialization.Entities.Context serializationContext)
        {
            base.OnGameLoaded(serializationContext);
            Array.Clear(m_ModalSamples, 0, m_ModalSamples.Length);
            Array.Clear(m_DeliverySamples, 0, m_DeliverySamples.Length);
            m_ModalSampleIndex = 0;
            m_DeliverySampleIndex = 0;
            m_HasTravellers = false;
            m_ScoreMeasuresSinceLoad = 0;
            m_ScoreBinding.Update(0f);
            m_FreeTransit.Reset();
            m_UpdateState.ForceUpdate();
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();

            if (!m_UpdateState.Advance())
                return;
            // Panel closed: the score still runs, for its rewards (ScoreRewardSystem), but slower.
            if (!IsPanelOpen() && ++m_ClosedPanelUpdates % ClosedPanelUpdateStride != 0)
                return;

            // Lookups below read components that simulation jobs may still be writing.
            CompleteDependency();

            UpdateModalShare();
            m_PersonalCarCountBinding.Update(Count(m_PersonalCarQuery, (PersonalCar car) => (car.m_State & PersonalCarFlags.DummyTraffic) == 0));
            var deliveryVehicles = DeliveryVehicleCount.Of(EntityManager, m_DeliveryTruckQuery, m_HubSaleSystem.DeliveryVehicles, null);
            m_DeliveryTruckCountBinding.Update(deliveryVehicles.Trucks);
            m_SmallDeliveryVehicleCountBinding.Update(deliveryVehicles.SmallVehicles);
            m_GarbageTruckCountBinding.Update(m_GarbageTruckQuery.CalculateEntityCount());
            UpdateCargoTrains();
            m_RenewableElectricityShareBinding.Update(Share(SumCapacity(m_RenewableElectricityProducerQuery) + AmbientHeatCapacity(), SumCapacity(m_ElectricityProducerQuery)));
            UpdateHubs();
            m_EnergyHistoryBinding.Update();
            m_HardTimesBinding.Update();
            m_HotResidentShareBinding.Update(m_HeatIslandSystem.HotResidentShare);
            UpdateDistrictHeat();
            var greenCells = m_HeatIslandSystem.GreenCellCount;
            m_GreenCellCountBinding.Update(greenCells);
            m_GreenConnectivityBinding.Update(greenCells > 0 ? (float)m_HeatIslandSystem.LargestCorridorCellCount / greenCells : 0f);
            m_HeatwaveBinding.Update(m_HeatIslandSystem.HotDay);
            m_FloodProneShareBinding.Update(m_StormwaterSystem.FloodProneShare);
            m_FloodedBuildingCountBinding.Update(m_StormwaterSystem.FloodedBuildingCount);
            m_HeatstrokeCountBinding.Update(m_HeatIslandSystem.HeatstrokeCount);
            UpdateScore(deliveryVehicles);
        }

        /// <summary>
        /// The "solarpunk city" score (module 20), 0 to 1: five shares, each 1 at best, weighted. Trips
        /// not made by car, goods delivered by small vehicle rather than truck (over the same samples as the
        /// modal share, so it does not flicker), renewable power, and storages able to carry the city's
        /// consumption for StorageHoursTarget hours, homes outside heat islands. Read from the figures above. A share without data
        /// (no traveller, no delivery, no consumption) counts 0: an empty city has proved nothing yet.
        /// </summary>
        private void UpdateScore(DeliveryVehicleCount deliveryVehicles)
        {
            m_DeliverySamples[m_DeliverySampleIndex] = deliveryVehicles;
            m_DeliverySampleIndex = (m_DeliverySampleIndex + 1) % ModalShareSampleCount;
            long truckLoad = 0, smallVehicleLoad = 0;
            foreach (var sample in m_DeliverySamples)
            {
                truckLoad += sample.TruckLoad;
                smallVehicleLoad += sample.SmallVehicleLoad;
            }
            var carFreeShare = m_HasTravellers ? 1f - m_CarShareBinding.value : 0f;
            // Weighed by the goods carried: one truck can carry what ten cargo bikes do.
            var smallDeliveryShare = truckLoad + smallVehicleLoad > 0 ? (float)smallVehicleLoad / (truckLoad + smallVehicleLoad) : 0f;
            var consumption = m_ElectricityStatisticsSystem.consumption;
            var storageShare = consumption > 0
                ? Math.Min(1f, m_ElectricityStatisticsSystem.batteryCapacity / (consumption * StorageHoursTarget))
                : 0f;
            var coolHomesShare = m_HeatIslandSystem.ResidentCount > 0 ? 1f - m_HeatIslandSystem.HotResidentShare : 0f;
            m_ScoreParts[0] = ("SCORE_PART_CAR_FREE", CarFreeWeight, carFreeShare);
            m_ScoreParts[1] = ("SCORE_PART_SMALL_DELIVERY", SmallDeliveryWeight, smallDeliveryShare);
            m_ScoreParts[2] = ("SCORE_PART_RENEWABLE", RenewableWeight, m_RenewableElectricityShareBinding.value);
            m_ScoreParts[3] = ("SCORE_PART_STORAGE", StorageWeight, storageShare);
            m_ScoreParts[4] = ("SCORE_PART_COOL_HOMES", CoolHomesWeight, coolHomesShare);
            var score = 0f;
            foreach (var part in m_ScoreParts)
                score += part.Weight * part.Share;
            m_ScoreBinding.Update(score);
            m_ScoreMeasuresSinceLoad++;
            m_ScorePartsBinding.Update();
            using (var carFreeDistricts = m_CarFreePolicy.GetActiveDistricts(Allocator.Temp))
                m_Scenario.Update(m_HubCountBinding.value, carFreeDistricts.Count, smallDeliveryShare, carFreeShare,
                    m_RenewableElectricityShareBinding.value, storageShare, coolHomesShare, m_StormwaterSystem.FloodProneShare);
            m_ScenarioBinding.Update();
        }

        /// <summary>The score's shares, each with its locale key, weight and value (0 to 1), in the score's order.</summary>
        private void WriteScoreParts(IJsonWriter writer)
        {
            // Empty until the first score update fills the parts.
            var count = m_ScoreParts[0].Key == null ? 0 : m_ScoreParts.Length;
            writer.ArrayBegin(count);
            for (var index = 0; index < count; index++)
            {
                var part = m_ScoreParts[index];
                writer.TypeBegin("ScorePart");
                writer.PropertyName("key");
                writer.Write(part.Key);
                writer.PropertyName("weight");
                writer.Write(part.Weight);
                writer.PropertyName("share");
                writer.Write(part.Share);
                writer.TypeEnd();
            }
            writer.ArrayEnd();
        }

        /// <summary>The hard times on now (EnergyHardshipSystem): the plant down by name, drought, windless night.</summary>
        private void WriteHardTimes(IJsonWriter writer)
        {
            var plant = m_EnergyHardshipSystem.TrippedPlant;
            writer.TypeBegin("HardTimes");
            writer.PropertyName("outagePlant");
            writer.Write(plant != Entity.Null && EntityManager.Exists(plant) ? m_NameSystem.GetRenderedLabelName(plant) : "");
            writer.PropertyName("drought");
            writer.Write(m_EnergyHardshipSystem.DroughtOn);
            writer.PropertyName("windless");
            writer.Write(m_EnergyHardshipSystem.WindlessOn);
            writer.TypeEnd();
        }

        /// <summary>The last game day of electricity, oldest reading first, as the game's electricity info view gives it.</summary>
        private void WriteEnergyHistory(IJsonWriter writer)
        {
            writer.ArrayBegin(m_EnergyHistorySystem.Count);
            for (var index = 0; index < m_EnergyHistorySystem.Count; index++)
            {
                var reading = m_EnergyHistorySystem[index];
                writer.TypeBegin("EnergyReading");
                writer.PropertyName("production");
                writer.Write(reading.Production);
                writer.PropertyName("consumption");
                writer.Write(reading.Consumption);
                writer.PropertyName("batteryCharge");
                writer.Write(reading.BatteryCharge);
                writer.PropertyName("batteryCapacity");
                writer.Write(reading.BatteryCapacity);
                writer.TypeEnd();
            }
            writer.ArrayEnd();
        }

        /// <summary>Local Hubs of the city, from HubSaleSystem's counts since the city was loaded.</summary>
        private void UpdateHubs()
        {
            var sales = m_HubSaleSystem.CitySaleCount();
            m_HubCountBinding.Update(m_HubSaleSystem.CountHubs());
            m_HubTruckTripsAvoidedBinding.Update(sales.TruckTripsAvoided);
            m_Co2AvoidedBinding.Update(sales.TruckTripsAvoided * TruckTripCo2Kilograms / 1000f);
            m_HubShopsWaitedBinding.Update(sales.ShopsWaited);
            m_ShortHubCountBinding.Update(m_HubSaleSystem.ShortHubCount());
        }

        private EntityQuery LiveQuery(params ComponentType[] components)
        {
            var allComponents = new List<ComponentType>(components)
            {
                ComponentType.Exclude<Deleted>(),
                ComponentType.Exclude<Temp>(),
            };
            return GetEntityQuery(allComponents.ToArray());
        }

        private ValueBinding<T> Bind<T>(string name, T initialValue)
        {
            var binding = new ValueBinding<T>(Mod.Id, name, initialValue);
            AddBinding(binding);
            m_ValueBindings.Add(binding);
            return binding;
        }

        private bool IsPanelOpen()
        {
            foreach (var binding in m_ValueBindings)
            {
                if (binding.active)
                    return true;
            }
            return false;
        }

        private void UpdateModalShare()
        {
            m_ModalSamples[m_ModalSampleIndex] = SampleModalCounts();
            m_ModalSampleIndex = (m_ModalSampleIndex + 1) % ModalShareSampleCount;

            var total = new ModalCounts();
            foreach (var sample in m_ModalSamples)
                total.Add(sample);

            m_HasTravellers = total.TravellerCount > 0;
            m_CarShareBinding.Update(total.ShareOf(total.Car));
            m_BicycleShareBinding.Update(total.ShareOf(total.Bicycle));
            m_PublicTransportShareBinding.Update(total.ShareOf(total.PublicTransport));
            m_WalkingShareBinding.Update(total.ShareOf(total.Walking));
            if (m_HasTravellers)
            {
                m_FreeTransit.Update(AllPassengerLinesFree(), new FreeTransitShift.ModeShares
                {
                    Car = m_CarShareBinding.value,
                    Bicycle = m_BicycleShareBinding.value,
                    Transit = m_PublicTransportShareBinding.value,
                    Walking = m_WalkingShareBinding.value,
                });
                m_FreeTransitBinding.Update();
            }
        }

        /// <summary>The districts whose residents live most in heat islands, the hottest first.</summary>
        private void UpdateDistrictHeat()
        {
            m_DistrictHeat.Clear();
            foreach (var pair in m_HeatIslandSystem.DistrictResidents)
            {
                var count = pair.Value;
                if (count.Residents > 0 && EntityManager.Exists(pair.Key))
                    m_DistrictHeat.Add((pair.Key, (float)count.Hot / count.Residents, count.Residents));
            }
            m_DistrictHeat.Sort((a, b) => b.HotShare.CompareTo(a.HotShare));
            m_DistrictHeatBinding.Update();
        }

        private void WriteDistrictHeat(IJsonWriter writer)
        {
            var count = Math.Min(DistrictHeatRows, m_DistrictHeat.Count);
            writer.ArrayBegin(count);
            for (var index = 0; index < count; index++)
            {
                var district = m_DistrictHeat[index];
                writer.TypeBegin("DistrictHeat");
                writer.PropertyName("name");
                writer.Write(m_NameSystem.GetRenderedLabelName(district.District));
                writer.PropertyName("hotShare");
                writer.Write(district.HotShare);
                writer.PropertyName("residents");
                writer.Write(district.Residents);
                writer.TypeEnd();
            }
            writer.ArrayEnd();
        }

        /// <summary>Whether the city has passenger lines and none of them charges a fare.</summary>
        private bool AllPassengerLinesFree()
        {
            using var lines = m_TransportLineQuery.ToComponentDataArray<Game.Routes.TransportLine>(Allocator.Temp);
            using var prefabs = m_TransportLineQuery.ToComponentDataArray<Game.Prefabs.PrefabRef>(Allocator.Temp);
            var passengerLines = 0;
            for (var index = 0; index < lines.Length; index++)
            {
                if (!EntityManager.TryGetComponent<Game.Prefabs.TransportLineData>(prefabs[index].m_Prefab, out var lineData) || !lineData.m_PassengerTransport)
                    continue;
                if (lines[index].m_TicketPrice > 0)
                    return false;
                passengerLines++;
            }
            return passengerLines > 0;
        }

        private ModalCounts SampleModalCounts()
        {
            m_TravelModeClassifier.Update(this);

            var counts = new ModalCounts();
            using var entities = m_ResidentQuery.ToEntityArray(Allocator.Temp);
            using var residents = m_ResidentQuery.ToComponentDataArray<Resident>(Allocator.Temp);
            for (var i = 0; i < entities.Length; i++)
                counts.Count(m_TravelModeClassifier.Classify(entities[i], residents[i].m_Flags, out _));
            return counts;
        }

        private static int Count<T>(EntityQuery query, Func<T, bool> isCounted) where T : unmanaged, IComponentData
        {
            using var components = query.ToComponentDataArray<T>(Allocator.Temp);
            var count = 0;
            foreach (var component in components)
            {
                if (isCounted(component))
                    count++;
            }
            return count;
        }

        /// <summary>Cargo trains on the move (leading vehicle, no through traffic), and the garbage aboard.</summary>
        private void UpdateCargoTrains()
        {
            m_LayoutLookup.Update(this);
            m_ResourcesLookup.Update(this);

            using var entities = m_CargoTrainQuery.ToEntityArray(Allocator.Temp);
            using var controllers = m_CargoTrainQuery.ToComponentDataArray<Controller>(Allocator.Temp);
            using var cargoTransports = m_CargoTrainQuery.ToComponentDataArray<CargoTransport>(Allocator.Temp);
            int trainCount = 0, garbageTrainCount = 0, garbageOnTrains = 0;
            for (var i = 0; i < entities.Length; i++)
            {
                var isLeadingVehicle = controllers[i].m_Controller == entities[i];
                var isThroughTraffic = (cargoTransports[i].m_State & CargoTransportFlags.DummyTraffic) != 0;
                if (!isLeadingVehicle || isThroughTraffic)
                    continue;

                trainCount++;
                var garbage = GarbageAboard(entities[i]);
                if (garbage > 0)
                {
                    garbageTrainCount++;
                    garbageOnTrains += garbage;
                }
            }
            m_CargoTrainCountBinding.Update(trainCount);
            m_GarbageTrainCountBinding.Update(garbageTrainCount);
            m_GarbageOnTrainsBinding.Update(garbageOnTrains);
        }

        /// <summary>Garbage carried by every car of the train: each car keeps its own load.</summary>
        private int GarbageAboard(Entity train)
        {
            if (!m_LayoutLookup.TryGetBuffer(train, out var layout) || layout.Length == 0)
                return GarbageIn(train);

            var amount = 0;
            foreach (var car in layout)
                amount += GarbageIn(car.m_Vehicle);
            return amount;
        }

        private int GarbageIn(Entity vehicle)
        {
            if (!m_ResourcesLookup.TryGetBuffer(vehicle, out var resources))
                return 0;

            var amount = 0;
            foreach (var resource in resources)
            {
                if (resource.m_Resource == Resource.Garbage)
                    amount += resource.m_Amount;
            }
            return amount;
        }

        /// <summary>
        /// The capacity of our river cooling plants and metro heat recoveries: ambient heat, renewable, though
        /// no game component marks them so (only the sun, wind and water ones do).
        /// </summary>
        private int AmbientHeatCapacity()
        {
            var riverCooling = m_RiverCoolingSystem.PrefabEntity;
            using var producers = m_OtherElectricityProducerQuery.ToEntityArray(Allocator.Temp);
            var capacity = 0;
            foreach (var producer in producers)
            {
                var producerCapacity = EntityManager.GetComponentData<ElectricityProducer>(producer).m_Capacity;
                if (riverCooling != Entity.Null && EntityManager.GetComponentData<Game.Prefabs.PrefabRef>(producer).m_Prefab == riverCooling)
                {
                    capacity += producerCapacity;
                    continue;
                }
                if (!EntityManager.TryGetBuffer<InstalledUpgrade>(producer, true, out var upgrades))
                    continue;
                foreach (var upgrade in upgrades)
                {
                    // One upgrade prefab per station: its name is ours followed by the station's.
                    var upgradePrefab = EntityManager.GetComponentData<Game.Prefabs.PrefabRef>(upgrade.m_Upgrade).m_Prefab;
                    if (!m_PrefabSystem.GetPrefabName(upgradePrefab).StartsWith(EnergyStorageSystem.MetroHeatRecoveryName, StringComparison.Ordinal))
                        continue;
                    capacity += Math.Min(producerCapacity, EnergyStorageSystem.MetroHeatRecoveryPower);
                    break;
                }
            }
            return capacity;
        }

        private static int SumCapacity(EntityQuery producerQuery)
        {
            using var producers = producerQuery.ToComponentDataArray<ElectricityProducer>(Allocator.Temp);
            var capacity = 0;
            foreach (var producer in producers)
                capacity += producer.m_Capacity;
            return capacity;
        }

        private static float Share(int part, int total)
        {
            return total > 0 ? (float)part / total : 0f;
        }

        /// <summary>Shows this map (a ClimateMapOverlaySystem.Map), or hides it when it is the one shown.</summary>
        private void ToggleClimateMap(int map)
        {
            var requested = (ClimateMapOverlaySystem.Map)map;
            m_ClimateMapOverlaySystem.Shown = m_ClimateMapOverlaySystem.Shown == requested
                ? ClimateMapOverlaySystem.Map.None
                : requested;
            m_ClimateMapBinding.Update((int)m_ClimateMapOverlaySystem.Shown);
        }
    }
}

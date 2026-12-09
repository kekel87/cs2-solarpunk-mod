import { bindValue } from "cs2/api";
import mod from "mod.json";

const bind = (name: string) => bindValue<number>(mod.id, name, 0);

export const carShare = bind("carShare");
export const bicycleShare = bind("bicycleShare");
export const publicTransportShare = bind("publicTransportShare");
export const walkingShare = bind("walkingShare");
export const personalCarCount = bind("personalCarCount");
export const deliveryTruckCount = bind("deliveryTruckCount");
export const smallDeliveryVehicleCount = bind("smallDeliveryVehicleCount");
export const garbageTruckCount = bind("garbageTruckCount");
export const cargoTrainCount = bind("cargoTrainCount");
export const garbageTrainCount = bind("garbageTrainCount");
export const garbageOnTrains = bind("garbageOnTrains");
export const renewableElectricityShare = bind("renewableElectricityShare");
export const hubCount = bind("hubCount");
export const hubTruckTripsAvoided = bind("hubTruckTripsAvoided");
export const co2AvoidedTonnes = bind("co2AvoidedTonnes");
export const hubShopsWaited = bind("hubShopsWaited");
export const shortHubCount = bind("shortHubCount");
export const solarpunkScore = bind("solarpunkScore");
export const hotResidentShare = bind("hotResidentShare");
export const heatstrokeCount = bind("heatstrokeCount");
export const greenCellCount = bind("greenCellCount");
export const greenConnectivity = bind("greenConnectivity");
export const heatwave = bindValue<boolean>(mod.id, "heatwave", false);
/** The climate map shown on the terrain: 0 none, 1 heat, 2 flood (ClimateMapOverlaySystem.Map). */
export const climateMap = bindValue<number>(mod.id, "climateMap", 0);
export const floodProneShare = bindValue<number>(mod.id, "floodProneShare", 0);
export const floodedBuildingCount = bindValue<number>(
  mod.id,
  "floodedBuildingCount",
  0,
);

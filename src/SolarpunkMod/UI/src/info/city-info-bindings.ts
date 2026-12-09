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
export const hubShopsWaited = bind("hubShopsWaited");
export const shortHubCount = bind("shortHubCount");
export const solarpunkScore = bind("solarpunkScore");
export const hotResidentShare = bind("hotResidentShare");
export const heatstrokeCount = bind("heatstrokeCount");
export const heatwave = bindValue<boolean>(mod.id, "heatwave", false);
export const heatMapVisible = bindValue<boolean>(mod.id, "heatMapVisible", false);

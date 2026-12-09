import { ValueBinding, bindValue, trigger, useValue } from "cs2/api";
import { LocalizedPercentage, Unit } from "cs2/l10n";
import {
  Button,
  Panel,
  PanelSection,
  PanelSectionRow,
  Scrollable,
} from "cs2/ui";
import * as bindings from "info/city-info-bindings";
import { useInfoText } from "info/city-info-text";
import styles from "info/city-info-panel.module.scss";
import { LocalizedNumber } from "info/localized-number";
import { EnergyHistorySection } from "energy/energy-history";
import mod from "mod.json";

type RowProps = { labelKey: string; binding: ValueBinding<number> };

const ShareRow = ({ labelKey, binding }: RowProps) => {
  const infoText = useInfoText();
  return (
    <PanelSectionRow
      left={infoText(labelKey)}
      right={<LocalizedPercentage value={useValue(binding)} max={1} />}
    />
  );
};

const CountRow = ({ labelKey, binding }: RowProps) => {
  const infoText = useInfoText();
  return (
    <PanelSectionRow
      left={infoText(labelKey)}
      right={<LocalizedNumber value={useValue(binding)} unit={Unit.Integer} />}
    />
  );
};

const HeatMap = 1;
const FloodMap = 2;

/** A row with a button that shows its climate map on the terrain, or hides it. */
const MapToggleRow = ({ labelKey, map }: { labelKey: string; map: number }) => {
  const infoText = useInfoText();
  const shown = useValue(bindings.climateMap) === map;
  return (
    <PanelSectionRow
      subRow
      left={infoText(labelKey)}
      right={
        <Button
          variant="flat"
          selected={shown}
          onSelect={() => trigger(mod.id, "toggleClimateMap", map)}
        >
          {infoText(shown ? "MAP_HIDE" : "MAP_SHOW")}
        </Button>
      }
    />
  );
};

/** A warning row whose text carries a {COUNT}. */
const WarningRow = ({
  labelKey,
  count,
}: {
  labelKey: string;
  count: number;
}) => {
  const infoText = useInfoText();
  return (
    <PanelSectionRow
      subRow
      left={
        <span className={styles.warning}>
          {(infoText(labelKey) ?? "").replace("{COUNT}", `${count}`)}
        </span>
      }
    />
  );
};

/** Stormwater (plan 029): buildings in a flood-prone cell, and the flooded ones while a storm lasts. */
const StormwaterSection = () => {
  const infoText = useInfoText();
  const flooded = useValue(bindings.floodedBuildingCount);
  return (
    <PanelSection tooltip={infoText("STORMWATER_TOOLTIP")}>
      <PanelSectionRow uppercase left={infoText("STORMWATER")} />
      <ShareRow labelKey="FLOOD_PRONE" binding={bindings.floodProneShare} />
      {flooded > 0 && <WarningRow labelKey="FLOODED" count={flooded} />}
      <MapToggleRow labelKey="FLOOD_MAP" map={FloodMap} />
    </PanelSection>
  );
};

/** A district's residents in heat islands, written by SolarpunkInfoUISystem.WriteDistrictHeat. */
type DistrictHeat = { name: string; hotShare: number; residents: number };

const districtHeat = bindValue<DistrictHeat[]>(mod.id, "districtHeat", []);

/** Urban heat (plan 026): residents in a heat island, the hottest districts, and the heatwave warning while one is on. */
const HeatSection = () => {
  const infoText = useInfoText();
  const heatwave = useValue(bindings.heatwave);
  const heatstrokes = useValue(bindings.heatstrokeCount);
  const districts = useValue(districtHeat);
  return (
    <PanelSection tooltip={infoText("HEAT_TOOLTIP")}>
      <PanelSectionRow uppercase left={infoText("HEAT")} />
      <ShareRow labelKey="HOT_RESIDENTS" binding={bindings.hotResidentShare} />
      <MapToggleRow labelKey="HEAT_MAP" map={HeatMap} />
      {districts.length > 0 && (
        <PanelSectionRow subRow left={infoText("HEAT_BY_DISTRICT")} />
      )}
      {districts.map((district, index) => (
        <PanelSectionRow
          key={index}
          subRow
          left={district.name}
          right={<LocalizedPercentage value={district.hotShare} max={1} />}
        />
      ))}
      {heatwave && <WarningRow labelKey="HEATWAVE" count={heatstrokes} />}
    </PanelSection>
  );
};

/** Score tiers, lowest first: the name of the step the city has reached (plan 025, step 3). */
const ScoreTiers = [
  { from: 0, key: "SCORE_TIER_CARBON" },
  { from: 0.25, key: "SCORE_TIER_TRANSITION" },
  { from: 0.5, key: "SCORE_TIER_GREEN" },
  { from: 0.75, key: "SCORE_TIER_SOLARPUNK" },
];

/** One share of the score, written by SolarpunkInfoUISystem.WriteScoreParts. */
type ScorePart = { key: string; weight: number; share: number };

const scoreParts = bindValue<ScorePart[]>(mod.id, "scoreParts", []);

/**
 * The step reached, then the guide to the next one (plan 025, step 3): the points still missing and the share
 * that would bring the most, the one with the largest weighted gap to 100 %.
 */
const ScoreTierRows = () => {
  const infoText = useInfoText();
  const score = useValue(bindings.solarpunkScore);
  const parts = useValue(scoreParts);
  const tierIndex = Math.max(
    0,
    ScoreTiers.filter((candidate) => score >= candidate.from).length - 1,
  );
  const next = ScoreTiers[tierIndex + 1];
  const lever = [...parts].sort(
    (a, b) => b.weight * (1 - b.share) - a.weight * (1 - a.share),
  )[0];
  return (
    <>
      <PanelSectionRow subRow left={infoText(ScoreTiers[tierIndex].key)} />
      {parts.map((part, index) => (
        <PanelSectionRow
          key={index}
          subRow
          left={infoText(part.key)}
          right={<LocalizedPercentage value={part.share} max={1} />}
        />
      ))}
      {next && lever && (
        <PanelSectionRow
          subRow
          left={(infoText("SCORE_NEXT") ?? "")
            .replace("{TIER}", infoText(next.key) ?? "")
            .replace("{POINTS}", `${Math.ceil(100 * (next.from - score))}`)
            .replace("{LEVER}", infoText(lever.key) ?? "")}
        />
      )}
    </>
  );
};

/** One objective of the challenge, written by ScenarioObjectives.Write. */
type ScenarioObjective = {
  key: string;
  value: number;
  target: number;
  isShare: boolean;
  met: boolean;
};

const scenarioObjectives = bindValue<ScenarioObjective[]>(
  mod.id,
  "scenarioObjectives",
  [],
);

const formatFigure = (value: number, isShare: boolean) =>
  isShare ? `${Math.round(100 * value)} %` : `${Math.round(value)}`;

/** The "transform a city" challenge (plan 032): its objectives, met or not, with the figure to reach. */
const ScenarioSection = () => {
  const infoText = useInfoText();
  const objectives = useValue(scenarioObjectives);
  const met = objectives.filter((objective) => objective.met).length;
  return (
    <PanelSection tooltip={infoText("SCENARIO_TOOLTIP")}>
      <PanelSectionRow
        uppercase
        left={infoText("SCENARIO")}
        right={`${met} / ${objectives.length}`}
      />
      {objectives.map((objective, index) => (
        <PanelSectionRow
          key={index}
          subRow
          left={`${objective.met ? "✓" : "○"} ${infoText(objective.key) ?? ""}`}
          right={`${formatFigure(objective.value, objective.isShare)} / ${formatFigure(objective.target, objective.isShare)}`}
        />
      ))}
    </PanelSection>
  );
};

/** Free transit, the honest version, written by FreeTransitShift.Write: shown once every passenger line is free. */
type FreeTransitShift = {
  free: boolean;
  transit: number;
  car: number;
  bicycle: number;
  walking: number;
};

const freeTransitShift = bindValue<FreeTransitShift>(
  mod.id,
  "freeTransitShift",
  { free: false, transit: 0, car: 0, bicycle: 0, walking: 0 },
);

const formatPoints = (change: number) =>
  `${change >= 0 ? "+" : ""}${(100 * change).toFixed(1)} pts`;

const FreeTransitSection = () => {
  const infoText = useInfoText();
  const shift = useValue(freeTransitShift);
  if (!shift.free) return null;
  const rows: [string, number][] = [
    ["FREE_TRANSIT_RIDERS", shift.transit],
    ["FREE_TRANSIT_FROM_CAR", shift.car],
    ["FREE_TRANSIT_FROM_BICYCLE", shift.bicycle],
    ["FREE_TRANSIT_FROM_WALKING", shift.walking],
  ];
  return (
    <PanelSection tooltip={infoText("FREE_TRANSIT_TOOLTIP")}>
      <PanelSectionRow uppercase left={infoText("FREE_TRANSIT")} />
      {rows.map(([key, change]) => (
        <PanelSectionRow
          key={key}
          subRow
          left={infoText(key)}
          right={formatPoints(change)}
        />
      ))}
    </PanelSection>
  );
};

export const CityInfoPanel = ({ onClose }: { onClose: () => void }) => {
  const infoText = useInfoText();

  return (
    <Panel
      className={styles.panel}
      header={infoText("TITLE")}
      onClose={onClose}
    >
      <Scrollable
        vertical
        trackVisibility="scrollable"
        className={styles.content}
      >
        <PanelSection tooltip={infoText("SCORE_TOOLTIP")}>
          <ShareRow labelKey="SCORE" binding={bindings.solarpunkScore} />
          <ScoreTierRows />
        </PanelSection>
        <ScenarioSection />
        <PanelSection tooltip={infoText("TRIPS_TOOLTIP")}>
          <PanelSectionRow uppercase left={infoText("TRIPS")} />
          <ShareRow labelKey="CAR" binding={bindings.carShare} />
          <ShareRow labelKey="BICYCLE" binding={bindings.bicycleShare} />
          <ShareRow
            labelKey="PUBLIC_TRANSPORT"
            binding={bindings.publicTransportShare}
          />
          <ShareRow labelKey="WALKING" binding={bindings.walkingShare} />
          <CountRow
            labelKey="PERSONAL_CARS"
            binding={bindings.personalCarCount}
          />
        </PanelSection>
        <FreeTransitSection />
        <PanelSection tooltip={infoText("HUBS_TOOLTIP")}>
          <PanelSectionRow uppercase left={infoText("HUBS")} />
          <CountRow
            labelKey="DELIVERY_TRUCKS"
            binding={bindings.deliveryTruckCount}
          />
          <CountRow
            labelKey="SMALL_DELIVERY_VEHICLES"
            binding={bindings.smallDeliveryVehicleCount}
          />
          <CountRow
            labelKey="CARGO_TRAINS"
            binding={bindings.cargoTrainCount}
          />
          <CountRow labelKey="HUB_COUNT" binding={bindings.hubCount} />
          <CountRow
            labelKey="TRUCK_TRIPS_AVOIDED"
            binding={bindings.hubTruckTripsAvoided}
          />
          <PanelSectionRow
            left={infoText("CO2_AVOIDED")}
            right={
              <LocalizedNumber
                value={useValue(bindings.co2AvoidedTonnes)}
                unit={Unit.FloatSingleFraction}
              />
            }
          />
          <CountRow labelKey="SHOPS_WAITED" binding={bindings.hubShopsWaited} />
          <CountRow labelKey="SHORT_HUBS" binding={bindings.shortHubCount} />
        </PanelSection>
        <PanelSection tooltip={infoText("GARBAGE_ON_TRAINS_TOOLTIP")}>
          <PanelSectionRow uppercase left={infoText("GARBAGE_ON_TRAINS")} />
          <CountRow
            labelKey="GARBAGE_TRUCKS"
            binding={bindings.garbageTruckCount}
          />
          <CountRow
            labelKey="GARBAGE_TRAINS"
            binding={bindings.garbageTrainCount}
          />
          <PanelSectionRow
            left={infoText("GARBAGE_ABOARD")}
            right={
              <LocalizedNumber
                value={useValue(bindings.garbageOnTrains)}
                unit={Unit.Weight}
              />
            }
          />
        </PanelSection>
        <PanelSection tooltip={infoText("RENEWABLE_TOOLTIP")}>
          <PanelSectionRow uppercase left={infoText("ELECTRICITY")} />
          <ShareRow
            labelKey="RENEWABLE_SHARE"
            binding={bindings.renewableElectricityShare}
          />
        </PanelSection>
        <EnergyHistorySection />
        <HeatSection />
        <PanelSection tooltip={infoText("GREEN_NETWORK_TOOLTIP")}>
          <PanelSectionRow uppercase left={infoText("GREEN_NETWORK")} />
          <CountRow labelKey="GREEN_CELLS" binding={bindings.greenCellCount} />
          <ShareRow
            labelKey="GREEN_CONNECTIVITY"
            binding={bindings.greenConnectivity}
          />
        </PanelSection>
        <StormwaterSection />
      </Scrollable>
    </Panel>
  );
};

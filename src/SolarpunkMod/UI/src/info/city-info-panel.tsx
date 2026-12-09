import { ValueBinding, useValue } from "cs2/api";
import { LocalizedPercentage, Unit } from "cs2/l10n";
import { Panel, PanelSection, PanelSectionRow } from "cs2/ui";
import * as bindings from "info/city-info-bindings";
import { useInfoText } from "info/city-info-text";
import styles from "info/city-info-panel.module.scss";
import { LocalizedNumber } from "info/localized-number";
import { EnergyHistorySection } from "energy/energy-history";

type RowProps = { labelKey: string; binding: ValueBinding<number> };

const ShareRow = ({ labelKey, binding }: RowProps) => {
  const infoText = useInfoText();
  return <PanelSectionRow left={infoText(labelKey)} right={<LocalizedPercentage value={useValue(binding)} max={1} />} />;
};

const CountRow = ({ labelKey, binding }: RowProps) => {
  const infoText = useInfoText();
  return <PanelSectionRow left={infoText(labelKey)} right={<LocalizedNumber value={useValue(binding)} unit={Unit.Integer} />} />;
};

/** Urban heat (plan 026): residents in a heat island, and the heatwave warning while one is on. */
const HeatSection = () => {
  const infoText = useInfoText();
  const heatwave = useValue(bindings.heatwave);
  const heatstrokes = useValue(bindings.heatstrokeCount);
  return (
    <PanelSection tooltip={infoText("HEAT_TOOLTIP")}>
      <PanelSectionRow uppercase left={infoText("HEAT")} />
      <ShareRow labelKey="HOT_RESIDENTS" binding={bindings.hotResidentShare} />
      {heatwave && (
        <PanelSectionRow
          subRow
          left={<span className={styles.warning}>{(infoText("HEATWAVE") ?? "").replace("{COUNT}", `${heatstrokes}`)}</span>}
        />
      )}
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

const ScoreTierRow = () => {
  const infoText = useInfoText();
  const score = useValue(bindings.solarpunkScore);
  const tier = ScoreTiers.filter((candidate) => score >= candidate.from).pop() ?? ScoreTiers[0];
  return <PanelSectionRow subRow left={infoText(tier.key)} />;
};

export const CityInfoPanel = ({ onClose }: { onClose: () => void }) => {
  const infoText = useInfoText();

  return (
    <Panel className={styles.panel} header={infoText("TITLE")} onClose={onClose}>
      <PanelSection tooltip={infoText("SCORE_TOOLTIP")}>
        <ShareRow labelKey="SCORE" binding={bindings.solarpunkScore} />
        <ScoreTierRow />
      </PanelSection>
      <PanelSection tooltip={infoText("TRIPS_TOOLTIP")}>
        <PanelSectionRow uppercase left={infoText("TRIPS")} />
        <ShareRow labelKey="CAR" binding={bindings.carShare} />
        <ShareRow labelKey="BICYCLE" binding={bindings.bicycleShare} />
        <ShareRow labelKey="PUBLIC_TRANSPORT" binding={bindings.publicTransportShare} />
        <ShareRow labelKey="WALKING" binding={bindings.walkingShare} />
      </PanelSection>
      <PanelSection>
        <PanelSectionRow uppercase left={infoText("VEHICLES")} />
        <CountRow labelKey="PERSONAL_CARS" binding={bindings.personalCarCount} />
        <CountRow labelKey="DELIVERY_TRUCKS" binding={bindings.deliveryTruckCount} />
        <CountRow labelKey="SMALL_DELIVERY_VEHICLES" binding={bindings.smallDeliveryVehicleCount} />
        <CountRow labelKey="GARBAGE_TRUCKS" binding={bindings.garbageTruckCount} />
        <CountRow labelKey="CARGO_TRAINS" binding={bindings.cargoTrainCount} />
      </PanelSection>
      <PanelSection tooltip={infoText("GARBAGE_ON_TRAINS_TOOLTIP")}>
        <PanelSectionRow uppercase left={infoText("GARBAGE_ON_TRAINS")} />
        <CountRow labelKey="GARBAGE_TRAINS" binding={bindings.garbageTrainCount} />
        <PanelSectionRow
          left={infoText("GARBAGE_ABOARD")}
          right={<LocalizedNumber value={useValue(bindings.garbageOnTrains)} unit={Unit.Weight} />}
        />
      </PanelSection>
      <PanelSection tooltip={infoText("HUBS_TOOLTIP")}>
        <PanelSectionRow uppercase left={infoText("HUBS")} />
        <CountRow labelKey="HUB_COUNT" binding={bindings.hubCount} />
        <CountRow labelKey="TRUCK_TRIPS_AVOIDED" binding={bindings.hubTruckTripsAvoided} />
        <CountRow labelKey="SHOPS_WAITED" binding={bindings.hubShopsWaited} />
        <CountRow labelKey="SHORT_HUBS" binding={bindings.shortHubCount} />
      </PanelSection>
      <PanelSection tooltip={infoText("RENEWABLE_TOOLTIP")}>
        <PanelSectionRow uppercase left={infoText("ELECTRICITY")} />
        <ShareRow labelKey="RENEWABLE_SHARE" binding={bindings.renewableElectricityShare} />
      </PanelSection>
      <EnergyHistorySection />
      <HeatSection />
    </Panel>
  );
};

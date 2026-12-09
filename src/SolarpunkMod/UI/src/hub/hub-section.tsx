import { Unit, useLocalization } from "cs2/l10n";
import { PanelSection, PanelSectionRow } from "cs2/ui";
import { useInfoText } from "info/city-info-text";
import { LocalizedNumber } from "info/localized-number";
import styles from "hub/hub-section.module.scss";

type StockLine = { resource: string; amount: number };

/** Properties written by SolarpunkHubSection.OnWriteProperties. */
type HubSectionProps = {
  truckTripsAvoided: number;
  cargoBikeSales: number;
  smallVehicleSales: number;
  shopTripSales: number;
  shopsWaited: number;
  boughtElsewhere: number;
  shortResources: string[];
  cargoBikeRadius: number;
  smallVehicleRadius: number;
  ownVehicles: number;
  incomingTransfers: number;
  outgoingTransfers: number;
  stockLimit: number;
  stock: StockLine[];
};

const Count = ({ value }: { value: number }) => <LocalizedNumber value={value} unit={Unit.Integer} />;

const StockBar = ({ line, limit }: { line: StockLine; limit: number }) => {
  const { translate } = useLocalization();
  const share = limit > 0 ? Math.min(1, line.amount / limit) : 0;
  return (
    <div className={styles.stockLine}>
      <div className={styles.stockLabel}>{translate(`Resources.TITLE[${line.resource}]`, line.resource)}</div>
      <div className={styles.stockTrack}>
        <div className={styles.stockFill} style={{ width: `${100 * share}%` }} />
      </div>
      <div className={styles.stockAmount}>
        <LocalizedNumber value={line.amount} unit={Unit.Weight} />
      </div>
    </div>
  );
};

/** First line: supplied, or the goods its shops are waiting for. */
const HubStatus = ({ shortResources }: { shortResources: string[] }) => {
  const infoText = useInfoText();
  const { translate } = useLocalization();
  if (shortResources.length === 0)
    return <PanelSectionRow left={infoText("HUB_STATUS")} right={<span className={styles.highlight}>{infoText("HUB_SUPPLIED")}</span>} />;
  const names = shortResources.map((resource) => translate(`Resources.TITLE[${resource}]`, resource)).join(", ");
  return <PanelSectionRow left={infoText("HUB_SHORT_OF")} right={<span className={styles.warning}>{names}</span>} />;
};

const HubSection = (props: HubSectionProps) => {
  const infoText = useInfoText();
  return (
    <PanelSection tooltip={infoText("HUB_TOOLTIP")}>
      <PanelSectionRow uppercase left={infoText("HUB_TITLE")} />
      <HubStatus shortResources={props.shortResources} />
      <PanelSectionRow left={infoText("TRUCK_TRIPS_AVOIDED")} right={<span className={styles.highlight}><Count value={props.truckTripsAvoided} /></span>} />
      <PanelSectionRow subRow left={infoText("BY_CARGO_BIKE")} right={<Count value={props.cargoBikeSales} />} />
      <PanelSectionRow subRow left={infoText("BY_SMALL_VEHICLE")} right={<Count value={props.smallVehicleSales} />} />
      <PanelSectionRow subRow left={infoText("BY_SHOP_TRIP")} right={<Count value={props.shopTripSales} />} />
      <PanelSectionRow left={infoText("SHOPS_WAITED")} right={<Count value={props.shopsWaited} />} />
      <PanelSectionRow left={infoText("BOUGHT_ELSEWHERE")} right={<Count value={props.boughtElsewhere} />} />
      <PanelSectionRow left={infoText("RADII")} right={`${props.cargoBikeRadius} m / ${props.smallVehicleRadius} m`} />
      <PanelSectionRow left={infoText("OWN_VEHICLES")} right={<Count value={props.ownVehicles} />} />
      <PanelSectionRow left={infoText("TRANSFERS")} right={`${props.incomingTransfers} / ${props.outgoingTransfers}`} />
      <PanelSectionRow left={infoText("STOCK")} />
      {props.stock.map((line) => (
        <StockBar key={line.resource} line={line} limit={props.stockLimit} />
      ))}
    </PanelSection>
  );
};

/**
 * Adds the section to the game's selected info panel, keyed by the C# section's full type name
 * (SolarpunkMod.Hub.SolarpunkHubSection): renaming or moving that class breaks the section silently.
 */
export const addHubSection = (components: Record<string, unknown>) => {
  components["SolarpunkMod.Hub.SolarpunkHubSection"] = HubSection;
  return components;
};

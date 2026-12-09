import { bindValue, useValue } from "cs2/api";
import { LocalizedPercentage, Unit } from "cs2/l10n";
import { PanelSection, PanelSectionRow } from "cs2/ui";
import { useInfoText } from "info/city-info-text";
import { LocalizedNumber } from "info/localized-number";
import mod from "mod.json";
import styles from "energy/energy-history.module.scss";

/** One reading (every 45 game minutes), written by SolarpunkInfoUISystem.WriteEnergyHistory. */
type EnergyReading = { production: number; consumption: number; batteryCharge: number; batteryCapacity: number };

const energyHistory = bindValue<EnergyReading[]>(mod.id, "energyHistory", []);

/** The hard times on now, written by SolarpunkInfoUISystem.WriteHardTimes. */
type HardTimes = { outagePlant: string; drought: boolean; windless: boolean };

const hardTimes = bindValue<HardTimes>(mod.id, "hardTimes", { outagePlant: "", drought: false, windless: false });

/** One warning row per hard time on now, nothing when all is calm. */
const HardTimesRows = () => {
  const infoText = useInfoText();
  const { outagePlant, drought, windless } = useValue(hardTimes);
  const warnings = [
    outagePlant ? (infoText("HARD_TIMES_OUTAGE") ?? "").replace("{PLANT}", outagePlant) : null,
    drought ? infoText("HARD_TIMES_DROUGHT") : null,
    windless ? infoText("HARD_TIMES_WINDLESS") : null,
  ].filter((warning): warning is string => !!warning);
  return (
    <>
      {warnings.map((warning) => (
        <PanelSectionRow key={warning} subRow left={<span className={styles.warning}>{warning}</span>} tooltip={infoText("HARD_TIMES_TOOLTIP")} />
      ))}
    </>
  );
};

const Bars = ({ values, max, className }: { values: number[]; max: number; className: string }) => (
  <div className={`${styles.history} ${className}`}>
    {values.map((value, index) => (
      <div key={index} className={styles.bar} style={{ height: `${(100 * value) / Math.max(max, 1e-6)}%` }} />
    ))}
  </div>
);

const Power = ({ value }: { value: number }) => <LocalizedNumber value={value} unit={Unit.Power} />;

/** Production, consumption and storage charge over the last game day, oldest bar on the left. */
export const EnergyHistorySection = () => {
  const infoText = useInfoText();
  const hours = useValue(energyHistory);
  if (hours.length === 0)
    return (
      <PanelSection tooltip={infoText("ENERGY_24H_TOOLTIP")}>
        <PanelSectionRow uppercase left={infoText("ENERGY_24H")} right={infoText("NOT_ENOUGH_DATA")} />
        <HardTimesRows />
      </PanelSection>
    );

  const last = hours[hours.length - 1];
  const powerMax = Math.max(...hours.map((hour) => Math.max(hour.production, hour.consumption)));
  const charges = hours.map((hour) => (hour.batteryCapacity > 0 ? hour.batteryCharge / hour.batteryCapacity : 0));
  return (
    <PanelSection tooltip={infoText("ENERGY_24H_TOOLTIP")}>
      <PanelSectionRow uppercase left={infoText("ENERGY_24H")} />
      <HardTimesRows />
      <PanelSectionRow subRow left={infoText("ENERGY_PRODUCTION")} right={<Power value={last.production} />} />
      <Bars values={hours.map((hour) => hour.production)} max={powerMax} className={styles.production} />
      <PanelSectionRow subRow left={infoText("ENERGY_CONSUMPTION")} right={<Power value={last.consumption} />} />
      <Bars values={hours.map((hour) => hour.consumption)} max={powerMax} className={styles.consumption} />
      <PanelSectionRow
        subRow
        left={infoText("ENERGY_STORAGE")}
        right={last.batteryCapacity > 0 ? <LocalizedPercentage value={charges[charges.length - 1]} max={1} /> : "-"}
      />
      <Bars values={charges} max={1} className={styles.storage} />
    </PanelSection>
  );
};

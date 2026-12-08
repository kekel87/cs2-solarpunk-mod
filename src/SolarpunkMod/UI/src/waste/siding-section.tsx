import { Unit } from "cs2/l10n";
import { PanelSection, PanelSectionRow } from "cs2/ui";
import { useInfoText } from "info/city-info-text";
import { LocalizedNumber } from "info/localized-number";

/** Properties written by SolarpunkSidingSection.OnWriteProperties. */
type SidingSectionProps = {
  expectedGarbage: number;
  deliveries: number;
  sendingHubs: number;
};

const SidingSection = (props: SidingSectionProps) => {
  const infoText = useInfoText();
  return (
    <PanelSection tooltip={infoText("SIDING_TOOLTIP")}>
      <PanelSectionRow uppercase left={infoText("SIDING_TITLE")} />
      <PanelSectionRow left={infoText("SIDING_EXPECTED")} right={<LocalizedNumber value={props.expectedGarbage} unit={Unit.Weight} />} />
      <PanelSectionRow left={infoText("SIDING_DELIVERIES")} right={<LocalizedNumber value={props.deliveries} unit={Unit.Integer} />} />
      <PanelSectionRow left={infoText("SIDING_HUBS")} right={<LocalizedNumber value={props.sendingHubs} unit={Unit.Integer} />} />
    </PanelSection>
  );
};

/**
 * Adds the section to the game's selected info panel, keyed by the C# section's full type name
 * (SolarpunkMod.Waste.SolarpunkSidingSection): renaming or moving that class breaks the section silently.
 */
export const addSidingSection = (components: Record<string, unknown>) => {
  components["SolarpunkMod.Waste.SolarpunkSidingSection"] = SidingSection;
  return components;
};

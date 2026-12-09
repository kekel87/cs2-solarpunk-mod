using Colossal.UI.Binding;

namespace SolarpunkMod.Info
{
    /// <summary>
    /// The "transform a city" challenge (plan 032): eight figures to reach, from any city, read from the
    /// measures of the city panel. An objective is met while the city holds it: nothing is saved, so the
    /// challenge starts again from what the city is whenever it loads.
    /// </summary>
    public sealed class ScenarioObjectives
    {
        private readonly struct Objective
        {
            public Objective(string key, float target, bool isShare, bool lowerIsBetter = false)
            {
                Key = key;
                Target = target;
                IsShare = isShare;
                LowerIsBetter = lowerIsBetter;
            }

            public string Key { get; }
            public float Target { get; }
            // A share, 0 to 1, shown as a percentage; otherwise a count.
            public bool IsShare { get; }
            public bool LowerIsBetter { get; }
        }

        // Balancing (Claude, 09/12/2026, to review): the steps of a car-centred city's transformation, in order.
        private static readonly Objective[] Objectives =
        {
            new Objective("SCENARIO_HUB", 1f, false),
            new Objective("SCENARIO_CAR_FREE_DISTRICT", 1f, false),
            new Objective("SCENARIO_SMALL_DELIVERY", 0.3f, true),
            new Objective("SCENARIO_TRIPS_WITHOUT_CAR", 0.6f, true),
            new Objective("SCENARIO_RENEWABLE", 0.6f, true),
            new Objective("SCENARIO_STORAGE", 0.5f, true),
            new Objective("SCENARIO_COOL_HOMES", 0.8f, true),
            new Objective("SCENARIO_FLOOD_PRONE", 0.1f, true, lowerIsBetter: true),
        };

        private readonly float[] m_Values = new float[Objectives.Length];
        private bool m_Measured;

        /// <summary>The city's figures, in the objectives' order.</summary>
        public void Update(int hubs, int carFreeDistricts, float smallDeliveryShare, float tripsWithoutCarShare,
            float renewableShare, float storageShare, float coolHomesShare, float floodProneShare)
        {
            m_Values[0] = hubs;
            m_Values[1] = carFreeDistricts;
            m_Values[2] = smallDeliveryShare;
            m_Values[3] = tripsWithoutCarShare;
            m_Values[4] = renewableShare;
            m_Values[5] = storageShare;
            m_Values[6] = coolHomesShare;
            m_Values[7] = floodProneShare;
            m_Measured = true;
        }

        public void Write(IJsonWriter writer)
        {
            var count = m_Measured ? Objectives.Length : 0;
            writer.ArrayBegin(count);
            for (var index = 0; index < count; index++)
            {
                var objective = Objectives[index];
                var value = m_Values[index];
                writer.TypeBegin("ScenarioObjective");
                writer.PropertyName("key");
                writer.Write(objective.Key);
                writer.PropertyName("value");
                writer.Write(value);
                writer.PropertyName("target");
                writer.Write(objective.Target);
                writer.PropertyName("isShare");
                writer.Write(objective.IsShare);
                writer.PropertyName("met");
                writer.Write(objective.LowerIsBetter ? value <= objective.Target : value >= objective.Target);
                writer.TypeEnd();
            }
            writer.ArrayEnd();
        }
    }
}

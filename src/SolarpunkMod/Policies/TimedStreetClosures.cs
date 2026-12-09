namespace SolarpunkMod.Policies
{
    /// <summary>The time windows of the timed policies: school streets, the ciclovía and night deliveries.</summary>
    internal static class TimedStreetClosures
    {
        // Drop-off 7:30-9:00 and pick-up 15:30-17:00, as shares of the day.
        private const float MorningStart = 7.5f / 24f;
        private const float MorningEnd = 9f / 24f;
        private const float AfternoonStart = 15.5f / 24f;
        private const float AfternoonEnd = 17f / 24f;
        // One day in seven, 8:00-14:00.
        public const int CicloviaDayInterval = 7;
        private const float CicloviaStart = 8f / 24f;
        private const float CicloviaEnd = 14f / 24f;

        // Night deliveries: 22:00 to 6:00.
        private const float NightStart = 22f / 24f;
        private const float NightEnd = 6f / 24f;

        public static bool IsNight(float timeOfDay) => timeOfDay >= NightStart || timeOfDay < NightEnd;

        public static bool IsSchoolRun(float timeOfDay) =>
            (timeOfDay >= MorningStart && timeOfDay < MorningEnd) || (timeOfDay >= AfternoonStart && timeOfDay < AfternoonEnd);

        public static bool IsCiclovia(int day, float timeOfDay) =>
            day % CicloviaDayInterval == CicloviaDayInterval - 1 && timeOfDay >= CicloviaStart && timeOfDay < CicloviaEnd;
    }
}

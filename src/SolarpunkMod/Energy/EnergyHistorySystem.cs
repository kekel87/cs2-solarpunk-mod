using Colossal.Serialization.Entities;
using Game;
using Game.Simulation;

namespace SolarpunkMod.Energy
{
    /// <summary>
    /// The city's last game day of electricity (plan 021, step 6): production, consumption and the
    /// charge of every storage, read off the game's ElectricityStatisticsSystem every 45 game minutes
    /// (the game wants a power of 2 as update interval: 32 readings a day), for the Solarpunk info
    /// panel. In memory only, emptied at each load.
    /// </summary>
    public partial class EnergyHistorySystem : GameSystemBase
    {
        public const int Readings = 32;

        public struct Reading
        {
            public int Production;
            public int Consumption;
            public int BatteryCharge;
            public int BatteryCapacity;
        }

        private ElectricityStatisticsSystem m_StatisticsSystem;
        private readonly Reading[] m_Readings = new Reading[Readings];
        private int m_Next;

        /// <summary>Readings since the load, up to a day's.</summary>
        public int Count { get; private set; }

        /// <summary>The readings, oldest first.</summary>
        public Reading this[int index] => m_Readings[(m_Next - Count + index + Readings) % Readings];

        public override int GetUpdateInterval(SystemUpdatePhase phase) => TimeSystem.kTicksPerDay / Readings;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_StatisticsSystem = World.GetOrCreateSystemManaged<ElectricityStatisticsSystem>();
        }

        protected override void OnGameLoaded(Context serializationContext)
        {
            base.OnGameLoaded(serializationContext);
            Count = 0;
            m_Next = 0;
        }

        protected override void OnUpdate()
        {
            m_Readings[m_Next] = new Reading
            {
                Production = m_StatisticsSystem.production,
                Consumption = m_StatisticsSystem.consumption,
                BatteryCharge = m_StatisticsSystem.batteryCharge,
                BatteryCapacity = m_StatisticsSystem.batteryCapacity,
            };
            m_Next = (m_Next + 1) % Readings;
            if (Count < Readings)
                Count++;
        }
    }
}

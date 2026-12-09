using Colossal.UI.Binding;

namespace SolarpunkMod.Info
{
    /// <summary>
    /// Free public transport, the honest version (design, idea 23): once every passenger line of the city
    /// is free, the panel tells where the new riders come from, by the change of each way of travelling
    /// since the fares went. Studies of free transit find most new riders used to walk or cycle; the panel
    /// lets the player see it in their city. Nothing is saved: after a load, the shares at load are the base.
    /// </summary>
    public sealed class FreeTransitShift
    {
        /// <summary>Shares of trips by way of travelling, 0 to 1.</summary>
        public struct ModeShares
        {
            public float Car;
            public float Bicycle;
            public float Transit;
            public float Walking;
        }

        private bool m_Free;
        private ModeShares m_Base;
        private ModeShares m_Current;

        public void Update(bool allLinesFree, ModeShares shares)
        {
            if (allLinesFree && !m_Free)
                m_Base = shares;
            m_Free = allLinesFree;
            m_Current = shares;
        }

        /// <summary>Forgets the previous city's lines and shares.</summary>
        public void Reset()
        {
            m_Free = false;
            m_Base = default;
            m_Current = default;
        }

        public void Write(IJsonWriter writer)
        {
            writer.TypeBegin("FreeTransitShift");
            writer.PropertyName("free");
            writer.Write(m_Free);
            writer.PropertyName("transit");
            writer.Write(m_Current.Transit - m_Base.Transit);
            writer.PropertyName("car");
            writer.Write(m_Current.Car - m_Base.Car);
            writer.PropertyName("bicycle");
            writer.Write(m_Current.Bicycle - m_Base.Bicycle);
            writer.PropertyName("walking");
            writer.Write(m_Current.Walking - m_Base.Walking);
            writer.TypeEnd();
        }
    }
}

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
        private bool m_Free;
        private float m_BaseCar;
        private float m_BaseBicycle;
        private float m_BaseTransit;
        private float m_BaseWalking;
        private float m_Car;
        private float m_Bicycle;
        private float m_Transit;
        private float m_Walking;

        public void Update(bool allLinesFree, float car, float bicycle, float transit, float walking)
        {
            if (allLinesFree && !m_Free)
            {
                m_BaseCar = car;
                m_BaseBicycle = bicycle;
                m_BaseTransit = transit;
                m_BaseWalking = walking;
            }
            m_Free = allLinesFree;
            m_Car = car;
            m_Bicycle = bicycle;
            m_Transit = transit;
            m_Walking = walking;
        }

        public void Write(IJsonWriter writer)
        {
            writer.TypeBegin("FreeTransitShift");
            writer.PropertyName("free");
            writer.Write(m_Free);
            writer.PropertyName("transit");
            writer.Write(m_Transit - m_BaseTransit);
            writer.PropertyName("car");
            writer.Write(m_Car - m_BaseCar);
            writer.PropertyName("bicycle");
            writer.Write(m_Bicycle - m_BaseBicycle);
            writer.PropertyName("walking");
            writer.Write(m_Walking - m_BaseWalking);
            writer.TypeEnd();
        }
    }
}

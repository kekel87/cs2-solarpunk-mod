using Colossal.Entities;
using Game.City;
using Unity.Entities;

namespace SolarpunkMod
{
    /// <summary>The city's money: what the mod's policies and clean-ups take from it, and its grants give.</summary>
    internal static class CityMoney
    {
        /// <summary>Takes this amount from the city's money; returns what was taken (0 without a city).</summary>
        public static int Pay(EntityManager entityManager, Entity city, int amount)
        {
            if (amount <= 0 || !entityManager.TryGetComponent<PlayerMoney>(city, out var money))
                return 0;
            money.Subtract(amount);
            entityManager.SetComponentData(city, money);
            return amount;
        }

        /// <summary>Gives this amount to the city.</summary>
        public static void Receive(EntityManager entityManager, Entity city, int amount)
        {
            if (amount <= 0 || !entityManager.TryGetComponent<PlayerMoney>(city, out var money))
                return;
            money.Add(amount);
            entityManager.SetComponentData(city, money);
        }
    }
}

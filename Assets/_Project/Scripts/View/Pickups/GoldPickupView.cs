using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.Pickups
{
    /// <summary>Монеты (GDD §7.9). Сумма задаётся при выпадении; RunDirector слушает Collected для статистики.</summary>
    public sealed class GoldPickupView : PickupBase
    {
        public static event System.Action<int> Collected;
        int _amount;

        public void Init(int amount) => _amount = Mathf.Max(1, amount);

        protected override void Collect(HeroController hero)
        {
            hero.AddGold(_amount);
            Collected?.Invoke(_amount);
        }
    }
}

using FotF.Logic.Loot;
using FotF.View.Combat;
using FotF.View.Heroes;

namespace FotF.View.Pickups
{
    /// <summary>Сфера маны (GDD §5.3): даёт ManaPerOrb из экономики; «Магнит» тянет и усиливает.</summary>
    public sealed class ManaOrbView : PickupBase
    {
        protected override void Collect(HeroController hero)
        {
            var ctx = CombatContext.Current;
            var eco = ctx && ctx.Bridge != null ? ctx.Bridge.Economy() : new EconomySpec();
            hero.AddMana(LootService.ManaPerOrb(eco, CombatContext.ModsOrDefault));
        }
    }
}

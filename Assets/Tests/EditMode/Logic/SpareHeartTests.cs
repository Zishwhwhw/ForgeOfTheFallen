using FotF.Logic;
using FotF.Logic.Loot;
using FotF.State;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    /// <summary>«Запасное сердце» (GDD §3.1, п.72): автоматически, одно сердце — одна жизнь.</summary>
    public class SpareHeartTests
    {
        [Test]
        public void Revive_ConsumesHeart_RestoresFraction_ClearsStatuses()
        {
            var h = new HeroState { MaxHp = 120, Hp = 0, SpareHearts = 1 };
            h.Statuses.PoisonLeft = 3f;
            Assert.True(ItemService.TryRevive(h, 0.5f));
            Assert.AreEqual(60, h.Hp);
            Assert.AreEqual(0, h.SpareHearts);
            Assert.AreEqual(0f, h.Statuses.PoisonLeft);
            h.Hp = 0;
            Assert.False(ItemService.TryRevive(h, 0.5f), "второго сердца нет");
        }

        [Test]
        public void Revive_OnlyWhenDead_AtLeastOneHp()
        {
            var h = new HeroState { MaxHp = 1, Hp = 1, SpareHearts = 1 };
            Assert.False(ItemService.TryRevive(h, 0.5f));
            h.Hp = 0;
            Assert.True(ItemService.TryRevive(h, 0f));
            Assert.AreEqual(1, h.Hp);
        }

        [Test]
        public void Apply_SpareHeart_GoesToPocket()
        {
            var h = new HeroState { MaxHp = 100, Hp = 50 };
            ItemService.Apply(h, new ItemSpec { Id = ItemService.SpareHeartId }, null);
            Assert.AreEqual(1, h.SpareHearts);
            Assert.AreEqual(50, h.Hp);
        }
    }
}

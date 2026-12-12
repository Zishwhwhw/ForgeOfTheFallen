using FotF.Logic.World;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    /// <summary>Лава и ловушки (GDD §8.1, §8.4): урон только после телеграфа.</summary>
    public class HazardTests
    {
        [Test]
        public void Lava_TelegraphFirst_ThenTicksForTenSeconds_ThenDone()
        {
            var c = HazardCycle.Once(1.5f, 10f, 0.5f);
            Assert.AreEqual(0, c.Tick(0.01f));
            Assert.True(c.Warning, "сначала телеграф");
            Assert.AreEqual(0, c.Tick(1.4f), "в телеграфе урона нет");
            int ticks = 0;
            for (int i = 0; i < 1200; i++) ticks += c.Tick(0.01f);
            Assert.AreEqual(HazardPhase.Done, c.Phase);
            Assert.AreEqual(20, ticks, 1, "10 с по тику 0.5 с");
            Assert.AreEqual(0, c.Tick(5f));
        }

        [Test]
        public void Spikes_Loop_IdleTelegraphActive()
        {
            var c = new HazardCycle(0.6f, 0.8f, 2f, 10f, true);
            Assert.AreEqual(HazardPhase.Idle, c.Phase);
            c.Tick(2.01f); Assert.True(c.Warning);
            Assert.AreEqual(1, c.Tick(0.6f), "вход в активную фазу — один удар");
            Assert.True(c.Dangerous);
            c.Tick(0.8f); Assert.AreEqual(HazardPhase.Idle, c.Phase);
        }

        [Test]
        public void BigStep_DoesNotSkipPhases()
        {
            var c = HazardCycle.Once(1f, 2f, 1f);
            int t = c.Tick(100f);
            Assert.AreEqual(HazardPhase.Done, c.Phase);
            Assert.AreEqual(2, t, 1);
        }
    }
}

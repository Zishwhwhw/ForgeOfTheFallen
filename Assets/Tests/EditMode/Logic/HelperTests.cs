using System.Collections.Generic;
using FotF.Logic;
using FotF.Logic.Allies;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    /// <summary>Спутник из клетки (решение владельца 13.12): цель, следование, темп стрельбы.</summary>
    public class HelperTests
    {
        [Test]
        public void Target_NearestInRange()
        {
            var e = new List<Vec2> { new Vec2(6, 0), new Vec2(3, 0), new Vec2(20, 0) };
            Assert.AreEqual(1, HelperBrain.Target(Vec2.Zero, e, 7f));
            Assert.AreEqual(-1, HelperBrain.Target(Vec2.Zero, new List<Vec2> { new Vec2(20, 0) }, 7f));
        }

        [Test]
        public void Follow_StopsNearHero_CatchesUpFaster()
        {
            var s = new HelperSpec { FollowDistance = 1.5f, MoveSpeed = 4f };
            Assert.AreEqual(Vec2.Zero, HelperBrain.Follow(Vec2.Zero, new Vec2(1, 0), s));
            Assert.AreEqual(4f, HelperBrain.Follow(Vec2.Zero, new Vec2(2, 0), s).Length, 1e-4f);
            Assert.AreEqual(6f, HelperBrain.Follow(Vec2.Zero, new Vec2(10, 0), s).Length, 1e-4f);
        }

        [Test]
        public void Shoot_RespectsRate_AndNeedsTarget()
        {
            var s = new HelperSpec { AttacksPerSecond = 2f };
            var st = new HelperState();
            Assert.False(HelperBrain.TryShoot(st, s, false, 0.1f));
            Assert.True(HelperBrain.TryShoot(st, s, true, 0.1f));
            Assert.False(HelperBrain.TryShoot(st, s, true, 0.3f));
            Assert.True(HelperBrain.TryShoot(st, s, true, 0.25f));
        }
    }
}

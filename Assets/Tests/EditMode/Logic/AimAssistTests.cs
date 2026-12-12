using System.Collections.Generic;
using FotF.Logic;
using FotF.Logic.Combat;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    /// <summary>Assist aim (GDD §5.5): доворот только в узком конусе и дальности.</summary>
    public class AimAssistTests
    {
        [Test]
        public void SnapsToEnemyInCone_ClosestToAimLine()
        {
            var enemies = new List<Vec2> { new Vec2(5, 0.6f), new Vec2(5, 0.2f), new Vec2(0, 5) };
            var d = AimAssist.Adjust(Vec2.Zero, Vec2.Right, enemies, 20f, 10f);
            Assert.AreEqual(new Vec2(5, 0.2f).Normalized.Y, d.Y, 1e-4f);
        }

        [Test]
        public void OutsideConeOrRange_KeepsMouseAim()
        {
            var enemies = new List<Vec2> { new Vec2(0, 5), new Vec2(30, 0) };
            Assert.AreEqual(Vec2.Right, AimAssist.Adjust(Vec2.Zero, Vec2.Right, enemies, 20f, 10f));
            Assert.AreEqual(Vec2.Right, AimAssist.Adjust(Vec2.Zero, Vec2.Right, new List<Vec2> { new Vec2(5, 0) }, 0f, 10f), "конус 0 — выкл");
        }
    }
}

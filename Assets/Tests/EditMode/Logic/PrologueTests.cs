using System.Collections.Generic;
using FotF.Logic.Prologue;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    /// <summary>Пролог (GDD §2.5): 5 комнат, шаги по порядку, чужие события не засчитываются.</summary>
    public class PrologueTests
    {
        [Test]
        public void FiveRooms_InOrder_ToDone()
        {
            var t = new PrologueTracker();
            var opened = new List<int>();
            t.RoomCompleted += opened.Add;
            Assert.AreEqual(PrologueStep.Move, t.Current);
            Assert.False(t.Report(PrologueEvent.Dashed), "dash в первой комнате не засчитывается");
            Assert.True(t.Report(PrologueEvent.Moved));
            Assert.AreEqual(PrologueStep.Shoot, t.Current);
            t.Report(PrologueEvent.Swapped);
            Assert.AreEqual(PrologueStep.Shoot, t.Current, "смена засчитана, но стрельба ещё нет");
            t.Report(PrologueEvent.HitDummy);
            t.Report(PrologueEvent.Dashed);
            t.Report(PrologueEvent.RoomCleared);
            Assert.AreEqual(PrologueStep.Fuse, t.Current);
            t.Report(PrologueEvent.Fused);
            Assert.True(t.Finished);
            Assert.AreEqual(PrologueStep.Done, t.Current);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, opened);
        }

        [Test]
        public void Need_CountsRepeats()
        {
            var t = new PrologueTracker(new Dictionary<PrologueStep, int> { [PrologueStep.Move] = 3 });
            t.Report(PrologueEvent.Moved); t.Report(PrologueEvent.Moved);
            Assert.AreEqual(0, t.Room);
            Assert.AreEqual(2, t.Progress(PrologueStep.Move));
            t.Report(PrologueEvent.Moved);
            Assert.AreEqual(1, t.Room);
        }
    }
}

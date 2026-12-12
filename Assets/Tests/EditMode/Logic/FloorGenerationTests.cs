using System.Collections.Generic;
using FotF.Logic.Generation;
using FotF.State;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    public class FloorGenerationTests
    {
        sealed class Info : IEnemyInfo
        {
            public int MaxHp(string id) => id == "enemy.rat" ? 12 : id.Contains("chimera") ? 52 : 40;
            public (int min, int max) PackSize(string id) => id == "enemy.rat" ? (4, 6) : (1, 1);
        }

        static FloorSpec Spec(float all = -1f) => new FloorSpec
        {
            Id = "floor.test", Index = 2,
            EnemyPool = { "enemy.skeleton_swordsman", "enemy.rat", "enemy.skeleton_archer" },
            ElitePool = { "enemy.chimera_rat_bat" },
            MiniBossChance = all >= 0 ? all : 0.3f, EliteRoomChance = all >= 0 ? all : 0.5f,
            ForgeChance = all >= 0 ? all : 0.4f, MerchantChance = all >= 0 ? all : 0.5f, TreasureChance = all >= 0 ? all : 0.3f,
            FountainChance = all >= 0 ? all : 0.15f, ShrineChance = all >= 0 ? all : 0.25f, SecretChance = all >= 0 ? all : 0.5f,
            HelperCageChance = all >= 0 ? all : 0.15f, LandmarkChance = all >= 0 ? all : 0.1f, RoomModifierChance = 0.125f,
        };

        [Test]
        public void ThousandSeeds_AllGuaranteesHold()
        {
            var spec = Spec(); var info = new Info();
            int forges = 0;
            for (int seed = 1; seed <= 1000; seed++)
            {
                var f = FloorGenerator.Generate(seed, spec, info);
                var errors = FloorValidator.Validate(f, spec);
                Assert.IsEmpty(errors, $"seed {seed}: {string.Join("; ", errors)}");
                foreach (var r in f.Rooms) if (r.Type == RoomType.Forge) { forges++; break; }
            }
            Assert.That(forges, Is.InRange(300, 500), "кузница на 30–50% этажей");
        }

        [Test]
        public void EverySpecialRoom_IsLeaf_EvenWhenAllRoll()
        {
            var spec = Spec(1f); var info = new Info();
            for (int seed = 1; seed <= 300; seed++)
            {
                var f = FloorGenerator.Generate(seed, spec, info);
                Assert.IsEmpty(FloorValidator.Validate(f, spec), "seed " + seed);
            }
        }

        [Test]
        public void SameSeed_SameFloor()
        {
            var a = FloorGenerator.Generate(42, Spec(), new Info());
            var b = FloorGenerator.Generate(42, Spec(), new Info());
            Assert.AreEqual(a.Rooms.Count, b.Rooms.Count);
            for (int i = 0; i < a.Rooms.Count; i++)
            {
                Assert.AreEqual((a.Rooms[i].X, a.Rooms[i].Y, a.Rooms[i].Type), (b.Rooms[i].X, b.Rooms[i].Y, b.Rooms[i].Type));
                Assert.AreEqual(a.Rooms[i].Waves.Count, b.Rooms[i].Waves.Count);
            }
        }

        [Test]
        public void Validator_Catches_ServiceOnPath_And_ReachableSecret()
        {
            var f = new FloorLayout();
            f.Rooms.Add(new RoomNode { Id = 0, X = 0, Y = 0, Type = RoomType.Start });
            f.Rooms.Add(new RoomNode { Id = 1, X = 1, Y = 0, Type = RoomType.Merchant });
            f.Rooms.Add(new RoomNode { Id = 2, X = 2, Y = 0, Type = RoomType.Combat });
            f.Rooms.Add(new RoomNode { Id = 3, X = 2, Y = 1, Type = RoomType.Secret });
            f.Edges.Add(new RoomEdge(0, 1, false)); f.Edges.Add(new RoomEdge(1, 2, false)); f.Edges.Add(new RoomEdge(2, 3, false));
            var w = new Wave(); w.Groups.Add(new WaveGroup("enemy.rat", 3)); f.Rooms[2].Waves.Add(w); f.Rooms[2].Waves.Add(w);
            var errors = string.Join(" | ", FloorValidator.Validate(f));
            StringAssert.Contains("Merchant 1 стоит на проходе", errors);
            StringAssert.Contains("секрет 3 доступен без бомбы", errors);
        }

        [Test]
        public void Combat_HasTwoOrThreeWaves_RatsInPacks()
        {
            var spec = Spec(); spec.EnemyPool.Clear(); spec.EnemyPool.Add("enemy.rat");
            var f = FloorGenerator.Generate(7, spec, new Info());
            foreach (var r in f.Rooms)
            {
                if (r.Type != RoomType.Combat) continue;
                Assert.That(r.Waves.Count, Is.InRange(2, 3));
                foreach (var wv in r.Waves) Assert.GreaterOrEqual(wv.TotalCount, 4, "крысы — стаей 4–6");
            }
        }

        [Test]
        public void Minimap_FogNeighbors_IconsOnDoors()
        {
            var f = new FloorLayout();
            f.Rooms.Add(new RoomNode { Id = 0, X = 0, Y = 0, Type = RoomType.Start, Status = RoomStatus.Visited });
            f.Rooms.Add(new RoomNode { Id = 1, X = 1, Y = 0, Type = RoomType.Merchant });
            f.Rooms.Add(new RoomNode { Id = 2, X = 0, Y = 1, Type = RoomType.Combat });
            f.Rooms.Add(new RoomNode { Id = 3, X = 0, Y = 2, Type = RoomType.Combat });
            f.Rooms.Add(new RoomNode { Id = 4, X = -1, Y = 0, Type = RoomType.Secret, BehindSecretWall = true });
            f.Edges.Add(new RoomEdge(0, 1, false)); f.Edges.Add(new RoomEdge(0, 2, false)); f.Edges.Add(new RoomEdge(2, 3, false)); f.Edges.Add(new RoomEdge(0, 4, true));
            var cells = Minimap.Build(f);
            Assert.AreEqual(3, cells.Count, "старт + 2 соседа; дальняя и секрет скрыты");
            var merchant = cells.Find(c => c.RoomId == 1);
            Assert.AreEqual(MinimapIcon.Merchant, merchant.DoorIcon); Assert.IsNull(merchant.Type);
            Assert.AreEqual(MinimapIcon.None, cells.Find(c => c.RoomId == 2).DoorIcon);
            Assert.AreEqual(4, Minimap.Build(f, new HashSet<int> { 4 }).Count, "стена взорвана — секрет виден");
        }
    }
}

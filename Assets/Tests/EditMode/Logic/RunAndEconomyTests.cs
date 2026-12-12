using System.Collections.Generic;
using FotF.Data;
using FotF.Logic;
using FotF.Logic.Combat;
using FotF.Logic.Fusion;
using FotF.Logic.Generation;
using FotF.Logic.Loot;
using FotF.Logic.Passives;
using FotF.Logic.Run;
using FotF.State;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    public class RunAndEconomyTests
    {
        sealed class Info : IEnemyInfo
        {
            public int MaxHp(string id) => 40;
            public (int min, int max) PackSize(string id) => (1, 1);
        }
        sealed class Pool : IWeaponPool
        {
            public IReadOnlyList<(string id, Rarity rarity)> Droppable { get; } = new List<(string, Rarity)>
            { ("weapon.nailgun", Rarity.Common), ("weapon.duelist_sabre", Rarity.Rare), ("weapon.rattler", Rarity.Epic) };
        }

        static RunContext Ctx()
        {
            var floors = new List<FloorSpec>();
            for (int i = 0; i < 4; i++) floors.Add(new FloorSpec { Id = "floor.castle_" + (i + 1), Index = i, EnemyPool = { "enemy.skeleton_swordsman" } });
            return new RunContext
            {
                Floors = floors, Enemies = new Info(), Weapons = new Pool(),
                PassiveIds = new[] { "passive.a", "passive.b", "passive.c", "passive.d" },
                ItemPrice = id => id == "item.bomb" ? 40 : 30,
            };
        }

        static HeroState Hero()
        {
            var h = new HeroState { HeroId = "hero.knight" };
            Vitals.Init(h, new VitalsConfig(120, 60, 150, 3f, 30f));
            return h;
        }

        static void ClearAllCombat(RunService run)
        {
            foreach (var r in run.State.Floor.Rooms)
                if (r.Type == RoomType.Combat) { run.EnterRoom(r.Id); run.ClearRoom(r.Id); }
        }

        [Test]
        public void FullRun_FourFloors_PassiveEach_ThenBoss_Victory()
        {
            var hero = Hero();
            var run = RunService.Start(123, hero, Ctx(), new HeroModifiers());
            for (int floor = 0; floor < 4; floor++)
            {
                Assert.AreEqual(floor, run.State.FloorIndex);
                Assert.IsEmpty(run.UsePortal(), "портал закрыт, пока есть незачищенные бои");
                ClearAllCombat(run);
                Assert.IsTrue(run.State.PortalOpen);
                var offer = run.UsePortal();
                Assert.That(offer.Count, Is.InRange(0, 3));
                run.ChoosePassiveAndAdvance(offer.Count > 0 ? offer[0] : null, new HeroModifiers());
            }
            Assert.AreEqual(RunStage.Boss, run.State.Stage);
            Assert.AreEqual(4, hero.Passives.Count, "4 этажа — 4 пассивки, без повторов");
            hero.Hp = 20;
            var reward = run.OnBossDefeated();
            Assert.AreEqual(60, reward.Healed);
            var summary = run.End(true);
            Assert.IsTrue(summary.Victory); Assert.AreEqual(5, summary.FloorReached);
            Assert.AreEqual(4 * 5 + 30, summary.Crystals);
        }

        [Test]
        public void Portal_AppearsInLastClearedCombatRoom()
        {
            var run = RunService.Start(5, Hero(), Ctx(), new HeroModifiers());
            int last = -1;
            foreach (var r in run.State.Floor.Rooms)
            {
                if (r.Type != RoomType.Combat) continue;
                var enter = run.EnterRoom(r.Id);
                Assert.IsTrue(enter.LockDoors);
                var c = run.ClearRoom(r.Id);
                Assert.IsTrue(c.SpawnChest);
                if (c.PortalHere) last = r.Id;
                Assert.IsFalse(run.EnterRoom(r.Id).LockDoors, "зачищенная комната не запирается снова");
            }
            Assert.AreEqual(run.State.PortalRoom, last); Assert.GreaterOrEqual(last, 0);
        }

        [Test]
        public void SecretWall_RevealedByThrownBomb_NoSecondBombSpent()
        {
            var hero = Hero(); hero.Bombs = 1;
            RunService run = null; int secret = -1;
            for (int seed = 1; seed < 200 && secret < 0; seed++)
            {
                run = RunService.Start(seed, hero, Ctx(), new HeroModifiers());
                foreach (var r in run.State.Floor.Rooms) if (r.Type == RoomType.Secret) secret = r.Id;
            }
            Assert.GreaterOrEqual(secret, 0, "нет этажа с секретом в 200 сидах");
            Assert.IsTrue(run.RevealSecret(secret));
            Assert.IsFalse(run.RevealSecret(secret), "второй раз не открывается");
            Assert.AreEqual(1, hero.Bombs, "бомба списывается при броске, не здесь");
            Assert.IsFalse(run.RevealSecret(run.State.Floor.StartRoom), "не секрет");
        }

        [Test]
        public void Death_Summary_FloorAndKills()
        {
            var hero = Hero();
            var run = RunService.Start(9, hero, Ctx(), new HeroModifiers());
            run.OnEnemyKilled(EnemyTier.Normal, null); run.OnEnemyKilled(EnemyTier.Elite, null);
            run.Tick(12f);
            var s = run.End(false);
            Assert.IsFalse(s.Victory); Assert.AreEqual(1, s.FloorReached); Assert.AreEqual(2, s.Kills); Assert.AreEqual(12f, s.TimeSeconds, 1e-4);
        }

        [Test]
        public void Gold_Tiers_AndGreedMultipliers()
        {
            var e = new EconomySpec(); var rng = new FixedRandom(0.99f);
            Assert.That(LootService.EnemyGold(EnemyTier.Normal, e, null, rng), Is.InRange(1, 3));
            Assert.AreEqual(40, LootService.EnemyGold(EnemyTier.MiniBoss, e, null, rng));
            var greed = ModifierService.Build(new[] { new PassiveSpec("p", "Greed", ("goldBonus", 0.5f), ("priceIncrease", 0.2f)) },
                new[] { new CurseSpec { Bonus = new EffectSpec("GoldMultiplier", ("multiplier", 2f)), Penalty = new EffectSpec("MimicChestChance", ("chance", 0.2f)) } });
            Assert.AreEqual(120, LootService.EnemyGold(EnemyTier.MiniBoss, e, greed, rng));   // 40 × 1.5 × 2
            Assert.AreEqual(0.2f, greed.MimicChestChance, 1e-4);
            Assert.AreEqual(144, MerchantService.Price(120, e, 0, greed));                       // +20%
        }

        [Test]
        public void Chest_WeaponCapPerFloor()
        {
            var e = new EconomySpec { ChestGoldOrPotion = 0f, ChestWeapon = 1f, ChestBombOrRare = 0f };
            var run = new RunState(); var rng = new SeededRandom(1);
            int weapons = 0;
            for (int i = 0; i < 10; i++) if (LootService.RollChest(e, run, new Pool(), new[] { 1f, 1f, 1f }, null, rng).Kind == ChestKind.Weapon) weapons++;
            Assert.AreEqual(e.MaxWeaponsPerFloor, weapons);
        }

        [Test]
        public void Merchant_ReputationDiscount_SellHalf_WeaponsUnique()
        {
            var e = new EconomySpec(); var run = new RunState(); var hero = Hero(); hero.Gold = 1000;
            var shop = MerchantService.CreateStock(e, new Pool(), new[] { 1f, 1f, 1f }, id => 30, new SeededRandom(3));
            var weapons = shop.Stock.FindAll(s => s.IsWeapon);
            Assert.AreEqual(2, weapons.Count); Assert.AreNotEqual(weapons[0].ItemId, weapons[1].ItemId);
            var potion = shop.Stock.Find(s => s.ItemId == "item.potion_hp_small");
            Assert.AreEqual(MerchantService.BuyResult.Ok, MerchantService.Buy(run, shop, potion, hero, e, null));
            Assert.AreEqual(970, hero.Gold);
            Assert.AreEqual(57, MerchantService.Price(60, e, run.MerchantReputation, null));      // −5% за покупку
            Assert.AreEqual(MerchantService.BuyResult.Ok, MerchantService.Buy(run, shop, weapons[0], hero, e, null));
            Assert.AreEqual(MerchantService.BuyResult.SoldOut, MerchantService.Buy(run, shop, weapons[0], hero, e, null));
            Assert.AreEqual(60, MerchantService.Sell(new WeaponInstance { Rarity = Rarity.Rare }, hero, e));
        }

        [Test]
        public void Items_PotionHalvedByBerserk_Heart_Bomb_Fountain()
        {
            var hero = Hero(); hero.Hp = 50;
            var berserk = ModifierService.Build(new[] { new PassiveSpec("p", "Berserk", ("maxDamageBonus", 0.6f), ("potionHealMultiplier", 0.5f)) }, null);
            ItemService.Apply(hero, new ItemSpec { Id = "item.potion_hp_big", Heal = 60 }, berserk);
            Assert.AreEqual(80, hero.Hp);
            ItemService.Apply(hero, new ItemSpec { Id = "item.chest_heart", Heal = 20 }, null);
            Assert.AreEqual(140, hero.MaxHp); Assert.AreEqual(100, hero.Hp); Assert.AreEqual(20, hero.MaxHpBonus);
            ItemService.Apply(hero, new ItemSpec { Id = "item.bomb", AreaDamage = 40, BreaksSecretWalls = true }, null);
            Assert.AreEqual(1, hero.Bombs);
            var run = new RunState();
            Assert.IsTrue(FountainService.Use(run, 7, hero, FountainChoice.FullHeal, new EconomySpec()));
            Assert.AreEqual(hero.MaxHp, hero.Hp);
            Assert.IsFalse(FountainService.Use(run, 7, hero, FountainChoice.MaxHp, new EconomySpec()), "фонтан — один раз");
        }

        [Test]
        public void Shrine_RemovesCurse_Once()
        {
            var hero = Hero(); var run = new RunState();
            Assert.IsTrue(CurseService.Take(hero, "curse.blood")); Assert.IsFalse(CurseService.Take(hero, "curse.blood"));
            CurseService.Take(hero, "curse.haste");
            Assert.IsTrue(CurseService.RemoveAtShrine(run, 3, hero, "curse.blood"));
            Assert.IsFalse(CurseService.RemoveAtShrine(run, 3, hero, "curse.haste"));
            CollectionAssert.AreEqual(new[] { "curse.haste" }, hero.Curses);
        }

        [Test]
        public void Forge_ReforgeOnce_ForGold()
        {
            var a = new WeaponInstance { DefinitionId = "weapon.a", Damage = 10, AttacksPerSecond = 2f, AttackType = AttackType.Melee, Elements = { Element.Physical } };
            var b = new WeaponInstance { DefinitionId = "weapon.b", Damage = 8, AttacksPerSecond = 4f, AttackType = AttackType.Projectile, Elements = { Element.Fire } };
            var run = new RunState(); var hero = Hero(); hero.Gold = 100; var e = new EconomySpec();
            ForgeService.Fuse(run, 4, a, b, new SeededRandom(1), FusionRules.Default);
            Assert.AreEqual(1, run.FusionsMade);
            Assert.AreEqual(ForgeService.ReforgeResult.Ok, ForgeService.Reforge(run, 4, hero, e, new SeededRandom(2), FusionRules.Default, out var r));
            Assert.AreEqual(50, hero.Gold); Assert.IsTrue(r.Weapon.IsHybrid);
            Assert.AreEqual(ForgeService.ReforgeResult.LimitReached, ForgeService.Reforge(run, 4, hero, e, new SeededRandom(3), FusionRules.Default, out _));
            Assert.AreEqual(ForgeService.ReforgeResult.NoFusionHere, ForgeService.Reforge(run, 5, hero, e, new SeededRandom(3), FusionRules.Default, out _));
        }

        [Test]
        public void BloodCurse_ManaPerKill_Magnet_OrbBonus()
        {
            var m = ModifierService.Build(new[] { new PassiveSpec("p", "Magnet", ("manaOrbBonus", 0.5f)) },
                new[] { new CurseSpec { Bonus = new EffectSpec("ManaPerKill", ("mana", 1f)), Penalty = new EffectSpec("PotionHealMultiplier", ("multiplier", 0.5f)) } });
            var hero = Hero(); hero.Mana = 10;
            var run = RunService.Start(1, hero, Ctx(), m);
            run.OnEnemyKilled(EnemyTier.Normal, m);
            Assert.AreEqual(11, hero.Mana);
            run.PickUpManaOrb(m);
            Assert.AreEqual(17, hero.Mana);                                 // 4 × 1.5 = 6
        }
    }
}

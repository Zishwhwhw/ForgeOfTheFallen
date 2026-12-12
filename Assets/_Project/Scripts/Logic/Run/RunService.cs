using System;
using System.Collections.Generic;
using FotF.Data;
using FotF.Logic.Generation;
using FotF.Logic.Loot;
using FotF.Logic.Passives;
using FotF.State;

namespace FotF.Logic.Run
{
    /// <summary>Всё, что забегу нужно из данных (собирает View/Bridge из SO).</summary>
    public sealed class RunContext
    {
        public IReadOnlyList<FloorSpec> Floors;              // 4 этажа Замка
        public IEnemyInfo Enemies;
        public EconomySpec Economy = new EconomySpec();
        public IReadOnlyList<string> PassiveIds = Array.Empty<string>();
        /// <summary>Сильные пассивки после Голема (решение владельца 13.12: отдельный редкий пул); пусто — обычный пул.</summary>
        public IReadOnlyList<string> BossPassiveIds = Array.Empty<string>();
        public IWeaponPool Weapons;
        /// <summary>Веса редкости оружия [обычное, редкое, эпическое] по индексу этажа.</summary>
        public Func<int, IReadOnlyList<float>> RarityWeights = _ => new[] { 0.6f, 0.3f, 0.1f };
        public Func<string, int> ItemPrice = _ => 0;
        public string BossWeaponId = "weapon.golem_fist";
    }

    public readonly struct RoomEnter
    {
        public readonly bool LockDoors;
        public readonly bool FirstVisit;
        public RoomEnter(bool lockDoors, bool first) { LockDoors = lockDoors; FirstVisit = first; }
    }

    public readonly struct RoomCleared
    {
        public readonly bool SpawnChest, ChestIsMimic, PortalHere;
        /// <summary>Тронный зал: испытание пройдено — id оружия-награды (иначе null).</summary>
        public readonly string RewardWeaponId;
        public RoomCleared(bool chest, bool mimic, bool portal, string rewardWeapon = null) { SpawnChest = chest; ChestIsMimic = mimic; PortalHere = portal; RewardWeaponId = rewardWeapon; }
    }

    public readonly struct KillReward
    {
        public readonly int Gold, ManaOrbs, ManaNow;
        public KillReward(int gold, int orbs, int manaNow) { Gold = gold; ManaOrbs = orbs; ManaNow = manaNow; }
    }

    public sealed class BossReward
    {
        public int Healed;
        public bool GolemFist;
        /// <summary>Выпало «Запасное сердце» (GDD §3.1) — уже в кармане героя.</summary>
        public bool SpareHeart;
        public int Crystals;
        public readonly List<string> PassiveChoice = new List<string>();
    }

    /// <summary>
    /// Забег (GDD §3): этажи 1–4 → босс → итоги. Комната: вошёл → двери заперты → волны → награда → двери открыты.
    /// Портал — после зачистки всех обязательных боевых комнат, прямо в последней зачищенной (п.163).
    /// После этажа — пассивка 1 из 3. Детерминирован от seed (у каждой подсистемы свой поток случайности).
    /// </summary>
    public sealed class RunService
    {
        public const int FloorCount = 4;

        public readonly RunState State;
        public readonly HeroState Hero;
        readonly RunContext _ctx;
        readonly IRandom _loot;

        RunService(RunState s, HeroState hero, RunContext ctx)
        {
            State = s; Hero = hero; _ctx = ctx;
            _loot = new SeededRandom(RandomExtensions.Derive(s.Seed, 1001));
        }

        public static RunService Start(int seed, HeroState hero, RunContext ctx, HeroModifiers mods)
        {
            var s = new RunState { Seed = seed, HeroId = hero.HeroId };
            var run = new RunService(s, hero, ctx);
            run.EnterFloor(0, mods);
            return run;
        }

        public FloorLayout EnterFloor(int index, HeroModifiers mods)
        {
            State.Stage = RunStage.Floor;
            State.FloorIndex = index;
            State.PortalOpen = false; State.PortalRoom = -1;
            State.WeaponsFromChestsThisFloor = 0;
            State.Forges.Clear(); State.Merchants.Clear(); State.OpenedSecretWalls.Clear(); State.UsedRooms.Clear();
            var spec = _ctx.Floors[Math.Min(index, _ctx.Floors.Count - 1)];
            State.Floor = FloorGenerator.Generate(RandomExtensions.Derive(State.Seed, 100 + index), spec, _ctx.Enemies, mods?.MimicChestChance ?? 0f);
            var start = State.Floor.Room(State.Floor.StartRoom);
            start.Status = RoomStatus.Cleared;
            return State.Floor;
        }

        public RoomEnter EnterRoom(int roomId)
        {
            var r = State.Floor.Room(roomId);
            bool first = r.Status == RoomStatus.Unvisited;
            if (first) r.Status = RoomStatus.Visited;
            if (!r.HasFight && r.Status != RoomStatus.Cleared) r.Status = RoomStatus.Cleared;
            if (r.Type == RoomType.Merchant && !State.Merchants.ContainsKey(roomId))
                State.Merchants[roomId] = MerchantService.CreateStock(_ctx.Economy, _ctx.Weapons, _ctx.RarityWeights(State.FloorIndex), _ctx.ItemPrice,
                                                                      new SeededRandom(RandomExtensions.Derive(State.Seed, 2000 + State.FloorIndex * 100 + roomId)));
            return new RoomEnter(r.HasFight && r.Status != RoomStatus.Cleared, first);
        }

        /// <summary>Все волны комнаты убиты.</summary>
        public RoomCleared ClearRoom(int roomId)
        {
            var r = State.Floor.Room(roomId);
            if (r.Status == RoomStatus.Cleared) return new RoomCleared(false, false, false);
            r.Status = RoomStatus.Cleared;
            bool chest = r.Type == RoomType.Combat || r.Type == RoomType.Elite || r.Type == RoomType.MiniBoss;
            bool portal = false;
            if (!State.PortalOpen && AllCombatCleared())
            {
                State.PortalOpen = true; State.PortalRoom = roomId; portal = true;
            }
            string reward = null;
            if (r.Type == RoomType.Landmark && r.HasFight)
            {
                var w = new float[3]; int ri = (int)_ctx.Economy.LandmarkRewardRarity;
                if (ri >= 0 && ri < 3) w[ri] = 1f;
                reward = LootService.PickWeapon(_ctx.Weapons, w, _loot);
            }
            return new RoomCleared(chest, chest && r.ChestIsMimic, portal, reward);
        }

        public bool AllCombatCleared()
        {
            foreach (var r in State.Floor.Rooms) if (r.Type == RoomType.Combat && r.Status != RoomStatus.Cleared) return false;
            return true;
        }

        public KillReward OnEnemyKilled(EnemyTier tier, HeroModifiers m)
        {
            State.Kills++;
            int gold = LootService.EnemyGold(tier, _ctx.Economy, m, _loot);
            int orbs = LootService.ManaOrbs(tier, _ctx.Economy, _loot);
            int manaNow = m?.ManaPerKill ?? 0;           // «Сделка крови»: +1 мана за убийство
            if (manaNow > 0) Combat.Vitals.AddMana(Hero, manaNow);
            return new KillReward(gold, orbs, manaNow);
        }

        public void PickUpGold(int gold) { Hero.Gold += gold; State.GoldCollected += gold; }

        public void PickUpManaOrb(HeroModifiers m) => Combat.Vitals.AddMana(Hero, LootService.ManaPerOrb(_ctx.Economy, m));

        public ChestLoot OpenChest(int roomId, HeroModifiers m)
        {
            var r = State.Floor.Room(roomId);
            r.ChestOpened = true;
            return LootService.RollChest(_ctx.Economy, State, _ctx.Weapons, _ctx.RarityWeights(State.FloorIndex), m, _loot);
        }

        public bool BombSecretWall(int secretRoomId)
        {
            var r = State.Floor.Room(secretRoomId);
            if (r.Type != RoomType.Secret || State.OpenedSecretWalls.Contains(secretRoomId)) return false;
            if (!ItemService.UseBomb(Hero)) return false;
            State.OpenedSecretWalls.Add(secretRoomId);
            return true;
        }

        /// <summary>Секретную стену сломала уже брошенная бомба (бомба списана при броске) — отметить проход открытым.</summary>
        public bool RevealSecret(int secretRoomId)
        {
            var r = State.Floor.Room(secretRoomId);
            return r.Type == RoomType.Secret && State.OpenedSecretWalls.Add(secretRoomId);
        }

        /// <summary>Вошёл в портал: кристаллы за этаж, предложение пассивки 1 из 3.</summary>
        public IReadOnlyList<string> UsePortal()
        {
            if (!State.PortalOpen || State.Stage != RunStage.Floor) return Array.Empty<string>();
            State.CrystalsEarned += _ctx.Economy.CrystalsPerFloorCleared;
            OfferPassives();
            return State.PendingPassiveChoice;
        }

        void OfferPassives(bool boss = false)
        {
            State.PendingPassiveChoice.Clear();
            var pool = boss && _ctx.BossPassiveIds != null && _ctx.BossPassiveIds.Count > 0 ? _ctx.BossPassiveIds : _ctx.PassiveIds;
            State.PendingPassiveChoice.AddRange(LootService.OfferPassives(pool, Hero.Passives, _ctx.Economy.PassiveChoices, _loot));
        }

        /// <summary>Выбор пассивки (или пропуск — null). Затем следующий этаж или босс.</summary>
        public void ChoosePassiveAndAdvance(string passiveId, HeroModifiers modsAfterChoice)
        {
            if (passiveId != null && State.PendingPassiveChoice.Contains(passiveId) && !Hero.Passives.Contains(passiveId)) Hero.Passives.Add(passiveId);
            State.PendingPassiveChoice.Clear();
            if (State.Stage == RunStage.Floor)
            {
                if (State.FloorIndex + 1 < FloorCount) EnterFloor(State.FloorIndex + 1, modsAfterChoice);
                else State.Stage = RunStage.Boss;
            }
        }

        /// <summary>Голем побеждён (GDD §7.7): лечение 50%, сильная пассивка 1 из 3, шанс «Кулака Голема», кристаллы.</summary>
        public BossReward OnBossDefeated()
        {
            var r = new BossReward();
            int heal = (int)Math.Round(Hero.MaxHp * _ctx.Economy.AfterBossHealFraction);
            int before = Hero.Hp;
            Hero.Hp = Math.Min(Hero.MaxHp, Hero.Hp + heal);
            r.Healed = Hero.Hp - before;
            r.GolemFist = _loot.Chance(_ctx.Economy.GolemFistDropChance);
            r.SpareHeart = _loot.Chance(_ctx.Economy.SpareHeartBossChance);
            if (r.SpareHeart) Hero.SpareHearts++;
            r.Crystals = _ctx.Economy.CrystalsBoss;
            State.CrystalsEarned += r.Crystals;
            OfferPassives(boss: true);
            r.PassiveChoice.AddRange(State.PendingPassiveChoice);
            State.Stage = RunStage.Victory;
            return r;
        }

        public void Tick(float dt) { if (State.Stage == RunStage.Floor || State.Stage == RunStage.Boss) State.TimeSeconds += dt; }

        /// <summary>Конец забега: смерть или победа → итоги (кристаллы уходят в мету).</summary>
        public RunSummary End(bool victory)
        {
            bool atBoss = State.Stage == RunStage.Boss || State.Stage == RunStage.Victory;
            State.Stage = victory ? RunStage.Victory : RunStage.Defeat;
            var s = new RunSummary
            {
                Victory = victory,
                FloorReached = atBoss ? FloorCount + 1 : State.FloorIndex + 1,
                Kills = State.Kills, TimeSeconds = State.TimeSeconds, Crystals = State.CrystalsEarned,
            };
            foreach (var w in Hero.Weapons) if (!w.IsEmpty) s.Weapons.Add(w.Instance?.DisplayName ?? w.WeaponId);
            s.Passives.AddRange(Hero.Passives);
            s.Curses.AddRange(Hero.Curses);
            return s;
        }
    }
}

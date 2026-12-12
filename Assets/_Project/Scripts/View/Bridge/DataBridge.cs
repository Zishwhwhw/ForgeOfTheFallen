using System;
using System.Collections.Generic;
using FotF.Data;
using FotF.Logic;
using FotF.Logic.Heroes;
using FotF.Logic.Boss;
using FotF.Logic.Enemies;
using FotF.Logic.Generation;
using FotF.Logic.Loot;
using FotF.Logic.Run;
using FotF.State;

namespace FotF.View.Bridge
{
    /// <summary>
    /// Перевод ScriptableObject (Data) → спецификации Logic (Architecture §2: Logic не видит SO).
    /// Кэширует по id; один экземпляр на сцену (держит RunDirector/GameSession).
    /// </summary>
    public sealed class DataBridge : IEnemyInfo, IWeaponPool
    {
        public readonly GameDatabase Db;
        readonly Dictionary<string, EnemySpec> _enemies = new Dictionary<string, EnemySpec>();
        List<(string id, Rarity rarity)> _droppable;

        public DataBridge(GameDatabase db) { Db = db ? db : throw new ArgumentNullException(nameof(db)); }

        // ── герои ──
        public static HeroSpec Hero(HeroDefinition h) => h == null ? null : new HeroSpec
        {
            Id = h.id, MaxHp = h.maxHp, MaxArmor = h.maxArmor, MaxMana = h.maxMana,
            ArmorRegenDelay = h.armorRegenDelay, ArmorRegenPerSecond = h.armorRegenPerSecond, MoveSpeed = h.moveSpeed,
            DashCharges = h.dashCharges, DashCooldown = h.dashCooldown, DashDuration = h.dashDuration, DashDistance = h.dashDistance,
            DashInvulnerability = h.dashInvulnerability, UltimateCooldown = h.ultimateCooldown,
            StartWeapon = h.startWeapon ? h.startWeapon.id : null, UnlockedFromStart = h.unlockedFromStart,
            Abilities = Abilities(h),
        };

        public static AbilitySpec Abilities(HeroDefinition h)
        {
            var a = new AbilitySpec { DashPushForce = h.dashPushForce, DashPhases = h.dashPhases };
            var s = h.skill; var u = h.ultimate;
            if (s != null)
            {
                Enum.TryParse(s.kind, out a.Skill);
                a.SkillCooldown = s.cooldown; a.BlockSeconds = s.blockSeconds; a.BlockArcDegrees = s.blockArcDegrees;
                a.CounterDamage = s.counterDamage; a.CounterRadius = s.counterRadius; a.CounterKnockback = s.counterKnockback;
                a.ChainDamage = s.chainDamage; a.ChainTargets = s.chainTargets; a.ChainRange = s.chainRange; a.ChainJump = s.chainJump;
                a.ChainShockChance = s.chainShockChance;
            }
            if (u != null)
            {
                Enum.TryParse(u.kind, out a.Ultimate);
                a.BastionSeconds = u.bastionSeconds; a.BastionDamageTaken = u.bastionDamageTaken;
                a.SphereSeconds = u.sphereSeconds; a.SphereSpeed = u.sphereSpeed; a.SphereRadius = u.sphereRadius; a.SphereTickSeconds = u.sphereTickSeconds;
                a.SphereDamage = u.sphereDamage; a.SphereTargets = u.sphereTargets; a.SphereShockChance = u.sphereShockChance;
            }
            return a;
        }

        // ── оружие ──
        public static WeaponInstance Weapon(WeaponDefinition d)
        {
            if (d == null) return null;
            var w = new WeaponInstance
            {
                DefinitionId = d.id, DisplayName = string.IsNullOrEmpty(d.displayName) ? d.id : d.displayName,
                Rarity = d.rarity, Family = d.family, AttackType = d.attackType,
                Damage = d.damage, CritChance = d.critChance, AttacksPerSecond = d.attacksPerSecond, ManaCost = d.manaCost,
                ProjectilesPerShot = d.projectilesPerShot, SpreadDegrees = d.spreadDegrees, ProjectileSpeed = d.projectileSpeed,
                ProjectileLifetime = d.projectileLifetime, StunSeconds = d.stunSeconds,
                MeleeRadius = d.meleeRadius, MeleeArcDegrees = d.meleeArcDegrees, CutsProjectiles = d.cutsProjectiles,
                StatusChance = d.statusChance,
            };
            w.Elements.Add(d.element);
            var sp = Special(d.special);
            if (sp != null) w.Specials.Add(sp);
            return w;
        }

        public static WeaponSpecial Special(SpecialData s)
        {
            if (s == null || s.IsEmpty) return null;
            if (!Enum.TryParse(s.type, out SpecialType type) || type == SpecialType.None) return null;   // поведенческие типы врагов сюда не попадают
            var w = new WeaponSpecial { Type = type };
            if (s.values != null) foreach (var v in s.values) if (v != null && string.IsNullOrEmpty(v.text)) w.Values[v.key] = v.number;
            return w;
        }

        public IReadOnlyList<(string id, Rarity rarity)> Droppable
        {
            get
            {
                if (_droppable != null) return _droppable;
                _droppable = new List<(string, Rarity)>();
                foreach (var w in Db.weapons)
                    if (w != null && w.rarity <= Rarity.Epic) _droppable.Add((w.id, w.rarity));   // легендарный «Кулак Голема» — только с босса
                return _droppable;
            }
        }

        // ── враги ──
        public EnemySpec Enemy(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_enemies.TryGetValue(id, out var cached)) return cached;
            var d = Db.Enemy(id);
            var spec = Enemy(d);
            if (spec != null) _enemies[id] = spec;
            return spec;
        }

        public static EnemySpec Enemy(EnemyDefinition d)
        {
            if (d == null) return null;
            var s = new EnemySpec
            {
                Id = d.id, Tier = d.tier, MaxHp = d.maxHp, AttackDamage = d.attackDamage, WindupSeconds = d.windupSeconds,
                MoveSpeed = d.moveSpeed, AttackRange = d.attackRange, StrikeRadius = d.strikeRadius, StrikeArcDegrees = d.strikeArcDegrees,
                RecoverSeconds = d.recoverSeconds, AggroRange = d.aggroRange, GoldMin = d.goldMin, GoldMax = d.goldMax,
                Behavior = d.special != null && !d.special.IsEmpty ? d.special.type : null,
            };
            if (d.special?.values != null)
                foreach (var v in d.special.values)
                {
                    if (v == null) continue;
                    if (string.IsNullOrEmpty(v.text)) s.Values[v.key] = v.number;
                    else if (v.key == "summon") s.SummonId = v.text;
                }
            // деление слизня: stages[i].count / stages[i].maxHp
            int stages = (int)NamedValues.Get(d.special?.values, "stages.count", 0f);
            for (int i = 0; i < stages; i++)
                s.SplitStages.Add(((int)NamedValues.Get(d.special.values, $"stages[{i}].count", 0f), (int)NamedValues.Get(d.special.values, $"stages[{i}].maxHp", 1f)));
            if (d.parents != null && d.parents.Length == 2 && d.parents[0] && d.parents[1]) s.Parents = new[] { d.parents[0].id, d.parents[1].id };
            return s;
        }

        public EnemyBrainBase Brain(string enemyId) => EnemyBrains.Create(Enemy(enemyId), Enemy);

        int IEnemyInfo.MaxHp(string id) => Enemy(id)?.MaxHp ?? 1;
        (int min, int max) IEnemyInfo.PackSize(string id)
        {
            var e = Enemy(id);
            if (e == null || e.Behavior != "Pack") return (1, 1);
            return ((int)e.Get("packMin", 4), (int)e.Get("packMax", 6));
        }

        // ── статусы, пассивки, проклятия ──
        public StatusRules Statuses()
        {
            var r = new StatusRules();
            foreach (var d in Db.statuses)
            {
                if (d == null) continue;
                var target = r.For(d.element);
                if (target == null) continue;
                target.TickDamage = d.tickDamage; target.TickSeconds = d.tickSeconds; target.DurationSeconds = d.durationSeconds;
                target.SlowFraction = d.slowFraction; target.StunSeconds = d.stunSeconds; target.Stacking = d.stacking;
                target.MaxStacks = d.maxStacks; target.FreezeAtStacks = d.freezeAtStacks; target.FreezeSeconds = d.freezeSeconds; target.BossResist = d.bossResist;
            }
            return r;
        }

        public PassiveSpec Passive(string id)
        {
            var d = Db.Passive(id);
            if (d == null) return null;
            var p = new PassiveSpec { Id = d.id, Effect = new EffectSpec { Effect = d.effect } };
            Fill(p.Effect.Values, d.values);
            return p;
        }

        public CurseSpec Curse(string id)
        {
            var d = Db.Curse(id);
            if (d == null) return null;
            var c = new CurseSpec { Id = d.id, Bonus = new EffectSpec { Effect = d.bonus?.effect }, Penalty = new EffectSpec { Effect = d.penalty?.effect } };
            Fill(c.Bonus.Values, d.bonus?.values); Fill(c.Penalty.Values, d.penalty?.values);
            return c;
        }

        static void Fill(Dictionary<string, float> to, NamedValue[] from)
        {
            if (from == null) return;
            foreach (var v in from) if (v != null && string.IsNullOrEmpty(v.text)) to[v.key] = v.number;
        }

        public List<PassiveSpec> Passives(IEnumerable<string> ids) { var l = new List<PassiveSpec>(); foreach (var id in ids) { var p = Passive(id); if (p != null) l.Add(p); } return l; }
        public List<CurseSpec> Curses(IEnumerable<string> ids) { var l = new List<CurseSpec>(); foreach (var id in ids) { var c = Curse(id); if (c != null) l.Add(c); } return l; }

        public ItemSpec Item(string id) => Item(Db.Item(id));

        public static ItemSpec Item(ConsumableDefinition d)
        {
            return d == null ? null : new ItemSpec { Id = d.id, Heal = d.heal, Mana = d.mana, Price = d.price, AreaDamage = d.areaDamage, BreaksSecretWalls = d.breaksSecretWalls, ReviveHpFraction = d.reviveHpFraction };
        }

        // ── экономика, этажи, забег ──
        public EconomySpec Economy()
        {
            var e = new EconomySpec();
            var c = Db.constants;
            if (c != null)
            {
                e.PriceCommon = c.weaponPrice.Common; e.PriceRare = c.weaponPrice.Rare; e.PriceEpic = c.weaponPrice.Epic; e.PriceFranken = c.weaponPrice.Franken;
                e.SellbackFraction = c.weaponSellbackFraction;
                e.GoldNormalMin = c.gold.normalMin; e.GoldNormalMax = c.gold.normalMax; e.GoldEliteMin = c.gold.eliteMin; e.GoldEliteMax = c.gold.eliteMax;
                e.GoldMiniBoss = c.gold.miniBoss; e.ChestGoldMin = c.gold.chestMin; e.ChestGoldMax = c.gold.chestMax;
                e.ChestGoldOrPotion = c.chestLoot.goldOrPotion; e.ChestWeapon = c.chestLoot.weapon; e.ChestBombOrRare = c.chestLoot.bombOrRare;
                e.MaxWeaponsPerFloor = c.chestLoot.maxWeaponsPerFloor;
                e.AfterBossHealFraction = c.healing.afterBossFraction; e.FountainMaxHpBonus = c.healing.fountainMaxHpBonus;
                e.PotionStockMax = c.healing.potionStockMax;
                e.ContactDamage = c.contact.damage; e.ContactCooldown = c.contact.cooldownSeconds;
                e.MerchantHitsToAnger = c.merchant.hitsToAnger; e.MerchantHitGrace = c.merchant.hitGraceSeconds;
                if (Enum.TryParse<Rarity>(c.landmark.rewardRarity, out var lr)) e.LandmarkRewardRarity = lr;
                e.PassiveChoices = c.passiveChoicesPerFloor; e.CorpseLimit = c.corpseLimitPerFloor;
                e.ManaOrbsNormalMin = c.manaOrbs.normalMin; e.ManaOrbsNormalMax = c.manaOrbs.normalMax; e.ManaOrbsElite = c.manaOrbs.elite; e.ManaOrbsMiniBoss = c.manaOrbs.miniBoss;
                e.ManaPerOrb = c.manaPerOrb; e.MerchantWeaponSlots = c.merchantWeaponSlots;
                e.ReputationDiscountPerPurchase = c.reputationDiscountPerPurchase; e.ReputationDiscountMax = c.reputationDiscountMax;
                e.CrystalsPerFloorCleared = c.crystalsPerFloorCleared;
                e.SpareHeartMerchantChance = c.spareHeart.merchantChance; e.SpareHeartBossChance = c.spareHeart.bossChance;
            }
            if (Db.fusion != null) { e.ReforgeLimit = Db.fusion.reforgeLimit; e.ReforgePrice = Db.fusion.reforgePrice; }
            var boss = Db.bosses.Length > 0 ? Db.bosses[0] : null;
            if (boss != null) { e.CrystalsBoss = boss.reward.crystals; e.GolemFistDropChance = boss.reward.fistDropChance; e.AfterBossHealFraction = boss.reward.healFraction; }
            return e;
        }

        public FloorSpec Floor(FloorDefinition f)
        {
            var s = new FloorSpec
            {
                Id = f.id, Index = f.index, CombatRoomsMin = f.combatRoomsMin, CombatRoomsMax = f.combatRoomsMax, WavesMin = f.wavesMin, WavesMax = f.wavesMax,
                WaveHpBudgetMin = f.waveHpBudgetMin, WaveHpBudgetMax = f.waveHpBudgetMax, ForgeChance = f.forgeChance, MerchantChance = f.merchantChance,
                MiniBossChance = f.miniBossChance, EliteRoomChance = f.eliteRoomChance, TreasureChance = f.treasureChance, FountainChance = f.fountainChance,
                ShrineChance = f.shrineChance, SecretChance = f.secretChance, HelperCageChance = f.helperCageChance, LandmarkChance = f.landmarkChance,
                RoomModifierChance = f.roomModifierChance, MimicChestChance = f.mimicChestChance,
                MiniBossId = f.miniBoss ? f.miniBoss.id : "enemy.captain_of_the_guard",
            };
            foreach (var e in f.enemyPool) if (e) s.EnemyPool.Add(e.id);
            foreach (var e in f.elitePool) if (e) s.ElitePool.Add(e.id);
            return s;
        }

        public RunContext RunContext()
        {
            var floors = new List<FloorSpec>();
            var defs = new List<FloorDefinition>(Db.floors);
            defs.Sort((a, b) => a.index.CompareTo(b.index));
            foreach (var f in defs) if (f) floors.Add(Floor(f));
            var passives = new List<string>();
            var bossPassives = new List<string>();
            foreach (var p in Db.passives) if (p) (p.pool == "boss" ? bossPassives : passives).Add(p.id);
            return new RunContext
            {
                Floors = floors, Enemies = this, Economy = Economy(), PassiveIds = passives, BossPassiveIds = bossPassives, Weapons = this,
                RarityWeights = i =>
                {
                    var f = defs.Find(x => x.index == i);
                    var w = f ? f.weaponRarityWeights : new FloorDefinition.RarityWeights();
                    return new[] { w.Common, w.Rare, w.Epic };
                },
                ItemPrice = id => Db.Item(id) ? Db.Item(id).price : 0,
            };
        }

        public static FotF.Logic.Fusion.FusionRules Fusion(FusionRulesDefinition f) =>
            f ? new FotF.Logic.Fusion.FusionRules(f.dominantWeight, f.jackpotChance, f.floorOfBestParent) : FotF.Logic.Fusion.FusionRules.Default;

        // ── босс ──
        public static BossSpec Boss(BossDefinition d)
        {
            var s = new BossSpec();
            if (d == null) return s;
            s.Id = d.id; s.MaxHp = d.maxHp; s.RageAtHpFraction = d.rageAtHpFraction; s.RageSpeedMultiplier = d.rageSpeedMultiplier;
            foreach (var p in d.phases)
            {
                var ph = new BossPhaseSpec { UntilHpFraction = p.untilHpFraction, MinionCount = p.minions?.count ?? 0, MinionMaxHp = p.minions?.maxHp ?? 0 };
                foreach (var a in p.attacks) ph.Attacks.Add(new BossAttackSpec { Id = a.id, Damage = a.damage, WindupSeconds = a.windupSeconds, Shape = a.shape, Count = Math.Max(1, a.count) });
                s.Phases.Add(ph);
            }
            return s;
        }
    }
}

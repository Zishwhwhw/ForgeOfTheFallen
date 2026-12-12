using System;
using System.Collections.Generic;
using FotF.Data;
using FotF.Logic.Fusion;
using FotF.Logic.Passives;
using FotF.State;

namespace FotF.Logic.Loot
{
    /// <summary>constants.json (GDD §7.9, §7.10, §6.3, мета). Поля без значения в GDD — черновик для плейтеста.</summary>
    public sealed class EconomySpec
    {
        public int PriceCommon = 60, PriceRare = 120, PriceEpic = 220;
        /// <summary>Цена гибрида для скупки — в GDD нет, считаем как эпическое (калибровать).</summary>
        public int PriceFranken = 220;
        public float SellbackFraction = 0.5f;
        public int GoldNormalMin = 1, GoldNormalMax = 3, GoldEliteMin = 8, GoldEliteMax = 12, GoldMiniBoss = 40;
        public int ChestGoldMin = 10, ChestGoldMax = 25;
        public float ChestGoldOrPotion = 0.6f, ChestWeapon = 0.3f, ChestBombOrRare = 0.1f;
        public int MaxWeaponsPerFloor = 2;
        public float AfterBossHealFraction = 0.5f;
        public int FountainMaxHpBonus = 15;
        public int PassiveChoices = 3;
        public int CorpseLimit = 300;

        // калибровать (в GDD нет)
        public int ManaOrbsNormalMin = 1, ManaOrbsNormalMax = 2, ManaOrbsElite = 4, ManaOrbsMiniBoss = 8;
        public int ManaPerOrb = 4;
        public int MerchantWeaponSlots = 2;
        public float ReputationDiscountPerPurchase = 0.05f, ReputationDiscountMax = 0.2f;
        public int ReforgePrice = 50;
        public int ReforgeLimit = 1;
        public int CrystalsPerFloorCleared = 5, CrystalsBoss = 30;
        public float GolemFistDropChance = 0.25f;
        public float SpareHeartMerchantChance = 0.15f, SpareHeartBossChance = 0.25f;

        // решения владельца 13.12
        /// <summary>Зелья копятся в запас (до N), пьются клавишей; при полном запасе — выпиваются сразу.</summary>
        public int PotionStockMax = 3;
        /// <summary>Контактный урон любого врага (калибровать) и пауза между касаниями, с.</summary>
        public int ContactDamage = 5;
        public float ContactCooldown = 0.5f;
        /// <summary>Торговец враждебен с N-го удара; удары чаще grace-окна (дробь) считаются за один.</summary>
        public int MerchantHitsToAnger = 3;
        public float MerchantHitGrace = 0.4f;
        /// <summary>Тронный зал (ориентир): после испытания — оружие этой редкости.</summary>
        public Rarity LandmarkRewardRarity = Rarity.Rare;

        public int WeaponPrice(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return PriceCommon;
                case Rarity.Rare: return PriceRare;
                case Rarity.Epic: return PriceEpic;
                default: return PriceFranken;
            }
        }
    }

    /// <summary>Каталог оружия для лута/торговца: id и редкость.</summary>
    public interface IWeaponPool
    {
        IReadOnlyList<(string id, Rarity rarity)> Droppable { get; }
    }

    public enum ChestKind { Gold, Potion, Weapon, Bomb, Heart }

    public readonly struct ChestLoot
    {
        public readonly ChestKind Kind;
        public readonly int Gold;
        public readonly string ItemId;   // item.* / weapon.*
        public ChestLoot(ChestKind k, int gold, string item) { Kind = k; Gold = gold; ItemId = item; }
    }

    /// <summary>Лут (GDD §7.9): золото и сферы с врагов, сундук после боевой комнаты, предложение пассивок.</summary>
    public static class LootService
    {
        public static readonly string[] ChestPotions = { "item.potion_hp_small", "item.potion_hp_big", "item.potion_mana", "item.potion_mixed" };

        public static int EnemyGold(EnemyTier tier, EconomySpec e, HeroModifiers m, IRandom rng)
        {
            int g;
            switch (tier)
            {
                case EnemyTier.Elite: g = rng.RangeInclusive(e.GoldEliteMin, e.GoldEliteMax); break;
                case EnemyTier.MiniBoss: g = e.GoldMiniBoss; break;
                default: g = rng.RangeInclusive(e.GoldNormalMin, e.GoldNormalMax); break;
            }
            return Scale(g, m);
        }

        public static int ManaOrbs(EnemyTier tier, EconomySpec e, IRandom rng)
        {
            switch (tier)
            {
                case EnemyTier.Elite: return e.ManaOrbsElite;
                case EnemyTier.MiniBoss: return e.ManaOrbsMiniBoss;
                default: return rng.RangeInclusive(e.ManaOrbsNormalMin, e.ManaOrbsNormalMax);
            }
        }

        /// <summary>Мана за сферу («Магнит»: +50%).</summary>
        public static int ManaPerOrb(EconomySpec e, HeroModifiers m) => (int)Math.Round(e.ManaPerOrb * (m?.ManaOrbMultiplier ?? 1f));

        static int Scale(int gold, HeroModifiers m) => (int)Math.Round(gold * (m?.GoldMultiplier ?? 1f));

        /// <summary>Сундук: золото/зелье ~60%, оружие ~30% (не больше 1–2 за этаж), бомба/редкость ~10%.</summary>
        public static ChestLoot RollChest(EconomySpec e, RunState run, IWeaponPool pool, IReadOnlyList<float> rarityWeights, HeroModifiers m, IRandom rng)
        {
            int k = rng.PickWeighted(new[] { e.ChestGoldOrPotion, e.ChestWeapon, e.ChestBombOrRare });
            if (k == 1 && run.WeaponsFromChestsThisFloor < e.MaxWeaponsPerFloor)
            {
                var id = PickWeapon(pool, rarityWeights, rng);
                if (id != null) { run.WeaponsFromChestsThisFloor++; return new ChestLoot(ChestKind.Weapon, 0, id); }
            }
            if (k == 2)
                return rng.Chance(0.5f) ? new ChestLoot(ChestKind.Bomb, 0, "item.bomb") : new ChestLoot(ChestKind.Heart, 0, "item.chest_heart");
            if (rng.Chance(0.5f)) return new ChestLoot(ChestKind.Potion, 0, rng.Pick(ChestPotions));
            return new ChestLoot(ChestKind.Gold, Scale(rng.RangeInclusive(e.ChestGoldMin, e.ChestGoldMax), m), null);
        }

        /// <summary>Оружие по весам редкости этажа [обычное, редкое, эпическое].</summary>
        public static string PickWeapon(IWeaponPool pool, IReadOnlyList<float> rarityWeights, IRandom rng)
        {
            var byRarity = new List<string>[3] { new List<string>(), new List<string>(), new List<string>() };
            foreach (var (id, r) in pool.Droppable)
                if (r == Rarity.Common || r == Rarity.Rare || r == Rarity.Epic) byRarity[(int)r].Add(id);
            var w = new float[3];
            for (int i = 0; i < 3; i++) w[i] = byRarity[i].Count > 0 && rarityWeights != null && i < rarityWeights.Count ? rarityWeights[i] : 0f;
            int pick = rng.PickWeighted(w);
            return pick < 0 ? null : rng.Pick(byRarity[pick]);
        }

        /// <summary>Пассивка 1 из N (GDD §7.2): без повторов и без уже взятых.</summary>
        public static List<string> OfferPassives(IReadOnlyList<string> all, ICollection<string> owned, int count, IRandom rng)
        {
            var free = new List<string>();
            foreach (var id in all) if (!owned.Contains(id)) free.Add(id);
            rng.Shuffle(free);
            if (free.Count > count) free.RemoveRange(count, free.Count - count);
            return free;
        }
    }

    /// <summary>Расходники (GDD §7.9).</summary>
    public static class ItemService
    {
        /// <summary>
        /// Подбор/покупка: бомба — в карман; сердце из сундука — +20 к макс. HP и лечение; зелье — в запас (решение владельца 13.12),
        /// при полном запасе (или potionStockMax 0) — выпивается сразу.
        /// </summary>
        public static void Apply(HeroState hero, ItemSpec item, HeroModifiers m, int potionStockMax = 0)
        {
            if (item.BreaksSecretWalls || item.AreaDamage > 0) { hero.Bombs++; return; }
            if (item.Id == SpareHeartId) { hero.SpareHearts++; return; }
            if (IsPotion(item) && hero.Potions.Count < potionStockMax) { hero.Potions.Add(item.Id); return; }
            if (item.Id == "item.chest_heart")
            {
                hero.MaxHpBonus += item.Heal;
                hero.MaxHp += item.Heal;
                hero.Hp = Math.Min(hero.MaxHp, hero.Hp + item.Heal);
                return;
            }
            Heal(hero, item.Heal, m);
            if (item.Mana > 0) FotF.Logic.Combat.Vitals.AddMana(hero, item.Mana);
        }

        public static bool IsPotion(ItemSpec item) =>
            item != null && item.Id != "item.chest_heart" && item.Id != SpareHeartId && !item.BreaksSecretWalls && item.AreaDamage <= 0 && (item.Heal > 0 || item.Mana > 0);

        /// <summary>Выпить зелье из запаса (клавиша H): самое старое. null — запас пуст или герой мёртв.</summary>
        public static string Drink(HeroState hero, Func<string, ItemSpec> lookup, HeroModifiers m)
        {
            if (hero.IsDead || hero.Potions.Count == 0) return null;
            var id = hero.Potions[0];
            hero.Potions.RemoveAt(0);
            var item = lookup?.Invoke(id);
            if (item == null) return id;
            Heal(hero, item.Heal, m);
            if (item.Mana > 0) FotF.Logic.Combat.Vitals.AddMana(hero, item.Mana);
            return id;
        }

        /// <summary>Лечение зельем: «Берсерк» и «Сделка крови» — вдвое слабее.</summary>
        public static int Heal(HeroState hero, int amount, HeroModifiers m)
        {
            if (amount <= 0 || hero.IsDead) return 0;
            int h = Math.Max(1, (int)Math.Round(amount * (m?.PotionHealMultiplier ?? 1f)));
            int before = hero.Hp;
            hero.Hp = Math.Min(hero.MaxHp, hero.Hp + h);
            return hero.Hp - before;
        }

        public const string SpareHeartId = "item.spare_heart";

        /// <summary>
        /// «Запасное сердце» (GDD §3.1, п.72): срабатывает автоматически при смерти — герой встаёт с долей макс. HP, статусы снимаются.
        /// false — сердца нет, смерть настоящая.
        /// </summary>
        public static bool TryRevive(HeroState hero, float hpFraction)
        {
            if (!hero.IsDead || hero.SpareHearts <= 0) return false;
            hero.SpareHearts--;
            hero.Hp = Math.Max(1, (int)Math.Round(hero.MaxHp * Math.Max(0f, Math.Min(1f, hpFraction))));
            hero.Statuses.Clear();
            return true;
        }

        public static bool UseBomb(HeroState hero)
        {
            if (hero.Bombs <= 0) return false;
            hero.Bombs--;
            return true;
        }
    }

    /// <summary>Торговец (GDD §7.10): оружие + зелья, без пассивок; скидка за репутацию; скупка за 50%.</summary>
    public static class MerchantService
    {
        public static readonly string[] Goods = { "item.potion_hp_small", "item.potion_hp_big", "item.potion_mana", "item.potion_mixed", "item.bomb" };

        public static MerchantState CreateStock(EconomySpec e, IWeaponPool pool, IReadOnlyList<float> rarityWeights, Func<string, int> itemPrice, IRandom rng)
        {
            var m = new MerchantState();
            var taken = new HashSet<string>();
            for (int i = 0; i < e.MerchantWeaponSlots; i++)
            {
                string id = null;
                for (int t = 0; t < 8 && (id == null || taken.Contains(id)); t++) id = LootService.PickWeapon(pool, rarityWeights, rng);
                if (id == null || !taken.Add(id)) continue;
                Rarity r = Rarity.Common;
                foreach (var (wid, wr) in pool.Droppable) if (wid == id) r = wr;
                m.Stock.Add(new ShopSlot { ItemId = id, IsWeapon = true, BasePrice = e.WeaponPrice(r) });
            }
            foreach (var g in Goods) m.Stock.Add(new ShopSlot { ItemId = g, BasePrice = itemPrice(g) });
            // «Запасное сердце» — редкий товар, не гарантирован (GDD §3.1)
            if (rng.Chance(e.SpareHeartMerchantChance)) m.Stock.Add(new ShopSlot { ItemId = ItemService.SpareHeartId, BasePrice = itemPrice(ItemService.SpareHeartId) });
            return m;
        }

        public static float Discount(EconomySpec e, int reputation) => Math.Min(e.ReputationDiscountMax, reputation * e.ReputationDiscountPerPurchase);

        /// <summary>Цена с «Жадностью» (+20%) и скидкой за репутацию.</summary>
        public static int Price(int basePrice, EconomySpec e, int reputation, HeroModifiers m) =>
            Math.Max(1, (int)Math.Round(basePrice * (m?.PriceMultiplier ?? 1f) * (1f - Discount(e, reputation))));

        public enum BuyResult { Ok, NotEnoughGold, SoldOut, Hostile }

        public enum HitResult { Ignored, Warning, Angered }

        /// <summary>
        /// Удар героя по торговцу (решение владельца 13.12): первые N−1 — предупреждение, N-й — враждебен (Капитан).
        /// Удары внутри grace-окна от предыдущего засчитанного не считаются (дробь, цепь — один удар).
        /// </summary>
        public static HitResult Hit(MerchantState shop, EconomySpec e, float now)
        {
            if (shop.Hostile) return HitResult.Ignored;
            if (shop.Hits > 0 && now - shop.LastHitTime < e.MerchantHitGrace) return HitResult.Ignored;
            shop.Hits++; shop.LastHitTime = now;
            if (shop.Hits < Math.Max(1, e.MerchantHitsToAnger)) return HitResult.Warning;
            shop.Hostile = true;
            return HitResult.Angered;
        }

        public static BuyResult Buy(RunState run, MerchantState shop, ShopSlot slot, HeroState hero, EconomySpec e, HeroModifiers m)
        {
            if (shop.Hostile) return BuyResult.Hostile;
            if (slot.Sold) return BuyResult.SoldOut;
            int price = Price(slot.BasePrice, e, run.MerchantReputation, m);
            if (hero.Gold < price) return BuyResult.NotEnoughGold;
            hero.Gold -= price;
            if (slot.IsWeapon) slot.Sold = true;          // оружие — штучно, зелья — сколько угодно
            run.MerchantReputation++;
            return BuyResult.Ok;
        }

        /// <summary>Скупка оружия за 50% цены (стартовое тоже можно).</summary>
        public static int Sell(WeaponInstance w, HeroState hero, EconomySpec e)
        {
            int g = (int)Math.Round(e.WeaponPrice(w.Rarity) * e.SellbackFraction);
            hero.Gold += g;
            return g;
        }
    }

    public enum FountainChoice { FullHeal, MaxHp }

    /// <summary>Комната-фонтан (GDD §7.9): полное лечение ИЛИ +15 макс. HP. Один раз.</summary>
    public static class FountainService
    {
        public static bool Use(RunState run, int roomId, HeroState hero, FountainChoice choice, EconomySpec e)
        {
            if (!run.UsedRooms.Add(roomId)) return false;
            if (choice == FountainChoice.FullHeal) hero.Hp = hero.MaxHp;
            else { hero.MaxHpBonus += e.FountainMaxHpBonus; hero.MaxHp += e.FountainMaxHpBonus; hero.Hp += e.FountainMaxHpBonus; }
            return true;
        }
    }

    /// <summary>Проклятия-сделки (GDD §7.8) и святилище: снимает одно проклятие бесплатно, забирая и его плюс.</summary>
    public static class CurseService
    {
        public static bool Take(HeroState hero, string curseId)
        {
            if (string.IsNullOrEmpty(curseId) || hero.Curses.Contains(curseId)) return false;
            hero.Curses.Add(curseId);
            return true;
        }

        public static bool RemoveAtShrine(RunState run, int roomId, HeroState hero, string curseId)
        {
            if (run.UsedRooms.Contains(roomId) || !hero.Curses.Remove(curseId)) return false;
            run.UsedRooms.Add(roomId);
            return true;
        }
    }

    /// <summary>Кузница (GDD §6): сплав без меню, перековка за золото 1 раз.</summary>
    public static class ForgeService
    {
        public static FusionResult Fuse(RunState run, int roomId, WeaponInstance a, WeaponInstance b, IRandom rng, in FusionRules rules)
        {
            var r = FusionService.Fuse(a, b, rng, rules);
            if (!run.Forges.TryGetValue(roomId, out var f)) run.Forges[roomId] = f = new ForgeState();
            f.ParentA = a.Clone(); f.ParentB = b.Clone(); f.LastResult = r.Weapon; f.Reforges = 0;
            run.FusionsMade++;
            return r;
        }

        public enum ReforgeResult { Ok, NoFusionHere, LimitReached, NotEnoughGold }

        /// <summary>Перековка: те же родители, новый бросок доминанты/джекпота. Гибрид на полу заменяется новым.</summary>
        public static ReforgeResult Reforge(RunState run, int roomId, HeroState hero, EconomySpec e, IRandom rng, in FusionRules rules, out FusionResult result)
        {
            result = default;
            if (!run.Forges.TryGetValue(roomId, out var f) || f.ParentA == null) return ReforgeResult.NoFusionHere;
            if (f.Reforges >= e.ReforgeLimit) return ReforgeResult.LimitReached;
            if (hero.Gold < e.ReforgePrice) return ReforgeResult.NotEnoughGold;
            hero.Gold -= e.ReforgePrice;
            f.Reforges++;
            result = FusionService.Fuse(f.ParentA, f.ParentB, rng, rules);
            f.LastResult = result.Weapon;
            return ReforgeResult.Ok;
        }
    }
}

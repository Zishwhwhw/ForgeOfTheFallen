using System.Collections.Generic;

namespace FotF.State
{
    /// <summary>Кузница на этаже (GDD §6.3): родители последнего сплава и перековка (1 раз за золото).</summary>
    public sealed class ForgeState
    {
        public WeaponInstance ParentA, ParentB;
        public WeaponInstance LastResult;
        public int Reforges;
    }

    /// <summary>Товар торговца.</summary>
    public sealed class ShopSlot
    {
        public string ItemId;            // item.* или weapon.*
        public bool IsWeapon;
        public int BasePrice;
        public bool Sold;
    }

    public sealed class MerchantState
    {
        public readonly List<ShopSlot> Stock = new List<ShopSlot>();
        public bool Hostile;             // напал на торговца → бой с мини-боссом (GDD §7.10)
        public int Hits;                 // засчитанные удары (враждебен с MerchantHitsToAnger-го)
        public float LastHitTime;
    }

    public enum RunStage { Floor, Boss, Victory, Defeat }

    /// <summary>Состояние забега (GDD §3). В срезе не сохраняется между сессиями (сейв между этажами — 1.0).</summary>
    public sealed class RunState
    {
        public int Seed;
        public string HeroId;
        public RunStage Stage = RunStage.Floor;
        public int FloorIndex;                      // 0..3
        public FloorLayout Floor;

        public bool PortalOpen;
        public int PortalRoom = -1;
        public int WeaponsFromChestsThisFloor;
        public readonly Dictionary<int, ForgeState> Forges = new Dictionary<int, ForgeState>();
        public readonly Dictionary<int, MerchantState> Merchants = new Dictionary<int, MerchantState>();
        public readonly HashSet<int> OpenedSecretWalls = new HashSet<int>();
        public readonly HashSet<int> UsedRooms = new HashSet<int>();   // фонтан, святилище, клетка — разовые
        /// <summary>Репутация у торговца в забеге (скидка, GDD §7.10).</summary>
        public int MerchantReputation;

        /// <summary>Ожидающий выбор пассивки 1 из N (после этажа/босса).</summary>
        public readonly List<string> PendingPassiveChoice = new List<string>();

        // статистика для экрана итогов (GDD §3.1)
        public int Kills;
        public float TimeSeconds;
        public int GoldCollected;
        public int CrystalsEarned;
        public int FusionsMade;
    }

    /// <summary>Экран итогов: этаж, убийства, время, билд, кристаллы (GDD §3.1, п.71).</summary>
    public sealed class RunSummary
    {
        public bool Victory;
        public int FloorReached;                    // 1..4, 5 — босс
        public int Kills;
        public float TimeSeconds;
        public int Crystals;
        public readonly List<string> Weapons = new List<string>();
        public readonly List<string> Passives = new List<string>();
        public readonly List<string> Curses = new List<string>();
    }
}

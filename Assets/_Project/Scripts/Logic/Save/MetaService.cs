using System;
using FotF.Logic.Fusion;
using FotF.State;

namespace FotF.Logic.Save
{
    /// <summary>Мета между забегами (GDD §9.1, §9.3): кристаллы, открытие героев, дневник сплавов, статистика.</summary>
    public static class MetaService
    {
        public static void OnRunStarted(ProfileState p, string heroId) { p.RunsStarted++; p.LastHeroId = heroId; }

        /// <summary>Итоги забега → кристаллы и статистика.</summary>
        public static void ApplyRunSummary(ProfileState p, RunSummary s)
        {
            p.Crystals += Math.Max(0, s.Crystals);
            p.TotalKills += s.Kills;
            p.BestFloor = Math.Max(p.BestFloor, s.FloorReached);
            if (s.Victory) p.Victories++;
        }

        public static bool IsUnlocked(ProfileState p, string heroId) => p.UnlockedHeroes.Contains(heroId);

        /// <summary>Открыть героя за кристаллы (Маг, GDD §4.2).</summary>
        public static bool TryUnlock(ProfileState p, string heroId, int price)
        {
            if (IsUnlocked(p, heroId) || p.Crystals < price) return false;
            p.Crystals -= price;
            p.UnlockedHeroes.Add(heroId);
            return true;
        }

        /// <summary>Отметить базовое оружие как увиденное (стенд полигона). Для гибрида — оба родителя. true — новое.</summary>
        public static bool SeeWeapon(ProfileState p, WeaponInstance w)
        {
            if (w == null) return false;
            if (!w.IsHybrid) return See(p, w.DefinitionId);
            bool a = See(p, w.ParentA), b = See(p, w.ParentB);
            return a || b;
        }

        static bool See(ProfileState p, string id)
        {
            if (string.IsNullOrEmpty(id) || p.SeenWeapons.Contains(id)) return false;
            p.SeenWeapons.Add(id);
            return true;
        }

        static (string a, string b) Key(string x, string y) => string.CompareOrdinal(x, y) <= 0 ? (x, y) : (y, x);

        /// <summary>Записать сплав в дневник (пара без учёта порядка).</summary>
        public static FusionJournalEntry Record(ProfileState p, string parentA, string parentB, Dominance d, bool jackpot, string name)
        {
            var e = Find(p, parentA, parentB);
            if (e == null)
            {
                var (a, b) = Key(parentA, parentB);
                e = new FusionJournalEntry { ParentA = a, ParentB = b };
                p.FusionJournal.Add(e);
            }
            // доминанту храним относительно отсортированной пары, чтобы «A» значило одно и то же
            string dom = d == Dominance.Middle ? "Middle" : ((d == Dominance.A) == (string.CompareOrdinal(parentA, parentB) <= 0) ? "A" : "B");
            if (!e.SeenDominances.Contains(dom)) e.SeenDominances.Add(dom);
            e.JackpotSeen |= jackpot;
            e.Times++;
            e.LastName = name;
            p.FusionsMade++;
            return e;
        }

        /// <summary>«Повторная пара показывает, что может выйти» (GDD §6.3): запись дневника или null, если пара новая.</summary>
        public static FusionJournalEntry Find(ProfileState p, string parentA, string parentB)
        {
            var (a, b) = Key(parentA, parentB);
            foreach (var e in p.FusionJournal) if (e.ParentA == a && e.ParentB == b) return e;
            return null;
        }
    }
}

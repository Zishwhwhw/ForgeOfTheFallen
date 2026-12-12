using System;
using System.Collections.Generic;
using FotF.Logic.Fusion;
using FotF.State;

namespace FotF.Logic.Hub
{
    /// <summary>Строка стенда полигона: базовое оружие или гибрид из дневника с той доминантой, что уже выходила.</summary>
    public readonly struct RangeEntry
    {
        public readonly string WeaponId;            // базовое оружие; для гибрида — null
        public readonly string ParentA, ParentB;    // гибрид: пара как в дневнике (отсортирована)
        public readonly Dominance Dominance;
        public readonly bool Jackpot;
        public bool IsHybrid => WeaponId == null;

        public RangeEntry(string weaponId) { WeaponId = weaponId; ParentA = ParentB = null; Dominance = Dominance.Middle; Jackpot = false; }
        public RangeEntry(string a, string b, Dominance d, bool jackpot) { WeaponId = null; ParentA = a; ParentB = b; Dominance = d; Jackpot = jackpot; }
    }

    /// <summary>
    /// Полигон сплавов в убежище (GDD §9.1, п.168): «манекены + стенд с увиденным оружием и гибридами из дневника».
    /// Порядок: базовое оружие в порядке каталога, затем пары дневника в порядке записи, доминанты A → B → середина, джекпот последним.
    /// </summary>
    public static class FusionRange
    {
        public static List<RangeEntry> Build(ProfileState p, IReadOnlyList<string> catalogOrder)
        {
            var list = new List<RangeEntry>();
            if (p == null) return list;
            var seen = new HashSet<string>(p.SeenWeapons);
            if (catalogOrder != null) foreach (var id in catalogOrder) if (seen.Remove(id)) list.Add(new RangeEntry(id));
            foreach (var id in p.SeenWeapons) if (seen.Contains(id)) list.Add(new RangeEntry(id));    // нет в каталоге — в конец
            foreach (var e in p.FusionJournal)
            {
                foreach (var dom in new[] { "A", "B", "Middle" })
                    if (e.SeenDominances.Contains(dom))
                        list.Add(new RangeEntry(e.ParentA, e.ParentB, (Dominance)Enum.Parse(typeof(Dominance), dom), false));
                if (e.JackpotSeen) list.Add(new RangeEntry(e.ParentA, e.ParentB, Dominance.Middle, true));
            }
            return list;
        }

        /// <summary>Экземпляр для выдачи с полигона. weapon — фабрика базового оружия по id (DataBridge).</summary>
        public static WeaponInstance Make(in RangeEntry e, Func<string, WeaponInstance> weapon, in FusionRules rules)
        {
            if (!e.IsHybrid) return weapon(e.WeaponId);
            var a = weapon(e.ParentA); var b = weapon(e.ParentB);
            if (a == null || b == null) return null;
            return FusionService.Build(a, b, e.Dominance, e.Jackpot, rules).Weapon;
        }
    }
}

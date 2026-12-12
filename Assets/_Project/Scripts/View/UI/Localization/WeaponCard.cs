using System.Text;
using FotF.Data;
using FotF.State;
using FotF.Utils.Localization;

namespace FotF.View.UI.Localization
{
    /// <summary>
    /// Карточка оружия при подходе (GDD §5.1, п.79): редкость, урон, мана, элемент, стрелки ↑↓ сравнения с оружием в руках;
    /// у сплавов — «родители: A + B» (строка подсказки).
    /// </summary>
    public static class WeaponCard
    {
        public static string Text(WeaponInstance w, WeaponInstance current)
        {
            if (w == null) return "";
            var sb = new StringBuilder();
            sb.Append(RarityTag(w.Rarity)).Append(Loc.T("rarity." + w.Rarity)).Append("</color>");
            if (w.IsJackpot) sb.Append(" ★");
            int dmg = w.Damage * System.Math.Max(1, w.ProjectilesPerShot);
            int curDmg = current == null ? -1 : current.Damage * System.Math.Max(1, current.ProjectilesPerShot);
            sb.Append(" · ").Append(Loc.T("card.damage", w.ProjectilesPerShot > 1 ? $"{w.Damage}×{w.ProjectilesPerShot}" : w.Damage.ToString()))
              .Append(Arrow(dmg, curDmg, false));
            sb.Append(" · ").Append(Loc.T("card.mana", w.ManaCost)).Append(Arrow(w.ManaCost, current == null ? -1 : current.ManaCost, true));
            foreach (var e in w.Elements)
                if (e != Element.Physical) sb.Append(" · ").Append(Loc.T("element." + e));
            return sb.ToString();
        }

        /// <summary>↑ лучше, ↓ хуже, пусто — равно или не с чем сравнивать.</summary>
        static string Arrow(int value, int current, bool lowerIsBetter)
        {
            if (current < 0 || value == current) return "";
            bool better = lowerIsBetter ? value < current : value > current;
            return better ? " <color=#63c74d>↑</color>" : " <color=#e43b44>↓</color>";
        }

        /// <summary>Цвета редкости (GDD §5.2) из палитры Endesga 32.</summary>
        static string RarityTag(Rarity r)
        {
            switch (r)
            {
                case Rarity.Rare: return "<color=#0099db>";
                case Rarity.Epic: return "<color=#b55088>";
                case Rarity.Legendary: return "<color=#feae34>";
                case Rarity.Franken: return "<color=#f77622>";
                default: return "<color=#ffffff>";
            }
        }
    }
}

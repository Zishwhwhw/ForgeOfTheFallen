using FotF.State;
using FotF.Utils.Localization;

namespace FotF.View.UI.Localization
{
    /// <summary>Отображаемые имена контента на текущем языке (ключ «&lt;id&gt;.name»).</summary>
    public static class Names
    {
        public static string Of(string id, string fallback = null) => string.IsNullOrEmpty(id) ? fallback ?? "" : Loc.Name(id, fallback);

        /// <summary>Обычное оружие — имя определения; гибрид — «база + деталь» (как в FusionService, но на текущем языке).</summary>
        public static string Weapon(WeaponInstance w)
        {
            if (w == null) return "";
            if (!w.IsHybrid) return Of(w.DefinitionId, w.DisplayName);
            return Of(w.DefinitionId) + " + " + Of(w.DetailId);
        }
    }
}

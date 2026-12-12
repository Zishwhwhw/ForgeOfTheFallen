using System.Collections.Generic;
using FotF.Data;
using FotF.Logic.Save;
using FotF.Utils.Localization;
using UnityEngine;

namespace FotF.View.UI.Localization
{
    /// <summary>Загрузка таблиц текстов из GameDatabase.localization в Loc и выбор языка из настроек (GDD §10.4).</summary>
    public static class LocTables
    {
        static bool _loaded;

        public static void Ensure(GameDatabase db)
        {
            if (_loaded || db == null || db.localization == null || db.localization.Length == 0) return;
            foreach (var asset in db.localization)
            {
                if (asset == null) continue;
                if (!(MiniJson.Parse(asset.text) is Dictionary<string, object> root) ||
                    !(root.TryGetValue("lang", out var l) && l is string lang) ||
                    !(root.TryGetValue("strings", out var s) && s is Dictionary<string, object> strings))
                {
                    Debug.LogError($"[Loc] таблица {asset.name}: ожидалось {{\"lang\":..,\"strings\":{{..}}}}");
                    continue;
                }
                var pairs = new List<KeyValuePair<string, string>>(strings.Count);
                foreach (var kv in strings) if (kv.Value is string text) pairs.Add(new KeyValuePair<string, string>(kv.Key, text));
                Loc.Load(lang, pairs);
            }
            Loc.OnMissing = key => Debug.LogWarning("[Loc] нет текста для ключа " + key);
            _loaded = true;
            Loc.SetLanguage(FotF.View.Run.GameSession.Settings.Language);
        }
    }
}

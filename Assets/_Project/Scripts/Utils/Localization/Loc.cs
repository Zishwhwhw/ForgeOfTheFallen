using System;
using System.Collections.Generic;

namespace FotF.Utils.Localization
{
    /// <summary>
    /// Тексты по ключам (GDD §10.4, E1). Источник — Assets/_Project/Localization/&lt;lang&gt;.json {"lang":..,"strings":{key:text}};
    /// разбор JSON делает вызывающий (View: LocTables), сюда приходят готовые пары.
    /// Нет ключа в текущем языке → русский → сам ключ (видно в игре, ловится тестом). Подстановки — {0}, {1}…
    /// </summary>
    public static class Loc
    {
        public static readonly string[] Languages = { "ru", "en", "pl" };
        public const string Fallback = "ru";

        static readonly Dictionary<string, Dictionary<string, string>> Tables = new Dictionary<string, Dictionary<string, string>>();
        static readonly HashSet<string> MissingReported = new HashSet<string>();

        public static string Language { get; private set; } = Fallback;
        public static event Action Changed;
        /// <summary>Сообщение о ненайденном ключе (View пишет в Console один раз на ключ).</summary>
        public static Action<string> OnMissing;

        /// <summary>Загрузить (заменить) таблицу языка.</summary>
        public static void Load(string lang, IEnumerable<KeyValuePair<string, string>> strings)
        {
            if (string.IsNullOrEmpty(lang)) throw new ArgumentException("пустой язык", nameof(lang));
            var table = new Dictionary<string, string>();
            if (strings != null) foreach (var kv in strings) if (kv.Key != null && kv.Value != null) table[kv.Key] = kv.Value;
            Tables[lang] = table;
            // Таблица текущего языка заменилась: надписи, включённые раньше загрузки (LocalizedText.OnEnable до LocTables.Ensure в Start),
            // иначе остались бы ключами — SetLanguage на тот же язык событие не шлёт.
            if (lang == Language) Changed?.Invoke();
        }

        public static void Clear() { Tables.Clear(); MissingReported.Clear(); Language = Fallback; }

        public static bool Has(string lang) => Tables.ContainsKey(lang);
        public static IEnumerable<string> Keys(string lang) => Tables.TryGetValue(lang, out var t) ? t.Keys : (IEnumerable<string>)Array.Empty<string>();

        public static void SetLanguage(string lang)
        {
            if (string.IsNullOrEmpty(lang) || Array.IndexOf(Languages, lang) < 0) lang = Fallback;
            if (Language == lang) return;
            Language = lang;
            Changed?.Invoke();
        }

        /// <summary>Следующий язык по кругу (кнопка в настройках).</summary>
        public static string Next(string lang)
        {
            int i = Array.IndexOf(Languages, lang);
            return Languages[(i + 1 + Languages.Length) % Languages.Length];
        }

        public static bool TryGet(string key, out string text)
        {
            text = null;
            if (string.IsNullOrEmpty(key)) return false;
            if (Tables.TryGetValue(Language, out var t) && t.TryGetValue(key, out text)) return true;
            return Tables.TryGetValue(Fallback, out var f) && f.TryGetValue(key, out text);
        }

        public static string T(string key)
        {
            if (TryGet(key, out var text)) return text;
            if (key != null && MissingReported.Add(key)) OnMissing?.Invoke(key);
            return key ?? "";
        }

        public static string T(string key, params object[] args)
        {
            var f = T(key);
            if (args == null || args.Length == 0) return f;
            try { return string.Format(f, args); }
            catch (FormatException) { return f; }
        }

        /// <summary>Имя контента по id: weapon.nailgun → weapon.nailgun.name; если перевода нет — запасной текст.</summary>
        public static string Name(string id, string fallback = null) =>
            TryGet(id + ".name", out var text) ? text : string.IsNullOrEmpty(fallback) ? id : fallback;
    }
}

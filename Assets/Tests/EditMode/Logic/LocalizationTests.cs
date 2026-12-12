using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FotF.Logic.Save;
using FotF.Utils.Localization;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    /// <summary>Тексты RU/EN/PL (GDD §2.2, §10.4): одинаковые ключи, одинаковые подстановки, имена всего контента.</summary>
    public class LocalizationTests
    {
        static string Root()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), Path.GetDirectoryName(typeof(LocalizationTests).Assembly.Location) })
                for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                    if (Directory.Exists(Path.Combine(d.FullName, "Assets", "_Project", "Localization"))) return d.FullName;
            Assert.Fail("не найдена папка Assets/_Project/Localization");
            return null;
        }

        static Dictionary<string, string> Table(string lang)
        {
            var path = Path.Combine(Root(), "Assets", "_Project", "Localization", lang + ".json");
            Assert.True(File.Exists(path), "нет таблицы " + path);
            var root = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(path));
            Assert.AreEqual(lang, root["lang"], "поле lang в " + path);
            return ((Dictionary<string, object>)root["strings"]).ToDictionary(kv => kv.Key, kv => (string)kv.Value);
        }

        static readonly Regex Placeholder = new Regex(@"\{(\d+)[^}]*\}");
        static string Holes(string s) => string.Join(",", Placeholder.Matches(s).Cast<Match>().Select(m => m.Groups[1].Value).Distinct().OrderBy(x => x));

        [Test]
        public void LoadingCurrentLanguage_RaisesChanged()
        {
            Loc.Clear();
            int fired = 0;
            System.Action h = () => fired++;
            Loc.Changed += h;
            try
            {
                Loc.Load(Loc.Language, new[] { new KeyValuePair<string, string>("k", "v") });
                Assert.AreEqual(1, fired, "надписи, включённые до загрузки таблиц, должны обновиться");
                Loc.Load("zz", new[] { new KeyValuePair<string, string>("k", "v") });
                Assert.AreEqual(1, fired, "таблица другого языка — без события");
            }
            finally { Loc.Changed -= h; Loc.Clear(); }
        }

        [Test]
        public void AllLanguages_HaveSameKeysAndPlaceholders()
        {
            var ru = Table("ru");
            foreach (var lang in Loc.Languages.Where(l => l != "ru"))
            {
                var t = Table(lang);
                CollectionAssert.AreEquivalent(ru.Keys, t.Keys, lang + ": ключи не совпадают с ru");
                foreach (var kv in ru)
                    Assert.AreEqual(Holes(kv.Value), Holes(t[kv.Key]), $"{lang}: подстановки в «{kv.Key}»");
                foreach (var kv in t) Assert.IsNotEmpty(kv.Value.Trim(), $"{lang}: пустой текст «{kv.Key}»");
            }
        }

        [Test]
        public void EveryBalanceNameKey_IsTranslated()
        {
            var ru = Table("ru");
            var dir = Path.Combine(Root(), "Assets", "_Project", "Data", "Balance");
            var missing = new List<string>();
            foreach (var file in Directory.GetFiles(dir, "*.json"))
            {
                var root = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(file));
                if (!(root.TryGetValue("items", out var items) && items is List<object> list)) continue;
                foreach (var o in list)
                    if (o is Dictionary<string, object> it && it.TryGetValue("nameKey", out var k) && k is string key && !ru.ContainsKey(key))
                        missing.Add(Path.GetFileName(file) + ": " + key);
            }
            CollectionAssert.IsEmpty(missing, "нет перевода для nameKey");
        }

        [Test]
        public void Lookup_FallsBackToRussian_ThenKey()
        {
            Loc.Clear();
            Loc.Load("ru", new Dictionary<string, string> { ["a"] = "А", ["b"] = "Б {0}" });
            Loc.Load("en", new Dictionary<string, string> { ["a"] = "A" });
            string missing = null;
            Loc.OnMissing = k => missing = k;
            Loc.SetLanguage("en");
            Assert.AreEqual("A", Loc.T("a"));
            Assert.AreEqual("Б 5", Loc.T("b", 5));
            Assert.AreEqual("nope", Loc.T("nope"));
            Assert.AreEqual("nope", missing);
            Assert.AreEqual("Меч", Loc.Name("weapon.x", "Меч"));
            Loc.SetLanguage("xx");
            Assert.AreEqual("ru", Loc.Language);
            Assert.AreEqual("en", Loc.Next("ru"));
            Assert.AreEqual("ru", Loc.Next("pl"));
            Loc.OnMissing = null;
            Loc.Clear();
        }

        [Test]
        public void BrokenFormat_DoesNotThrow()
        {
            Loc.Clear();
            Loc.Load("ru", new Dictionary<string, string> { ["x"] = "Плохо {1" });
            Assert.AreEqual("Плохо {1", Loc.T("x", 1));
            Loc.Clear();
        }
    }
}

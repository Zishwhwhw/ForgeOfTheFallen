using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using FotF.Logic.Fusion;
using FotF.Logic.Save;
using FotF.State;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    public class SaveTests
    {
        sealed class MemFiles : ISaveFiles
        {
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
            public bool FailNextMove;
            public bool Exists(string p) => Files.ContainsKey(p);
            public string Read(string p) => Files.TryGetValue(p, out var t) ? t : throw new IOException("нет файла " + p);
            public void Write(string p, string t) => Files[p] = t;
            public void Copy(string a, string b) => Files[b] = Files[a];
            public void Move(string a, string b) { if (FailNextMove) { FailNextMove = false; throw new IOException("сбой диска"); } Files[b] = Files[a]; Files.Remove(a); }
            public void Delete(string p) => Files.Remove(p);
        }

        [Test]
        public void MiniJson_RoundTrip()
        {
            var tree = new Dictionary<string, object> { ["a"] = 1, ["b"] = "x\"y\nz", ["c"] = new List<object> { true, false, null, 2.5 }, ["d"] = new Dictionary<string, object>() };
            var back = (Dictionary<string, object>)MiniJson.Parse(MiniJson.Write(tree));
            Assert.AreEqual(1.0, back["a"]); Assert.AreEqual("x\"y\nz", back["b"]);
            CollectionAssert.AreEqual(new object[] { true, false, null, 2.5 }, (List<object>)back["c"]);
            Assert.Throws<FormatException>(() => MiniJson.Parse("{\"a\": }"));
        }

        [Test]
        public void Profile_RoundTrip_AndMissingFieldsGetDefaults()
        {
            var p = new ProfileState { Crystals = 42, TotalKills = 7 };
            p.UnlockedHeroes.Add("hero.mage");
            MetaService.Record(p, "weapon.nailgun", "weapon.eternal_sword", Dominance.A, false, "Гвоздомеч");
            var fs = new MemFiles(); var store = new SaveStore(fs);
            store.SaveProfile("profile.json", p);
            var r = store.LoadProfile("profile.json");
            Assert.AreEqual(LoadSource.Main, r.Source);
            Assert.AreEqual(42, r.Value.Crystals); CollectionAssert.Contains(r.Value.UnlockedHeroes, "hero.mage");
            Assert.AreEqual(1, r.Value.FusionJournal.Count);

            fs.Files["old.json"] = "{\"saveVersion\": 1, \"crystals\": 5}";
            var old = store.LoadProfile("old.json").Value;
            Assert.AreEqual(5, old.Crystals); CollectionAssert.AreEqual(new[] { "hero.knight" }, old.UnlockedHeroes);
        }

        [Test]
        public void Corrupt_FallsBackToBak_ThenFresh()
        {
            var fs = new MemFiles(); var store = new SaveStore(fs);
            store.SaveProfile("p.json", new ProfileState { Crystals = 1 });
            store.SaveProfile("p.json", new ProfileState { Crystals = 2 });
            Assert.AreEqual(1, store.LoadProfile("p.json.bak").Value.Crystals, ".bak — предыдущая версия");
            fs.Files["p.json"] = "{ битый";
            var r = store.LoadProfile("p.json");
            Assert.AreEqual(LoadSource.Backup, r.Source); Assert.AreEqual(1, r.Value.Crystals); Assert.IsTrue(r.Recovered);
            fs.Files["p.json.bak"] = "[]";
            var r2 = store.LoadProfile("p.json");
            Assert.AreEqual(LoadSource.Fresh, r2.Source); Assert.IsTrue(r2.Recovered);
        }

        [Test]
        public void FailedWrite_KeepsPreviousFile()
        {
            var fs = new MemFiles(); var store = new SaveStore(fs);
            store.SaveProfile("p.json", new ProfileState { Crystals = 10 });
            fs.FailNextMove = true;
            Assert.Throws<IOException>(() => store.SaveProfile("p.json", new ProfileState { Crystals = 99 }));
            Assert.AreEqual(10, store.LoadProfile("p.json").Value.Crystals);
        }

        [Test]
        public void Migrator_Chain_AndFutureVersionRejected()
        {
            var m = new SaveMigrator(3).Register(1, t => t["b"] = t["a"]).Register(2, t => t.Remove("a"));
            var tree = new Dictionary<string, object> { ["saveVersion"] = 1.0, ["a"] = "x" };
            m.Migrate(tree);
            Assert.AreEqual(3, tree["saveVersion"]); Assert.AreEqual("x", tree["b"]); Assert.IsFalse(tree.ContainsKey("a"));
            Assert.Throws<InvalidDataException>(() => new SaveMigrator(1).Migrate(new Dictionary<string, object> { ["saveVersion"] = 2.0 }));
        }

        [Test]
        public void UnknownIds_ReplacedOrDropped()
        {
            var p = new ProfileState { LastHeroId = "hero.old" };
            p.UnlockedHeroes.Add("hero.old");
            p.FusionJournal.Add(new FusionJournalEntry { ParentA = "weapon.gone", ParentB = "weapon.nailgun" });
            p.FusionJournal.Add(new FusionJournalEntry { ParentA = "weapon.renamed", ParentB = "weapon.nailgun" });
            var known = new HashSet<string> { "hero.knight", "hero.mage", "weapon.nailgun", "weapon.new" };
            var log = ProfileSanitizer.Clean(p, known.Contains, new Dictionary<string, string> { ["weapon.renamed"] = "weapon.new", ["hero.old"] = "hero.mage" });
            CollectionAssert.AreEqual(new[] { "hero.knight", "hero.mage" }, p.UnlockedHeroes);
            Assert.AreEqual("hero.mage", p.LastHeroId);
            Assert.AreEqual(1, p.FusionJournal.Count); Assert.AreEqual("weapon.new", p.FusionJournal[0].ParentA);
            Assert.IsNotEmpty(log);
        }

        [Test]
        public void Meta_UnlockMage_ForCrystals_JournalPairIgnoresOrder()
        {
            var p = new ProfileState();
            MetaService.ApplyRunSummary(p, new RunSummary { Crystals = 30, Kills = 50, FloorReached = 3 });
            Assert.IsFalse(MetaService.TryUnlock(p, "hero.mage", 100));
            MetaService.ApplyRunSummary(p, new RunSummary { Crystals = 80, Victory = true, FloorReached = 5 });
            Assert.IsTrue(MetaService.TryUnlock(p, "hero.mage", 100));
            Assert.AreEqual(10, p.Crystals); Assert.AreEqual(5, p.BestFloor); Assert.AreEqual(1, p.Victories);
            MetaService.Record(p, "weapon.b", "weapon.a", Dominance.A, false, "x");
            var e = MetaService.Find(p, "weapon.a", "weapon.b");
            Assert.NotNull(e); CollectionAssert.AreEqual(new[] { "B" }, e.SeenDominances, "доминанта A пары (b,a) — это B в отсортированной паре");
        }

        // ── SaveSchemaSnapshot (Architecture §8.5): поля State-моделей сейва сравниваются со снимком в репозитории ──
        static readonly Type[] SavedTypes = { typeof(ProfileState), typeof(SettingsState), typeof(FusionJournalEntry) };

        public static string CurrentSchema() => string.Join("\n", SavedTypes.SelectMany(t =>
            t.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => $"{t.Name}.{f.Name}: {TypeName(f.FieldType)}")).OrderBy(x => x, StringComparer.Ordinal)) + "\n";

        static string TypeName(Type t) => t.IsGenericType
            ? t.Name.Substring(0, t.Name.IndexOf('`')) + "<" + string.Join(",", t.GetGenericArguments().Select(TypeName)) + ">"
            : t.Name;

        public static string SnapshotPath()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), Path.GetDirectoryName(typeof(SaveTests).Assembly.Location) })
                for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                {
                    var p = Path.Combine(d.FullName, "Assets", "Tests", "SaveSamples", "save_schema_snapshot.txt");
                    if (Directory.Exists(Path.Combine(d.FullName, "Assets", "Tests", "SaveSamples"))) return p;
                }
            return null;
        }

        [Test]
        public void SaveSchemaSnapshot_MatchesStateModels()
        {
            var path = SnapshotPath();
            Assert.NotNull(path, "не найдена папка Assets/Tests/SaveSamples");
            var current = CurrentSchema();
            if (!File.Exists(path) || Environment.GetEnvironmentVariable("FOTF_UPDATE_SNAPSHOT") == "1") { File.WriteAllText(path, current); Assert.Pass("снимок записан: " + path); }
            Assert.AreEqual(File.ReadAllText(path).Replace("\r\n", "\n"), current,
                "Поля сейва изменились. Добавили поле — обновите снимок (FOTF_UPDATE_SNAPSHOT=1). Переименовали/удалили/сменили тип — saveVersion + 1, миграция, образец старого сейва.");
        }
    }
}

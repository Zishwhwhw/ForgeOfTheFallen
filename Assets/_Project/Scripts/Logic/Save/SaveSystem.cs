using System;
using System.Collections.Generic;
using System.IO;
using FotF.State;

namespace FotF.Logic.Save
{
    /// <summary>Перевод State ↔ JSON-дерево. Отсутствующее поле → значение по умолчанию (добавление полей миграции не требует, Architecture §8.5).</summary>
    public static class SaveCodec
    {
        public const int ProfileVersion = 1;
        public const int SettingsVersion = 1;

        public static Dictionary<string, object> ToTree(ProfileState p)
        {
            var journal = new List<object>();
            foreach (var e in p.FusionJournal)
                journal.Add(new Dictionary<string, object>
                {
                    ["parentA"] = e.ParentA, ["parentB"] = e.ParentB, ["seenDominances"] = new List<object>(e.SeenDominances),
                    ["jackpotSeen"] = e.JackpotSeen, ["times"] = e.Times, ["lastName"] = e.LastName,
                });
            return new Dictionary<string, object>
            {
                ["saveVersion"] = ProfileVersion,
                ["crystals"] = p.Crystals,
                ["unlockedHeroes"] = new List<object>(p.UnlockedHeroes),
                ["lastHeroId"] = p.LastHeroId,
                ["fusionJournal"] = journal,
                ["runsStarted"] = p.RunsStarted, ["victories"] = p.Victories, ["totalKills"] = p.TotalKills,
                ["bestFloor"] = p.BestFloor, ["fusionsMade"] = p.FusionsMade,
                ["seenWeapons"] = new List<object>(p.SeenWeapons), ["prologueDone"] = p.PrologueDone,
            };
        }

        public static ProfileState ProfileFromTree(IDictionary<string, object> d)
        {
            var p = new ProfileState
            {
                Crystals = MiniJson.Int(d, "crystals", 0),
                UnlockedHeroes = MiniJson.Strings(d, "unlockedHeroes", new List<string> { "hero.knight" }),
                LastHeroId = MiniJson.Str(d, "lastHeroId", "hero.knight"),
                RunsStarted = MiniJson.Int(d, "runsStarted", 0), Victories = MiniJson.Int(d, "victories", 0),
                TotalKills = MiniJson.Int(d, "totalKills", 0), BestFloor = MiniJson.Int(d, "bestFloor", 0), FusionsMade = MiniJson.Int(d, "fusionsMade", 0),
                SeenWeapons = MiniJson.Strings(d, "seenWeapons", new List<string>()),
                PrologueDone = MiniJson.Bool(d, "prologueDone", false),
            };
            var j = MiniJson.List(d, "fusionJournal");
            if (j != null)
                foreach (var o in j)
                    if (o is IDictionary<string, object> e)
                        p.FusionJournal.Add(new FusionJournalEntry
                        {
                            ParentA = MiniJson.Str(e, "parentA", null), ParentB = MiniJson.Str(e, "parentB", null),
                            SeenDominances = MiniJson.Strings(e, "seenDominances", new List<string>()),
                            JackpotSeen = MiniJson.Bool(e, "jackpotSeen", false), Times = MiniJson.Int(e, "times", 0), LastName = MiniJson.Str(e, "lastName", null),
                        });
            return p;
        }

        public static Dictionary<string, object> ToTree(SettingsState s) => new Dictionary<string, object>
        {
            ["saveVersion"] = SettingsVersion,
            ["musicVolume"] = s.MusicVolume, ["sfxVolume"] = s.SfxVolume, ["language"] = s.Language,
            ["gameFeel"] = s.GameFeel, ["screenShake"] = s.ScreenShake, ["damageNumbers"] = s.DamageNumbers, ["assistAim"] = s.AssistAim,
        };

        public static SettingsState SettingsFromTree(IDictionary<string, object> d)
        {
            var def = new SettingsState();
            return new SettingsState
            {
                MusicVolume = Clamp01(MiniJson.Float(d, "musicVolume", def.MusicVolume)),
                SfxVolume = Clamp01(MiniJson.Float(d, "sfxVolume", def.SfxVolume)),
                Language = MiniJson.Str(d, "language", def.Language),
                GameFeel = Math.Max(0, Math.Min(2, MiniJson.Int(d, "gameFeel", def.GameFeel))),
                ScreenShake = MiniJson.Bool(d, "screenShake", def.ScreenShake),
                DamageNumbers = MiniJson.Bool(d, "damageNumbers", def.DamageNumbers),
                AssistAim = MiniJson.Bool(d, "assistAim", def.AssistAim),
            };
        }

        static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
    }

    /// <summary>
    /// Цепочка миграций Migrate_N_to_N+1 (Architecture §8.4). Сейчас версия 1 — миграций нет;
    /// при переименовании/удалении поля: +1 к версии в SaveCodec, Register(N, fn), образец старого сейва в Tests/SaveSamples.
    /// </summary>
    public sealed class SaveMigrator
    {
        readonly Dictionary<int, Action<Dictionary<string, object>>> _steps = new Dictionary<int, Action<Dictionary<string, object>>>();
        public readonly int CurrentVersion;
        public SaveMigrator(int currentVersion) { CurrentVersion = currentVersion; }

        public SaveMigrator Register(int fromVersion, Action<Dictionary<string, object>> migrate) { _steps[fromVersion] = migrate; return this; }

        /// <summary>Довести дерево до текущей версии. Версия новее текущей (сейв из будущей сборки) — ошибка, файл не трогаем.</summary>
        public void Migrate(Dictionary<string, object> tree)
        {
            int v = MiniJson.Int(tree, "saveVersion", 1);
            if (v > CurrentVersion) throw new InvalidDataException($"сейв версии {v} новее игры ({CurrentVersion})");
            while (v < CurrentVersion)
            {
                if (!_steps.TryGetValue(v, out var step)) throw new InvalidDataException($"нет миграции {v} → {v + 1}");
                step(tree);
                v++;
                tree["saveVersion"] = v;
            }
        }

        public static SaveMigrator Profile() => new SaveMigrator(SaveCodec.ProfileVersion);
        public static SaveMigrator Settings() => new SaveMigrator(SaveCodec.SettingsVersion);
    }

    /// <summary>Файлы для SaveStore: в игре — диск, в тестах — память.</summary>
    public interface ISaveFiles
    {
        bool Exists(string path);
        string Read(string path);
        void Write(string path, string text);
        void Copy(string from, string to);
        void Move(string from, string to);
        void Delete(string path);
    }

    public sealed class DiskFiles : ISaveFiles
    {
        public bool Exists(string p) => File.Exists(p);
        public string Read(string p) => File.ReadAllText(p);
        public void Write(string p, string t) { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(p))); File.WriteAllText(p, t); }
        public void Copy(string a, string b) => File.Copy(a, b, true);
        public void Move(string a, string b) { if (File.Exists(b)) File.Delete(b); File.Move(a, b); }
        public void Delete(string p) { if (File.Exists(p)) File.Delete(p); }
    }

    public enum LoadSource { Main, Backup, Fresh }

    public readonly struct LoadResult<T>
    {
        public readonly T Value; public readonly LoadSource Source; public readonly string Error;
        public LoadResult(T v, LoadSource s, string e) { Value = v; Source = s; Error = e; }
        /// <summary>Сообщить игроку: сейв был повреждён (взяли .bak или начали заново).</summary>
        public bool Recovered => Source != LoadSource.Main && Error != null;
    }

    /// <summary>
    /// Атомарная запись (Architecture §8.4): file.tmp → проверка чтения → прежний файл в .bak → замена.
    /// Чтение: основной → .bak → новый профиль (+ сообщение).
    /// </summary>
    public sealed class SaveStore
    {
        readonly ISaveFiles _fs;
        public SaveStore(ISaveFiles fs) { _fs = fs; }

        public void Save(string path, Dictionary<string, object> tree)
        {
            string json = MiniJson.Write(tree);
            string tmp = path + ".tmp";
            _fs.Write(tmp, json);
            MiniJson.Parse(_fs.Read(tmp));                     // проверка, что записалось читаемым
            if (_fs.Exists(path)) _fs.Copy(path, path + ".bak");
            _fs.Move(tmp, path);
        }

        public LoadResult<T> Load<T>(string path, SaveMigrator migrator, Func<IDictionary<string, object>, T> decode, Func<T> fresh)
        {
            string error = null;
            foreach (var (p, src) in new[] { (path, LoadSource.Main), (path + ".bak", LoadSource.Backup) })
            {
                if (!_fs.Exists(p)) continue;
                try
                {
                    if (!(MiniJson.Parse(_fs.Read(p)) is Dictionary<string, object> tree)) throw new InvalidDataException("корень сейва — не объект");
                    migrator.Migrate(tree);
                    return new LoadResult<T>(decode(tree), src, error);
                }
                catch (Exception e) when (e is FormatException || e is InvalidDataException || e is IOException || e is InvalidCastException)
                {
                    error = (error == null ? "" : error + "; ") + Path.GetFileName(p) + ": " + e.Message;
                }
            }
            return new LoadResult<T>(fresh(), LoadSource.Fresh, error);
        }

        public LoadResult<ProfileState> LoadProfile(string path) => Load(path, SaveMigrator.Profile(), SaveCodec.ProfileFromTree, () => new ProfileState());
        public LoadResult<SettingsState> LoadSettings(string path) => Load(path, SaveMigrator.Settings(), SaveCodec.SettingsFromTree, () => new SettingsState());
        public void SaveProfile(string path, ProfileState p) => Save(path, SaveCodec.ToTree(p));
        public void SaveSettings(string path, SettingsState s) => Save(path, SaveCodec.ToTree(s));
    }

    /// <summary>Неизвестные id в сейве (сущность убрали из игры) не роняют игру: замена по таблице или удаление с записью в лог.</summary>
    public static class ProfileSanitizer
    {
        public static List<string> Clean(ProfileState p, Func<string, bool> isKnown, IReadOnlyDictionary<string, string> replacements = null)
        {
            var log = new List<string>();
            string Fix(string id)
            {
                if (id == null || isKnown(id)) return id;
                if (replacements != null && replacements.TryGetValue(id, out var r) && isKnown(r)) { log.Add($"{id} → {r}"); return r; }
                log.Add($"{id} удалён");
                return null;
            }
            var heroes = new List<string>();
            foreach (var h in p.UnlockedHeroes) { var f = Fix(h); if (f != null && !heroes.Contains(f)) heroes.Add(f); }
            if (!heroes.Contains("hero.knight")) heroes.Insert(0, "hero.knight");
            p.UnlockedHeroes = heroes;
            p.LastHeroId = Fix(p.LastHeroId) ?? "hero.knight";
            for (int i = p.FusionJournal.Count - 1; i >= 0; i--)
            {
                var e = p.FusionJournal[i];
                e.ParentA = Fix(e.ParentA); e.ParentB = Fix(e.ParentB);
                if (e.ParentA == null || e.ParentB == null) p.FusionJournal.RemoveAt(i);
            }
            return log;
        }
    }
}

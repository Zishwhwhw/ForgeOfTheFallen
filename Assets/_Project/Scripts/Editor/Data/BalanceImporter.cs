using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using FotF.Data;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace FotF.EditorTools.Data
{
    /// <summary>
    /// Импорт баланса (Architecture §8.1): Assets/_Project/Data/Balance/*.json → ScriptableObject-ы по id.
    /// Перезаписываются только числа/ссылки из JSON; спрайты, префабы и поля, которых нет в JSON, не трогаются.
    /// null в JSON = «калибровать» — остаётся значение SO. Новый id → новый ассет Data/&lt;Папка&gt;/&lt;id&gt;.asset.
    /// id, которого больше нет в JSON, — SO не удаляется, предупреждение в Console.
    /// </summary>
    public static class BalanceImporter
    {
        public const string BalanceDir = "Assets/_Project/Data/Balance";
        public const string LocalizationDir = "Assets/_Project/Localization";
        public const string DataRoot = "Assets/_Project/Data";
        public const string DatabasePath = "Assets/_Project/Data/game_database.asset";

        /// <summary>kind → (класс SO, папка ассетов).</summary>
        public static readonly Dictionary<string, (Type type, string folder)> Kinds = new Dictionary<string, (Type, string)>
        {
            ["weapon"] = (typeof(WeaponDefinition), "Weapons"),
            ["hero"] = (typeof(HeroDefinition), "Heroes"),
            ["enemy"] = (typeof(EnemyDefinition), "Enemies"),
            ["boss"] = (typeof(BossDefinition), "Bosses"),
            ["passive"] = (typeof(PassiveDefinition), "Passives"),
            ["status"] = (typeof(StatusDefinition), "Statuses"),
            ["curse"] = (typeof(CurseDefinition), "Curses"),
            ["item"] = (typeof(ConsumableDefinition), "Items"),
            ["constants"] = (typeof(BalanceConstants), "Constants"),
            ["fusion"] = (typeof(FusionRulesDefinition), "Fusion"),
            ["encounter"] = (typeof(EncounterDefinition), "Rooms"),
            ["gamefeel"] = (typeof(GameFeelSettings), "GameFeel"),
            ["floor"] = (typeof(FloorDefinition), "Floors"),
        };

        public sealed class Report
        {
            public int Created, Updated;
            public readonly List<string> Warnings = new List<string>();
            public readonly List<string> Errors = new List<string>();
            public override string ToString() => $"создано {Created}, обновлено {Updated}, предупреждений {Warnings.Count}, ошибок {Errors.Count}";
        }

        [MenuItem("FotF/Данные/Импорт баланса")]
        public static void ImportMenu()
        {
            var r = ImportAll();
            foreach (var w in r.Warnings) Debug.LogWarning("[Balance] " + w);
            foreach (var e in r.Errors) Debug.LogError("[Balance] " + e);
            Debug.Log("[Balance] импорт: " + r);
        }

        public static Report ImportAll()
        {
            var report = new Report();
            var docs = new Dictionary<string, JObject>();
            foreach (var path in Directory.GetFiles(BalanceDir, "*.json"))
            {
                try
                {
                    var doc = JObject.Parse(File.ReadAllText(path));
                    var kind = (string)doc["kind"];
                    if (kind == null || !Kinds.ContainsKey(kind)) { report.Errors.Add($"{Path.GetFileName(path)}: неизвестный kind '{kind}'"); continue; }
                    docs[kind] = doc;
                }
                catch (Exception e) { report.Errors.Add($"{Path.GetFileName(path)}: {e.Message}"); }
            }

            // проход 1: найти или создать ассет на каждый id
            var byId = new Dictionary<string, ScriptableObject>();
            foreach (var (kind, doc) in docs)
            {
                var (type, folder) = Kinds[kind];
                var existing = FindAll(type);
                foreach (var item in doc["items"]?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
                {
                    var id = (string)item["id"];
                    if (string.IsNullOrEmpty(id)) { report.Errors.Add($"{kind}: элемент без id"); continue; }
                    if (!existing.TryGetValue(id, out var so))
                    {
                        so = ScriptableObject.CreateInstance(type);
                        SetId(so, id);
                        var dir = $"{DataRoot}/{folder}";
                        EnsureFolder(dir);
                        AssetDatabase.CreateAsset(so, $"{dir}/{id.Replace('.', '_')}.asset");
                        report.Created++;
                    }
                    byId[id] = so;
                }
                var inJson = new HashSet<string>(doc["items"]?.OfType<JObject>().Select(i => (string)i["id"]) ?? Enumerable.Empty<string>());
                foreach (var id in existing.Keys) if (!inJson.Contains(id)) report.Warnings.Add($"{id}: есть ассет, но нет в {kind} JSON — не удалён");
            }

            // проход 2: значения и ссылки
            var ctx = new Ctx(byId, report);
            foreach (var (kind, doc) in docs)
                foreach (var item in doc["items"]?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
                {
                    var id = (string)item["id"];
                    if (id == null || !byId.TryGetValue(id, out var so)) continue;
                    Undo.RecordObject(so, "Import balance");
                    AssignObject(so, item, ctx, id);
                    EditorUtility.SetDirty(so);
                    report.Updated++;
                }

            UpdateDatabase(byId.Values);
            AssetDatabase.SaveAssets();
            return report;
        }

        // ── поиск и создание ──
        static Dictionary<string, ScriptableObject> FindAll(Type type)
        {
            var map = new Dictionary<string, ScriptableObject>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + type.Name))
            {
                var so = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guid), type) as ScriptableObject;
                var id = so ? GetId(so) : null;
                if (!string.IsNullOrEmpty(id) && !map.ContainsKey(id)) map[id] = so;
            }
            return map;
        }

        static string GetId(ScriptableObject so) => so.GetType().GetField("id", BindingFlags.Public | BindingFlags.Instance)?.GetValue(so) as string;
        static void SetId(ScriptableObject so, string id) => so.GetType().GetField("id", BindingFlags.Public | BindingFlags.Instance)?.SetValue(so, id);

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void UpdateDatabase(IEnumerable<ScriptableObject> all)
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DatabasePath);
            if (db == null) { db = ScriptableObject.CreateInstance<GameDatabase>(); AssetDatabase.CreateAsset(db, DatabasePath); }
            var list = all.ToList();
            db.weapons = Sorted<WeaponDefinition>(list, x => x.id);
            db.heroes = Sorted<HeroDefinition>(list, x => x.id);
            db.enemies = Sorted<EnemyDefinition>(list, x => x.id);
            db.bosses = Sorted<BossDefinition>(list, x => x.id);
            db.passives = Sorted<PassiveDefinition>(list, x => x.id);
            db.statuses = Sorted<StatusDefinition>(list, x => x.id);
            db.curses = Sorted<CurseDefinition>(list, x => x.id);
            db.items = Sorted<ConsumableDefinition>(list, x => x.id);
            db.floors = Sorted<FloorDefinition>(list, x => x.id);
            db.constants = list.OfType<BalanceConstants>().FirstOrDefault();
            db.fusion = list.OfType<FusionRulesDefinition>().FirstOrDefault();
            db.gameFeel = list.OfType<GameFeelSettings>().FirstOrDefault();
            db.localization = AssetDatabase.FindAssets("t:TextAsset", new[] { LocalizationDir })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".json")).OrderBy(p => p, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>).Where(t => t != null).ToArray();
            EditorUtility.SetDirty(db);

            // каталог оружия для WeaponView/кузницы серой коробки — тот же список
            foreach (var guid in AssetDatabase.FindAssets("t:WeaponCatalog"))
            {
                var cat = AssetDatabase.LoadAssetAtPath<WeaponCatalog>(AssetDatabase.GUIDToAssetPath(guid));
                if (cat == null) continue;
                cat.weapons = db.weapons;
                EditorUtility.SetDirty(cat);
            }
        }

        static T[] Sorted<T>(List<ScriptableObject> list, Func<T, string> id) where T : ScriptableObject =>
            list.OfType<T>().OrderBy(id, StringComparer.Ordinal).ToArray();

        // ── присвоение значений ──
        sealed class Ctx
        {
            readonly Dictionary<string, ScriptableObject> _byId;
            public readonly Report Report;
            public Ctx(Dictionary<string, ScriptableObject> byId, Report r) { _byId = byId; Report = r; }

            public UnityEngine.Object Resolve(string id, Type type, string where)
            {
                if (string.IsNullOrEmpty(id)) return null;
                if (_byId.TryGetValue(id, out var so) && type.IsInstanceOfType(so)) return so;
                Report.Errors.Add($"{where}: ссылка на неизвестный {type.Name} '{id}'");
                return null;
            }
        }

        static FieldInfo FindField(Type t, string name) =>
            t.GetFields(BindingFlags.Public | BindingFlags.Instance).FirstOrDefault(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));

        static void AssignObject(object target, JObject obj, Ctx ctx, string where)
        {
            var t = target.GetType();
            foreach (var p in obj.Properties())
            {
                if (p.Name.StartsWith("_") || p.Name == "id") continue;
                var f = FindField(t, p.Name);
                if (f == null) { ctx.Report.Warnings.Add($"{where}: в {t.Name} нет поля '{p.Name}'"); continue; }
                if (p.Value.Type == JTokenType.Null)
                {
                    // null у механики/родителей = «нет»; у остальных — «калибровать», значение SO остаётся
                    if (f.FieldType == typeof(SpecialData)) f.SetValue(target, new SpecialData());
                    else if (f.FieldType.IsArray && typeof(UnityEngine.Object).IsAssignableFrom(f.FieldType.GetElementType()))
                        f.SetValue(target, Array.CreateInstance(f.FieldType.GetElementType(), 0));
                    continue;
                }
                try
                {
                    if (TryConvert(f.FieldType, f.GetValue(target), p.Value, ctx, $"{where}.{p.Name}", out var value)) f.SetValue(target, value);
                }
                catch (Exception e) { ctx.Report.Errors.Add($"{where}.{p.Name}: {e.Message}"); }
            }
        }

        static bool TryConvert(Type type, object existing, JToken token, Ctx ctx, string where, out object value)
        {
            value = null;
            if (token == null || token.Type == JTokenType.Null) return false;
            if (type == typeof(NamedValue[])) { value = Flatten(token); return true; }
            if (typeof(UnityEngine.Object).IsAssignableFrom(type)) { value = ctx.Resolve((string)token, type, where); return true; }
            if (type.IsArray)
            {
                if (!(token is JArray arr)) { ctx.Report.Errors.Add($"{where}: ожидался список"); return false; }
                var et = type.GetElementType();
                var old = existing as Array;
                var res = Array.CreateInstance(et, arr.Count);
                for (int i = 0; i < arr.Count; i++)
                {
                    var prev = old != null && i < old.Length ? old.GetValue(i) : null;
                    if (TryConvert(et, prev, arr[i], ctx, $"{where}[{i}]", out var v)) res.SetValue(v, i);
                    else if (prev != null) res.SetValue(prev, i);
                }
                value = res; return true;
            }
            if (type.IsEnum) { value = Enum.Parse(type, (string)token); return true; }
            if (IsSerializableClass(type))
            {
                var inst = existing ?? Activator.CreateInstance(type);
                if (token is JObject o) AssignObject(inst, o, ctx, where);
                else { ctx.Report.Errors.Add($"{where}: ожидался объект"); return false; }
                value = inst; return true;
            }
            value = token.ToObject(type);
            return true;
        }

        static bool IsSerializableClass(Type t) => t.IsClass && t != typeof(string) && t.GetCustomAttribute<SerializableAttribute>() != null;

        /// <summary>Свободная карта → список именованных значений: числа, булевы (0/1), строки; вложенное — через «.» и «[i]».</summary>
        public static NamedValue[] Flatten(JToken token)
        {
            var list = new List<NamedValue>();
            void Walk(JToken t, string key)
            {
                switch (t.Type)
                {
                    case JTokenType.Object:
                        foreach (var p in ((JObject)t).Properties())
                            if (!p.Name.StartsWith("_")) Walk(p.Value, string.IsNullOrEmpty(key) ? p.Name : key + "." + p.Name);
                        break;
                    case JTokenType.Array:
                        var a = (JArray)t;
                        list.Add(new NamedValue { key = key + ".count", number = a.Count });
                        for (int i = 0; i < a.Count; i++) Walk(a[i], $"{key}[{i}]");
                        break;
                    case JTokenType.Integer:
                    case JTokenType.Float: list.Add(new NamedValue { key = key, number = (float)t }); break;
                    case JTokenType.Boolean: list.Add(new NamedValue { key = key, number = (bool)t ? 1f : 0f }); break;
                    case JTokenType.String: list.Add(new NamedValue { key = key, text = (string)t }); break;
                    case JTokenType.Null: break;   // калибровать — в Logic сработает значение по умолчанию
                }
            }
            Walk(token, "");
            return list.ToArray();
        }
    }

    /// <summary>Авто-импорт при изменении любого Balance/*.json (Architecture §8.1).</summary>
    public sealed class BalanceAutoImport : AssetPostprocessor
    {
        static bool _queued;

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (_queued) return;
            bool touched = imported.Concat(moved).Any(p => (p.StartsWith(BalanceImporter.BalanceDir) || p.StartsWith(BalanceImporter.LocalizationDir)) && p.EndsWith(".json"));
            if (!touched) return;
            _queued = true;
            EditorApplication.delayCall += () => { _queued = false; BalanceImporter.ImportMenu(); };
        }
    }
}

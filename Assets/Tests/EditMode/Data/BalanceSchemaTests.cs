using System;
using System.IO;
using System.Linq;
using System.Reflection;
using FotF.Data;
using FotF.EditorTools.Data;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;

namespace FotF.Tests.Data
{
    /// <summary>Architecture §8.3: каждое поле схемы есть в классе SO; каждый id из JSON имеет SO-ассет (после импорта).</summary>
    public class BalanceSchemaTests
    {
        static JObject Schema() => JObject.Parse(File.ReadAllText("Tools/data/balance_schema.json"));

        [Test]
        public void EverySchemaField_ExistsInScriptableObject()
        {
            var errors = (from kind in ((JObject)Schema()["kinds"]).Properties()
                          let type = typeof(WeaponDefinition).Assembly.GetType("FotF.Data." + (string)kind.Value["so"])
                          from field in ((JObject)kind.Value["fields"]).Properties()
                          where type == null || type.GetField(field.Name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase) == null
                          select $"{kind.Name}.{field.Name} → {(string)kind.Value["so"]}").ToList();
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void EveryJsonId_HasAsset_AfterImport()
        {
            var report = BalanceImporter.ImportAll();
            Assert.IsEmpty(report.Errors, string.Join("\n", report.Errors));
            foreach (var path in Directory.GetFiles(BalanceImporter.BalanceDir, "*.json"))
            {
                var doc = JObject.Parse(File.ReadAllText(path));
                var (type, _) = BalanceImporter.Kinds[(string)doc["kind"]];
                var ids = AssetDatabase.FindAssets("t:" + type.Name)
                    .Select(g => AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(g), type))
                    .Select(o => type.GetField("id")?.GetValue(o) as string).ToHashSet();
                foreach (var item in doc["items"]) Assert.IsTrue(ids.Contains((string)item["id"]), $"{(string)item["id"]}: нет ассета {type.Name}");
            }
        }

        [Test]
        public void GreyboxNumbers_SurviveImport()
        {
            BalanceImporter.ImportAll();
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(BalanceImporter.DatabasePath);
            Assert.NotNull(db);
            var sword = db.Weapon("weapon.eternal_sword");
            Assert.AreEqual(18, sword.damage); Assert.AreEqual(2.5f, sword.attacksPerSecond, 1e-4);
            var nail = db.Weapon("weapon.nailgun");
            Assert.AreEqual(8, nail.damage); Assert.AreEqual(0.5f, nail.stunSeconds, 1e-4);
            var knight = db.Hero("hero.knight");
            Assert.AreEqual(120, knight.maxHp); Assert.AreSame(sword, knight.startWeapon);
            Assert.AreEqual(40, db.Enemy("enemy.skeleton_swordsman").maxHp);
            Assert.AreEqual("Split", db.Enemy("enemy.slime").special.type);
            Assert.AreEqual(2f, db.Enemy("enemy.slime").special.Get("stages.count", 0f));
        }
    }
}

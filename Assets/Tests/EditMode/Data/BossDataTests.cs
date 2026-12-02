using System.Linq;
using FotF.Data;
using NUnit.Framework;
using UnityEditor;

namespace FotF.Tests.Data
{
    /// <summary>Голем (Docs/design/Босс Голем.md): у каждой атаки есть числа, нужные её форме; префаб босса проведён.</summary>
    public class BossDataTests
    {
        [Test]
        public void GolemAttacks_HaveNumbersForTheirShape()
        {
            var boss = AssetDatabase.FindAssets("t:BossDefinition", new[] { "Assets/_Project/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<BossDefinition>(AssetDatabase.GUIDToAssetPath(g))).Single(b => b.id == "boss.armor_golem");
            Assert.AreEqual(1500, boss.maxHp);
            Assert.AreEqual(3, boss.phases.Length);
            foreach (var p in boss.phases)
                foreach (var a in p.attacks)
                {
                    Assert.Greater(a.windupSeconds, 0f, $"{a.id}: нет замаха (телеграф раньше урона, п.86)");
                    Assert.Greater(a.damage, 0, a.id);
                    switch (a.shape)
                    {
                        case AttackShape.Circle: Assert.Greater(a.radius, 0f, $"{a.id}: радиус"); break;
                        case AttackShape.Ring: Assert.Greater(a.speed, 0f, $"{a.id}: скорость"); if (a.count <= 1) Assert.Greater(a.radius, 0f, $"{a.id}: предел волны"); break;
                        case AttackShape.Fan: Assert.Greater(a.speed, 0f, a.id); Assert.Greater(a.count, 1, a.id); break;
                        case AttackShape.Line: Assert.Greater(a.speed, 0f, a.id); break;
                    }
                }
            Assert.Greater(boss.reward.crystals, 0);
            Assert.Greater(boss.reward.fistDropChance, 0f);
        }

        [Test]
        public void GolemPrefab_IsWired()
        {
            var g = AssetDatabase.LoadAssetAtPath<FotF.View.Enemies.GolemController>("Assets/_Project/Prefabs/Enemies/boss_golem.prefab");
            Assert.IsNotNull(g);
            var so = new SerializedObject(g);
            foreach (var f in new[] { "definition", "feel", "body", "circleZone", "lineZone", "ring", "helmetPrefab", "orbPrefab", "shieldMinionPrefab" })
                Assert.IsNotNull(so.FindProperty(f).objectReferenceValue, $"GolemController.{f}");
        }
    }
}

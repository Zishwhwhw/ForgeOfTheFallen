using System.Linq;
using FotF.Data;
using FotF.Logic.Curses;
using FotF.View.World;
using NUnit.Framework;
using UnityEditor;

namespace FotF.Tests.Data
{
    /// <summary>Фонтан, святилище, клетка помощника (Docs/design): комнаты собраны с объектами, данные заполнены.</summary>
    public class WorldRoomsDataTests
    {
        static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);

        [Test]
        public void SpecialRooms_HaveTheirObjects()
        {
            Assert.IsNotNull(Load<UnityEngine.GameObject>("Assets/_Project/Prefabs/Rooms/room_fountain.prefab").GetComponentInChildren<FountainView>(), "фонтан");
            Assert.IsNotNull(Load<UnityEngine.GameObject>("Assets/_Project/Prefabs/Rooms/room_shrine.prefab").GetComponentInChildren<ShrineView>(), "святилище");
            Assert.IsNotNull(Load<UnityEngine.GameObject>("Assets/_Project/Prefabs/Rooms/room_cage.prefab").GetComponentInChildren<CageView>(), "клетка");
        }

        [Test]
        public void Curses_AllEffectsKnown_AndNumbersSet()
        {
            var known = new[] { CurseRules.ManaPerKillEffect, CurseRules.PotionHeal, CurseRules.Gold, CurseRules.MimicChest,
                CurseRules.Crit, CurseRules.LightRadius, CurseRules.SpeedAndFireRate, CurseRules.MaxHp };
            var curses = AssetDatabase.FindAssets("t:CurseDefinition", new[] { "Assets/_Project/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<CurseDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            Assert.AreEqual(4, curses.Count, "GDD §7.8: 4 сделки");
            foreach (var c in curses)
            {
                CollectionAssert.Contains(known, c.bonus.effect, c.id);
                CollectionAssert.Contains(known, c.penalty.effect, c.id);
                foreach (var e in c.bonus.values.entries.Concat(c.penalty.values.entries))
                    Assert.AreEqual(ValueMap.Kind.Number, e.kind, $"{c.id}.{e.key}: число не задано");
            }
        }

        [Test]
        public void Helper_IsWired()
        {
            var d = Load<HelperDefinition>("Assets/_Project/Data/Helpers/helper_squire.asset");
            Assert.IsNotNull(d);
            Assert.IsNotNull(d.weaponId, "оружие помощника");
            Assert.Greater(d.maxHp, 0);
            Assert.Less(d.followMin, d.followMax);
            Assert.Less(d.followMax, d.teleportDistance);
            var cage = Load<UnityEngine.GameObject>("Assets/_Project/Prefabs/Interactables/prop_cage.prefab").GetComponent<CageView>();
            var so = new SerializedObject(cage);
            foreach (var f in new[] { "helperPrefab", "body", "blocker" })
                Assert.IsNotNull(so.FindProperty(f).objectReferenceValue, "CageView." + f);
            var helper = (FotF.View.Heroes.HelperController)so.FindProperty("helperPrefab").objectReferenceValue;
            var hso = new SerializedObject(helper);
            foreach (var f in new[] { "definition", "weapon", "body" })
                Assert.IsNotNull(hso.FindProperty(f).objectReferenceValue, "HelperController." + f);
        }
    }
}

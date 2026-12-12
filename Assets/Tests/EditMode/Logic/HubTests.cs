using System.Collections.Generic;
using FotF.Data;
using FotF.Logic.Fusion;
using FotF.Logic.Hub;
using FotF.Logic.Save;
using FotF.State;
using NUnit.Framework;

namespace FotF.Tests.Logic
{
    /// <summary>Убежище (GDD §9.1): стенд полигона сплавов, увиденное оружие, пролог.</summary>
    public class HubTests
    {
        static WeaponInstance W(string id, Rarity r, int dmg) => new WeaponInstance
        {
            DefinitionId = id, DisplayName = id, Rarity = r, Family = WeaponFamily.Sword, AttackType = AttackType.Melee,
            Damage = dmg, AttacksPerSecond = 1f, Elements = new List<Element> { Element.Physical },
        };

        static WeaponInstance Make(string id) => id == "weapon.b" ? W(id, Rarity.Rare, 30) : W(id, Rarity.Common, 10);

        [Test]
        public void SeeWeapon_Hybrid_MarksBothParents_Once()
        {
            var p = new ProfileState();
            var h = FusionService.Build(Make("weapon.a"), Make("weapon.b"), Dominance.A, false, FusionRules.Default).Weapon;
            Assert.True(MetaService.SeeWeapon(p, h));
            Assert.False(MetaService.SeeWeapon(p, Make("weapon.a")));
            CollectionAssert.AreEquivalent(new[] { "weapon.a", "weapon.b" }, p.SeenWeapons);
        }

        [Test]
        public void Range_CatalogOrderFirst_ThenJournalDominancesAndJackpot()
        {
            var p = new ProfileState { SeenWeapons = { "weapon.b", "weapon.x", "weapon.a" } };
            MetaService.Record(p, "weapon.a", "weapon.b", Dominance.Middle, false, "h");
            MetaService.Record(p, "weapon.a", "weapon.b", Dominance.A, true, "h");
            var list = FusionRange.Build(p, new[] { "weapon.a", "weapon.b" });
            Assert.AreEqual("weapon.a", list[0].WeaponId);
            Assert.AreEqual("weapon.b", list[1].WeaponId);
            Assert.AreEqual("weapon.x", list[2].WeaponId, "нет в каталоге — в конец базового списка");
            Assert.True(list[3].IsHybrid); Assert.AreEqual(Dominance.A, list[3].Dominance);
            Assert.AreEqual(Dominance.Middle, list[4].Dominance);
            Assert.True(list[5].Jackpot);
            Assert.AreEqual(6, list.Count);
        }

        [Test]
        public void Range_Make_RebuildsSameHybridAsFusion()
        {
            var a = Make("weapon.a"); var b = Make("weapon.b");
            var fused = FusionService.Build(a, b, Dominance.B, false, FusionRules.Default).Weapon;
            var made = FusionRange.Make(new RangeEntry("weapon.a", "weapon.b", Dominance.B, false), Make, FusionRules.Default);
            Assert.True(made.IsHybrid);
            Assert.AreEqual(fused.Damage, made.Damage);
            Assert.AreEqual(fused.DefinitionId, made.DefinitionId);
            Assert.AreEqual("weapon.a", FusionRange.Make(new RangeEntry("weapon.a"), Make, FusionRules.Default).DefinitionId);
            Assert.IsNull(FusionRange.Make(new RangeEntry("weapon.a", "weapon.zz", Dominance.A, false), id => id == "weapon.zz" ? null : Make(id), FusionRules.Default));
        }

        [Test]
        public void Profile_NewFields_RoundTrip_AndOldSaveDefaults()
        {
            var p = new ProfileState { PrologueDone = true, SeenWeapons = { "weapon.a" } };
            var back = SaveCodec.ProfileFromTree((Dictionary<string, object>)MiniJson.Parse(MiniJson.Write(SaveCodec.ToTree(p))));
            Assert.True(back.PrologueDone);
            CollectionAssert.AreEqual(new[] { "weapon.a" }, back.SeenWeapons);
            var old = SaveCodec.ProfileFromTree(new Dictionary<string, object> { ["saveVersion"] = 1.0, ["crystals"] = 5.0 });
            Assert.False(old.PrologueDone);
            Assert.IsEmpty(old.SeenWeapons);
        }
    }
}

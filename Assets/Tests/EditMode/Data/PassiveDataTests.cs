using System.Linq;
using FotF.Data;
using FotF.Logic.Passives;
using NUnit.Framework;
using UnityEditor;

namespace FotF.Tests.Data
{
    /// <summary>Пассивки: у каждой есть иконка, описание для карточки и эффект, который знает PassiveRules.</summary>
    public class PassiveDataTests
    {
        static readonly string[] KnownEffects =
        {
            PassiveRules.ExtraDashCharge, PassiveRules.MeleeReflects, PassiveRules.BulletRicochet, PassiveRules.ArrowPierce,
            PassiveRules.StaffRicochet, PassiveRules.BurnImmunity, PassiveRules.FreeManaChance, PassiveRules.CritAfterDash,
            PassiveRules.StatusSpread, PassiveRules.Magnet, PassiveRules.IronVow, PassiveRules.GlassCannon, PassiveRules.Greed,
            PassiveRules.Berserk, PassiveRules.DoubleHolster,
        };

        [Test]
        public void EveryPassive_HasIcon_Description_KnownEffect()
        {
            var all = AssetDatabase.FindAssets("t:PassiveDefinition", new[] { "Assets/_Project/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<PassiveDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            Assert.AreEqual(15, all.Count, "GDD §7.2: 15 пассивок");
            foreach (var p in all)
            {
                Assert.IsNotNull(p.icon, $"{p.id}: нет иконки");
                Assert.IsFalse(string.IsNullOrWhiteSpace(p.description), $"{p.id}: нет описания для карточки");
                CollectionAssert.Contains(KnownEffects, p.effect, $"{p.id}: эффект {p.effect} не реализован");
            }
        }
    }
}

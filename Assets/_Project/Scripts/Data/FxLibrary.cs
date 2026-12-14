using UnityEngine;

namespace FotF.Data
{
    /// <summary>Набор боевых эффектов (GameDatabase.fx): общие вспышки и снаряды/попадания по стихиям.</summary>
    [CreateAssetMenu(menuName = "FotF/FX Library", fileName = "fx_library")]
    public sealed class FxLibrary : ScriptableObject
    {
        [Header("Общие")]
        public FxAnimation explosion;
        public FxAnimation hitSpark;
        public FxAnimation wallHit;
        public FxAnimation muzzleFlash;
        public FxAnimation deathPuff;
        public FxAnimation dashDust;
        public FxAnimation heal;
        public FxAnimation pickupSparkle;
        [Header("Снаряды по стихиям (если у оружия нет своего вида)")]
        public FxAnimation fireBolt;
        public FxAnimation frostShard;
        public FxAnimation sparkBolt;
        public FxAnimation stormOrb;
        public FxAnimation enemyBolt;
        [Header("Попадания по стихиям")]
        public FxAnimation fireHit;
        public FxAnimation frostHit;
        public FxAnimation shockHit;

        /// <summary>Вид снаряда по первой нефизической стихии; null — оставить спрайт префаба.</summary>
        public FxAnimation ProjectileFor(Element[] elements)
        {
            switch (Main(elements))
            {
                case Element.Fire: return fireBolt;
                case Element.Ice: return frostShard;
                case Element.Lightning: return sparkBolt;
                case Element.Dark: case Element.Poison: return enemyBolt;
                default: return null;
            }
        }

        /// <summary>Вспышка попадания по стихии; физический урон — искры.</summary>
        public FxAnimation HitFor(Element[] elements)
        {
            switch (Main(elements))
            {
                case Element.Fire: return fireHit ? fireHit : hitSpark;
                case Element.Ice: return frostHit ? frostHit : hitSpark;
                case Element.Lightning: return shockHit ? shockHit : hitSpark;
                default: return hitSpark;
            }
        }

        static Element Main(Element[] elements)
        {
            if (elements != null)
                foreach (var e in elements) if (e != Element.Physical) return e;
            return Element.Physical;
        }
    }
}

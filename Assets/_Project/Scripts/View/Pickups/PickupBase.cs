using FotF.View.Combat;
using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.Pickups
{
    /// <summary>
    /// Подбираемое на полу: золото, сфера маны, зелье/бомба/сердце. Собирается касанием; «Магнит» тянет издалека.
    /// Нужен триггер-коллайдер на префабе.
    /// </summary>
    public abstract class PickupBase : MonoBehaviour
    {
        [Tooltip("Притяжение без «Магнита», юниты (0 — только касание)")]
        [SerializeField] protected float attractRadius = 1.2f;
        [SerializeField] protected float attractSpeed = 9f;
        [Tooltip("Задержка перед подбором после появления, с (чтобы видно было выпадение)")]
        [SerializeField] protected float pickupDelay = 0.25f;

        protected HeroController Hero;
        float _age;
        bool _taken, _forced;
        static readonly System.Collections.Generic.List<PickupBase> All = new System.Collections.Generic.List<PickupBase>();

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        /// <summary>После зачистки комнаты сферы маны летят к герою (GDD §7.9).</summary>
        public static void AttractAll<T>() where T : PickupBase
        {
            foreach (var p in All) if (p is T) p._forced = true;
        }

        protected virtual bool Magnetic => true;

        protected virtual void Update()
        {
            _age += Time.deltaTime;
            if (_taken || _age < pickupDelay) return;
            if (Hero == null) Hero = FindAnyObjectByType<HeroController>();
            if (Hero == null || Hero.State.IsDead) return;
            float radius = attractRadius;
            var mods = CombatContext.ModsOrDefault;
            if (Magnetic && mods != null && mods.Magnet) radius = Mathf.Max(radius, mods.MagnetRadius);
            if (_forced) radius = float.MaxValue;
            Vector2 to = Hero.transform.position - transform.position;
            if (to.magnitude <= 0.35f)
            {
                _taken = true; Collect(Hero);
                var lib = CombatContext.Current ? CombatContext.Current.FxLib : null;
                if (lib && lib.pickupSparkle) CombatContext.Fx(lib.pickupSparkle, transform.position, 0f, 1f, 31);
                Destroy(gameObject); return;
            }
            if (to.magnitude <= radius) transform.position += (Vector3)(to.normalized * attractSpeed * Time.deltaTime);
        }

        protected abstract void Collect(HeroController hero);
    }
}

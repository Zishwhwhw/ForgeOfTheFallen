using FotF.Data;
using FotF.View.Combat;
using UnityEngine;

namespace FotF.View.World.Hazards
{
    /// <summary>
    /// Разрушаемое укрытие / бочка (GDD §8.4): блокирует снаряды (слой Cover), принимает урон от всех, ломается.
    /// Обломки (дочерний объект) исчезают через пару секунд (GDD §10.2). HP — constants.json environment.coverHp, или своё (&gt;0).
    /// </summary>
    public sealed class DestructibleView : MonoBehaviour, IDamageable
    {
        [Tooltip("0 — из данных (environment.coverHp)")]
        [SerializeField] int hpOverride;
        [SerializeField] SpriteRenderer body;
        [SerializeField] Collider2D blocker;
        [Tooltip("Обломки: включаются при поломке, исчезают через environment.debrisSeconds")]
        [SerializeField] GameObject debris;
        [SerializeField] Material flashMaterial;

        int _hp;
        bool _broken;
        Material _normal;
        float _flashLeft;

        public Team Team => Team.Neutral;
        public bool Broken => _broken;

        BalanceConstants C => CombatContext.Current && CombatContext.Current.Database ? CombatContext.Current.Database.constants : null;

        void Start()
        {
            _hp = hpOverride > 0 ? hpOverride : C ? C.environment.coverHp : new BalanceConstants.Environment().coverHp;
            if (body) _normal = body.sharedMaterial;
            if (debris) debris.SetActive(false);
        }

        public void TakeHit(in HitInfo hit)
        {
            if (_broken || hit.Amount <= 0) return;
            _hp -= hit.Amount;
            if (body && flashMaterial) { body.sharedMaterial = flashMaterial; _flashLeft = 0.05f; }
            if (_hp <= 0) Break();
        }

        void Break()
        {
            _broken = true;
            if (blocker) blocker.enabled = false;
            if (body) body.enabled = false;
            if (debris)
            {
                debris.SetActive(true);
                Destroy(debris, C ? C.environment.debrisSeconds : 2f);
            }
            GameFeel.Shake(0.5f);
        }

        void Update()
        {
            if (_flashLeft > 0f && (_flashLeft -= Time.deltaTime) <= 0f && body) body.sharedMaterial = _normal;
        }
    }
}

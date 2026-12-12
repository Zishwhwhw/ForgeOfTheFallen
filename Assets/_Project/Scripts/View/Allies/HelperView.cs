using System.Collections.Generic;
using FotF.Data;
using FotF.Logic;
using FotF.Logic.Allies;
using FotF.Logic.Combat;
using FotF.View.Combat;
using FotF.View.Enemies;
using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.Allies
{
    /// <summary>
    /// Спутник из клетки помощника (GDD §8.3, решение владельца 13.12): держится рядом с героем и стреляет в ближайшего врага
    /// до конца этажа. Неуязвим (не IDamageable) — простой помощник, не цель врагов. Числа — constants.json helper.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class HelperView : MonoBehaviour
    {
        [SerializeField] ProjectileView projectilePrefab;
        [SerializeField] SpriteRenderer body;

        static readonly List<HelperView> All = new List<HelperView>();
        static readonly List<Vec2> Positions = new List<Vec2>();
        static readonly List<EnemyController> Alive = new List<EnemyController>();

        HeroController _hero;
        HelperSpec _spec;
        readonly HelperState _state = new HelperState();
        Rigidbody2D _rb;
        Vector2 _velocity;

        public void Bind(HeroController hero)
        {
            _hero = hero;
            var c = CombatContext.Current && CombatContext.Current.Database && CombatContext.Current.Database.constants
                ? CombatContext.Current.Database.constants.helper : new BalanceConstants.Helper();
            _spec = new HelperSpec { Damage = c.damage, AttacksPerSecond = c.attacksPerSecond, Range = c.range, ProjectileSpeed = c.projectileSpeed, FollowDistance = c.followDistance, MoveSpeed = c.moveSpeed };
        }

        /// <summary>Новый этаж / арена босса: спутник уходит.</summary>
        public static void DismissAll()
        {
            foreach (var h in All.ToArray()) if (h) Destroy(h.gameObject);
            All.Clear();
        }

        void Awake() { _rb = GetComponent<Rigidbody2D>(); All.Add(this); }
        void OnDestroy() => All.Remove(this);

        void Update()
        {
            if (_hero == null || _spec == null) return;
            if (_hero.State.IsDead) { _velocity = Vector2.zero; return; }
            _velocity = HelperBrain.Follow(transform.position.ToVec(), _hero.transform.position.ToVec(), _spec).ToVector();

            Positions.Clear(); Alive.Clear();
            foreach (var e in EnemyController.Active) if (e && !e.State.IsDead) { Alive.Add(e); Positions.Add(e.transform.position.ToVec()); }
            int t = HelperBrain.Target(transform.position.ToVec(), Positions, _spec.Range);
            if (body && t >= 0) body.flipX = Alive[t].transform.position.x < transform.position.x;
            if (!HelperBrain.TryShoot(_state, _spec, t >= 0, Time.deltaTime) || !projectilePrefab) return;
            Vector2 dir = ((Vector2)Alive[t].transform.position - (Vector2)transform.position).normalized;
            var p = Instantiate(projectilePrefab, transform.position, Quaternion.identity);
            p.Launch(new ProjectileShot { AngleDeg = dir.Deg(), Speed = _spec.ProjectileSpeed, Lifetime = _spec.Range / Mathf.Max(0.1f, _spec.ProjectileSpeed) + 0.1f, Hit = new HitPayload { Damage = _spec.Damage } }, Team.Player);
        }

        void FixedUpdate() { if (_rb) _rb.linearVelocity = _velocity; }
    }
}

using System;
using System.Collections.Generic;
using FotF.Data;
using FotF.Logic;
using FotF.Logic.Boss;
using FotF.Logic.Combat;
using FotF.Logic.Enemies;
using FotF.View.Animation;
using FotF.View.Combat;
using FotF.View.Enemies;
using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.Boss
{
    /// <summary>
    /// Голем из доспехов (GDD §7.5): 3 фазы, атаки и телеграфы из GolemBrain (Logic), щиты-миньоны во 2-й фазе,
    /// ярость на 15%. Числа — BossDefinition (bosses.json). View: движение, зоны, снаряды, ударная волна, отклик.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class BossGolemController : MonoBehaviour, IDamageable
    {
        [SerializeField] BossDefinition definition;
        [SerializeField] DirectionalSpriteAnimator body;
        [SerializeField] SpriteFlash flash;
        [SerializeField] TelegraphView telegraph;
        [Tooltip("Снаряд шлема и пуль кольца")]
        [SerializeField] ProjectileView projectilePrefab;
        [SerializeField] float projectileLifetime = 4f;
        [SerializeField] ShockwaveView shockwavePrefab;
        [SerializeField] ShieldMinionController minionPrefab;
        [SerializeField] Collider2D bodyCollider;
        [SerializeField] DamageNumberView damageNumberPrefab;
        [SerializeField] Vector3 numberOffset = new Vector3(0f, 2f, 0f);
        [SerializeField] float heroRadius = 0.35f;
        [SerializeField] float contactRadius = 1.4f;

        public BossState State { get; } = new BossState();
        public BossSpec Spec { get; private set; }
        public Team Team => Team.Enemy;
        public bool Started { get; private set; }

        public event Action<BossGolemController> Died;
        public event Action<int> PhaseChanged;
        public event Action RageStarted;

        Rigidbody2D _rb;
        HeroController _hero;
        IRandom _rng;
        Vector2 _velocity;
        float _contactCooldown;
        readonly List<ShieldMinionController> _minions = new List<ShieldMinionController>();

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rng = new SeededRandom(GetEntityId().GetHashCode());
            Spec = Bridge.DataBridge.Boss(definition);
            GolemBrain.Init(State, Spec);
        }

        /// <summary>Начать бой (герой вошёл на арену, двери заперты). До этого босс стоит.</summary>
        public void Begin(HeroController hero) { _hero = hero; Started = true; }

        void Update()
        {
            if (!Started || State.IsDead) return;
            float dt = Time.deltaTime;
            if (_contactCooldown > 0f) _contactCooldown -= dt;
            Vector2 self = transform.position;
            Vector2 heroPos = _hero ? (Vector2)_hero.transform.position : self;
            int hpBefore = State.Hp;
            var o = GolemBrain.Tick(State, Spec, self.ToVec(), heroPos.ToVec(), CombatContext.StatusRulesOrDefault, dt, _rng);
            if (State.Hp < hpBefore) ShowNumber(hpBefore - State.Hp, false);    // урон статусами

            _velocity = o.Velocity.ToVector();
            if (telegraph) telegraph.Show(o.Telegraph);
            if (o.RageStarted) { RageStarted?.Invoke(); foreach (var m in _minions) if (m) m.Rage = Spec.RageSpeedMultiplier; }

            switch (o.Action)
            {
                case BossAction.PhaseChanged: PhaseChanged?.Invoke(o.PhaseIndex); if (body) body.Play("transition", true); break;
                case BossAction.SpawnMinions: SpawnMinions(o.MinionCount, o.MinionMaxHp); break;
                case BossAction.AttackHit: Hit(o, self, heroPos); break;
                case BossAction.Died: Die(); return;
            }

            if (o.DamagingContact && _hero && _contactCooldown <= 0f && Vector2.Distance(self, heroPos) <= contactRadius + heroRadius)
            {
                _contactCooldown = 0.5f;
                _hero.TakeHit(HitInfo.FromEnemy(o.Attack.Damage, (heroPos - self).normalized, self, false));
            }

            if (body)
            {
                if (_velocity.sqrMagnitude > 0.01f) body.SetFacing(_velocity);
                else if (_hero) body.SetFacing(heroPos - self);
                body.Play(State.Phase == BossPhase.Windup ? "windup" : State.Phase == BossPhase.Active ? "dash" : _velocity.sqrMagnitude > 0.01f ? "walk" : "idle");
            }
        }

        void Hit(in BossOutput o, Vector2 self, Vector2 heroPos)
        {
            var a = o.Attack;
            if (o.ProjectileAngles != null && projectilePrefab)
            {
                foreach (var ang in o.ProjectileAngles)
                    Instantiate(projectilePrefab, self + VecExt.Dir(ang) * 1.2f, Quaternion.identity).LaunchEnemy(ang, o.ProjectileSpeed, projectileLifetime, a);
                return;
            }
            if (o.AttackId == "shockwave")
            {
                if (shockwavePrefab) Instantiate(shockwavePrefab, self, Quaternion.identity).Run(a.Damage, a.ProjectileSpeed, Spec.ShockwaveMaxRadius, a.Length, heroRadius);
                return;
            }
            if (a.Shape == AttackShape.Circle)
            {
                Vector2 at = o.AttackPoint.ToVector();
                if (_hero && HeroDefense.Hits(a, at.ToVec(), heroPos.ToVec(), heroRadius))
                    _hero.TakeHit(HitInfo.FromEnemy(a.Damage, (heroPos - at).normalized, at, false));
                GameFeel.HeavyHit();
                if (CombatContext.Current) CombatContext.Current.Explosion(at, a.Radius);
            }
        }

        void SpawnMinions(int count, int maxHp)
        {
            if (minionPrefab == null) { Debug.LogWarning("[Boss] нет префаба щита-миньона", this); return; }
            int ram = 0;
            foreach (var p in Spec.Phases) foreach (var at in p.Attacks) if (at.Id == "shield_ram") ram = at.Damage;
            for (int i = 0; i < count; i++)
            {
                var m = Instantiate(minionPrefab, transform.position + (Vector3)(VecExt.Dir(90f + 180f * i) * 1.5f), Quaternion.identity, transform.parent);
                m.Init(this, _hero, i, maxHp, ram);
                if (State.Raged) m.Rage = Spec.RageSpeedMultiplier;
                _minions.Add(m);
            }
        }

        void FixedUpdate() => _rb.linearVelocity = State.IsDead ? Vector2.zero : _velocity;

        public void TakeHit(in HitInfo hit)
        {
            if (!Started || State.IsDead || hit.Source == Team.Enemy) return;
            int dealt = GolemBrain.ApplyHit(State, hit.Payload, CombatContext.StatusRulesOrDefault, _rng);
            if (dealt <= 0) return;
            ShowNumber(dealt, hit.IsCrit);
            if (flash) flash.Flash();
            CombatContext.HitFx((Vector2)transform.position + Vector2.up * 0.8f, hit.Payload.Elements);
            if (State.Hp <= 0) { State.Phase = BossPhase.Dead; Die(); }
        }

        void ShowNumber(int amount, bool crit)
        {
            if (damageNumberPrefab)
                Instantiate(damageNumberPrefab, transform.position + numberOffset + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.3f), Quaternion.identity).Show(amount, crit);
            else if (CombatContext.Current) CombatContext.Current.ShowDamage(transform.position + numberOffset, amount, crit);
        }

        void Die()
        {
            if (telegraph) telegraph.Show(default);
            if (bodyCollider) bodyCollider.enabled = false;
            _rb.linearVelocity = Vector2.zero; _rb.simulated = false;
            foreach (var m in _minions) if (m) m.Kill();
            if (body) body.Play("death", true);
            GameFeel.HeavyHit(); GameFeel.Shake(3f);
            Died?.Invoke(this);
        }
    }
}

using FotF.Logic;
using FotF.Logic.Boss;
using FotF.Logic.Combat;
using FotF.Logic.Enemies;
using FotF.State;
using FotF.View.Animation;
using FotF.View.Combat;
using FotF.View.Enemies;
using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.Boss
{
    /// <summary>Щит-миньон 2-й фазы Голема: прикрывает тело от снарядов, таранит по линии (ShieldMinionBrain).</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class ShieldMinionController : MonoBehaviour, IDamageable
    {
        [SerializeField] DirectionalSpriteAnimator body;
        [SerializeField] SpriteFlash flash;
        [SerializeField] TelegraphView telegraph;
        [SerializeField] Collider2D bodyCollider;
        [SerializeField] float heroRadius = 0.35f;
        [SerializeField] float contactRadius = 0.7f;

        public EnemyState State { get; } = new EnemyState();
        public Team Team => Team.Enemy;
        public float Rage { get; set; } = 1f;

        Rigidbody2D _rb;
        BossGolemController _golem;
        HeroController _hero;
        int _index, _ram;
        Vector2 _velocity;
        float _contactCooldown;
        IRandom _rng;

        void Awake() { _rb = GetComponent<Rigidbody2D>(); _rng = new SeededRandom(GetEntityId().GetHashCode()); }

        public void Init(BossGolemController golem, HeroController hero, int index, int maxHp, int ramDamage)
        {
            _golem = golem; _hero = hero; _index = index; _ram = ramDamage;
            State.MaxHp = State.Hp = Mathf.Max(1, maxHp);
            State.Phase = EnemyPhase.Chase;
        }

        void Update()
        {
            if (State.IsDead || _golem == null || _hero == null) return;
            if (_contactCooldown > 0f) _contactCooldown -= Time.deltaTime;
            Vector2 self = transform.position, heroPos = _hero.transform.position;
            var o = ShieldMinionBrain.Tick(State, self.ToVec(), ((Vector2)_golem.transform.position).ToVec(), heroPos.ToVec(), _index, _ram, Time.deltaTime, Rage);
            _velocity = o.Velocity.ToVector();
            if (telegraph) telegraph.Show(o.Telegraph);
            if (o.DamagingContact && _contactCooldown <= 0f && Vector2.Distance(self, heroPos) <= contactRadius + heroRadius)
            {
                _contactCooldown = 0.5f;
                _hero.TakeHit(HitInfo.FromEnemy(o.Attack.Damage, (heroPos - self).normalized, self, false));
            }
            if (body) { body.SetFacing(VecExt.Dir(o.FacingDeg)); body.Play(State.Phase == EnemyPhase.Windup ? "windup" : State.Phase == EnemyPhase.Lunge ? "dash" : _velocity.sqrMagnitude > 0.01f ? "walk" : "idle"); }
        }

        void FixedUpdate() => _rb.linearVelocity = State.IsDead ? Vector2.zero : _velocity;

        public void TakeHit(in HitInfo hit)
        {
            if (State.IsDead || hit.Source == Team.Enemy) return;
            var r = EnemyCombat.ApplyHit(State, null, hit.Payload, (hit.SourcePosition - (Vector2)transform.position).ToVec(), hit.IsProjectile, hit.IsArea,
                                         CombatContext.StatusRulesOrDefault, _rng);
            if (r.Outcome != HitOutcome.Hit) return;
            if (CombatContext.Current) CombatContext.Current.ShowDamage(transform.position + Vector3.up, r.Dealt, hit.IsCrit);
            if (flash) flash.Flash();
            if (r.Killed) Kill();
        }

        public void Kill()
        {
            State.Phase = EnemyPhase.Dead;
            if (telegraph) telegraph.Show(default);
            if (bodyCollider) bodyCollider.enabled = false;
            _rb.linearVelocity = Vector2.zero; _rb.simulated = false;
            if (body) body.Play("death", true);
        }
    }
}

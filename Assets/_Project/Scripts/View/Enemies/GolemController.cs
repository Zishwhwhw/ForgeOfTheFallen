using System;
using System.Collections.Generic;
using FotF.Data;
using FotF.Logic.Status;
using FotF.State;
using FotF.View.Combat;
using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.Enemies
{
    /// <summary>
    /// Босс Голем из доспехов (Docs/design/Босс Голем.md, GDD §7.7). Фазы по HP, атаки — из BossDefinition:
    /// Circle — красный круг (кулак у героя, топот у тела), Ring — ударная волна (без count) или кольцо пуль (с count),
    /// Fan — веер шлемов, Line — рывок по линии (в фазе с миньонами таранят щиты). Ярость: всё быстрее.
    /// Каждая фаза видна: Голем теряет части (масштаб и цвет тела).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class GolemController : MonoBehaviour, IDamageable
    {
        [SerializeField] BossDefinition definition;
        [SerializeField] GameFeelDefinition feel;
        [SerializeField] StatusCatalog statuses;
        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteFlash flash;
        [SerializeField] Collider2D bodyCollider;
        [SerializeField] DamageNumberView damageNumberPrefab;

        [Header("Телеграфы (красное на полу, п.86)")]
        [SerializeField] SpriteRenderer circleZone;
        [SerializeField] SpriteRenderer lineZone;
        [SerializeField] LineRenderer ring;

        [Header("Снаряды и миньоны")]
        [SerializeField] ProjectileView helmetPrefab;
        [SerializeField] ProjectileView orbPrefab;
        [SerializeField] EnemyController shieldMinionPrefab;

        [Header("Вид фаз")]
        [SerializeField] Color[] phaseTints = { Color.white, new Color(0.8f, 0.82f, 0.9f), new Color(1f, 0.62f, 0.35f) };
        [SerializeField] float[] phaseScales = { 1f, 0.85f, 0.65f };

        public EnemyState State { get; } = new EnemyState();
        public Team Team => Team.Enemy;
        public BossDefinition Definition => definition;
        public int Phase { get; private set; }
        public bool Raging { get; private set; }
        /// <summary>Побеждён (после растворения) — сборщик этажа выдаёт награду.</summary>
        public event Action<GolemController> Defeated;

        enum Step { Idle, Windup, Act, Recover, Dying }
        Step _step;
        float _t, _cooldown = 1.5f;
        int _attackCursor;
        BossDefinition.Attack _attack;
        Vector2 _aimPoint, _dashDir;
        bool _hitThisAttack;
        float _ringRadius;
        HeroController _hero;
        Rigidbody2D _rb;
        StatusConfig[] _statusConfigs;
        readonly FotF.Logic.SeededRandom _rng = new FotF.Logic.SeededRandom(Environment.TickCount);
        readonly List<EnemyController> _minions = new List<EnemyController>();
        Vector3 _baseScale;
        static readonly List<Collider2D> Hits = new List<Collider2D>();

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            State.MaxHp = State.Hp = definition ? definition.maxHp : 1500;
            State.IsBoss = true;
            _statusConfigs = StatusConfigs.From(statuses);
            _baseScale = body ? body.transform.localScale : Vector3.one;
            Zones(false, false); if (ring) ring.enabled = false;
            ApplyPhaseLook();
        }

        public void SetTarget(HeroController hero) => _hero = hero;

        float Speed => Raging && definition ? definition.rageSpeedMultiplier : 1f;
        BossDefinition.Phase CurrentPhase => definition.phases[Mathf.Clamp(Phase, 0, definition.phases.Length - 1)];
        bool MinionsAlive { get { _minions.RemoveAll(m => m == null || m.State.IsDead); return _minions.Count > 0; } }

        void Update()
        {
            if (_step == Step.Dying || definition == null) return;
            if (_hero == null) _hero = FindAnyObjectByType<HeroController>();
            float dt = Time.deltaTime * Speed;

            var st = StatusEffects.Tick(State, _statusConfigs, Time.deltaTime);
            if (st.Damage > 0) Damage(st.Damage, false);
            if (_step == Step.Dying) return;

            switch (_step)
            {
                case Step.Idle:
                    _rb.linearVelocity = Vector2.zero;
                    _cooldown -= dt;
                    if (_cooldown <= 0f && _hero && !_hero.State.IsDead) BeginAttack();
                    break;
                case Step.Windup:
                    _t += dt;
                    TrackTelegraph();
                    if (_t >= Mathf.Max(0.3f, _attack.windupSeconds)) { Zones(false, false); Act(); }
                    break;
                case Step.Act:
                    _t += dt;
                    TickAct(dt);
                    break;
                case Step.Recover:
                    _rb.linearVelocity = Vector2.zero;
                    _t += dt;
                    if (_t >= 0.6f) { _step = Step.Idle; _cooldown = 1.1f; }
                    break;
            }
        }

        // ── Атаки ──
        void BeginAttack()
        {
            var attacks = CurrentPhase.attacks;
            if (attacks.Length == 0) return;
            for (int i = 0; i < attacks.Length; i++)
            {
                var a = attacks[(_attackCursor + i) % attacks.Length];
                // в фазе с миньонами таран по линии делают щиты, тело — остальное
                if (a.shape == AttackShape.Line && CurrentPhase.minions != null && CurrentPhase.minions.count > 0) continue;
                _attack = a; _attackCursor = (_attackCursor + i + 1) % attacks.Length;
                break;
            }
            if (_attack == null) return;
            _t = 0f; _step = Step.Windup; _hitThisAttack = false;
            _aimPoint = _attack.id == "stomp" ? (Vector2)transform.position : (Vector2)_hero.transform.position;
            _dashDir = ((Vector2)_hero.transform.position - (Vector2)transform.position).normalized;
            if (_attack.shape == AttackShape.Circle) { Zones(true, false); circleZone.transform.position = _aimPoint; circleZone.transform.localScale = Vector3.one * Mathf.Max(0.5f, _attack.radius) * 2f; }
            if (_attack.shape == AttackShape.Line && _attack.count <= 1) { Zones(false, true); lineZone.transform.position = transform.position; lineZone.transform.right = _dashDir; lineZone.transform.localScale = new Vector3(_attack.speed * 0.5f, 1.4f, 1f); }
            if (body) body.color = new Color32(0xff, 0x88, 0x88, 0xff);                       // замах: краснеет
        }

        void TrackTelegraph()
        {
            if (_attack.shape == AttackShape.Line && lineZone && _t < _attack.windupSeconds * 0.6f && _hero)
            {
                _dashDir = ((Vector2)_hero.transform.position - (Vector2)transform.position).normalized;
                lineZone.transform.right = _dashDir;
            }
        }

        void Act()
        {
            ApplyPhaseLook();
            _t = 0f; _step = Step.Act;
            switch (_attack.shape)
            {
                case AttackShape.Circle:
                    HitHeroInRadius(_aimPoint, _attack.radius, _attack.damage);
                    Finish();
                    break;
                case AttackShape.Ring:
                    if (_attack.count > 1) { Radial(orbPrefab, _attack.count, _attack.damage, _attack.speed); Finish(); }
                    else { _ringRadius = 0.3f; if (ring) ring.enabled = true; }
                    break;
                case AttackShape.Fan:
                    Fan(helmetPrefab, Mathf.Max(1, _attack.count), _attack.damage, _attack.speed, _attack.spreadDegrees);
                    Finish();
                    break;
                case AttackShape.Line:
                    break;                                                                       // рывок — в TickAct
            }
        }

        void TickAct(float dt)
        {
            if (_attack.shape == AttackShape.Ring && _attack.count <= 1)
            {
                _ringRadius += _attack.speed * dt;
                DrawRing(_ringRadius);
                if (!_hitThisAttack && _hero)
                {
                    float d = ((Vector2)_hero.transform.position - (Vector2)transform.position).magnitude;
                    if (Mathf.Abs(d - _ringRadius) < 0.45f && !_hero.State.IsInvulnerable) { HitHero(_attack.damage); _hitThisAttack = true; }  // рывком — сквозь
                }
                if (_ringRadius >= Mathf.Max(3f, _attack.radius)) { if (ring) ring.enabled = false; Finish(); }
                return;
            }
            if (_attack.shape == AttackShape.Line)
            {
                _rb.linearVelocity = _dashDir * _attack.speed * Speed;
                if (!_hitThisAttack) _hitThisAttack = HitHeroInRadius(transform.position, 1.2f, _attack.damage);
                if (_t >= 0.8f) { _rb.linearVelocity = Vector2.zero; Finish(); }
            }
        }

        void Finish() { _step = Step.Recover; _t = 0f; ApplyPhaseLook(); }

        bool HitHeroInRadius(Vector2 at, float radius, int damage)
        {
            if (!_hero) return false;
            if (((Vector2)_hero.transform.position - at).magnitude > radius + 0.3f) return false;
            HitHero(damage);
            return true;
        }

        void HitHero(int damage)
        {
            Vector2 dir = ((Vector2)_hero.transform.position - (Vector2)transform.position).normalized;
            _hero.TakeHit(new HitInfo(damage, false, dir, 0f, Team.Enemy));
        }

        void Radial(ProjectileView prefab, int count, int damage, float speed)
        {
            if (!prefab) return;
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Quaternion.Euler(0, 0, 360f * i / count) * Vector2.right;
                Instantiate(prefab, transform.position + Vector3.up * 0.8f, Quaternion.identity).Launch(dir, speed * Speed, 4f, new HitInfo(damage, false, dir, 0f, Team.Enemy));
            }
        }

        void Fan(ProjectileView prefab, int count, int damage, float speed, float spread)
        {
            if (!prefab || !_hero) return;
            Vector2 at = ((Vector2)_hero.transform.position - (Vector2)transform.position).normalized;
            for (int i = 0; i < count; i++)
            {
                float a = count > 1 ? Mathf.Lerp(-spread * 0.5f, spread * 0.5f, i / (float)(count - 1)) : 0f;
                Vector2 dir = Quaternion.Euler(0, 0, a) * at;
                Instantiate(prefab, transform.position + Vector3.up * 0.8f, Quaternion.identity).Launch(dir, speed * Speed, 3f, new HitInfo(damage, false, dir, 0f, Team.Enemy));
            }
        }

        void DrawRing(float r)
        {
            if (!ring) return;
            ring.positionCount = 48;
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                ring.SetPosition(i, transform.position + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
        }

        void Zones(bool circle, bool line)
        {
            if (circleZone) circleZone.enabled = circle;
            if (lineZone) lineZone.enabled = line;
        }

        // ── Урон и фазы ──
        public void TakeHit(in HitInfo hit)
        {
            if (_step == Step.Dying || hit.Source == Team.Enemy) return;
            if (hit.FromProjectile && MinionsAlive) { if (damageNumberPrefab) Instantiate(damageNumberPrefab, transform.position + Vector3.up * 2f, Quaternion.identity).Show(0, false); return; } // щиты прикрывают тело
            Damage(hit.Amount, hit.IsCrit);
            if (hit.Elements != null && hit.StatusChance > 0f && _statusConfigs != null)
                foreach (var e in hit.Elements)
                    if (StatusEffects.Exists(_statusConfigs, e) && _rng.NextFloat() < hit.StatusChance)
                        StatusEffects.Apply(State, StatusEffects.ConfigFor(_statusConfigs, e), _rng);
        }

        void Damage(int amount, bool crit)
        {
            State.Hp = Mathf.Max(0, State.Hp - amount);
            if (damageNumberPrefab) Instantiate(damageNumberPrefab, transform.position + Vector3.up * 2f + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.4f), Quaternion.identity).Show(amount, crit);
            if (flash) flash.Flash();
            float frac = (float)State.Hp / State.MaxHp;
            int phase = 0;
            for (int i = 0; i < definition.phases.Length; i++) if (frac <= definition.phases[i].untilHpFraction) phase = i + 1;
            phase = Mathf.Min(phase, definition.phases.Length - 1);
            if (phase != Phase) EnterPhase(phase);
            if (!Raging && frac <= definition.rageAtHpFraction) { Raging = true; Announce("Голем в ярости!"); }
            if (State.Hp <= 0) Die();
        }

        void EnterPhase(int phase)
        {
            Phase = phase;
            _attackCursor = 0;
            ApplyPhaseLook();
            var m = CurrentPhase.minions;
            if (m != null && m.count > 0 && shieldMinionPrefab)
                for (int i = 0; i < m.count; i++)
                {
                    var e = Instantiate(shieldMinionPrefab, transform.position + new Vector3(i == 0 ? -2f : 2f, 1f), Quaternion.identity, transform.parent);
                    if (m.maxHp > 0) e.OverrideMaxHp(m.maxHp);
                    e.SetTarget(_hero);
                    _minions.Add(e);
                }
            if (phase > 0 && definition.phases.Length > phase && (CurrentPhase.minions == null || CurrentPhase.minions.count == 0))
                foreach (var e in _minions) if (e && !e.State.IsDead) e.TakeHit(new HitInfo(99999, false, Vector2.zero, 0f, Team.Player));   // фаза ядра: щиты рассыпаются
            Announce(phase == 1 ? "Голем сбросил руки" : "Ядро-сердце!");
        }

        void ApplyPhaseLook()
        {
            if (!body) return;
            int p = Mathf.Clamp(Phase, 0, phaseTints.Length - 1);
            body.color = phaseTints[p];
            body.transform.localScale = _baseScale * phaseScales[Mathf.Clamp(Phase, 0, phaseScales.Length - 1)];
        }

        void Die()
        {
            _step = Step.Dying;
            Zones(false, false); if (ring) ring.enabled = false;
            _rb.linearVelocity = Vector2.zero; _rb.simulated = false;
            if (bodyCollider) bodyCollider.enabled = false;
            foreach (var e in _minions) if (e && !e.State.IsDead) e.TakeHit(new HitInfo(99999, false, Vector2.zero, 0f, Team.Player));
            HitStop.Request(0.08f);
            StartCoroutine(DeathSequence());
        }

        /// <summary>GDD §10.2: вспышка → «лежит» ~1.5 с → растворяется в угли (пока — затухание; шейдер — с артом).</summary>
        System.Collections.IEnumerator DeathSequence()
        {
            if (flash) flash.Flash(0.2f);
            yield return new WaitForSeconds(0.2f);
            if (body) { body.transform.localRotation = Quaternion.Euler(0, 0, 90f); body.color = new Color(0.55f, 0.5f, 0.5f); }
            yield return new WaitForSeconds(feel ? feel.death.bossLieSeconds : 1.5f);
            float dur = feel ? feel.death.bossDissolveSeconds : 1f, t = 0f;
            var c0 = body ? body.color : Color.white;
            while (t < dur)
            {
                t += Time.deltaTime;
                if (body) body.color = Color.Lerp(c0, new Color(0.97f, 0.46f, 0.13f, 0f), t / dur);   // угли #f77622 → пепел
                yield return null;
            }
            Defeated?.Invoke(this);
            gameObject.SetActive(false);
        }

        void Announce(string text)
        {
            var hud = FindAnyObjectByType<UI.HeroHudView>();
            if (hud) hud.ShowAnnouncement(text);
        }
    }
}

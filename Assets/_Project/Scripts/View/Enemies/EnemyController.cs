using System;
using System.Collections.Generic;
using FotF.Data;
using FotF.Logic;
using FotF.Logic.Combat;
using FotF.Logic.Enemies;
using FotF.Logic.Status;
using FotF.State;
using FotF.View.Animation;
using FotF.View.Combat;
using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.Enemies
{
    /// <summary>
    /// Любой враг на сцене. Решения — мозг из Logic (EnemyBrains по special.type из данных); здесь сенсоры
    /// (позиция героя, видимость, союзники), исполнение EnemyOutput (телеграф, удар, выстрел, пикирование, луч, призыв)
    /// и отклик (цифры, вспышка, отбрасывание). Один префаб на вид врага, числа — в EnemyDefinition.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyController : MonoBehaviour, IDamageable
    {
        [SerializeField] EnemyDefinition definition;
        [SerializeField] DirectionalSpriteAnimator body;
        [SerializeField] SpriteFlash flash;
        [Tooltip("Красная зона замаха на полу (GDD п.86)")]
        [SerializeField] TelegraphView telegraph;
        [Tooltip("Снаряд врага (стрела, болт). Нужен стрелкам")]
        [SerializeField] ProjectileView projectilePrefab;
        [SerializeField] float projectileLifetime = 3f;
        [Tooltip("Луч культиста к союзнику")]
        [SerializeField] LineRenderer beam;
        [SerializeField] Collider2D bodyCollider;
        [Tooltip("Смерть по GDD §10.2 (мерцание → сплющивание → труп). Нет — играется клип death")]
        [SerializeField] EnemyDeathView death;
        [SerializeField] DamageNumberView damageNumberPrefab;
        [SerializeField] Vector3 numberOffset = new Vector3(0f, 1f, 0f);
        [Tooltip("Стены и укрытия: закрывают видимость стрелкам")]
        [SerializeField] LayerMask sightBlockers;
        [Tooltip("Радиус тела героя для попаданий по зоне")]
        [SerializeField] float heroRadius = 0.35f;
        [Tooltip("Радиус касания при пикировании/выпаде")]
        [SerializeField] float contactRadius = 0.6f;
        [Tooltip("Затухание отбрасывания, 1/с")]
        [SerializeField] float knockbackDamping = 12f;
        [Tooltip("Слой полёта (мышь, пикирование) — не сталкивается с укрытиями. Пусто/нет слоя — без смены")]
        [SerializeField] string flyingLayerName = "EnemyFlying";

        /// <summary>Все живые враги сцены (сенсоры союзников, «Цепная реакция», поддержка культиста).</summary>
        public static readonly List<EnemyController> Active = new List<EnemyController>();

        public EnemyDefinition Definition => definition;
        public EnemyState State { get; } = new EnemyState();
        public EnemySpec Spec { get; private set; }
        public EnemyBrainBase Brain { get; private set; }
        public Team Team => Team.Enemy;
        public bool IsElite => Spec != null && Spec.Tier != EnemyTier.Normal;

        public event Action<EnemyController> Died;
        /// <summary>Сейчас в воздухе (летучая мышь, пикирование): пол — лава и шипы не задевают.</summary>
        public bool Flying { get; private set; }
        /// <summary>Появился новый враг от этого (дети слизня, подмога капитана) — комната должна его посчитать.</summary>
        public event Action<EnemyController> ChildSpawned;

        Rigidbody2D _rb;
        HeroController _target;
        IRandom _rng;
        Vector2 _desired, _knockback;
        float _contactCooldown;
        int _groundLayer, _flyingLayer = -1;
        bool _initialized;
        readonly List<AllyInfo> _allies = new List<AllyInfo>();
        readonly List<EnemyController> _allyRefs = new List<EnemyController>();

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _groundLayer = gameObject.layer;
            if (!string.IsNullOrEmpty(flyingLayerName)) _flyingLayer = LayerMask.NameToLayer(flyingLayerName);
            _rng = new SeededRandom(GetEntityId().GetHashCode());
            if (beam) beam.enabled = false;
        }

        void Start() { if (!_initialized) Init(null); }
        void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        void OnDisable() { Active.Remove(this); }

        /// <summary>Настроить врага. spec = null — из EnemyDefinition префаба.</summary>
        public void Init(EnemySpec spec)
        {
            _initialized = true;
            var bridge = CombatContext.Current ? CombatContext.Current.Bridge : null;
            Spec = spec ?? bridge?.Enemy(definition?.id) ?? Bridge.DataBridge.Enemy(definition);
            Func<string, EnemySpec> lookup = id => bridge?.Enemy(id);
            Brain = EnemyBrains.Create(Spec, lookup);
            Brain.Init(State);
        }

        /// <summary>Ребёнок слизня: своя стадия и HP.</summary>
        public void InitAsChild(int parentStage, int maxHp, EnemySpec spec)
        {
            Init(spec);
            SlimeSplit.InitChild(State, parentStage, maxHp);
        }

        public void SetTarget(HeroController hero) => _target = hero;

        void Update()
        {
            if (!_initialized || State.IsDead) return;
            if (_target == null) _target = FindAnyObjectByType<HeroController>();
            float dt = Time.deltaTime;
            if (_contactCooldown > 0f) _contactCooldown -= dt;

            Vector2 self = transform.position;
            Vector2 heroPos = _target ? (Vector2)_target.transform.position : self + Vector2.right * 999f;
            bool heroAlive = _target && !_target.State.IsDead;
            var sense = new EnemySense
            {
                Self = self.ToVec(),
                Target = heroAlive ? heroPos.ToVec() : (self + Vector2.right * 999f).ToVec(),
                TargetVisible = heroAlive && (sightBlockers.value == 0 || !Physics2D.Linecast(self, heroPos, sightBlockers)),
                OthersAlive = Active.Count - 1,
                Allies = CollectAllies(self),
            };

            var o = EnemyRuntime.Tick(State, Brain, sense, CombatContext.StatusRulesOrDefault, dt, _rng);
            if (o.StatusDamage > 0) ShowNumber(o.StatusDamage, false);
            if (o.DiedFromStatus) { Die(); return; }

            _desired = o.Velocity.ToVector();
            Flying = o.Flying;
            if (_flyingLayer >= 0) gameObject.layer = o.Flying ? _flyingLayer : _groundLayer;
            if (telegraph) telegraph.Show(o.Telegraph);
            if (beam) beam.enabled = false;
            Execute(o, self, heroPos, heroAlive);

            if (heroAlive && _contactCooldown <= 0f && Vector2.Distance(self, heroPos) <= contactRadius + heroRadius)
            {                                                  // касание любого врага ранит (решение владельца 13.12)
                var eco = CombatContext.Current ? CombatContext.Current.Economy : null;
                int dmg = ContactDamage.Amount(State.Phase, o.DamagingContact, o.Attack.Damage, eco != null ? eco.ContactDamage : 5);
                if (dmg > 0)
                {
                    _contactCooldown = eco != null ? eco.ContactCooldown : 0.5f;
                    _target.TakeHit(HitInfo.FromEnemy(dmg, (heroPos - self).normalized, self, false));
                }
            }

            if (body)
            {
                body.SetFacing(VecExt.Dir(o.FacingDeg));
                if (!_oneShotPlaying) body.Play(AnimFor(o));
            }
        }

        bool _oneShotPlaying;

        string AnimFor(in EnemyOutput o)
        {
            switch (State.Phase)
            {
                case EnemyPhase.Windup: return "windup";
                case EnemyPhase.Recover: return "attack";
                case EnemyPhase.Stunned: return "idle";
                case EnemyPhase.Disguised: return "disguised";
                case EnemyPhase.Statue: return "statue";
                case EnemyPhase.Dive: case EnemyPhase.Lunge: return "dash";
                case EnemyPhase.Channel: return "cast";
                default: return o.Velocity.SqrLength > 0.01f ? "walk" : "idle";
            }
        }

        IReadOnlyList<AllyInfo> CollectAllies(Vector2 self)
        {
            _allies.Clear(); _allyRefs.Clear();
            foreach (var e in Active)
            {
                if (e == this || e.State.IsDead || !e._initialized) continue;
                _allies.Add(new AllyInfo(((Vector2)e.transform.position).ToVec(), e.State.MaxHp > 0 ? (float)e.State.Hp / e.State.MaxHp : 1f, e.State.Shield > 0));
                _allyRefs.Add(e);
            }
            return _allies;
        }

        void Execute(in EnemyOutput o, Vector2 self, Vector2 heroPos, bool heroAlive)
        {
            var a = o.Attack;
            switch (o.Action)
            {
                case EnemyAction.MeleeStrike:
                case EnemyAction.Land:
                    if (heroAlive && HeroDefense.Hits(a, self.ToVec(), heroPos.ToVec(), heroRadius))
                        _target.TakeHit(HitInfo.FromEnemy(a.Damage, (heroPos - self).normalized, self, false,
                            a.PoisonChance > 0f ? Element.Poison : Element.Physical, a.PoisonChance));
                    if (o.Action == EnemyAction.Land) GameFeel.Shake(0.5f);
                    break;
                case EnemyAction.Shoot:
                    if (projectilePrefab == null) { Debug.LogWarning($"[Enemy] {Spec.Id}: нет префаба снаряда", this); break; }
                    int n = Mathf.Max(1, a.Count);
                    for (int i = 0; i < n; i++)
                    {
                        float ang = n == 1 ? a.AngleDeg : a.AngleDeg - a.SpreadDeg * 0.5f + a.SpreadDeg * i / (n - 1);
                        Instantiate(projectilePrefab, self + VecExt.Dir(ang) * 0.4f, Quaternion.identity).LaunchEnemy(ang, a.ProjectileSpeed, projectileLifetime, a);
                    }
                    break;
                case EnemyAction.Beam:
                    if (o.BeamTarget >= 0 && o.BeamTarget < _allyRefs.Count)
                    {
                        var ally = _allyRefs[o.BeamTarget];
                        EnemyCombat.Support(ally.State, o.BeamHeal, o.BeamShield);
                        if (beam) { beam.enabled = true; beam.positionCount = 2; beam.SetPosition(0, self); beam.SetPosition(1, ally.transform.position); }
                    }
                    break;
                case EnemyAction.Summon:
                    for (int i = 0; i < o.SummonCount; i++) SpawnChild(o.SummonId, self + UnityEngine.Random.insideUnitCircle * 1.2f, null);
                    PlayOnce("summon");
                    break;
                case EnemyAction.Reveal: PlayOnce("reveal"); break;
                case EnemyAction.Awaken: PlayOnce("awaken"); break;
            }
        }

        void PlayOnce(string anim)
        {
            if (!body) return;
            body.Play(anim, true);
            _oneShotPlaying = true;
            CancelInvoke(nameof(EndOneShot));
            Invoke(nameof(EndOneShot), 0.5f);
        }

        void EndOneShot() => _oneShotPlaying = false;

        void FixedUpdate()
        {
            if (State.IsDead) { _rb.linearVelocity = Vector2.zero; return; }
            _knockback = Geometry.Damp(_knockback.ToVec(), knockbackDamping, Time.fixedDeltaTime).ToVector();
            _rb.linearVelocity = _desired + _knockback;
        }

        public void TakeHit(in HitInfo hit)
        {
            if (!_initialized || State.IsDead || hit.Source == Team.Enemy) return;
            Vector2 self = transform.position;
            var r = EnemyCombat.ApplyHit(State, Brain, hit.Payload, (hit.SourcePosition - self).ToVec(), hit.IsProjectile, hit.IsArea,
                                         CombatContext.StatusRulesOrDefault, _rng);
            if (r.Outcome == HitOutcome.Ignored) return;
            if (r.Outcome == HitOutcome.Blocked) { ShowNumber(0, false); return; }      // щит/неуязвимость: без цифры урона
            ShowNumber(r.Dealt + r.Absorbed, hit.IsCrit);
            if (flash) flash.Flash();
            CombatContext.HitFx(BodyCenter, hit.Payload.Elements);
            if (hit.Payload.HitStop) GameFeel.HeavyHit();
            if (r.Killed) { Die(); return; }
            if (hit.Payload.Knockback > 0f)
                _knockback += Geometry.Knockback(hit.SourcePosition.ToVec(), self.ToVec(), hit.Payload.Knockback, hit.Payload.KnockbackMaxDistance).ToVector();
        }

        Vector2 BodyCenter => bodyCollider ? (Vector2)bodyCollider.bounds.center : (Vector2)transform.position;

        void ShowNumber(int amount, bool crit)
        {
            if (amount <= 0) return;
            if (damageNumberPrefab)
                Instantiate(damageNumberPrefab, transform.position + numberOffset + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.2f), Quaternion.identity).Show(amount, crit);
            else if (CombatContext.Current) CombatContext.Current.ShowDamage(transform.position + numberOffset, amount, crit);
        }

        void Die()
        {
            if (telegraph) telegraph.Show(default);
            if (beam) beam.enabled = false;
            if (bodyCollider) bodyCollider.enabled = false;
            _rb.linearVelocity = Vector2.zero; _rb.simulated = false;
            Active.Remove(this);
            if (death) { if (body) body.enabled = false; death.Play(); }
            else if (body) body.Play("death", true);
            var lib = CombatContext.Current ? CombatContext.Current.FxLib : null;
            if (lib) CombatContext.Fx(lib.deathPuff, BodyCenter, 0f, 1f, 35);
            GameFeel.KillPause();                     // GDD §10.2: микропауза на убийстве
            FotF.View.Audio.AudioDirector.Sfx("kill");
            SpreadStatuses();
            Split();
            Died?.Invoke(this);                       // труп остаётся до конца этажа (GDD §10.2)
        }

        /// <summary>«Цепная реакция»: статусы умершего перекидываются на врагов рядом.</summary>
        void SpreadStatuses()
        {
            var mods = CombatContext.ModsOrDefault;
            if (mods == null || !mods.StatusSpreadOnDeath) return;
            var elements = StatusService.SpreadableOnDeath(State.Statuses);
            if (elements == null || elements.Length == 0) return;
            var rules = CombatContext.StatusRulesOrDefault;
            foreach (var e in Active.ToArray())
                if (e != this && !e.State.IsDead && Vector2.Distance(e.transform.position, transform.position) <= mods.StatusSpreadRadius)
                    foreach (var el in elements) StatusService.Apply(e.State.Statuses, el, rules, _rng);
        }

        void Split()
        {
            var (count, maxHp) = SlimeSplit.Children(Spec, State.Stage);
            for (int i = 0; i < count; i++)
            {
                Vector2 at = (Vector2)transform.position + VecExt.Dir(360f * i / count + 45f) * 0.5f;
                SpawnChild(Spec.Id, at, c => c.InitAsChild(State.Stage, maxHp, Spec));
            }
        }

        void SpawnChild(string enemyId, Vector2 at, Action<EnemyController> setup)
        {
            var ctx = CombatContext.Current;
            var prefab = ctx ? ctx.EnemyPrefab(enemyId) : null;
            if (prefab == null) { Debug.LogWarning($"[Enemy] нет префаба для {enemyId} (CombatContext → Enemy Prefabs)", this); return; }
            var child = Instantiate(prefab, at, Quaternion.identity, transform.parent);
            if (setup != null) setup(child); else child.Init(null);
            child.SetTarget(_target);
            ChildSpawned?.Invoke(child);
        }

        /// <summary>Химера лучник+культист: попадание стрелы лечит и даёт щит врагам рядом с целью.</summary>
        public static void SupportAround(Vector2 at, float radius, float heal, int shield)
        {
            foreach (var e in Active)
                if (!e.State.IsDead && Vector2.Distance(e.transform.position, at) <= radius) EnemyCombat.Support(e.State, heal, shield);
        }

        void OnDrawGizmosSelected()
        {
            if (!definition) return;
            Gizmos.color = new Color(1f, 0f, 0.27f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, definition.strikeRadius);
        }
    }
}

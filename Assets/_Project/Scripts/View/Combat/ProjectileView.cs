using System.Collections.Generic;
using FotF.Logic;
using FotF.Logic.Combat;
using FotF.Logic.Enemies;
using UnityEngine;

namespace FotF.View.Combat
{
    /// <summary>
    /// Снаряд героя или врага. Героя: пробивание (лук), рикошет (пули, посохи), самонаводка, взрыв, цепь, статусы — по ProjectileShot.
    /// Врага: урон/яд по герою, у химеры лучник+культист — лечит и даёт щит врагам рядом с целью.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class ProjectileView : MonoBehaviour
    {
        [SerializeField] LayerMask wallMask;
        [Tooltip("Спрайт снаряда: его кадры подменяет SetLook (снаряды стихий, стрела, дробь)")]
        [SerializeField] SpriteRenderer art;
        [Tooltip("Радиус поиска цели самонаводящимся снарядом, юниты")]
        [SerializeField] float homingRange = 7f;

        Rigidbody2D _body;
        Team _team;
        ProjectileShot _shot;
        HitInfo _enemyHit;
        EnemyAttack _enemyAttack;
        bool _fromEnemy;
        float _angle, _speed, _lifeLeft;
        int _pierceLeft, _bouncesLeft;
        readonly HashSet<IDamageable> _hit = new HashSet<IDamageable>();
        static readonly List<Collider2D> Near = new List<Collider2D>();

        public Team Team => _team;
        FotF.Data.FxAnimation _look; float _lookT;

        /// <summary>Вид снаряда — покадровая анимация вместо спрайта префаба (рисуется остриём вправо).</summary>
        public void SetLook(FotF.Data.FxAnimation look)
        {
            if (!look || look.frames.Length == 0) return;
            if (!art) art = GetComponentInChildren<SpriteRenderer>();
            _look = look; _lookT = 0f;
            if (!art) return;
            art.sprite = look.Frame(0f); art.color = Color.white;
            if (art.transform != transform) art.transform.localScale = Vector3.one * look.scale;     // корень не трогаем — на нём коллайдер
        }

        void Awake() { _body = GetComponent<Rigidbody2D>(); }

        /// <summary>Модификатор комнаты «низкая гравитация пуль» (GDD §8.1, решение 13.12): множители для новых снарядов.</summary>
        public static float WorldSpeedScale { get; private set; } = 1f;
        public static float WorldLifetimeScale { get; private set; } = 1f;
        public static void SetWorldScale(float speed, float lifetime) { WorldSpeedScale = speed > 0f ? speed : 1f; WorldLifetimeScale = lifetime > 0f ? lifetime : 1f; }

        /// <summary>Снаряд героя из AttackPlan.</summary>
        public void Launch(in ProjectileShot shot, Team team)
        {
            _shot = shot; _team = team; _fromEnemy = false;
            _pierceLeft = shot.Pierce; _bouncesLeft = shot.Bounces;
            Go(shot.AngleDeg, shot.Speed, shot.Lifetime);
        }

        /// <summary>Снаряд врага (стрела, болт культиста, выстрел статуи).</summary>
        public void LaunchEnemy(float angleDeg, float speed, float lifetime, in EnemyAttack attack)
        {
            _fromEnemy = true; _team = Team.Enemy; _enemyAttack = attack;
            _enemyHit = HitInfo.FromEnemy(attack.Damage, VecExt.Dir(angleDeg), transform.position, true,
                attack.PoisonChance > 0f ? FotF.Data.Element.Poison : FotF.Data.Element.Physical, attack.PoisonChance);
            Go(angleDeg, speed, lifetime);
        }

        /// <summary>Старый вызов серой коробки: прямой снаряд с готовым HitInfo.</summary>
        public void Launch(Vector2 direction, float speed, float lifetime, in HitInfo hit)
        {
            _fromEnemy = hit.Source == Team.Enemy; _team = hit.Source; _enemyHit = hit;
            _shot = new ProjectileShot { Hit = hit.Payload, Speed = speed, Lifetime = lifetime, AngleDeg = direction.Deg() };
            Go(direction.Deg(), speed, lifetime);
        }

        /// <summary>Отражение мечом («Отражение клинка»): снаряд разворачивается и становится снарядом другой команды.</summary>
        public void Reflect(Team newTeam, int damage)
        {
            _team = newTeam; _fromEnemy = newTeam == Team.Enemy; _hit.Clear();
            if (!_fromEnemy) _shot = new ProjectileShot { Hit = new HitPayload { Damage = damage } };
            Go(_angle + 180f, _speed, Mathf.Max(_lifeLeft, 0.6f), false);
        }

        public int Damage => _fromEnemy ? _enemyHit.Amount : _shot.Hit.Damage;

        void Go(float angle, float speed, float life, bool worldScale = true)
        {
            if (worldScale) { speed *= WorldSpeedScale; life *= WorldLifetimeScale; }
            _angle = angle; _speed = speed; _lifeLeft = life;
            Apply();
        }

        void Apply()
        {
            var dir = VecExt.Dir(_angle);
            transform.right = dir;
            _body.linearVelocity = dir * _speed;
        }

        void Update()
        {
            _lifeLeft -= Time.deltaTime;
            if (_look && art) { _lookT += Time.deltaTime; art.sprite = _look.Frame(_lookT); }
            if (_lifeLeft <= 0f) { Expire(); return; }
            if (!_fromEnemy && _shot.HomingTurnRate > 0f) Home(Time.deltaTime);
        }

        void Home(float dt)
        {
            var filter = new ContactFilter2D { useTriggers = true };
            var ctx = CombatContext.Current;
            if (ctx && ctx.EnemyMask.value != 0) { filter.useLayerMask = true; filter.layerMask = ctx.EnemyMask; }
            Physics2D.OverlapCircle(transform.position, homingRange, filter, Near);
            Vector2 best = Vector2.zero; float bestD = float.MaxValue;
            foreach (var c in Near)
            {
                var t = c.GetComponentInParent<IDamageable>();
                if (t == null || t.Team == _team || _hit.Contains(t)) continue;
                Vector2 to = (Vector2)c.bounds.center - (Vector2)transform.position;
                if (to.sqrMagnitude < bestD) { bestD = to.sqrMagnitude; best = to; }
            }
            if (bestD == float.MaxValue) return;
            _angle = Geometry.SteerDeg(_angle, best.ToVec(), _shot.HomingTurnRate, dt);
            Apply();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (((1 << other.gameObject.layer) & wallMask) != 0) { HitWall(other); return; }
            if (other.TryGetComponent(out ProjectileView _)) return;
            var target = other.GetComponentInParent<IDamageable>();
            if (target == null || target.Team == _team || !_hit.Add(target)) return;

            Vector2 dir = VecExt.Dir(_angle);
            if (_fromEnemy) { HitHero(target, dir); return; }
            HitResolver.Deliver(target, transform.position, _shot.Hit, dir, _team, true, (Vector2)transform.position - dir);
            if (_shot.Hit.ExplosionRadius > 0f || _pierceLeft-- <= 0) Destroy(gameObject);
        }

        void HitHero(IDamageable target, Vector2 dir)
        {
            var h = _enemyHit;
            target.TakeHit(new HitInfo(h.Payload, dir, Team.Enemy, true, false, (Vector2)transform.position - dir, h.Element, h.StatusChance));
            if (_enemyAttack.HealAlliesOnHit) Enemies.EnemyController.SupportAround(transform.position, _enemyAttack.HealRadius, _enemyAttack.HealAmount, _enemyAttack.ShieldAmount);
            Destroy(gameObject);
        }

        void HitWall(Collider2D wall)
        {
            if (!_fromEnemy && _bouncesLeft > 0)
            {
                _bouncesLeft--;
                Vector2 pos = transform.position;
                Vector2 normal = pos - wall.ClosestPoint(pos);
                if (normal.sqrMagnitude < 1e-6f) normal = -VecExt.Dir(_angle);
                _angle = Geometry.RicochetDeg(_angle, normal.ToVec());
                _hit.Clear();
                Apply();
                return;
            }
            var lib = CombatContext.Current ? CombatContext.Current.FxLib : null;
            if (lib) CombatContext.Fx(_fromEnemy ? lib.wallHit : (_look ? lib.HitFor(_shot.Hit.Elements) : lib.wallHit), transform.position, Random.Range(0f, 360f), 1f, 45);
            Expire();
        }

        void Expire()
        {
            if (!_fromEnemy && _shot.Hit.ExplosionRadius > 0f) HitResolver.Explode(transform.position, _shot.Hit, _team, transform.position);
            Destroy(gameObject);
        }
    }
}

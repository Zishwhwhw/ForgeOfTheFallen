using System.Collections.Generic;
using FotF.Data;
using FotF.Logic;
using FotF.State;
using FotF.View.Combat;
using TMPro;
using UnityEngine;

namespace FotF.View.Heroes
{
    /// <summary>
    /// Помощник из клетки (Docs/design/Клетка помощника.md): идёт за героем в 2–4 клетках, стреляет в ближайшего
    /// врага своим оружием (урон × damageMultiplier), отставший телепортируется. Враги бьют ближайшего — героя
    /// или помощника. Гибнет без лута. Числа — HelperDefinition (helpers.json).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class HelperController : MonoBehaviour, IDamageable
    {
        [SerializeField] HelperDefinition definition;
        [SerializeField] WeaponView weapon;
        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteFlash flash;
        [SerializeField] TextMeshPro bubble;
        [SerializeField] DamageNumberView damageNumberPrefab;
        [SerializeField] float bubbleSeconds = 2.5f;

        /// <summary>Живые помощники на сцене (для выбора цели врагами).</summary>
        public static readonly List<HelperController> All = new List<HelperController>();

        public HelperDefinition Definition => definition;
        public Team Team => Team.Player;
        public int Hp { get; private set; }
        public int MaxHp => definition ? definition.maxHp : 1;
        public bool IsDead => Hp <= 0;

        HeroController _hero;
        Rigidbody2D _rb;
        WeaponInstance _weapon;
        IRandom _rng;
        float _cooldown, _bubbleLeft, _retarget;
        IDamageable _targetDmg;
        Transform _targetTf;
        Vector2 _desired;
        readonly List<Collider2D> _near = new List<Collider2D>();

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rng = new SeededRandom(Random.Range(1, int.MaxValue));
            Hp = MaxHp;
            if (bubble) bubble.gameObject.SetActive(false);
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        /// <summary>Освобождён из клетки: идёт за героем до конца забега.</summary>
        public void Init(HeroController hero, string line)
        {
            _hero = hero;
            _weapon = WeaponFactory.Create(definition ? definition.weaponId : null);
            if (weapon) weapon.Show(_weapon);
            Say(line);
            var floor = FindAnyObjectByType<FotF.View.World.FloorRunner>();
            if (floor) floor.FloorBuilt += OnFloorBuilt;
        }

        void OnDestroy()
        {
            var floor = FindAnyObjectByType<FotF.View.World.FloorRunner>();
            if (floor) floor.FloorBuilt -= OnFloorBuilt;
        }

        /// <summary>Новый этаж или арена босса — рядом с героем.</summary>
        void OnFloorBuilt(FotF.View.World.FloorRunner f) => TeleportToHero();

        public void Say(string line)
        {
            if (!bubble || string.IsNullOrEmpty(line)) return;
            bubble.text = line;
            bubble.gameObject.SetActive(true);
            _bubbleLeft = bubbleSeconds;
        }

        void TeleportToHero()
        {
            if (!_hero) return;
            Vector2 offset = Random.insideUnitCircle.normalized * (definition ? definition.followMin : 2f);
            transform.position = _hero.transform.position + (Vector3)offset;
            _rb.position = transform.position;
        }

        void Update()
        {
            if (_bubbleLeft > 0f && (_bubbleLeft -= Time.deltaTime) <= 0f && bubble) bubble.gameObject.SetActive(false);
            if (IsDead || _hero == null || _hero.State.IsDead) { _desired = Vector2.zero; return; }
            var d = definition;
            Vector2 toHero = _hero.transform.position - transform.position;
            float heroDist = toHero.magnitude;
            if (heroDist > d.teleportDistance) { TeleportToHero(); return; }
            _desired = heroDist > d.followMax ? toHero / heroDist * d.moveSpeed
                : heroDist < d.followMin * 0.5f ? -toHero.normalized * d.moveSpeed * 0.5f : Vector2.zero;

            if ((_retarget -= Time.deltaTime) <= 0f) { _retarget = 0.25f; FindTarget(d.attackRange); }
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
            Vector2 aim = _targetTf ? (Vector2)(_targetTf.position - transform.position) : (_desired.sqrMagnitude > 0.01f ? _desired : Vector2.down);
            if (aim.sqrMagnitude > 0.0001f) aim.Normalize();
            if (weapon) weapon.Aim(aim);
            if (body && Mathf.Abs(aim.x) > 0.1f) body.flipX = aim.x < 0f;
            if (_targetTf && _weapon != null && _cooldown <= 0f)
            {
                weapon.Attack(aim, Team, _rng, -1f, new AttackBuff { DamageMultiplier = d.damageMultiplier });
                _cooldown = 1f / Mathf.Max(0.1f, _weapon.AttacksPerSecond);
            }
        }

        void FixedUpdate() => _rb.linearVelocity = IsDead ? Vector2.zero : _desired;

        /// <summary>Ближайший живой враг в радиусе атаки (мимик-сундук и статуя тоже считаются — бьём как герой).</summary>
        void FindTarget(float range)
        {
            _targetDmg = null; _targetTf = null;
            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = 1 << LayerMask.NameToLayer("Enemy") };
            Physics2D.OverlapCircle(transform.position, range, filter, _near);
            float best = float.MaxValue;
            foreach (var c in _near)
            {
                var t = c.GetComponentInParent<IDamageable>();
                if (t == null || t.Team == Team) continue;
                if (t is FotF.View.Enemies.EnemyController e && e.State.IsDead) continue;
                float dist = ((Vector2)c.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (dist < best) { best = dist; _targetDmg = t; _targetTf = ((Component)t).transform; }
            }
        }

        public void TakeHit(in HitInfo hit)
        {
            if (IsDead || hit.Source == Team) return;
            Hp = Mathf.Max(0, Hp - hit.Amount);
            if (flash) flash.Flash();
            if (damageNumberPrefab) Instantiate(damageNumberPrefab, transform.position + Vector3.up, Quaternion.identity).Show(hit.Amount, hit.IsCrit);
            if (Hp == 0) Die();
        }

        void Die()
        {
            All.Remove(this);
            _desired = Vector2.zero;
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            if (weapon) weapon.gameObject.SetActive(false);
            var hud = FindAnyObjectByType<FotF.View.UI.HeroHudView>();
            if (hud) hud.ShowAnnouncement((definition ? definition.displayName : "Помощник") + " пал");
            StartCoroutine(Fade());
        }

        System.Collections.IEnumerator Fade()
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                if (body) body.color = new Color(1f, 1f, 1f, 1f - t);
                yield return null;
            }
            Destroy(gameObject);
        }

        /// <summary>Ближайшая живая цель врага: герой или помощник.</summary>
        public static Transform NearestPlayerSide(Vector2 from, HeroController hero)
        {
            Transform best = hero && !hero.State.IsDead ? hero.transform : null;
            float bestD = best ? ((Vector2)best.position - from).sqrMagnitude : float.MaxValue;
            foreach (var h in All)
            {
                if (!h || h.IsDead) continue;
                float d = ((Vector2)h.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = h.transform; }
            }
            return best;
        }
    }
}

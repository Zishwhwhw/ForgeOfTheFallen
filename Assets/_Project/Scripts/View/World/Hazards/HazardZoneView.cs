using System.Collections.Generic;
using FotF.Data;
using FotF.Logic.Combat;
using FotF.Logic.World;
using FotF.State;
using FotF.View.Combat;
using FotF.View.Enemies;
using FotF.View.Heroes;
using UnityEngine;

namespace FotF.View.World.Hazards
{
    /// <summary>
    /// Опасный пол с телеграфом (GDD §8.1 «пол — лава» 10 с, §8.4 ловушки). Зона — триггер-коллайдер, нарисованный в префабе комнаты.
    /// Лава — разовая, запускает RoomView при запирании дверей; шипы — циклично с начала. Числа — constants.json (roomModifiers / environment).
    /// Лава — огонь: «Огнеупорность» (GDD §7.2) позволяет ходить по ней.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class HazardZoneView : MonoBehaviour
    {
        public enum Kind { Lava, Spikes }

        [SerializeField] Kind kind = Kind.Spikes;
        [Tooltip("Ранит и врагов (летающие не задеваются)")]
        [SerializeField] bool hurtsEnemies;
        [SerializeField] SpriteRenderer visual;
        [SerializeField] Color idleColor = new Color(1f, 1f, 1f, 0f), warnColor = new Color(0.97f, 0.46f, 0.13f, 0.35f), activeColor = new Color(0.89f, 0.23f, 0.27f, 0.85f);
        [Tooltip("Вкл/выкл объектов фаз (шипы поднялись и т.п.)")]
        [SerializeField] GameObject activeObject;

        HazardCycle _cycle;
        int _damage;
        readonly HashSet<HeroController> _heroes = new HashSet<HeroController>();
        readonly HashSet<EnemyController> _enemies = new HashSet<EnemyController>();

        BalanceConstants C => CombatContext.Current && CombatContext.Current.Database ? CombatContext.Current.Database.constants : null;

        void Start()
        {
            GetComponent<Collider2D>().isTrigger = true;
            if (kind == Kind.Spikes)
            {
                var e = C ? C.environment : new BalanceConstants.Environment();
                _damage = e.spikeDamage;
                _cycle = new HazardCycle(e.spikeTelegraphSeconds, e.spikeActiveSeconds, e.spikeIdleSeconds, e.spikeActiveSeconds + e.spikeTelegraphSeconds + e.spikeIdleSeconds, true);
            }
            Paint();
        }

        /// <summary>Лава: начать отсчёт (телеграф → 10 с огня).</summary>
        public void Arm()
        {
            if (kind != Kind.Lava || (_cycle != null && _cycle.Phase != HazardPhase.Done)) return;
            var r = C ? C.roomModifiers : new BalanceConstants.RoomModifiers();
            _damage = r.lavaDamage;
            _cycle = HazardCycle.Once(r.lavaTelegraphSeconds, r.lavaSeconds, r.lavaTickSeconds);
        }

        void Update()
        {
            if (_cycle == null) return;
            int ticks = _cycle.Tick(Time.deltaTime);
            for (int i = 0; i < ticks; i++) Hurt();
            Paint();
        }

        void Hurt()
        {
            foreach (var h in _heroes)
            {
                if (!h || h.State.IsDead) continue;
                if (kind == Kind.Lava && h.Mods != null && h.Mods.BurnImmune) continue;
                h.TakeHit(HitInfo.FromEnemy(_damage, Vector2.zero, transform.position, false, kind == Kind.Lava ? Element.Fire : Element.Physical));
            }
            if (!hurtsEnemies) return;
            foreach (var e in _enemies)
                if (e && !e.Flying) e.TakeHit(new HitInfo(new HitPayload { Damage = _damage }, Vector2.zero, Team.Player, false, true, transform.position, kind == Kind.Lava ? Element.Fire : Element.Physical, 0f));
        }

        void Paint()
        {
            var phase = _cycle == null ? HazardPhase.Idle : _cycle.Phase;
            if (visual) visual.color = phase == HazardPhase.Active ? activeColor : phase == HazardPhase.Telegraph ? warnColor : idleColor;
            if (activeObject) activeObject.SetActive(phase == HazardPhase.Active);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var h = other.GetComponentInParent<HeroController>(); if (h) _heroes.Add(h);
            var e = other.GetComponentInParent<EnemyController>(); if (e) _enemies.Add(e);
        }

        void OnTriggerExit2D(Collider2D other)
        {
            var h = other.GetComponentInParent<HeroController>(); if (h) _heroes.Remove(h);
            var e = other.GetComponentInParent<EnemyController>(); if (e) _enemies.Remove(e);
        }
    }
}

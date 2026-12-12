using System.Collections.Generic;
using FotF.Data;
using FotF.Logic;
using FotF.Logic.Combat;
using FotF.Logic.Heroes;
using FotF.State;
using FotF.View.Enemies;
using UnityEngine;

namespace FotF.View.Combat
{
    /// <summary>
    /// Грозовая сфера Мага (ульта, GDD §4.2, трактовка ◆): медленно летит к точке прицела, каждые SphereTickSeconds
    /// бьёт молнией до SphereTargets ближайших врагов в радиусе (шок с шансом). Префаб — CombatContext.stormSpherePrefab.
    /// </summary>
    public sealed class StormSphereView : MonoBehaviour
    {
        AbilitySpec _a;
        Vector2 _dir;
        float _left, _tick, _travel;
        static readonly List<Vec2> Positions = new List<Vec2>();
        static readonly List<EnemyController> Alive = new List<EnemyController>();

        public void Launch(AbilitySpec a, Vector2 dir, float travel)
        {
            _a = a; _dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            _left = a.SphereSeconds; _tick = 0f; _travel = Mathf.Max(0f, travel);
        }

        void Update()
        {
            if (_a == null) return;
            float dt = Time.deltaTime;
            if (_travel > 0f)
            {
                float step = Mathf.Min(_travel, _a.SphereSpeed * dt);
                transform.position += (Vector3)(_dir * step);
                _travel -= step;
            }
            if ((_tick -= dt) <= 0f) { _tick = _a.SphereTickSeconds; Zap(); }
            if ((_left -= dt) <= 0f) Destroy(gameObject);
        }

        void Zap()
        {
            Positions.Clear(); Alive.Clear();
            foreach (var e in EnemyController.Active) if (e && !e.State.IsDead) { Alive.Add(e); Positions.Add(e.transform.position.ToVec()); }
            var targets = HeroAbilities.SphereTargets(transform.position.ToVec(), Positions, _a);
            if (targets.Count == 0) return;
            var payload = new HitPayload { Damage = _a.SphereDamage, Elements = new[] { Element.Lightning }, StatusChance = _a.SphereShockChance };
            var points = new Vector2[targets.Count * 2];
            for (int k = 0; k < targets.Count; k++)
            {
                var e = Alive[targets[k]];
                Vector2 at = e.transform.position;
                e.TakeHit(new HitInfo(payload, (at - (Vector2)transform.position).normalized, Team.Player, false, true, transform.position));
                points[k * 2] = transform.position; points[k * 2 + 1] = at;
            }
            if (CombatContext.Current) for (int k = 0; k < targets.Count; k++) CombatContext.Current.Chain(new[] { points[k * 2], points[k * 2 + 1] });
        }
    }
}

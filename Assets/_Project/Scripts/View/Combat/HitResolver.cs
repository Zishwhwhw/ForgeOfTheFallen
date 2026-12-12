using System.Collections.Generic;
using FotF.Logic;
using FotF.Logic.Combat;
using UnityEngine;

namespace FotF.View.Combat
{
    /// <summary>
    /// Доставка удара героя: прямое попадание, взрыв по площади (Посох углей), цепная молния (Посох искр), ударная волна.
    /// Числа — в HitPayload из Logic; здесь только поиск целей на сцене.
    /// </summary>
    public static class HitResolver
    {
        static readonly List<Collider2D> Buffer = new List<Collider2D>();
        static readonly List<IDamageable> Targets = new List<IDamageable>();
        static readonly List<Vec2> Positions = new List<Vec2>();

        /// <summary>Попадание в цель (снаряд или взмах). Взрыв заменяет прямой удар: урон получают все в радиусе, включая цель.</summary>
        public static void Deliver(IDamageable primary, Vector2 point, in HitPayload p, Vector2 dir, Team team, bool projectile, Vector2 sourcePos)
        {
            if (p.ExplosionRadius > 0f) { Explode(point, p, team, sourcePos); return; }
            if (primary == null) return;
            primary.TakeHit(new HitInfo(p, dir, team, projectile, false, sourcePos));
            if (p.ChainTargets > 1) Chain(primary, point, p, team);
        }

        /// <summary>Взрыв в точке (снаряд погас о стену или по времени — тоже взрывается).</summary>
        public static void Explode(Vector2 point, in HitPayload p, Team team, Vector2 sourcePos)
        {
            var area = p; area.ExplosionRadius = 0f; area.ChainTargets = 0;
            Area(point, p.ExplosionRadius, area, team, sourcePos, null);
            if (CombatContext.Current) CombatContext.Current.Explosion(point, p.ExplosionRadius);
        }

        /// <summary>Урон всем целям другой команды в круге (взрыв, бомба, ударная волна). exclude — уже задетые.</summary>
        public static int Area(Vector2 center, float radius, in HitPayload p, Team team, Vector2 sourcePos, HashSet<IDamageable> exclude)
        {
            Collect(center, radius, team);
            int n = 0;
            foreach (var t in Targets)
            {
                if (exclude != null && !exclude.Add(t)) continue;
                var c = (Component)t;
                Vector2 dir = ((Vector2)c.transform.position - center);
                t.TakeHit(new HitInfo(p, dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.up, team, false, true, sourcePos));
                n++;
            }
            return n;
        }

        static void Chain(IDamageable primary, Vector2 point, in HitPayload p, Team team)
        {
            Collect(point, p.ChainRange * p.ChainTargets, team);
            Targets.Remove(primary);
            Targets.Insert(0, primary);
            Positions.Clear();
            foreach (var t in Targets) Positions.Add(((Component)t).transform.position.ToVec());
            var order = Geometry.Chain(0, Positions, p.ChainTargets, p.ChainRange);
            var link = p; link.ChainTargets = 0; link.ExplosionRadius = 0f;
            var points = new Vector2[order.Count];
            for (int i = 0; i < order.Count; i++)
            {
                points[i] = Positions[order[i]].ToVector();
                if (i == 0) continue;
                var prev = points[i - 1];
                Targets[order[i]].TakeHit(new HitInfo(link, (points[i] - prev).normalized, team, false, false, prev));
            }
            if (CombatContext.Current) CombatContext.Current.Chain(points);
        }

        static void Collect(Vector2 center, float radius, Team team)
        {
            Targets.Clear();
            var filter = new ContactFilter2D { useTriggers = true };
            var ctx = CombatContext.Current;
            if (ctx && ctx.EnemyMask.value != 0 && team == Team.Player) { filter.useLayerMask = true; filter.layerMask = ctx.EnemyMask; }
            Physics2D.OverlapCircle(center, radius, filter, Buffer);
            foreach (var col in Buffer)
            {
                var t = col.GetComponentInParent<IDamageable>();
                if (t != null && t.Team != team && !Targets.Contains(t)) Targets.Add(t);
            }
        }
    }
}

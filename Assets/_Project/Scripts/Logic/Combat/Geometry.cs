using System;
using System.Collections.Generic;

namespace FotF.Logic.Combat
{
    /// <summary>Геометрия боя без физического движка: дуги, площади, цепи, отбрасывание, самонаводка.</summary>
    public static class Geometry
    {
        /// <summary>Точка внутри сектора (взмах, щит спереди, конус).</summary>
        public static bool InArc(Vec2 origin, float facingDeg, float arcDeg, float radius, Vec2 point)
        {
            var d = point - origin;
            if (d.SqrLength > radius * radius) return false;
            if (d.SqrLength < 1e-8f || arcDeg >= 360f) return true;
            return Math.Abs(Vec2.SignedAngle(Vec2.FromAngle(facingDeg), d)) <= arcDeg * 0.5f;
        }

        /// <summary>Пришёл ли удар с лицевой стороны (щит): направление «от цели к источнику» внутри дуги щита.</summary>
        public static bool FromFront(float facingDeg, Vec2 toSource, float shieldArcDeg)
        {
            if (toSource.SqrLength < 1e-8f) return true;
            return Math.Abs(Vec2.SignedAngle(Vec2.FromAngle(facingDeg), toSource)) <= shieldArcDeg * 0.5f;
        }

        /// <summary>Индексы целей в круге (взрыв, топот, бомба).</summary>
        public static List<int> InCircle(Vec2 center, float radius, IReadOnlyList<Vec2> targets)
        {
            var r = new List<int>();
            float r2 = radius * radius;
            for (int i = 0; i < targets.Count; i++) if ((targets[i] - center).SqrLength <= r2) r.Add(i);
            return r;
        }

        /// <summary>Попадает ли точка в кольцо ударной волны (между inner и outer).</summary>
        public static bool InRing(Vec2 center, float inner, float outer, Vec2 point)
        {
            float d = Vec2.Distance(center, point);
            return d >= inner && d <= outer;
        }

        /// <summary>Расстояние от точки до отрезка (удар по линии: выпад, таран).</summary>
        public static float DistanceToSegment(Vec2 a, Vec2 b, Vec2 p)
        {
            var ab = b - a; float len2 = ab.SqrLength;
            if (len2 < 1e-8f) return Vec2.Distance(a, p);
            float t = Math.Max(0f, Math.Min(1f, Vec2.Dot(p - a, ab) / len2));
            return Vec2.Distance(a + ab * t, p);
        }

        /// <summary>
        /// Цепная молния: от первой цели прыгает к ближайшей ещё не задетой в пределах range.
        /// Возвращает порядок индексов (первый — firstIndex).
        /// </summary>
        public static List<int> Chain(int firstIndex, IReadOnlyList<Vec2> targets, int maxTargets, float range)
        {
            var order = new List<int>();
            if (firstIndex < 0 || firstIndex >= targets.Count || maxTargets <= 0) return order;
            order.Add(firstIndex);
            float r2 = range * range;
            while (order.Count < maxTargets)
            {
                var from = targets[order[order.Count - 1]];
                int best = -1; float bestD = float.MaxValue;
                for (int i = 0; i < targets.Count; i++)
                {
                    if (order.Contains(i)) continue;
                    float d = (targets[i] - from).SqrLength;
                    if (d <= r2 && d < bestD) { bestD = d; best = i; }
                }
                if (best < 0) break;
                order.Add(best);
            }
            return order;
        }

        /// <summary>Ближайшая цель (самонаводка, «Цепная реакция»), −1 — нет никого в range.</summary>
        public static int Nearest(Vec2 from, IReadOnlyList<Vec2> targets, float range = float.MaxValue, int exclude = -1)
        {
            int best = -1; float bestD = range * range;
            for (int i = 0; i < targets.Count; i++)
            {
                if (i == exclude) continue;
                float d = (targets[i] - from).SqrLength;
                if (d <= bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>Поворот направления к цели не быстрее turnRate °/с (самонаводящиеся осколки).</summary>
        public static float SteerDeg(float currentDeg, Vec2 toTarget, float turnRateDegPerSec, float dt)
        {
            if (toTarget.SqrLength < 1e-8f || turnRateDegPerSec <= 0f) return currentDeg;
            float delta = Vec2.SignedAngle(Vec2.FromAngle(currentDeg), toTarget);
            float max = turnRateDegPerSec * dt;
            return currentDeg + Math.Max(-max, Math.Min(max, delta));
        }

        /// <summary>Импульс отбрасывания от источника к цели. Ноль — если дальше maxDistance (0 — без ограничения).</summary>
        public static Vec2 Knockback(Vec2 source, Vec2 target, float force, float maxDistance = 0f)
        {
            var d = target - source;
            if (force <= 0f) return Vec2.Zero;
            if (maxDistance > 0f && d.Length > maxDistance) return Vec2.Zero;
            var dir = d.SqrLength > 1e-8f ? d.Normalized : Vec2.Right;
            return dir * force;
        }

        /// <summary>Затухание импульса отбрасывания (экспоненциально, damping 1/с).</summary>
        public static Vec2 Damp(Vec2 velocity, float damping, float dt) => velocity * (float)Math.Exp(-damping * dt);

        /// <summary>Отскок от стены (нормаль стены от View/физики).</summary>
        public static float RicochetDeg(float angleDeg, Vec2 wallNormal) => Vec2.FromAngle(angleDeg).Reflect(wallNormal.Normalized).AngleDeg;

        /// <summary>Точки веером (бросок шлемов, кольцо пуль): count углов вокруг centerDeg в пределах spread (360 — равномерно по кругу).</summary>
        public static float[] Fan(float centerDeg, int count, float spreadDeg)
        {
            var r = new float[Math.Max(0, count)];
            if (count <= 0) return r;
            if (count == 1) { r[0] = centerDeg; return r; }
            if (spreadDeg >= 360f) { for (int i = 0; i < count; i++) r[i] = centerDeg + 360f * i / count; return r; }
            for (int i = 0; i < count; i++) r[i] = centerDeg - spreadDeg * 0.5f + spreadDeg * i / (count - 1);
            return r;
        }
    }
}

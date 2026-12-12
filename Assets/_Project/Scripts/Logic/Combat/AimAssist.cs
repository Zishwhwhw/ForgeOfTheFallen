using System;
using System.Collections.Generic;

namespace FotF.Logic.Combat
{
    /// <summary>
    /// Assist aim — опция доступности (GDD §5.5): если в узком конусе вокруг прицела есть враг в пределах дальности,
    /// направление доворачивается на ближайшего к линии прицела. Иначе — точно по мыши.
    /// </summary>
    public static class AimAssist
    {
        public static Vec2 Adjust(Vec2 hero, Vec2 aimDir, IReadOnlyList<Vec2> enemies, float coneDegrees, float range)
        {
            if (enemies == null || enemies.Count == 0 || coneDegrees <= 0f || range <= 0f) return aimDir;
            var dir = aimDir.Normalized;
            float best = coneDegrees * 0.5f;
            Vec2 result = aimDir;
            foreach (var e in enemies)
            {
                var to = e - hero;
                float d = to.Length;
                if (d < 1e-4f || d > range) continue;
                float angle = Math.Abs(Vec2.SignedAngle(dir, to));
                if (angle <= best) { best = angle; result = to.Normalized; }
            }
            return result;
        }
    }
}

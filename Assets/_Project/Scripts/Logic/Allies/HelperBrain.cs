using System;
using System.Collections.Generic;

namespace FotF.Logic.Allies
{
    /// <summary>Спутник из клетки помощника (GDD §8.3, решение владельца 13.12): числа — constants.json helper.</summary>
    public sealed class HelperSpec
    {
        public int Damage = 6;
        public float AttacksPerSecond = 2f, Range = 7f, ProjectileSpeed = 12f, FollowDistance = 1.5f, MoveSpeed = 5.5f;
    }

    public sealed class HelperState { public float CooldownLeft; }

    /// <summary>Держится рядом с героем, стреляет в ближайшего врага в радиусе. До конца этажа.</summary>
    public static class HelperBrain
    {
        /// <summary>Индекс ближайшего врага в радиусе или -1.</summary>
        public static int Target(Vec2 helper, IReadOnlyList<Vec2> enemies, float range)
        {
            int best = -1; float bestD = range * range;
            if (enemies == null) return -1;
            for (int i = 0; i < enemies.Count; i++)
            {
                float d = (enemies[i] - helper).SqrLength;
                if (d <= bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>Скорость к герою: стоит, если ближе followDistance, иначе догоняет (быстрее, если отстал вдвое).</summary>
        public static Vec2 Follow(Vec2 helper, Vec2 hero, in HelperSpec s)
        {
            var to = hero - helper;
            float d = to.Length;
            if (d <= s.FollowDistance) return Vec2.Zero;
            float speed = d > s.FollowDistance * 2f ? s.MoveSpeed * 1.5f : s.MoveSpeed;
            return to.Normalized * speed;
        }

        /// <summary>Перезарядка; true — выстрел в этот кадр (есть цель).</summary>
        public static bool TryShoot(HelperState st, HelperSpec s, bool hasTarget, float dt)
        {
            st.CooldownLeft = Math.Max(0f, st.CooldownLeft - dt);
            if (!hasTarget || st.CooldownLeft > 0f || s.AttacksPerSecond <= 0f) return false;
            st.CooldownLeft = 1f / s.AttacksPerSecond;
            return true;
        }
    }
}

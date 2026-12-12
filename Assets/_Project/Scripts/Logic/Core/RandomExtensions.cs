using System.Collections.Generic;

namespace FotF.Logic
{
    /// <summary>Удобные броски поверх IRandom (детерминированы от seed).</summary>
    public static class RandomExtensions
    {
        /// <summary>[min, max)</summary>
        public static float Range(this IRandom r, float min, float max) => min + (max - min) * r.NextFloat();
        /// <summary>[min, max] включительно.</summary>
        public static int RangeInclusive(this IRandom r, int min, int max) => max <= min ? min : r.NextInt(min, max + 1);
        public static bool Chance(this IRandom r, float p) => p > 0f && (p >= 1f || r.NextFloat() < p);
        public static T Pick<T>(this IRandom r, IReadOnlyList<T> list) => list[r.NextInt(0, list.Count)];

        public static void Shuffle<T>(this IRandom r, IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = r.NextInt(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        /// <summary>Индекс по весам; −1, если все веса ≤ 0.</summary>
        public static int PickWeighted(this IRandom r, IReadOnlyList<float> weights)
        {
            float total = 0f;
            foreach (var w in weights) if (w > 0f) total += w;
            if (total <= 0f) return -1;
            float x = r.NextFloat() * total;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0f) continue;
                if (x < weights[i]) return i;
                x -= weights[i];
            }
            for (int i = weights.Count - 1; i >= 0; i--) if (weights[i] > 0f) return i;
            return -1;
        }

        /// <summary>Производный seed для подсистемы (этаж, комната), чтобы броски не зависели от порядка вызовов.</summary>
        public static int Derive(int seed, int salt)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u ^ (uint)salt * 0x85EBCA77u;
                h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
                return (int)(h & 0x7FFFFFFF);
            }
        }
    }
}

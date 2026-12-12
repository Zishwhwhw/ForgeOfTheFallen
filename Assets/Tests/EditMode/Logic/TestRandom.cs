using FotF.Logic;

namespace FotF.Tests.Logic
{
    /// <summary>Управляемый IRandom для тестов: NextFloat всегда F, NextInt — min (или I в пределах).</summary>
    public sealed class FixedRandom : IRandom
    {
        public float F; public int? I;
        public FixedRandom(float f = 0.5f, int? i = null) { F = f; I = i; }
        public float NextFloat() => F;
        public int NextInt(int min, int max) => I.HasValue ? System.Math.Max(min, System.Math.Min(max - 1, I.Value)) : min;
    }
}

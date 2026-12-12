using System.Collections.Generic;
using FotF.Data;

namespace FotF.State
{
    /// <summary>Нестандартная механика оружия: тип + числа (weapons.json → special). Булевы значения — 0/1.</summary>
    public sealed class WeaponSpecial
    {
        public SpecialType Type;
        public Dictionary<string, float> Values = new Dictionary<string, float>();

        public WeaponSpecial() { }
        public WeaponSpecial(SpecialType type, params (string key, float value)[] values)
        {
            Type = type;
            foreach (var (k, v) in values) Values[k] = v;
        }

        public float Get(string key, float fallback) => Values != null && Values.TryGetValue(key, out var v) ? v : fallback;
        public bool Flag(string key) => Get(key, 0f) > 0.5f;

        public WeaponSpecial Clone() => new WeaponSpecial { Type = Type, Values = new Dictionary<string, float>(Values) };
    }
}

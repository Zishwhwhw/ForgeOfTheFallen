using System;

namespace FotF.Data
{
    /// <summary>Значение из свободной карты values (special.values, effect.values): число или текст. Булевы — 0/1.</summary>
    [Serializable]
    public sealed class NamedValue
    {
        public string key;
        public float number;
        public string text;
    }

    public static class NamedValues
    {
        public static float Get(NamedValue[] values, string key, float fallback)
        {
            if (values != null) foreach (var v in values) if (v != null && v.key == key) return v.number;
            return fallback;
        }

        public static string Text(NamedValue[] values, string key)
        {
            if (values != null) foreach (var v in values) if (v != null && v.key == key) return v.text;
            return null;
        }

        public static bool Has(NamedValue[] values, string key)
        {
            if (values != null) foreach (var v in values) if (v != null && v.key == key) return true;
            return false;
        }
    }

    /// <summary>Нестандартная механика (weapons.json / enemies.json → special). Пустой type — механики нет.</summary>
    [Serializable]
    public sealed class SpecialData
    {
        public string type;
        public NamedValue[] values = Array.Empty<NamedValue>();
        public bool IsEmpty => string.IsNullOrEmpty(type);
        public float Get(string key, float fallback) => NamedValues.Get(values, key, fallback);
        public string Text(string key) => NamedValues.Text(values, key);
    }

    /// <summary>Эффект пассивки/половинки проклятия.</summary>
    [Serializable]
    public sealed class EffectData
    {
        public string effect;
        public NamedValue[] values = Array.Empty<NamedValue>();
        public float Get(string key, float fallback) => NamedValues.Get(values, key, fallback);
    }
}

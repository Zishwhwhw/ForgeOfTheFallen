using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace FotF.Logic.Save
{
    /// <summary>
    /// Маленький JSON для сейвов в Logic (без UnityEngine и сторонних пакетов).
    /// Дерево: Dictionary&lt;string, object&gt;, List&lt;object&gt;, string, double, bool, null.
    /// </summary>
    public static class MiniJson
    {
        public static object Parse(string text)
        {
            if (text == null) throw new FormatException("пустой JSON");
            int i = 0;
            var v = Value(text, ref i);
            Skip(text, ref i);
            if (i != text.Length) throw new FormatException($"лишние символы на позиции {i}");
            return v;
        }

        static void Skip(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Skip(s, ref i);
            if (i >= s.Length) throw new FormatException("неожиданный конец JSON");
            char c = s[i];
            if (c == '{') return Obj(s, ref i);
            if (c == '[') return Arr(s, ref i);
            if (c == '"') return Str(s, ref i);
            if (c == 't' && Lit(s, ref i, "true")) return true;
            if (c == 'f' && Lit(s, ref i, "false")) return false;
            if (c == 'n' && Lit(s, ref i, "null")) return null;
            return Num(s, ref i);
        }

        static bool Lit(string s, ref int i, string lit)
        {
            if (string.CompareOrdinal(s, i, lit, 0, lit.Length) != 0) throw new FormatException($"ожидалось {lit} на позиции {i}");
            i += lit.Length; return true;
        }

        static Dictionary<string, object> Obj(string s, ref int i)
        {
            var d = new Dictionary<string, object>();
            i++; Skip(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return d; }
            while (true)
            {
                Skip(s, ref i);
                if (i >= s.Length || s[i] != '"') throw new FormatException($"ожидался ключ на позиции {i}");
                string k = Str(s, ref i);
                Skip(s, ref i);
                if (i >= s.Length || s[i] != ':') throw new FormatException($"ожидалось ':' на позиции {i}");
                i++;
                d[k] = Value(s, ref i);
                Skip(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == '}') { i++; return d; }
                throw new FormatException($"ожидалось ',' или '}}' на позиции {i}");
            }
        }

        static List<object> Arr(string s, ref int i)
        {
            var l = new List<object>();
            i++; Skip(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return l; }
            while (true)
            {
                l.Add(Value(s, ref i));
                Skip(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == ']') { i++; return l; }
                throw new FormatException($"ожидалось ',' или ']' на позиции {i}");
            }
        }

        static string Str(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++;
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= s.Length) break;
                char e = s[i++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 > s.Length) throw new FormatException("обрезанный \\u");
                        sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: throw new FormatException($"неизвестный escape \\{e}");
                }
            }
            throw new FormatException("незакрытая строка");
        }

        static double Num(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (start == i) throw new FormatException($"неожиданный символ '{s[start]}' на позиции {start}");
            return double.Parse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        // ── запись ──
        public static string Write(object v)
        {
            var sb = new StringBuilder();
            WriteValue(sb, v, 0);
            sb.Append('\n');
            return sb.ToString();
        }

        static void Indent(StringBuilder sb, int n) { sb.Append('\n'); sb.Append(' ', n * 2); }

        static void WriteValue(StringBuilder sb, object v, int depth)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case string str: WriteString(sb, str); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case IDictionary<string, object> d:
                {
                    if (d.Count == 0) { sb.Append("{}"); break; }
                    sb.Append('{'); bool first = true;
                    foreach (var kv in d)
                    {
                        if (!first) sb.Append(','); first = false;
                        Indent(sb, depth + 1); WriteString(sb, kv.Key); sb.Append(": "); WriteValue(sb, kv.Value, depth + 1);
                    }
                    Indent(sb, depth); sb.Append('}'); break;
                }
                case System.Collections.IEnumerable list:
                {
                    sb.Append('['); bool first = true; bool any = false;
                    foreach (var item in list)
                    {
                        if (!first) sb.Append(','); first = false; any = true;
                        Indent(sb, depth + 1); WriteValue(sb, item, depth + 1);
                    }
                    if (any) Indent(sb, depth);
                    sb.Append(']'); break;
                }
                case float f: sb.Append(f.ToString("R", CultureInfo.InvariantCulture)); break;
                case double dbl: sb.Append(dbl.ToString("R", CultureInfo.InvariantCulture)); break;
                case IFormattable num: sb.Append(num.ToString(null, CultureInfo.InvariantCulture)); break;
                default: WriteString(sb, v.ToString()); break;
            }
        }

        static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        // ── чтение полей с дефолтами ──
        public static int Int(IDictionary<string, object> d, string k, int def) => d != null && d.TryGetValue(k, out var v) && v is double x ? (int)x : def;
        public static float Float(IDictionary<string, object> d, string k, float def) => d != null && d.TryGetValue(k, out var v) && v is double x ? (float)x : def;
        public static bool Bool(IDictionary<string, object> d, string k, bool def) => d != null && d.TryGetValue(k, out var v) && v is bool x ? x : def;
        public static string Str(IDictionary<string, object> d, string k, string def) => d != null && d.TryGetValue(k, out var v) && v is string x ? x : def;
        public static List<object> List(IDictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out var v) && v is List<object> l ? l : null;
        public static List<string> Strings(IDictionary<string, object> d, string k, List<string> def)
        {
            var l = List(d, k);
            if (l == null) return def;
            var r = new List<string>();
            foreach (var o in l) if (o is string s) r.Add(s);
            return r;
        }
    }
}

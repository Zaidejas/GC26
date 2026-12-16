using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GC26.Soaringplane
{
    /// <summary>A small JSON reader and writer: objects become Dictionary&lt;string, object&gt;, arrays List&lt;object&gt;, numbers double.</summary>
    public static class Json
    {
        public static object Parse(string s) { int i = 0; var v = Value(s, ref i); return v; }

        public static string Write(object v) { var sb = new StringBuilder(); Write(sb, v); return sb.ToString(); }

        static void Skip(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Skip(s, ref i);
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++; Skip(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Skip(s, ref i); string k = Str(s, ref i); Skip(s, ref i); i++; // ':'
                    d[k] = Value(s, ref i); Skip(s, ref i);
                    if (s[i++] == '}') return d;
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++; Skip(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value(s, ref i)); Skip(s, ref i);
                    if (s[i++] == ']') return l;
                }
            }
            if (c == '"') return Str(s, ref i);
            if (string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }

        static string Str(string s, ref int i)
        {
            var sb = new StringBuilder(); i++; // opening quote
            while (true)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
        }

        static void Write(StringBuilder sb, object v)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case string s:
                    sb.Append('"');
                    foreach (char c in s)
                    {
                        if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                        else if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                    }
                    sb.Append('"'); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case IDictionary<string, object> d:
                    sb.Append('{'); bool first = true;
                    foreach (var kv in d) { if (!first) sb.Append(','); first = false; Write(sb, kv.Key); sb.Append(':'); Write(sb, kv.Value); }
                    sb.Append('}'); break;
                case System.Collections.IEnumerable l:
                    sb.Append('['); bool f = true;
                    foreach (var x in l) { if (!f) sb.Append(','); f = false; Write(sb, x); }
                    sb.Append(']'); break;
                case IFormattable n: sb.Append(n.ToString(null, CultureInfo.InvariantCulture)); break;
                default: Write(sb, v.ToString()); break;
            }
        }

        // ---- convenience readers for parsed data
        public static Dictionary<string, object> Obj(this object o, string key) => (Dictionary<string, object>)((Dictionary<string, object>)o)[key];
        public static List<object> Arr(this object o, string key) => (List<object>)((Dictionary<string, object>)o)[key];
        public static string Str(this object o, string key) => ((Dictionary<string, object>)o).TryGetValue(key, out var v) ? v as string : null;
        public static float Num(this object o, string key, float def = 0) => ((Dictionary<string, object>)o).TryGetValue(key, out var v) && v is double d ? (float)d : def;
        public static bool Flag(this object o, string key) => ((Dictionary<string, object>)o).TryGetValue(key, out var v) && (v is bool b ? b : v is double d && d != 0);
        public static bool Has(this object o, string key) => ((Dictionary<string, object>)o).ContainsKey(key);
        public static float[] Floats(this object o) { var l = (List<object>)o; var r = new float[l.Count]; for (int i = 0; i < r.Length; i++) r[i] = (float)(double)l[i]; return r; }
        public static string[] Strings(this object o) { var l = (List<object>)o; var r = new string[l.Count]; for (int i = 0; i < r.Length; i++) r[i] = (string)l[i]; return r; }
    }
}

using System.Collections.Generic;
using System.Text.RegularExpressions;
using GC26.Core;
using UnityEngine;

namespace GC26.Bomber
{
    public enum BomberLang { Ru = 0, En = 1 }

    /// <summary>
    /// Languages. The game is written in Russian; every text the player sees goes through BomberWorld.T / F
    /// (or BomberPhoneUI.T / F), which looks the Russian text up in the English table
    /// Resources/gc26_bomber/gc26_bomber_en.txt ("russian TAB english" per line, \n for a line break).
    /// A text missing from the table stays Russian (a test checks that none is missing).
    /// </summary>
    public static class BomberLoc
    {
        static Dictionary<string, string> _en;   // read-only table, loaded once from Resources

        static Dictionary<string, string> En
        {
            get
            {
                if (_en != null) return _en;
                _en = new Dictionary<string, string>();
                var ta = Resources.Load<TextAsset>(BomberGame.Id + "/" + BomberGame.Id + "_en");
                if (ta == null) return _en;
                foreach (var raw in ta.text.Split('\n'))
                {
                    var line = raw.TrimEnd('\r'); if (line.Length == 0 || line.StartsWith("#")) continue;
                    int tab = line.IndexOf('\t'); if (tab <= 0) continue;
                    _en[Unescape(line.Substring(0, tab))] = Unescape(line.Substring(tab + 1));
                }
                return _en;
            }
        }

        static string Unescape(string s) => s.Replace("\\n", "\n");

        public static string Tr(BomberLang lang, string ru)
        {
            if (lang == BomberLang.Ru || string.IsNullOrEmpty(ru)) return ru;
            return En.TryGetValue(ru, out var en) ? en : Localize(lang, ru);   // names with numbers: by fragments
        }

        public static bool Has(string ru) => En.ContainsKey(ru);

        public static bool HasCyrillic(string s)
        {
            foreach (var c in s) if ((c >= 'А' && c <= 'я') || c == 'Ё' || c == 'ё') return true;
            return false;
        }

        // A Russian fragment: starts with a Cyrillic letter and goes on over letters, spaces and punctuation,
        // stopping at digits, Latin letters, tags "<...>", symbols like × ▲ ·.
        static readonly Regex Run = new Regex(@"[А-Яа-яЁё][А-Яа-яЁё \.,:;!?—–\-«»()/%…]*", RegexOptions.Compiled);
        // inside an unknown fragment: separators to split it at (a name stuck to a phrase: "Спасён: Механик Ори")
        static readonly Regex Sep = new Regex(@"(\s*[:«»()]\s*|\s+[—–-]\s+|[.!?…]\s+|,\s+)", RegexOptions.Compiled);
        const string TrailOut = " \t:(«-–—/,";

        /// <summary>Translates a text with tags and numbers: whole text if known, else every Russian fragment.</summary>
        public static string Localize(BomberLang lang, string s)
        {
            if (lang == BomberLang.Ru || string.IsNullOrEmpty(s)) return s;
            if (En.TryGetValue(s, out var whole)) return whole;
            return Run.Replace(s, m => TrFragment(m.Value));
        }

        /// <summary>The lookup keys of a text's Russian fragments (used by the translation tests and tools).</summary>
        public static List<string> FragmentKeys(string s)
        {
            var keys = new List<string>();
            foreach (Match m in Run.Matches(s)) { var (key, _) = SplitTail(m.Value); if (key.Length > 0) keys.Add(key); }
            return keys;
        }

        static (string key, string tail) SplitTail(string run)
        {
            int end = run.Length; while (end > 0 && TrailOut.IndexOf(run[end - 1]) >= 0) end--;
            return (run.Substring(0, end), run.Substring(end));
        }

        static string TrFragment(string run)
        {
            var (key, tail) = SplitTail(run);
            if (key.Length == 0) return run;
            if (En.TryGetValue(key, out var e)) return e + tail;
            var parts = Sep.Split(key);
            for (int i = 0; i < parts.Length; i++)
            {
                if (i % 2 == 1) continue;                                   // separators stay
                var p = parts[i]; if (p.Length > 0 && En.TryGetValue(p, out var pe)) parts[i] = pe;
            }
            return string.Concat(parts) + tail;
        }

        static string Key => MicrogameSave.Key(BomberGame.Id, "lang");

        /// <summary>Saved choice; first launch: Russian for Russian / Ukrainian / Belarusian systems, English otherwise.</summary>
        public static BomberLang Load()
        {
            var sys = Application.systemLanguage;
            int def = sys == SystemLanguage.Russian || sys == SystemLanguage.Ukrainian || sys == SystemLanguage.Belarusian ? 0 : 1;
            return PlayerPrefs.GetInt(Key, def) == 1 ? BomberLang.En : BomberLang.Ru;
        }

        public static void Save(BomberLang lang) { PlayerPrefs.SetInt(Key, (int)lang); PlayerPrefs.Save(); }
    }
}

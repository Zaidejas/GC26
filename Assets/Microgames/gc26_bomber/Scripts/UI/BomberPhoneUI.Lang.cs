using System.Collections.Generic;
using UnityEngine.UI;

namespace GC26.Bomber
{
    // Language of the interface. Every Text the UI creates is registered; once per frame each text whose content
    // changed is translated (BomberLoc.Localize: Russian fragments between tags and numbers are looked up in the
    // English table). Panels and toasts are translated right away, so their layout is measured on the final text.
    public sealed partial class BomberPhoneUI
    {
        readonly List<Text> _allTexts = new List<Text>();
        readonly Dictionary<Text, (string src, string shown)> _locState = new Dictionary<Text, (string, string)>();
        readonly Dictionary<string, string> _locCache = new Dictionary<string, string>();

        BomberLang Lang => _ctx.World.Lang;

        /// <summary>A text from the game data (name, description): exact translation, or by fragments.</summary>
        string T(string ru) => _ctx.World.T(ru);

        /// <summary>Translates a whole Russian text (with tags and numbers) into the current language.</summary>
        string L(string s)
        {
            if (Lang == BomberLang.Ru || string.IsNullOrEmpty(s) || !BomberLoc.HasCyrillic(s)) return s;
            if (_locCache.TryGetValue(s, out var r)) return r;
            r = BomberLoc.Localize(Lang, s);
            if (_locCache.Count > 4000) _locCache.Clear();
            _locCache[s] = r; return r;
        }

        void RegisterText(Text t) => _allTexts.Add(t);

        /// <summary>End of every frame: translate texts that got new content this frame.</summary>
        void LocalizeTexts()
        {
            for (int i = _allTexts.Count - 1; i >= 0; i--)
            {
                var t = _allTexts[i];
                if (t == null) { _allTexts.RemoveAt(i); continue; }
                string cur = t.text;
                if (_locState.TryGetValue(t, out var st) && (ReferenceEquals(cur, st.shown) || cur == st.shown)) continue;
                var o = L(cur); _locState[t] = (cur, o);
                if (!ReferenceEquals(o, cur)) t.text = o;
            }
            if (_locState.Count > _allTexts.Count + 64)   // forget destroyed texts
            {
                var dead = new List<Text>(); foreach (var k in _locState.Keys) if (k == null) dead.Add(k);
                foreach (var k in dead) _locState.Remove(k);
            }
        }

        void SetLanguage(BomberLang lang)
        {
            _ctx.World.Lang = lang; BomberLoc.Save(lang); _locCache.Clear();
            var keys = new List<Text>(_locState.Keys);
            foreach (var t in keys)
            {
                if (t == null) { _locState.Remove(t); continue; }
                var src = _locState[t].src; var o = L(src); t.text = o; _locState[t] = (src, o);
            }
        }
    }
}

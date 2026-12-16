using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GC26.Soaringplane
{
    /// <summary>
    /// The player's progress, in the same JSON shape (version 3) as the HTML game, so old saves load as they are.
    /// Stored in persistentDataPath/save.json. On Android the first start also imports the save the old WebView
    /// version kept in SharedPreferences "soaring_plane" / "save".
    /// </summary>
    public sealed class Save
    {
        public int coins, best, music = 80, fx = 90;
        public List<string> owned = new(), booms = new(), trails = new(), regions = new();
        public string sel, boom = "standard", trail = "none", region, lang;
        public Dictionary<string, int> bests = new();
        public bool sound = true, tutSeen;

        public static Save Now { get; private set; }
        static string FilePath => Path.Combine(GC26.Core.MicrogameSave.Folder("gc26_soaringplane"), "save.json");

        public static Save Load()
        {
            var s = Fresh();
            string raw = null;
            try { if (File.Exists(FilePath)) raw = File.ReadAllText(FilePath); } catch { }
            bool imported = false;
#if !GC26_MICROGAME
            if (raw == null) { raw = ImportOld(); imported = raw != null; }
#endif
            try { if (raw != null) s.Read(Json.Parse(raw) as Dictionary<string, object>); } catch (System.Exception e) { Debug.LogWarning("Soaring Plane: could not read the save: " + e.Message); }
#if GC26_MICROGAME
            if (string.IsNullOrEmpty(s.lang)) s.lang = "en";   // GC26 rule 10: games start in English
#else
            if (string.IsNullOrEmpty(s.lang)) s.lang = SystemLang();
#endif
            Now = s;
            if (imported) s.Persist();
            return s;
        }

        static Save Fresh() { var s = new Save { owned = new() { Data.Starter }, sel = Data.Starter, booms = new() { "standard" }, trails = new() { "none" }, regions = new() { Data.FirstRegion }, region = Data.FirstRegion }; AddFree(s.regions); return s; }

        /// <summary>Every free region (cost 0) on a map is open from the start, old saves included.</summary>
        static void AddFree(List<string> regions) { foreach (var r in Data.Regions) if (r.cost == 0 && Data.Playable(r.id) && !regions.Contains(r.id)) regions.Add(r.id); }

        /// <summary>Port of loadSave(s): keeps only known ids, converts saves from versions 1 and 2.</summary>
        public void Read(Dictionary<string, object> s)
        {
            if (s == null) return;
            List<string> L(string key) { var r = new List<string>(); if (s.TryGetValue(key, out var v) && v is List<object> l) foreach (var x in l) if (x is string str) r.Add(str); return r; }
            string S(string key) => s.TryGetValue(key, out var v) ? v as string : null;
            double N(string key) => s.TryGetValue(key, out var v) && v is double d ? d : 0;
            bool hasV = s.TryGetValue("v", out var ver) && ver != null && !(ver is double dv && dv == 0);
            var ownedIn = L("owned"); string selIn = S("sel"); var bestsIn = new Dictionary<string, int>();
            if (s.TryGetValue("bests", out var b) && b is Dictionary<string, object> bd) foreach (var kv in bd) if (kv.Value is double d) bestsIn[kv.Key] = (int)d;
            if (!hasV)
            {
                ownedIn = ownedIn.ConvertAll(id => Data.OldIds.TryGetValue(id, out var n) ? n : id);
                if (selIn != null && Data.OldIds.TryGetValue(selIn, out var ns)) selIn = ns;
                bestsIn = new Dictionary<string, int> { ["cliffs"] = (int)N("best") };
            }
            List<string> Keep(List<string> a, System.Func<string, bool> known, string first) { var r = new List<string> { first }; foreach (var id in a) if (!r.Contains(id) && known(id)) r.Add(id); return r; }
            coins = Mathf.Max(0, (int)System.Math.Floor(N("coins"))); best = (int)N("best"); bests = bestsIn;
            sound = !(s.TryGetValue("sound", out var so) && so is bool sb && !sb);
            owned = Keep(ownedIn, Data.PlaneById.ContainsKey, Data.Starter);
            booms = Keep(L("booms"), id => Data.Booms.Exists(x => x.id == id), "standard");
            regions = Keep(L("regions"), Data.RegionById.ContainsKey, Data.FirstRegion);
            AddFree(regions);
            sel = owned.Contains(selIn) ? selIn : Data.Starter;
            boom = booms.Contains(S("boom")) ? S("boom") : "standard";
            string reg = S("region"); region = reg != null && regions.Contains(reg) && Data.Playable(reg) ? reg : Data.FirstRegion;
            trails = Keep(L("trails"), Data.TrailById.ContainsKey, "none"); trail = trails.Contains(S("trail")) ? S("trail") : "none";
            int Vol(string key, int d) => s.TryGetValue(key, out var v) && v is double x && !double.IsNaN(x) ? Mathf.Clamp(Mathf.RoundToInt((float)x), 0, 100) : d;
            music = Vol("music", 80); fx = Vol("fx", 90);
            string lg = S("lang"); lang = lg != null && System.Array.IndexOf(Data.Langs, lg) >= 0 ? lg : null;
            tutSeen = (s.TryGetValue("tutSeen", out var ts) && ts is bool tb && tb) || N("best") > 0;
        }

        public Dictionary<string, object> ToJson()
        {
            var b = new Dictionary<string, object>(); foreach (var kv in bests) b[kv.Key] = kv.Value;
            return new Dictionary<string, object>
            {
                ["v"] = 3, ["coins"] = coins, ["best"] = best, ["owned"] = owned, ["sel"] = sel, ["booms"] = booms, ["boom"] = boom, ["trails"] = trails, ["trail"] = trail,
                ["regions"] = regions, ["region"] = region, ["bests"] = b, ["sound"] = sound, ["music"] = music, ["fx"] = fx, ["lang"] = lang, ["tutSeen"] = tutSeen,
            };
        }

        /// <summary>Set by the test switches: nothing is written, so a test run never touches the real save.</summary>
        public static bool ReadOnly;

        public void Persist()
        {
            if (ReadOnly) return;
            try
            {
                string tmp = FilePath + ".tmp"; File.WriteAllText(tmp, Json.Write(ToJson()));
                if (File.Exists(FilePath)) File.Delete(FilePath); File.Move(tmp, FilePath);
            }
            catch (System.Exception e) { Debug.LogWarning("Soaring Plane: could not write the save: " + e.Message); }
        }

        /// <summary>The save of the WebView version (before 2.0), which SoaringWebView.Bridge.save kept in SharedPreferences.</summary>
        static string ImportOld()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var prefs = activity.Call<AndroidJavaObject>("getSharedPreferences", "soaring_plane", 0);
                return prefs.Call<string>("getString", "save", null);
            }
            catch (System.Exception e) { Debug.LogWarning("Soaring Plane: no old save to import: " + e.Message); }
#endif
            return null;
        }

        static string SystemLang() => Application.systemLanguage switch
        {
            SystemLanguage.Spanish => "es", SystemLanguage.German => "de", SystemLanguage.Russian => "ru", SystemLanguage.Japanese => "ja", SystemLanguage.French => "fr",
            SystemLanguage.Portuguese => "pt", SystemLanguage.Italian => "it", SystemLanguage.Turkish => "tr", SystemLanguage.Dutch => "nl",
            SystemLanguage.Chinese or SystemLanguage.ChineseSimplified or SystemLanguage.ChineseTraditional => "zh", SystemLanguage.Korean => "ko", SystemLanguage.Lithuanian => "lt", _ => "en",
        } is var l && System.Array.IndexOf(Data.Langs, l) >= 0 ? l : "en";
    }

    /// <summary>The interface texts of the chosen language, as the bake resolved them.</summary>
    public static class L
    {
        static Dictionary<string, object> cur, en;
        public static string Lang { get; private set; }
        public static bool Alt { get; private set; }

        public static void Use(string lang)
        {
            en = (Dictionary<string, object>)Data.Texts["en"];
            cur = Data.Texts.TryGetValue(lang ?? "en", out var o) ? (Dictionary<string, object>)o : en; Lang = Data.Texts.ContainsKey(lang ?? "") ? lang : "en";
            Alt = cur.Flag("alt");
        }

        static string Get(string group, string key)
        {
            if (cur != null && cur.TryGetValue(group, out var g) && ((Dictionary<string, object>)g).TryGetValue(key, out var v) && v is string s) return s;
            if (en != null && en.TryGetValue(group, out var g2) && ((Dictionary<string, object>)g2).TryGetValue(key, out var v2) && v2 is string s2) return s2;
            return key;
        }

        public static string T(string key) => Get("ui", key);
        public static string T(string key, string var, object val) => T(key).Replace("{" + var + "}", val.ToString());
        public static string Country(string ck) => Get("countries", ck);
        public static string Class(string cls) => Get("classes", cls);
        public static string Story(string planeId) => Get("stories", planeId);
        public static string Flag(string lang) => Data.Texts.TryGetValue(lang, out var o) ? o.Str("flag") : "";

        public static (string name, string place, string text, string wname, string obs) Region(string id)
        {
            var o = (cur.TryGetValue("regions", out var g) && ((Dictionary<string, object>)g).TryGetValue(id, out var r) ? r : ((Dictionary<string, object>)en["regions"])[id]);
            return (o.Str("name"), o.Str("place"), o.Str("text"), o.Str("wname"), o.Str("obs"));
        }

        public static (string name, string text) Item(string group, string id)
        {
            var o = cur.TryGetValue(group, out var g) && ((Dictionary<string, object>)g).TryGetValue(id, out var r) ? r : ((Dictionary<string, object>)en[group])[id];
            return (o.Str("name"), o.Str("text"));
        }
    }
}

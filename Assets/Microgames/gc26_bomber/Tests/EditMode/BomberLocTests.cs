using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace GC26.Bomber.Tests
{
    public class BomberLocTests
    {
        static readonly Regex Cyr = new Regex("[А-Яа-яЁё]");

        /// <summary>Every name and description in the game data has an English line.</summary>
        [Test]
        public void AllGameData_IsTranslated()
        {
            var missing = new List<string>();
            foreach (var t in new[] { typeof(BomberData), typeof(BomberItems), typeof(BomberMetaData), typeof(BomberCodex) })
                foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Static))
                    Collect(f.GetValue(null), missing, 0);
            Assert.IsEmpty(missing, "no English for: " + string.Join(" | ", missing));
        }

        static void Collect(object o, List<string> missing, int depth)
        {
            if (o == null || depth > 4) return;
            if (o is string s) { if (Cyr.IsMatch(s) && !BomberLoc.Has(s) && !missing.Contains(s)) missing.Add(s); return; }
            if (o is IDictionary d) { foreach (DictionaryEntry e in d) { Collect(e.Value, missing, depth + 1); } return; }
            if (o is IEnumerable en) { foreach (var x in en) Collect(x, missing, depth + 1); return; }
            var ty = o.GetType(); if (ty.IsPrimitive || ty.IsEnum || ty.Namespace == "UnityEngine") return;
            foreach (var f in ty.GetFields(BindingFlags.Public | BindingFlags.Instance)) Collect(f.GetValue(o), missing, depth + 1);
        }

        /// <summary>Every text the simulation translates with T("...") / F("...") has an English line.</summary>
        [Test]
        public void AllSimulationTexts_AreTranslated()
        {
            var root = Path.Combine(Application.dataPath, "Microgames", BomberGame.Id, "Scripts");
            var call = new Regex(@"(?<![A-Za-z_])[TF]\(""((?:[^""\\]|\\.)*)""");
            var missing = new List<string>();
            foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
                foreach (Match m in call.Matches(File.ReadAllText(file)))
                {
                    var s = m.Groups[1].Value.Replace("\\n", "\n");
                    if (Cyr.IsMatch(s) && !BomberLoc.Has(s)) missing.Add(Path.GetFileName(file) + ": " + s);
                }
            Assert.IsEmpty(missing, string.Join(" | ", missing));
        }

        [Test]
        public void Localize_TranslatesFragmentsAndKeepsTagsAndNumbers()
        {
            Assert.AreEqual("<b>Pause</b>", BomberLoc.Localize(BomberLang.En, "<b>Пауза</b>"));
            Assert.AreEqual("<color=#b48cff>120 Data</color>", BomberLoc.Localize(BomberLang.En, "<color=#b48cff>120 Данных</color>"));
            Assert.AreEqual("Пауза", BomberLoc.Localize(BomberLang.Ru, "Пауза"));
            var w = new BomberWorld { Lang = BomberLang.En };
            Assert.AreEqual("You need 5 scrap, you have 2", w.F("Нужно {0} скрапа, у тебя {1}", 5, 2));
            Assert.AreEqual("Welder Beetle", w.T("Жук-сварщик"));
        }
    }
}

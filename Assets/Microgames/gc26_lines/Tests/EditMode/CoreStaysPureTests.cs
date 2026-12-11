using System.IO;
using NUnit.Framework;

namespace GC26.Lines.Tests
{
    /// <summary>
    /// The game rules (Scripts/Core) are plain C#: they never use Unity, so they can be tested alone and reused.
    /// They used to be their own code package that forbade Unity; since Dec 11, 2026 they are part of GC26.Lines
    /// (the team check warns about extra packages), and this test keeps the rule.
    /// </summary>
    public class CoreStaysPureTests
    {
        const string CoreFolder = "Assets/Microgames/gc26_lines/Scripts/Core";

        [Test]
        public void CoreFiles_DoNotUseUnity()
        {
            var files = Directory.GetFiles(CoreFolder, "*.cs", SearchOption.AllDirectories);
            Assert.IsNotEmpty(files, "the Core folder has code");
            foreach (var file in files)
            {
                var text = File.ReadAllText(file);
                StringAssert.DoesNotContain("using UnityEngine", text, file);
                StringAssert.DoesNotContain("UnityEngine.", text, file);
                StringAssert.DoesNotContain("using GC26.Lines.Game", text, file);
                StringAssert.DoesNotContain("using GC26.Lines.View", text, file);
                StringAssert.DoesNotContain("using GC26.Lines.UI", text, file);
            }
        }
    }
}

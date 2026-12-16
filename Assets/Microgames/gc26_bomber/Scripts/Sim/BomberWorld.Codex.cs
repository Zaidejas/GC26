using System.Collections.Generic;

namespace GC26.Bomber
{
    // Enemy glossary: the first defeat of an enemy kind or a boss opens its entry (BomberCodex) and shows a toast.
    public sealed partial class BomberWorld
    {
        /// <summary>Opens the glossary entry for a defeated enemy ("beetle") or boss ("boss:loader").</summary>
        public void Discover(string id)
        {
            if (Meta.Codex == null) Meta.Codex = new List<string>();
            if (Meta.Codex.Contains(id)) return;
            var e = BomberCodex.Get(id); if (e == null) return;
            Meta.Codex.Add(id); SaveMeta();
            Toast?.Invoke(F("Глоссарий: новая запись — {0}", T(BomberCodex.Name(e))), 2f);
        }

        static string CodexId(BomberEnemy e) => e.IsBoss ? "boss:" + e.Boss.Key : e.Kind;
    }
}

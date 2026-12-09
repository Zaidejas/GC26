using System;
using System.Collections.Generic;
using GC26.Core;
using UnityEngine;

namespace GC26.Bomber
{
    /// <summary>
    /// Progress kept between runs (prototype "meta"): Data, unlocks, upgrades, rescued survivors, achievements, stats.
    /// Saved as JSON in PlayerPrefs under MicrogameSave.Key(gc26_bomber, "meta").
    /// </summary>
    [Serializable]
    public sealed class BomberMeta
    {
        [Serializable] public sealed class Level { public string Id; public int L; }

        public int Data, Best;
        public bool TutorialDone;
        public string Char = "spark", StartWeapon = "blaster", Tactic = "vent";
        public List<string> Ach = new List<string>(), Rescued = new List<string>(), Weapons = new List<string>(), Chars = new List<string>(), Tactics = new List<string>();
        public List<Level> Ups = new List<Level>(), CharUps = new List<Level>(), Mks = new List<Level>(), Quests = new List<Level>();
        public List<string> QDone = new List<string>();
        /// <summary>Enemy glossary: kinds ("beetle") and bosses ("boss:loader") the player has defeated at least once.</summary>
        public List<string> Codex = new List<string>();
        public bool InCodex(string id) => Codex != null && Codex.Contains(id);
        public int Ol, OlMax;
        public string SeedMode = "random"; public long LastSeed;
        public int Runs, Wins, Kills, Overheats, NoDmg, BestSector = 1, Bosses, DataEarned, Fusions, BestCombo;

        static string SaveKey => MicrogameSave.Key(BomberGame.Id, "meta");

        public static BomberMeta Load()
        {
            try
            {
                var raw = PlayerPrefs.GetString(SaveKey, "");
                if (!string.IsNullOrEmpty(raw)) { var m = JsonUtility.FromJson<BomberMeta>(raw); if (m != null) return m; }
            }
            catch (Exception e) { Debug.LogWarning($"[{BomberGame.Id}] save is damaged, starting fresh: {e.Message}"); }
            return new BomberMeta();
        }

        public void Save() { PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this)); PlayerPrefs.Save(); }

        // ---- levels ----
        static int Get(List<Level> l, string id) { foreach (var x in l) if (x.Id == id) return x.L; return 0; }
        static void Inc(List<Level> l, string id) { foreach (var x in l) if (x.Id == id) { x.L++; return; } l.Add(new Level { Id = id, L = 1 }); }
        public int Up(string id) => Get(Ups, id);
        public void AddUp(string id) => Inc(Ups, id);
        public int CharUp(string ch, string k) => Get(CharUps, ch + "." + k);
        public void AddCharUp(string ch, string k) => Inc(CharUps, ch + "." + k);
        public int Mk(string weapon) => Get(Mks, weapon);
        public int MkSum() { int s = 0; foreach (var x in Mks) s += x.L; return s; }
        public int UpSum() { int s = 0; foreach (var x in Ups) s += x.L; return s; }
        public void AddMk(string weapon) => Inc(Mks, weapon);

        // ---- quests: Quests holds taken ones (L = progress), QDone the turned-in ones ----
        public bool QTaken(string id) { foreach (var x in Quests) if (x.Id == id) return true; return false; }
        public int QProg(string id) => Get(Quests, id);
        public void SetQProg(string id, int v) { foreach (var x in Quests) if (x.Id == id) { x.L = v; return; } Quests.Add(new Level { Id = id, L = v }); }
        public bool QActive(BomberQuestDef q) => q != null && QTaken(q.Id) && !QDone.Contains(q.Id);
        public bool QReady(BomberQuestDef q) => QActive(q) && QProg(q.Id) >= q.Need;
        /// <summary>The NPC's current quest: the first one in its chain that is not turned in yet.</summary>
        public BomberQuestDef QuestOf(string npc) { foreach (var q in BomberMetaData.Quests) if (q.Npc == npc && !QDone.Contains(q.Id)) return q; return null; }

        public int CharUpSum(string ch) { int s = 0; foreach (var u in BomberMetaData.CharUps) s += CharUp(ch, u.Id); return s; }

        // ---- unlocks ----
        public bool HasAch(string id) => Ach.Contains(id);
        public bool IsRescued(string id) => Rescued.Contains(id);

        public bool CharUnlocked(string id)
        {
            var c = BomberMetaData.Char(id);
            if (c.Id != id) return false;
            if (c.Rescue) return IsRescued(id);
            if (c.Ach != null) return HasAch(c.Ach);
            return c.Cost == 0 || Chars.Contains(id);
        }

        public bool WeaponUnlocked(string id)
        {
            var quest = BomberMetaData.QuestForWeapon(id); if (quest != null) return QDone.Contains(quest);
            if (!BomberMetaData.WeaponUnlock.TryGetValue(id, out var u)) return Array.IndexOf(BomberItems.BaseWeapons, id) >= 0;
            return u.ach != null ? HasAch(u.ach) : Weapons.Contains(id);
        }

        public bool TacticUnlocked(string id) => id == "vent" || Tactics.Contains(id);
        public bool CompUnlocked(string id) => id != "striker" || HasAch("rooms12");
    }
}

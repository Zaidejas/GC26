using System.Collections.Generic;
using UnityEngine;

namespace GC26.Bomber
{
    // NPC quests, Overload difficulty levels and permanent Mk weapon upgrades (prototype qProg, placeQuestItem, OVERLOAD, MK_COST).
    public sealed partial class BomberWorld
    {
        // ================= quests =================
        void QProgress(string type, string target, int n = 1)
        {
            if (Mode != BomberMode.Run) return;
            foreach (var q in BomberMetaData.Quests)
            {
                if (!Meta.QActive(q) || q.Type != type || (q.Target != null && q.Target != "any" && q.Target != target)) continue;
                int p = Meta.QProg(q.Id); if (p >= q.Need) continue;
                p = Mathf.Min(q.Need, p + n); Meta.SetQProg(q.Id, p);
                if (p >= q.Need) Toast?.Invoke(F("Квест выполнен: «{0}». Вернись к {1} в хаб за наградой.", T(q.Name), T(BomberMetaData.Npc(q.Npc).Name)), 3.2f);
                SaveMeta();
            }
        }

        /// <summary>An item for an active fetch quest may lie somewhere in a room (38% of rooms).</summary>
        void PlaceQuestItem()
        {
            if (Mode != BomberMode.Run) return;
            var need = new List<BomberQuestDef>();
            foreach (var q in BomberMetaData.Quests) if (q.Type == "fetch" && Meta.QActive(q) && Meta.QProg(q.Id) < q.Need) need.Add(q);
            if (need.Count == 0 || _rngC.Next() > 0.38f) return;
            var qd = _rngC.Pick(need);
            var far = FreeCells().FindAll(c => Dist(c.x * Cell + 16f, c.y * Cell + 16f, P.X, P.Y) > 260f);
            if (far.Count == 0) return;
            var cell = far[_rngC.Range(far.Count)];
            Pickups.Add(new BomberPickup { Kind = "quest", Id = qd.Id, X = cell.x * Cell + 16f, Y = cell.y * Cell + 16f });
        }

        void CollectQuestItem(BomberPickup p)
        {
            var q = BomberMetaData.Quest(p.Id); if (q == null || !Meta.QActive(q)) return;
            int pr = Mathf.Min(q.Need, Meta.QProg(q.Id) + 1); Meta.SetQProg(q.Id, pr); SaveMeta();
            for (int i = 0; i < 20; i++) Spark(p.X, p.Y, BomberData.C("#b48cff"), 220f);
            Toast?.Invoke(pr >= q.Need ? F("{0}: {1}/{1}. Квест «{2}» выполнен, вернись к {3}.", T(q.Item), q.Need, T(q.Name), T(BomberMetaData.Npc(q.Npc).Name)) : F("Найдено: {0} {1}/{2}", T(q.Item), pr, q.Need), 2.6f);
        }

        public bool TakeQuest(string id)
        {
            var q = BomberMetaData.Quest(id); if (q == null || Meta.QTaken(id) || Meta.QDone.Contains(id) || Meta.QuestOf(q.Npc) != q) return false;
            Meta.SetQProg(id, 0); SaveMeta(); Toast?.Invoke(F("Квест взят: «{0}»", T(q.Name)), 2f); return true;
        }

        public bool TurnInQuest(string id)
        {
            var q = BomberMetaData.Quest(id); if (!Meta.QReady(q)) return false;
            Sound("ach"); Meta.QDone.Add(id); Meta.Quests.RemoveAll(x => x.Id == id); Meta.Data += q.RewardData;
            SaveMeta(); RefreshHubPlayer();
            Toast?.Invoke(F("Награда: {0}", BomberMetaData.RewardText(q, Lang)) + (q.RewardWeapon != null ? T(". Оружие появится в наградах и магазинах, его можно взять на старт в Арсенале.") : ""), 3.5f);
            return true;
        }

        /// <summary>Hub: survivors that have a quest to give (!) or to turn in (✓).</summary>
        public string QuestMark(string npc)
        {
            var q = Meta.QuestOf(npc); if (q == null) return null;
            return Meta.QReady(q) ? "ready" : Meta.QTaken(q.Id) ? "active" : "new";
        }

        // ================= overload =================
        /// <summary>Overload level of the current run (chosen in the hub, fixed at the start of a run).</summary>
        public int Ol { get; private set; }
        float OlHp => 1f + 0.12f * Ol;

        public bool SetOverload(int lvl) { if (lvl < 0 || lvl > Mathf.Min(5, Meta.OlMax)) return false; Meta.Ol = lvl; SaveMeta(); return true; }

        // ================= threat: enemies grow with the player's power =================
        /// <summary>Power of the player (permanent upgrades, drone upgrades, and in a run: weapon upgrades, fusions, modules, companions, sector).</summary>
        public float PowerLevel
        {
            get
            {
                float p = Meta.UpSum() * 0.5f + Meta.MkSum() * 0.6f + Meta.CharUpSum(P.Char) * 0.5f;
                if (Mode == BomberMode.Run)
                {
                    foreach (var w in P.Weapons) { p += w.UpSum * 0.8f; if (w.Def.Fused) p += 4f; }
                    p += P.Mods.Count * 1.2f + P.Comps.Count * 1.5f + Sector * 1.5f;
                }
                return p;
            }
        }
        /// <summary>«Угроза»: enemy health multiplier from the player's power (up to ×2).</summary>
        public float ThreatMul => 1f + Mathf.Min(1f, PowerLevel * 0.025f);

        // ================= seed =================
        public static uint DailySeed { get { var d = System.DateTime.UtcNow; return (uint)(d.Year * 10000 + d.Month * 100 + d.Day); } }
        uint NextSeed()
        {
            if (Meta.SeedMode == "daily") return DailySeed;
            if (Meta.SeedMode == "repeat" && Meta.LastSeed > 0) return (uint)Meta.LastSeed;
            return (uint)UnityEngine.Random.Range(1, int.MaxValue);
        }
        public void SetSeedMode(string mode) { Meta.SeedMode = mode; SaveMeta(); }

        // ================= Mk upgrades =================
        public int MkPrice(string id)
        {
            int l = Meta.Mk(id); if (l >= BomberMetaData.MkCost.Length) return -1;
            return Mathf.RoundToInt(BomberMetaData.MkCost[l] * (Meta.IsRescued("mechanic") ? 0.8f : 1f));
        }

        public bool BuyMk(string id)
        {
            int p = MkPrice(id); if (p < 0 || !Meta.WeaponUnlocked(id) || Meta.Data < p) return false;
            Meta.AddMk(id); return Spend(p);
        }
    }
}

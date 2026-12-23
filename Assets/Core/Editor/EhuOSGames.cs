using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace GC26.Core.Editor
{
    /// <summary>
    /// GC26 → EhuOS Games: puts games from their branches onto the EhuOS desktop.
    /// Lists every branch on origin that has Assets/Microgames/&lt;id&gt;/microgame.json, shows which games are
    /// installed here and whether they match their branch, and installs / updates / removes a game by copying
    /// ONLY its folder (Assets/Microgames/&lt;id&gt; and its .meta) from the branch, so nothing outside that folder
    /// is touched and nothing conflicts. Then runs Sync: the game appears on the desktop at once.
    /// Changes are left in the working copy (staged) for the organizer to review and commit.
    /// </summary>
    public class EhuOSGames : EditorWindow
    {
        const string GamesDir = "Assets/Microgames";
        const string OfficialPrefix = "game/";

        [Serializable]
        class Remote
        {
            public string id, branch, title, date, author;
            public bool official;      // game/<id> branch and the id is in tools/games.txt
            public string state;       // "not installed", "up to date", "differs"
            public int newCommits;     // commits on the branch since the installed one (this game's folder only)
            public bool source;        // the game here was installed from this branch
        }

        /// <summary>Where each installed game came from: Assets/Core/Editor/ehuos_sources.json.</summary>
        [Serializable]
        class Sources
        {
            [Serializable]
            public class Item
            {
                public string id, branch, commit, installed;
            }

            public List<Item> items = new List<Item>();
            public Item Get(string id) => items.Find(i => i.id == id);
        }

        const string SourcesPath = "Assets/Core/Editor/ehuos_sources.json";

        static Sources LoadSources() =>
            File.Exists(SourcesPath) ? JsonUtility.FromJson<Sources>(File.ReadAllText(SourcesPath)) ?? new Sources() : new Sources();

        static void SaveSources(Sources sources)
        {
            sources.items.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            File.WriteAllText(SourcesPath, JsonUtility.ToJson(sources, true));
        }

        class Check
        {
            public bool ok;
            public string text;
        }

        // Serialized, so the list survives the script reload that installing a game causes.
        [SerializeField] List<Remote> remotes = new List<Remote>();
        readonly Dictionary<string, List<Check>> checks = new Dictionary<string, List<Check>>();
        HashSet<string> knownIds = new HashSet<string>();
        Vector2 scroll;
        [SerializeField] string savedStatus;
        string status { get => string.IsNullOrEmpty(savedStatus) ? "Press Refresh to read the branches." : savedStatus; set => savedStatus = value; }
        bool onlyOfficial = true;

        [MenuItem("GC26/EhuOS Games", priority = 0)]
        public static void Open()
        {
            var w = GetWindow<EhuOSGames>("EhuOS Games");
            w.minSize = new Vector2(760, 360);
            w.Refresh();
        }

        const string DisplayPath = "Assets/Core/Resources/" + DisplaySettings.ResourcePath + ".json";
        static readonly string[] DisplayValues = { "", DisplaySettings.Window, DisplaySettings.Landscape, DisplaySettings.Fullscreen };
        static readonly string[] DisplayNames = { "Auto (microgame.json)", "Window 9:16", "Window 16:9 (landscape)", "Full screen" };
        DisplaySettings display = new DisplaySettings();

        static DisplaySettings LoadDisplay() =>
            File.Exists(DisplayPath) ? JsonUtility.FromJson<DisplaySettings>(File.ReadAllText(DisplayPath)) ?? new DisplaySettings() : new DisplaySettings();

        void SetDisplay(string id, string mode)
        {
            display.Set(id, mode);
            Directory.CreateDirectory(Path.GetDirectoryName(DisplayPath));
            File.WriteAllText(DisplayPath, JsonUtility.ToJson(display, true));
            AssetDatabase.ImportAsset(DisplayPath);
            status = $"{id} opens: {(string.IsNullOrEmpty(mode) ? "auto" : mode)}";
            RunChecks();
        }

        void OnEnable()
        {
            display = LoadDisplay();
            // after a script reload: the dictionary of checks is not serialized, build it again
            knownIds = ReadKnownIds();
            if (remotes.Count > 0) RunChecks();
        }

        // ================================================================ UI

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(70))) Refresh();
                if (GUILayout.Button("Pull updates", EditorStyles.toolbarButton, GUILayout.Width(95)))
                {
                    PullUpdates();
                    Refresh();
                }
                onlyOfficial = GUILayout.Toggle(onlyOfficial, "Only game/<id> branches", EditorStyles.toolbarButton, GUILayout.Width(170));
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Install / update all official", EditorStyles.toolbarButton, GUILayout.Width(180)))
                    InstallAll();
                if (GUILayout.Button("Sync", EditorStyles.toolbarButton, GUILayout.Width(50))) SyncAndCheck();
            }

            EditorGUILayout.HelpBox(
                "Install copies only Assets/Microgames/<id> from the branch (nothing else changes), then Sync adds the game " +
                "to Build Settings and to the EhuOS desktop. Changes stay in your working copy: check, then commit to main.",
                MessageType.None);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            var shown = remotes.Where(r => !onlyOfficial || r.official).ToList();
            if (shown.Count == 0) EditorGUILayout.LabelField("No game branches found.", EditorStyles.centeredGreyMiniLabel);

            foreach (var group in shown.GroupBy(r => r.id).OrderBy(g => g.Key))
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    var installed = Directory.Exists($"{GamesDir}/{group.Key}");
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField($"{group.First().title}", EditorStyles.boldLabel, GUILayout.Width(220));
                        EditorGUILayout.LabelField(group.Key, EditorStyles.miniLabel, GUILayout.Width(170));
                        GUILayout.FlexibleSpace();
                        if (installed)
                        {
                            // How the game opens on the desktop: the organizer's choice wins over microgame.json.
                            var current = Array.IndexOf(DisplayValues, display.Get(group.Key) ?? "");
                            EditorGUILayout.LabelField("Opens:", GUILayout.Width(44));
                            var picked = EditorGUILayout.Popup(Mathf.Max(0, current), DisplayNames, GUILayout.Width(170));
                            if (picked != Mathf.Max(0, current)) SetDisplay(group.Key, DisplayValues[picked]);
                        }
                        if (installed && GUILayout.Button("Remove", GUILayout.Width(70))) Remove(group.Key);
                    }

                    foreach (var r in group)
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            var color = r.source && r.newCommits > 0 ? new Color(1f, 0.8f, 0.3f)
                                : r.state == "up to date" ? new Color(0.45f, 0.85f, 0.45f)
                                : r.state == "differs" ? new Color(1f, 0.8f, 0.3f) : Color.gray;
                            var old = GUI.color;
                            GUI.color = color;
                            GUILayout.Label("●", GUILayout.Width(14));
                            GUI.color = old;
                            EditorGUILayout.LabelField(r.branch + (r.official ? "" : "  (not official)"), GUILayout.Width(230));
                            EditorGUILayout.LabelField($"{r.date}  {r.author}", EditorStyles.miniLabel, GUILayout.Width(200));
                            var stateText = r.state;
                            if (r.source && r.newCommits > 0) stateText = r.newCommits == 1 ? "1 new commit" : $"{r.newCommits} new commits";
                            else if (r.source && r.state == "differs") stateText = "local changes";
                            EditorGUILayout.LabelField(stateText + (r.source ? "  ◂ installed" : ""), GUILayout.Width(190));
                            GUILayout.FlexibleSpace();
                            var label = r.state == "not installed" ? "Install" : r.state == "differs" ? "Update" : "Reinstall";
                            if (GUILayout.Button(label, GUILayout.Width(80))) Install(r, true);
                        }
                    }

                    if (installed && checks.TryGetValue(group.Key, out var list))
                        foreach (var c in list)
                            EditorGUILayout.LabelField((c.ok ? "   ✓ " : "   ⚠ ") + c.text, c.ok ? EditorStyles.miniLabel : EditorStyles.boldLabel);
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.LabelField(status, EditorStyles.miniLabel);
        }

        // ================================================================ actions

        void Refresh()
        {
            remotes.Clear();
            knownIds = ReadKnownIds();
            var sources = LoadSources();
            if (!Git("fetch origin --prune --quiet", out _, out var err))
            {
                status = "git fetch failed: " + err.Trim();
                return;
            }

            Git("for-each-ref --format=%(refname:short)|%(committerdate:short)|%(authorname) refs/remotes/origin", out var refs, out _);
            foreach (var line in refs.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                var parts = line.Split('|');
                if (!parts[0].StartsWith("origin/")) continue; // origin/HEAD is listed as plain "origin"
                var branch = parts[0].Substring("origin/".Length);
                if (branch == "HEAD" || branch == "main") continue;
                Git($"ls-tree --name-only origin/{branch} {GamesDir}/", out var dirs, out _);
                foreach (var dir in dirs.Split('\n').Select(d => d.Trim()).Where(d => d.Length > 0))
                {
                    var id = dir.Substring(GamesDir.Length + 1);
                    if (!Git($"show origin/{branch}:{dir}/microgame.json", out var json, out _)) continue;
                    MicrogameManifest manifest;
                    try { manifest = JsonUtility.FromJson<MicrogameManifest>(json); }
                    catch (Exception) { manifest = null; }
                    remotes.Add(new Remote
                    {
                        id = id,
                        branch = branch,
                        title = manifest != null && !string.IsNullOrEmpty(manifest.title) ? manifest.title : id,
                        date = parts.Length > 1 ? parts[1] : "",
                        author = parts.Length > 2 ? parts[2] : "",
                        official = branch == OfficialPrefix + id && knownIds.Contains(id),
                        state = StateOf(id, branch),
                    });
                    var src = sources.Get(id);
                    var last = remotes[remotes.Count - 1];
                    last.source = src != null && src.branch == branch;
                    if (last.source) last.newCommits = NewCommits(src);
                }
            }
            // Games copied here by hand (or before sources were kept) that match their branch exactly:
            // remember that branch, so Pull updates knows where to take new commits from.
            var adopted = false;
            foreach (var r in remotes.Where(r => r.state == "up to date" && sources.Get(r.id) == null).GroupBy(r => r.id).Select(g => g.OrderByDescending(x => x.official).First()))
            {
                Git($"rev-parse origin/{r.branch}", out var commit, out _);
                sources.items.Add(new Sources.Item { id = r.id, branch = r.branch, commit = commit.Trim(), installed = "found matching" });
                r.source = true;
                adopted = true;
            }
            if (adopted) SaveSources(sources);

            RunChecks();
            status = $"{remotes.Select(r => r.id).Distinct().Count()} game(s) in {remotes.Select(r => r.branch).Distinct().Count()} branch(es).";
            Repaint();
        }

        void InstallAll()
        {
            var official = remotes.Where(r => r.official && r.state != "up to date").ToList();
            if (official.Count == 0) { status = "All official games are up to date."; return; }
            if (!EditorUtility.DisplayDialog("EhuOS Games", $"Install or update {official.Count} game(s)?\n\n" +
                    string.Join("\n", official.Select(r => $"{r.title} ({r.branch})")), "Install", "Cancel")) return;
            foreach (var r in official) Install(r, false);
            SyncAndCheck();
        }

        void Install(Remote r, bool sync)
        {
            var folder = $"{GamesDir}/{r.id}";
            if (Directory.Exists(folder) && r.state != "not installed" && sync &&
                !EditorUtility.DisplayDialog("EhuOS Games", $"Replace {folder} with the version from {r.branch}?\nLocal changes in this folder are lost.", "Replace", "Cancel"))
                return;

            if (!CopyGame(r.id, r.branch, out var err))
            {
                status = $"{r.id}: copy from {r.branch} failed: {err}";
                return;
            }
            status = $"Installed {r.title} from {r.branch}.";
            if (sync) SyncAndCheck();
        }

        /// <summary>
        /// Clean copy of a game's folder from a branch: drop the old folder (tracked and untracked files), take the
        /// branch's version, pull its Git LFS files, and remember the branch and commit in ehuos_sources.json.
        /// </summary>
        static bool CopyGame(string id, string branch, out string error)
        {
            var folder = $"{GamesDir}/{id}";
            Git($"rm -r -q --cached --ignore-unmatch -- {folder} {folder}.meta", out _, out _);
            FileUtil.DeleteFileOrDirectory(folder);
            FileUtil.DeleteFileOrDirectory(folder + ".meta");
            if (!Git($"checkout origin/{branch} -- {folder}", out _, out var err))
            {
                error = err.Trim();
                Debug.LogError($"[EhuOS] {id}: copy from {branch} failed: {error}");
                return false;
            }
            Git($"checkout origin/{branch} -- {folder}.meta", out _, out _); // older branches may lack it
            Git($"lfs pull --include \"{folder}/**\"", out _, out _);            // big files kept in Git LFS

            Git($"rev-parse origin/{branch}", out var commit, out _);
            var sources = LoadSources();
            sources.items.RemoveAll(i => i.id == id);
            sources.items.Add(new Sources.Item { id = id, branch = branch, commit = commit.Trim(), installed = DateTime.Now.ToString("yyyy-MM-dd HH:mm") });
            SaveSources(sources);
            Debug.Log($"[EhuOS] installed {id} from {branch} ({commit.Trim().Substring(0, Math.Min(7, commit.Trim().Length))})");
            error = null;
            return true;
        }

        /// <summary>New commits on the source branch that touch the game's folder, since it was installed.</summary>
        static int NewCommits(Sources.Item src)
        {
            if (string.IsNullOrEmpty(src.commit)) return 0;
            return Git($"rev-list --count {src.commit}..origin/{src.branch} -- {GamesDir}/{src.id}", out var n, out _)
                && int.TryParse(n.Trim(), out var count) ? count : 0;
        }

        /// <summary>
        /// GC26 → Pull Game Updates: fetches the branches and copies the new commits of every installed game from the
        /// branch it was installed from (games installed before this button existed: from game/&lt;id&gt;), then Sync.
        /// </summary>
        [MenuItem("GC26/Pull Game Updates", priority = 1)]
        public static void PullUpdates()
        {
            if (!Git("fetch origin --prune --quiet", out _, out var fetchErr))
            {
                EditorUtility.DisplayDialog("EhuOS Games", "git fetch failed:\n" + fetchErr.Trim(), "OK");
                return;
            }
            var sources = LoadSources();
            var updates = new List<(string id, string branch, string why)>();
            if (Directory.Exists(GamesDir))
                foreach (var dir in Directory.GetDirectories(GamesDir))
                {
                    var id = Path.GetFileName(dir);
                    var src = sources.Get(id);
                    if (src != null)
                    {
                        if (!Git($"rev-parse --verify --quiet origin/{src.branch}", out _, out _)) continue; // branch is gone
                        var n = NewCommits(src);
                        if (n > 0) updates.Add((id, src.branch, n == 1 ? "1 new commit" : $"{n} new commits"));
                    }
                    else if (Git($"rev-parse --verify --quiet origin/{OfficialPrefix}{id}", out _, out _)
                             && !FolderMatches(id, OfficialPrefix + id))
                        updates.Add((id, OfficialPrefix + id, "differs from the branch"));
                }

            if (updates.Count == 0)
            {
                Debug.Log("[EhuOS] all installed games are up to date");
                EditorUtility.DisplayDialog("EhuOS Games", "All installed games are up to date.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("EhuOS Games", "Pull updates into the project?\n\n" +
                    string.Join("\n", updates.Select(u => $"{u.id}  ←  {u.branch}  ({u.why})")) +
                    "\n\nLocal changes in these game folders are replaced.", "Pull", "Cancel"))
                return;

            var done = 0;
            foreach (var u in updates)
                if (CopyGame(u.id, u.branch, out _)) done++;
            AssetDatabase.Refresh();
            MicrogameSync.Sync();
            Debug.Log($"[EhuOS] pulled updates for {done} game(s): {string.Join(", ", updates.Select(u => u.id))}");
        }

        void Remove(string id)
        {
            var folder = $"{GamesDir}/{id}";
            if (!EditorUtility.DisplayDialog("EhuOS Games", $"Remove {folder} from this project?\n(The branch is not touched.)", "Remove", "Cancel"))
                return;
            Git($"rm -r -q --cached --ignore-unmatch -- {folder} {folder}.meta", out _, out _);
            FileUtil.DeleteFileOrDirectory(folder);
            FileUtil.DeleteFileOrDirectory(folder + ".meta");
            var sources = LoadSources();
            if (sources.items.RemoveAll(i => i.id == id) > 0) SaveSources(sources);
            Debug.Log($"[EhuOS] removed {id}");
            status = $"Removed {id}.";
            SyncAndCheck();
        }

        void SyncAndCheck()
        {
            AssetDatabase.Refresh();
            MicrogameSync.Sync();
            foreach (var r in remotes) r.state = StateOf(r.id, r.branch);
            RunChecks();
            Repaint();
        }

        // ================================================================ checks

        string StateOf(string id, string branch)
        {
            var folder = $"{GamesDir}/{id}";
            if (!Directory.Exists(folder)) return "not installed";
            return FolderMatches(id, branch) ? "up to date" : "differs";
        }

        /// <summary>
        /// True when the files of Assets/Microgames/&lt;id&gt; here are exactly the branch's (same paths, same contents).
        /// Compares blob hashes, so it works whether the files are tracked, staged or untracked; Git LFS files are
        /// hashed through the LFS filter, like the branch stores them.
        /// </summary>
        static bool FolderMatches(string id, string branch)
        {
            var folder = $"{GamesDir}/{id}";
            if (!Git($"ls-tree -r origin/{branch} -- {folder}", out var tree, out _)) return false;
            var remote = new Dictionary<string, string>();
            foreach (var line in tree.Split('\n').Where(l => l.Contains('\t')))
            {
                var tab = line.IndexOf('\t');
                remote[line.Substring(tab + 1).Trim()] = line.Substring(0, tab).Split(' ')[2];
            }
            var local = Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).OrderBy(f => f).ToList();
            if (local.Count != remote.Count || local.Any(f => !remote.ContainsKey(f))) return false;
            if (!GitWithInput("hash-object --stdin-paths", string.Join("\n", local) + "\n", out var hashes)) return false;
            var lines = hashes.Split('\n').Select(h => h.Trim()).Where(h => h.Length > 0).ToList();
            if (lines.Count != local.Count) return false;
            for (var i = 0; i < local.Count; i++)
                if (remote[local[i]] != lines[i]) return false;
            return true;
        }

        /// <summary>What a game needs to show up and run on the desktop (see EHUOS.md).</summary>
        void RunChecks()
        {
            checks.Clear();
            if (!Directory.Exists(GamesDir)) return;
            foreach (var dir in Directory.GetDirectories(GamesDir))
            {
                var id = Path.GetFileName(dir);
                var list = new List<Check>();
                checks[id] = list;

                var jsonPath = Path.Combine(dir, "microgame.json");
                MicrogameManifest m = null;
                if (File.Exists(jsonPath))
                    try { m = JsonUtility.FromJson<MicrogameManifest>(File.ReadAllText(jsonPath)); }
                    catch (Exception) { m = null; }
                Add(list, m != null, "microgame.json", "microgame.json missing or broken");
                if (m == null) continue;
                Add(list, m.id == id, "id matches the folder", $"id \"{m.id}\" differs from the folder \"{id}\"");
                Add(list, !string.IsNullOrEmpty(m.title), $"title: {m.title}", "no title (the icon caption would be the id)");

                var scene = $"{dir}/Scenes/{m.entry_scene}.unity";
                Add(list, File.Exists(scene), $"entry scene {m.entry_scene}", $"entry scene not found: {scene}");

                var scripts = Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories);
                var hasMicrogame = scripts.Any(f => File.ReadAllText(f).Contains("IMicrogame"));
                Add(list, hasMicrogame, "IMicrogame component", "no script implements IMicrogame (the window would close at once)");
                var quits = scripts.Where(f => File.ReadAllText(f).Contains("Application.Quit") && !File.ReadAllText(f).Contains("IsRunning")).ToList();
                Add(list, quits.Count == 0, "no Application.Quit without a shell check",
                    "Application.Quit() without MicrogameRunner.IsRunning check: closes the whole EhuOS (" +
                    string.Join(", ", quits.Select(Path.GetFileName)) + ")");
                var lobby = scripts.Any(f => { var t = File.ReadAllText(f); return t.Contains("ExitToMenu") || t.Contains("exit(") || t.Contains("exit?.Invoke") || t.Contains("callback("); });
                Add(list, lobby, "calls exit (Lobby)", "exit(score) is never called: the game cannot close its window by itself");

                // Window or full screen (see EHUOS.md, "Окно или весь экран")
                var texts = scripts.Select(File.ReadAllText).ToList();
                var imgui = texts.Any(t => t.Contains("void OnGUI") || t.Contains("UIDocument"));
                var mode = display.Resolve(m);
                if (imgui || mode == DisplaySettings.Fullscreen)
                    list.Add(new Check
                    {
                        ok = true,
                        text = mode == DisplaySettings.Fullscreen ? "opens full screen"
                            : "has OnGUI / UI Toolkit code: if it runs in the start scene, the game opens full screen",
                    });
                else if (display.Get(id) != null)
                    list.Add(new Check { ok = true, text = $"opens: {mode} (set by the organizer)" });
                else
                {
                    var screenUse = scripts.Where(f => { var t = File.ReadAllText(f); return t.Contains("Screen.width") || t.Contains("Screen.height"); }).ToList();
                    Add(list, screenUse.Count == 0, "opens in a window",
                        "uses Screen.width/height: in a window that is the whole screen, the layout may break (" +
                        string.Join(", ", screenUse.Select(Path.GetFileName).Take(4)) + "). Lay out from the camera, or set \"display\": \"fullscreen\"");
                }

                var icon = $"{dir}/Resources/{id}/{id}_icon.png";
                var iconOk = File.Exists(icon) && PngSize(icon) == new Vector2Int(256, 256);
                Add(list, iconOk, "icon 256x256", File.Exists(icon) ? $"icon is {PngSize(icon).x}x{PngSize(icon).y}, must be 256x256" : $"no icon {icon} (a tile with initials is shown)");
            }
        }

        static void Add(List<Check> list, bool ok, string good, string bad) => list.Add(new Check { ok = ok, text = ok ? good : bad });

        static Vector2Int PngSize(string path)
        {
            try
            {
                using (var f = File.OpenRead(path))
                {
                    var b = new byte[24];
                    if (f.Read(b, 0, 24) < 24) return default;
                    int W(int o) => (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3];
                    return new Vector2Int(W(16), W(20));
                }
            }
            catch (Exception) { return default; }
        }

        static HashSet<string> ReadKnownIds()
        {
            var path = "tools/games.txt";
            if (!File.Exists(path)) return new HashSet<string>();
            return new HashSet<string>(File.ReadAllLines(path).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")));
        }

        // ================================================================ git

        /// <summary>Runs git with text on its standard input (for --stdin-paths).</summary>
        static bool GitWithInput(string args, string input, out string stdout)
        {
            var psi = new ProcessStartInfo("git", $"-c core.quotepath=off {args}")
            {
                WorkingDirectory = Path.GetDirectoryName(Application.dataPath),
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
            };
            try
            {
                using (var p = Process.Start(psi))
                {
                    var outTask = p.StandardOutput.ReadToEndAsync();
                    p.StandardError.ReadToEndAsync();
                    using (var w = new StreamWriter(p.StandardInput.BaseStream, new UTF8Encoding(false))) w.Write(input);
                    p.WaitForExit(120000);
                    stdout = outTask.Result;
                    return p.ExitCode == 0;
                }
            }
            catch (Exception)
            {
                stdout = "";
                return false;
            }
        }

        /// <summary>Runs git in the project folder. Returns true on exit code 0.</summary>
        static bool Git(string args, out string stdout, out string stderr)
        {
            var root = Path.GetDirectoryName(Application.dataPath);
            var psi = new ProcessStartInfo("git", $"-c core.quotepath=off {args}")
            {
                WorkingDirectory = root,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            try
            {
                using (var p = Process.Start(psi))
                {
                    var outTask = p.StandardOutput.ReadToEndAsync();
                    var errTask = p.StandardError.ReadToEndAsync();
                    p.WaitForExit(120000);
                    stdout = outTask.Result;
                    stderr = errTask.Result;
                    return p.ExitCode == 0;
                }
            }
            catch (Exception e)
            {
                stdout = "";
                stderr = "git not found: " + e.Message;
                return false;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using GC26.Lines.Audio;
using GC26.Lines.Core;
using GC26.Lines.UI;
using GC26.Lines.View;
using UnityEngine;

namespace GC26.Lines.Game
{
    /// <summary>
    /// Shows the turn on the <see cref="BoardView"/> and the <see cref="HudView"/> (score, next pieces).
    /// Animations: bounce, rolling along the path, score and preview, grow-in, pop and burst,
    /// and the blocked-move shake with the "No path" alert.
    /// </summary>
    public sealed class BoardPresenter : IBoardPresenter
    {
        // Prototype: the selected ball bounces about a fifth of a cell, 0.36 s up and 0.36 s down.
        public const float BounceHeight = 0.17f;
        public const float BounceHalfPeriod = 0.36f;
        public const float SecondsPerCell = 0.04f;
        // Prototype: a blocked move shakes the ball left and right (up to 14 % of a cell) for 0.32 s.
        public const float ShakeStrength = 0.14f;
        public const float ShakeSeconds = 0.32f;
        /// <summary>The "No path" message, in the current language.</summary>
        public static string NoPathText => UI.Texts.Get("noPath");

        readonly BoardView board;
        readonly HudView hud; // optional (tests can leave it out)
        TweenHandle bounce, shake;
        Cell? selected;

        public BoardPresenter(BoardView board, HudView hud = null)
        {
            this.board = board ?? throw new ArgumentNullException(nameof(board));
            this.hud = hud;
        }

        /// <summary>Plays the board's sounds (select, move, landing, clear, spawn, no path); tests can leave it out.</summary>
        public LinesAudio Sounds { get; set; }

        /// <summary>Vibrates for a cleared line and for no path (task L02); tests can leave it out.</summary>
        public Haptics.LinesHaptics Haptics { get; set; }

        void Sound(LinesSound sound, int detail = 0)
        {
            if (Sounds != null) Sounds.Play(sound, detail);
        }

        /// <summary>
        /// Redraws balls, preview dots, score and next pieces from the game. During a turn the game already
        /// holds the result, so this is only called at the start and at the end of each turn.
        /// </summary>
        public void ShowState(GameState game)
        {
            StopShake();
            StopBounce();
            selected = null;
            board.Held = null;
            board.ShowBoard(game.Board);
            board.ShowPreviewDots(game.Preview, game.Board);
            if (hud != null)
            {
                hud.SetScore(game.Score);
                hud.SetPreview(game.Preview.Colors, game.Preview.Frozen, board.Pieces);
                hud.SetUndoEnabled(game.CanUndo);
                hud.SetPuffballs(game.Puffballs, game.PuffballProgress);
            }
        }

        /// <summary>
        /// L15: a frozen ball was tapped: it shakes with a small ice crack and "Frozen — can't move" / "Make a line
        /// through it to break the ice" (a light tick). A selected ball stays selected.
        /// </summary>
        public void ShowFrozen(Cell cell)
        {
            hud?.ShowAlert(UI.Texts.Get("frozen"), UI.Texts.Get("frozenHint"));
            Sound(LinesSound.Crack);
            Haptics?.Play(GC26.Lines.Haptics.LinesFeel.Tick);
            var ball = board.BallAt(cell);
            if (ball == null) return;
            Tween.Kill(ball.transform);
            Tween.Shake(ball.transform, ShakeStrength, ShakeSeconds);
        }

        /// <summary>A preview was tapped with nothing selected: it shakes, with "Still growing" and a light tick.</summary>
        public void ShowStillGrowing(Cell cell)
        {
            hud?.ShowAlert(UI.Texts.Get("growing"), UI.Texts.Get("growingHint"));
            Haptics?.Play(GC26.Lines.Haptics.LinesFeel.Tick);
            board.ShakeDotAt(cell, ShakeStrength, ShakeSeconds);
        }

        /// <summary>L16: the aimed 3×3 square (or none).</summary>
        public void ShowAim(Cell? centre) => board.ShowAim(centre);

        // ---- L16: the puffball's burst: a flash and a cloud of golden-green spores; the balls pop, ice shatters ----
        public const int SporeCount = 24;
        public const float BurstSeconds = 0.3f, SporeSeconds = 1f;
        static readonly Color[] SporeColors = { Palette.Hex(0xFFF4C2), Palette.Hex(0xE8F59A), Palette.Hex(0xC8E86A), Palette.Hex(0xFFE08A) };

        public void PlayBurst(BurstResult burst, Action done)
        {
            Sound(LinesSound.Boom);
            Haptics?.Play(GC26.Lines.Haptics.LinesFeel.Burst);
            var centre = BoardView.CellToLocal(burst.Centre);
            Flash(centre);
            for (int k = 0; k < SporeCount; k++) Spore(centre, SporeColors[k % SporeColors.Length]);
            for (int i = 0; i < burst.Cells.Count; i++)
            {
                var cell = burst.Cells[i];
                var ball = board.BallAt(cell);
                if (ball == null) continue;
                Burst(cell, board.Pieces.ParticleColor(ball.Color), ball.Color == BallColor.Rainbow);
                if (burst.WasFrozen[i]) Shards(cell);
                Pop(ball);
            }
            Tween.Delay(BurstSeconds, () =>
            {
                foreach (var cell in burst.Cells) board.RemoveBall(cell);
                done();
            });
        }

        void Flash(Vector3 centre)
        {
            var flash = TakeParticle();
            var sr = flash.Glow;
            sr.sprite = SpriteFactory.SoftDisc();
            var t = sr.transform;
            t.localPosition = centre;
            Tween.To(t, 0.55f, p =>
            {
                float size = p < 0.4f ? Mathf.Lerp(0.6f, 3.4f, p / 0.4f) : Mathf.Lerp(3.4f, 4.2f, (p - 0.4f) / 0.6f);
                t.localScale = Vector3.one * size;
                sr.color = new Color(1f, 0.97f, 0.8f, p < 0.4f ? 1f : 1f - (p - 0.4f) / 0.6f);
            }, Ease.OutQuad).OnComplete(() => { sr.sprite = SpriteFactory.Disc(); Release(particlePool, flash); });
        }

        void Spore(Vector3 centre, Color color)
        {
            var spark = TakeDust();
            var glow = spark.Glow;
            var core = spark.Core;
            var t = glow.transform;
            // Prototype: 1.4–3.6 % of the width, flying 7–19 % out (a little upwards), 1 s, starting within 0.12 s.
            float size = 0.14f + UnityEngine.Random.value * 0.22f, angle = UnityEngine.Random.value * Mathf.PI * 2f;
            float distance = 0.7f + UnityEngine.Random.value * 1.2f, delay = UnityEngine.Random.value * 0.12f;
            var drift = new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance + 0.2f, 0f);
            t.localPosition = centre;
            glow.enabled = core.enabled = false;
            Tween.To(t, SporeSeconds + delay, p =>
            {
                float q = Mathf.Clamp01((p * (SporeSeconds + delay) - delay) / SporeSeconds);
                glow.enabled = core.enabled = true;
                float eased = Easing.Evaluate(Ease.OutQuad, q);
                t.localPosition = centre + drift * eased;
                t.localScale = Vector3.one * (size * Mathf.Lerp(0.5f, 1.5f, eased));
                glow.color = new Color(color.r, color.g, color.b, 1f - q);
                core.color = new Color(1f, 1f, 1f, 1f - q);
            }).OnComplete(() => Release(dustPool, spark));
        }

        // L15: breaking ice throws a few pale shards.
        void Shards(Cell cell)
        {
            var centre = BoardView.CellToLocal(cell);
            for (int k = 0; k < 6; k++)
            {
                var spark = TakeParticle();
                var sr = spark.Glow;
                sr.color = new Color(0.85f, 0.95f, 1f);
                var t = sr.transform;
                t.localPosition = centre;
                t.localRotation = Quaternion.Euler(0f, 0f, 45f);
                const float size = 0.18f;
                float angle = k / 6f * Mathf.PI * 2f + UnityEngine.Random.value * 0.8f, distance = 0.4f + UnityEngine.Random.value * 0.5f;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Tween.To(t, ParticleSeconds, p =>
                {
                    t.localPosition = centre + direction * (distance * p);
                    t.localScale = Vector3.one * (size * (1f - 0.8f * p));
                    sr.color = new Color(0.85f, 0.95f, 1f, 1f - p);
                }, Ease.OutQuad).OnComplete(() => { t.localRotation = Quaternion.identity; Release(particlePool, spark); });
            }
        }

        /// <summary>The selected ball bounces; the previously selected one settles back into its cell.</summary>
        public void ShowSelected(Cell? cell)
        {
            StopShake();
            StopBounce();
            if (cell.HasValue && cell != selected) Sound(LinesSound.Select);
            selected = cell;
            board.Held = cell; // the selected ball bounces instead of swaying
            StartBounce();
        }

        void StartBounce()
        {
            if (selected is Cell c && board.BallAt(c) is BallView ball)
                bounce = Tween.Bounce(ball.transform, BounceHeight, BounceHalfPeriod);
        }

        void StopBounce()
        {
            bounce?.Kill(); // puts the ball back where it was
            bounce = null;
        }

        void StopShake()
        {
            shake?.Kill(complete: true); // a shake always ends where it started
            shake = null;
        }

        /// <summary>
        /// The selected ball can't reach the tapped cell: it shakes, "No path" shows over the board,
        /// and the ball stays selected (it bounces again after the shake). Input is not locked.
        /// </summary>
        public void ShowBlocked(Cell from, Cell to)
        {
            hud?.ShowAlert(NoPathText);
            Sound(LinesSound.Blocked);
            Haptics?.Play(GC26.Lines.Haptics.LinesFeel.Error);
            var ball = board.BallAt(from);
            if (ball == null) return;
            StopShake();
            StopBounce();
            shake = Tween.Shake(ball.transform, ShakeStrength, ShakeSeconds).OnComplete(() =>
            {
                shake = null;
                if (selected == from && bounce == null) StartBounce(); // still selected: bounce again
            });
        }

        /// <summary>The ball rolls along the path at an even speed, one cell every 40 ms (as in the prototype).</summary>
        public void PlayMove(IReadOnlyList<Cell> path, Action done)
        {
            var from = path[0];
            var to = path[path.Count - 1];
            var ball = board.BallAt(from);
            if (ball == null || path.Count < 2) { board.MoveBall(from, to); board.HideDotAt(to); done(); return; }

            var points = new Vector3[path.Count - 1];
            for (int i = 1; i < path.Count; i++) points[i - 1] = BoardView.CellToLocal(path[i]);
            ball.Swaying = false;
            board.Held = null;
            // Magic dust: as the ball leaves each cell, a few sparkles in its colour stay behind.
            var dust = board.Pieces.ParticleColor(ball.Color);
            for (int i = 0; i < path.Count - 1; i++)
            {
                var left = path[i];
                int step = i;
                Tween.Delay(i * SecondsPerCell, () =>
                {
                    Dust(left, dust);
                    Sound(LinesSound.Step, step); // the sparkle run: one rising note per cell
                });
            }
            Tween.MovePath(ball.transform, points, SecondsPerCell).OnComplete(() =>
            {
                board.MoveBall(from, to);
                board.HideDotAt(to); // the ball now covers that dot; its ball will appear elsewhere
                Sound(LinesSound.Land);
                Land(ball);
                done();
            });
        }

        // ---- The moving ball's magic dust and its landing pulse (teacher's feedback, prototype) ----
        public const int DustPerCell = 3;
        public const float DustSeconds = 0.6f, DustStagger = 0.04f;
        public const float LandSeconds = 0.38f, LandSmallest = 0.82f, LandLargest = 1.12f;

        /// <summary>3 sparkles in the ball's colour on <paramref name="cell"/>: they drift down a little and fade.</summary>
        void Dust(Cell cell, Color color)
        {
            if (board == null) return;
            var centre = BoardView.CellToLocal(cell);
            for (int k = 0; k < DustPerCell; k++)
            {
                // Prototype: 1.2–2.1 % of the width (about 0.12–0.2 of a cell), within ±3 % of the cell centre,
                // drifting up to ±1.5 % sideways and 1–3.5 % down.
                float size = 0.12f + UnityEngine.Random.value * 0.09f;
                var start = centre + new Vector3((UnityEngine.Random.value - 0.5f) * 0.55f, (UnityEngine.Random.value - 0.5f) * 0.55f, 0f);
                var drift = new Vector3((UnityEngine.Random.value - 0.5f) * 0.3f, -(0.1f + UnityEngine.Random.value * 0.24f), 0f);
                var spark = TakeDust();
                var glow = spark.Glow;
                var core = spark.Core;
                glow.color = color;
                var t = glow.transform;
                t.localPosition = start;
                t.localScale = Vector3.one * size;
                glow.enabled = core.enabled = false; // each sparkle starts a little after the last one
                float delay = k * DustStagger;
                Tween.To(t, DustSeconds + delay, p =>
                {
                    float q = Mathf.Clamp01((p * (DustSeconds + delay) - delay) / DustSeconds);
                    glow.enabled = core.enabled = true;
                    float eased = Easing.Evaluate(Ease.OutQuad, q);
                    t.localPosition = start + drift * eased;
                    t.localScale = Vector3.one * (size * Mathf.Lerp(1f, 0.3f, eased));
                    float alpha = 1f - eased;
                    glow.color = new Color(color.r, color.g, color.b, alpha);
                    core.color = new Color(1f, 1f, 1f, alpha);
                }).OnComplete(() => Release(dustPool, spark));
            }
        }

        // ---- Reused sparkles (task 35: object pooling) ----
        // Dust and burst sparkles are hidden and kept when they finish, and used again for the next move,
        // instead of making and deleting objects every time.

        sealed class Spark
        {
            public SpriteRenderer Glow, Core; // Core: the white centre of a dust sparkle (none for burst particles)
        }

        readonly Stack<Spark> dustPool = new Stack<Spark>(), particlePool = new Stack<Spark>();

        Spark TakeDust()
        {
            var spark = Take(dustPool);
            if (spark != null) return spark;
            spark = new Spark { Glow = NewSprite("Dust", SpriteFactory.SoftDisc(), BoardView.BallOrder + 1, board.transform) };
            spark.Core = NewSprite("Core", SpriteFactory.Disc(), BoardView.BallOrder + 2, spark.Glow.transform);
            spark.Core.transform.localScale = Vector3.one * 0.35f;
            return spark;
        }

        Spark TakeParticle() =>
            Take(particlePool) ?? new Spark { Glow = NewSprite("Particle", SpriteFactory.Disc(), BoardView.BallOrder + 1, board.transform) };

        static Spark Take(Stack<Spark> pool)
        {
            while (pool.Count > 0)
            {
                var spark = pool.Pop();
                if (spark.Glow == null) continue; // its board is gone
                spark.Glow.gameObject.SetActive(true);
                return spark;
            }
            return null;
        }

        static void Release(Stack<Spark> pool, Spark spark)
        {
            if (spark.Glow == null) return;
            spark.Glow.gameObject.SetActive(false);
            pool.Push(spark);
        }

        static SpriteRenderer NewSprite(string name, Sprite sprite, int order, Transform parent)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.transform.SetParent(parent, false);
            return sr;
        }

        /// <summary>The ball has arrived: it contracts to 82 %, expands to 112 % and settles, in 0.38 s, then sways again.</summary>
        static void Land(BallView ball)
        {
            var t = ball.transform;
            var full = ball.FullScale;
            Tween.To(ball, LandSeconds, p =>
            {
                float size = p < 0.3f ? Mathf.Lerp(1f, LandSmallest, Smooth(p / 0.3f))
                    : p < 0.65f ? Mathf.Lerp(LandSmallest, LandLargest, Smooth((p - 0.3f) / 0.35f))
                    : Mathf.Lerp(LandLargest, 1f, Smooth((p - 0.65f) / 0.35f));
                t.localScale = full * size;
            }).OnComplete(() =>
            {
                if (ball == null) return;
                t.localScale = full;
                ball.Swaying = true;
            });
            ball.Swaying = true; // it may sway while it pulses, like the prototype
        }

        static float Smooth(float x) => x * x * (3f - 2f * x);

        // Prototype timings (docs/prototype/lines-prototype.html).
        public const float GrowSeconds = 0.22f;      // new pieces grow in
        public const float SpawnSeconds = 0.24f;     // the turn continues after this
        public const float PopSeconds = 0.24f;       // cleared pieces swell, then shrink away
        public const float ClearSeconds = 0.26f;     // the turn continues (and the score updates) after this
        public const float ParticleSeconds = 0.45f;  // the burst keeps flying a little longer, without holding the turn
        public const int ParticlesPerPiece = 7;

        /// <summary>New pieces grow in from nothing; their preview dots go away.</summary>
        public void PlaySpawn(IReadOnlyList<Cell> cells, IReadOnlyList<BallColor> colors, Action done) => PlaySpawn(cells, colors, null, done);

        public void PlaySpawn(IReadOnlyList<Cell> cells, IReadOnlyList<BallColor> colors, IReadOnlyList<bool> frozen, Action done)
        {
            bool rainbow = false, ice = false;
            for (int i = 0; i < cells.Count; i++)
            {
                board.HideDotAt(cells[i]);
                bool isFrozen = frozen != null && i < frozen.Count && frozen[i];
                rainbow |= colors[i] == BallColor.Rainbow;
                ice |= isFrozen;
                var ball = board.AddBall(cells[i], colors[i], isFrozen);
                var full = ball.FullScale;
                ball.transform.localScale = Vector3.zero;
                Tween.Scale(ball.transform, full, GrowSeconds, Ease.OutQuad);
            }
            if (cells.Count > 0) Sound(LinesSound.Spawn);
            if (rainbow) Sound(LinesSound.Rainbow); // L14: a shimmer
            if (ice) Sound(LinesSound.Frost);       // L15: a frosty chime
            Tween.Delay(SpawnSeconds, done);
        }

        /// <summary>
        /// Cleared pieces swell to 118 %, then shrink and fade, while 7 particles in their color burst out.
        /// Then the pieces are removed and the points float up next to the score.
        /// </summary>
        public void PlayClear(IReadOnlyList<Cell> cells, int points, Action done)
        {
            if (cells.Count > 0)
            {
                int longest = LongestLine(cells);
                Sound(LinesSound.Clear, longest);
                Haptics?.Play(GC26.Lines.Haptics.LinesHaptics.ForLine(longest), LineCount(cells)); // one tap per line
            }
            bool ice = false;
            foreach (var cell in cells)
            {
                var ball = board.BallAt(cell);
                if (ball == null) continue;
                Burst(cell, board.Pieces.ParticleColor(ball.Color), ball.Color == BallColor.Rainbow);
                if (ball.Frozen) { Shards(cell); ice = true; }
                Pop(ball);
            }
            if (ice) Sound(LinesSound.Shatter); // L15: the ice breaks
            Tween.Delay(ClearSeconds, () =>
            {
                foreach (var cell in cells) board.RemoveBall(cell);
                hud?.AddScore(points);
                done();
            });
        }

        /// <summary>The longest straight line among the cleared cells (the harp climbs higher for longer lines).</summary>
        public static int LongestLine(IReadOnlyList<Cell> cells)
        {
            var set = new HashSet<Cell>(cells);
            int longest = 0;
            var directions = new[] { (1, 0), (0, 1), (1, 1), (1, -1) };
            foreach (var cell in cells)
            foreach (var (dx, dy) in directions)
            {
                if (set.Contains(new Cell(cell.Column - dx, cell.Row - dy))) continue; // count each line from its start
                int length = 1;
                while (set.Contains(new Cell(cell.Column + dx * length, cell.Row + dy * length))) length++;
                longest = Math.Max(longest, length);
            }
            return longest;
        }

        /// <summary>How many lines (of 5 or more) the cleared cells make; crossing lines share a cell.</summary>
        public static int LineCount(IReadOnlyList<Cell> cells)
        {
            var set = new HashSet<Cell>(cells);
            int count = 0;
            var directions = new[] { (1, 0), (0, 1), (1, 1), (1, -1) };
            foreach (var cell in cells)
            foreach (var (dx, dy) in directions)
            {
                if (set.Contains(new Cell(cell.Column - dx, cell.Row - dy))) continue;
                int length = 1;
                while (set.Contains(new Cell(cell.Column + dx * length, cell.Row + dy * length))) length++;
                if (length >= GameConfig.MinLineLength) count++;
            }
            return Math.Max(1, count);
        }

        static void Pop(BallView ball)
        {
            Tween.Kill(ball); // a landing pulse gives way to the clear
            var t = ball.transform;
            var full = ball.FullScale;
            Tween.To(t, PopSeconds, p =>
            {
                float size = p < 0.4f ? Mathf.Lerp(1f, 1.18f, p / 0.4f) : Mathf.Lerp(1.18f, 0f, (p - 0.4f) / 0.6f);
                t.localScale = full * size;
                ball.SetAlpha(1f - p);
            }, Ease.InQuad);
        }

        void Burst(Cell cell, Color color, bool rainbow = false)
        {
            var centre = BoardView.CellToLocal(cell);
            for (int k = 0; k < ParticlesPerPiece; k++)
            {
                var spark = TakeParticle();
                var sr = spark.Glow;
                var tint = rainbow ? PieceSet.RainbowSparkles[k % PieceSet.RainbowSparkles.Length] : color; // L14: rainbow sparkles
                sr.color = tint;
                var t = sr.transform;
                t.localPosition = centre;
                const float size = 0.22f; // prototype: 2.2 % of the width ≈ a fifth of a cell
                t.localScale = Vector3.one * size;

                // Evenly around the circle, a little jitter; 0.5–1 cell away (prototype: 5–10 % of the width).
                float angle = k / (float)ParticlesPerPiece * Mathf.PI * 2f + UnityEngine.Random.value * 0.6f;
                float distance = 0.5f + UnityEngine.Random.value * 0.5f;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Tween.To(t, ParticleSeconds, p =>
                {
                    t.localPosition = centre + direction * (distance * p);
                    t.localScale = Vector3.one * (size * (1f - 0.8f * p));
                    sr.color = new Color(tint.r, tint.g, tint.b, 1f - p);
                }, Ease.OutQuad).OnComplete(() => Release(particlePool, spark));
            }
        }

        /// <summary>The board filled up and every animation has finished (the game-over pop-up opens).</summary>
        public event Action<int> GameOver;

        public void ShowGameOver(int score) => GameOver?.Invoke(score);
    }
}

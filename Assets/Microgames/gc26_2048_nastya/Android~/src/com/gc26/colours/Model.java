package com.gc26.colours;

import java.util.ArrayList;
import java.util.List;
import java.util.Random;

/**
 * Game rules, ported one to one from the Unity build (Scripts/Model: Board2048, GameState2048,
 * TileSpawner2048, Tutorial2048). Pure Java: no Android types.
 * Coordinates are (x, y): x to the right, y down from the top row.
 */
final class Model {
    private Model() {}

    enum Dir { UP, DOWN, LEFT, RIGHT }

    static final class Tile {
        final int id, value;
        Tile(int id, int value) { this.id = id; this.value = value; }
    }

    static final class TileMove {
        final int id, fromX, fromY, toX, toY;
        TileMove(int id, int fromX, int fromY, int toX, int toY) {
            this.id = id; this.fromX = fromX; this.fromY = fromY; this.toX = toX; this.toY = toY;
        }
    }

    static final class TileMerge {
        final int idA, idB, x, y;
        final Tile tile;
        TileMerge(int idA, int idB, Tile tile, int x, int y) {
            this.idA = idA; this.idB = idB; this.tile = tile; this.x = x; this.y = y;
        }
    }

    static final class Spawn {
        final Tile tile;
        final int x, y;
        Spawn(Tile tile, int x, int y) { this.tile = tile; this.x = x; this.y = y; }
    }

    static final class MoveResult {
        boolean moved;
        int scoreGained, maxValue;
        final List<TileMove> moves = new ArrayList<>(16);
        final List<TileMerge> merges = new ArrayList<>(8);

        void clear() { moved = false; scoreGained = 0; maxValue = 0; moves.clear(); merges.clear(); }
    }

    /** The Levels screen (Levels2048): board sizes; a bigger board asks for a bigger tile. */
    static final int[] LEVELS = {4, 6, 8};

    static int goalFor(int size) { return size >= 8 ? 8192 : size >= 6 ? 4096 : 2048; }

    static String levelCaption(int size) { return size + " x " + size + "  (" + goalFor(size) + ")"; }

    /** The hard level (the classic 4x4) gets help from the spawner; the goal stays the same. */
    static boolean getsHelp(int size) { return size == 4; }

    static boolean isPowerOfTwo(int v) { return v >= 2 && (v & (v - 1)) == 0; }

    /**
     * The runes of the levels (port of Rune2048). Level 1 (4x4): rune I, completion. Level 2 (6x6): I and II,
     * transformation. Level 3 (8x8): I, II and III, movement. Rune tiles are negative values: minus a bit mask of the
     * parts they hold, bits 0-2 rune I, 3-5 rune II, 6-8 rune III. Parts join in order; parts of different runes freeze
     * into one ice tile, minus (512 | both parts' bits), that a tap thaws for THAW_PRICE points.
     */
    static final class Rune {
        private Rune() {}
        static final int PART1 = -1, PART2 = -2, PART12 = -3, PART3 = -4, FULL = -7;
        static final int R2_PART1 = -8, R2_PART2 = -16, R2_PART12 = -24, R2_PART3 = -32, R2_FULL = -56;
        static final int R3_PART1 = -64, R3_PART2 = -128, R3_PART12 = -192, R3_PART3 = -256, R3_FULL = -448;
        static final int CLASH = -512, THAW_PRICE = 100;

        /** A frozen tile: the clash flag and the parts of exactly two different runes. */
        static boolean isClash(int value) {
            if (value >= 0 || value <= -1024 || (-value & 512) == 0) return false;
            int m = -value;
            return ((m & 7) != 0 ? 1 : 0) + ((m & 0x38) != 0 ? 1 : 0) + ((m & 0x1C0) != 0 ? 1 : 0) == 2;
        }

        /** The two parts a frozen tile holds, rune I before II before III. */
        static int[] unfreeze(int value) {
            int m = -value;
            int[] parts = new int[2];
            int n = 0;
            for (int group : new int[]{7, 0x38, 0x1C0}) if ((m & group) != 0 && n < 2) parts[n++] = -(m & group);
            return parts;
        }

        static boolean madeClash(MoveResult r) {
            for (TileMerge m : r.merges) if (isClash(m.tile.value)) return true;
            return false;
        }
        static final int PART3_AFTER_MOVES = 15, FAST_AFTER_MOVES = 10;

        static int count(int size) { return size == 4 ? 1 : size == 6 ? 2 : size == 8 ? 3 : 0; }
        static int steps(int size) { return size == 4 ? 3 : size == 6 ? 4 : size == 8 ? 6 : 0; }
        static int fullOf(int rune) { return -(7 << (3 * rune)); }

        static boolean isRune(int value) {
            if (isClash(value)) return true;
            if (value >= 0 || value < R3_FULL) return false;
            int m = -value, groups = ((m & 7) != 0 ? 1 : 0) + ((m & 0x38) != 0 ? 1 : 0) + ((m & 0x1C0) != 0 ? 1 : 0);
            if (groups != 1) return false;
            int p = parts(value);
            return p == 1 || p == 2 || p == 3 || p == 4 || p == 7;
        }

        static int which(int value) { return isClash(value) ? 0 : -value >= 64 ? 2 : -value >= 8 ? 1 : 0; }
        static int parts(int value) { return isClash(value) ? 0 : (-value) >> (3 * which(value)); }

        /** What two tiles in a line merge into, 0 = no merge. */
        static int merge(int a, int b) {
            if (a > 0 || b > 0) return a == b ? a * 2 : 0;
            if (isClash(a) || isClash(b)) return 0;
            if (which(a) != which(b)) return -(512 | -a | -b);
            int pa = parts(a), pb = parts(b), p = pa | pb;
            return (pa & pb) == 0 && (p == 3 || p == 7) ? -(p << (3 * which(a))) : 0;
        }

        static boolean made(MoveResult r, int value) {
            for (TileMerge m : r.merges) if (m.tile.value == value) return true;
            return false;
        }

        /** The parts the next schedule step brings with this move, or null (see Rune2048.Due). */
        static int[] due(int size, int step, int max, int score, int timer, Board board) {
            boolean late = timer >= PART3_AFTER_MOVES, soon = timer >= FAST_AFTER_MOVES;
            if (size == 4) switch (step) {
                case 0: return max >= 128 || score > 800 ? new int[]{PART1} : null;
                case 1: return max >= 256 || score > 3000 ? new int[]{PART2} : null;
                case 2: return late || board.contains(PART12) ? new int[]{PART3} : null;
            }
            else if (size == 6) switch (step) {
                case 0: return max >= 32 || score > 500 ? new int[]{PART1} : null;
                case 1: return max >= 128 || score > 1500 ? new int[]{PART2, R2_PART1} : null;
                case 2: return late || board.contains(PART12) ? new int[]{PART3, R2_PART2} : null;
                case 3: return late || board.contains(R2_PART12) ? new int[]{R2_PART3} : null;
            }
            else if (size == 8) switch (step) {
                case 0: return max >= 16 || score > 200 ? new int[]{PART1} : null;
                case 1: return max >= 64 || score > 600 ? new int[]{PART2, R2_PART1} : null;
                case 2: return soon || board.contains(PART12) ? new int[]{PART3, R2_PART2} : null;
                case 3: return soon || board.contains(R2_PART12) ? new int[]{R2_PART3, R3_PART1} : null;
                case 4: return max >= 256 || score > 3000 ? new int[]{R3_PART2} : null;
                case 5: return late || board.contains(R3_PART12) ? new int[]{R3_PART3} : null;
            }
            return null;
        }

        /** The move the rune of completion plays: most empty cells, then points, the biggest tile in a corner. */
        static Dir autoMove(Board board) {
            Dir best = null;
            float bestScore = -Float.MAX_VALUE;
            MoveResult r = new MoveResult();
            for (Dir d : Dir.values()) {
                Board copy = board.copy();
                copy.move(d, r);
                if (!r.moved) continue;
                int n = copy.size - 1, max = copy.maxValue();
                boolean corner = is(copy, 0, 0, max) || is(copy, n, 0, max) || is(copy, 0, n, max) || is(copy, n, n, max);
                float score = copy.emptyCount() * 10f + r.scoreGained / 4f + (corner ? 50f : 0f);
                if (score > bestScore) { bestScore = score; best = d; }
            }
            return best;
        }

        private static boolean is(Board b, int x, int y, int v) { return b.get(x, y) != null && b.get(x, y).value == v; }
    }

    static final class Board {
        static final int DEFAULT_SIZE = 4, MIN_SIZE = 3, MAX_SIZE = 8;

        final int size;
        private final Tile[][] cells; // [x][y]
        private int nextId = 1;
        private final Tile[] lineTiles;
        private final int[] lineFrom;

        Board(int size) {
            if (size < MIN_SIZE || size > MAX_SIZE) throw new IllegalArgumentException("size " + size);
            this.size = size;
            cells = new Tile[size][size];
            lineTiles = new Tile[size];
            lineFrom = new int[size];
        }

        Tile get(int x, int y) { return cells[x][y]; }
        boolean isEmpty(int x, int y) { return cells[x][y] == null; }

        Tile place(int x, int y, int value) {
            if (!isPowerOfTwo(value) && !Rune.isRune(value)) throw new IllegalArgumentException("value " + value);
            if (cells[x][y] != null) throw new IllegalStateException("cell not empty");
            Tile t = new Tile(nextId++, value);
            cells[x][y] = t;
            return t;
        }

        boolean contains(int value) {
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                if (cells[x][y] != null && cells[x][y].value == value) return true;
            return false;
        }

        void remove(int x, int y) { cells[x][y] = null; }

        /** Rune of transformation: the number becomes the next one (new id, so it pops). Null for empty or a rune. */
        Tile upgrade(int x, int y) {
            Tile t = cells[x][y];
            if (t == null || t.value <= 0) return null;
            return cells[x][y] = new Tile(nextId++, t.value * 2);
        }

        /** Rune of movement: a tile jumps to an empty cell and keeps its id, so it slides. */
        boolean relocate(int fx, int fy, int tx, int ty) {
            if (cells[fx][fy] == null || cells[tx][ty] != null) return false;
            cells[tx][ty] = cells[fx][fy];
            cells[fx][fy] = null;
            return true;
        }

        int emptyCount() {
            int n = 0;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) if (cells[x][y] == null) n++;
            return n;
        }

        int maxValue() {
            int m = 0;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                if (cells[x][y] != null && cells[x][y].value > m) m = cells[x][y].value;
            return m;
        }

        /** True if some move is possible: an empty cell or two equal neighbours. */
        boolean hasMoves() {
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) {
                Tile t = cells[x][y];
                if (t == null) return true;
                if (x + 1 < size && cells[x + 1][y] != null && Rune.merge(t.value, cells[x + 1][y].value) != 0) return true;
                if (y + 1 < size && cells[x][y + 1] != null && Rune.merge(t.value, cells[x][y + 1].value) != 0) return true;
            }
            return false;
        }

        void move(Dir dir, MoveResult result) {
            result.clear();
            for (int line = 0; line < size; line++) moveLine(dir, line, result);
            result.moved = !result.moves.isEmpty() || !result.merges.isEmpty();
        }

        // k = 0 is the cell at the wall the tiles move toward.
        private void moveLine(Dir dir, int line, MoveResult result) {
            int count = 0;
            int[] xy = new int[2];
            for (int k = 0; k < size; k++) {
                cell(dir, line, k, xy);
                Tile t = cells[xy[0]][xy[1]];
                if (t != null) {
                    lineTiles[count] = t;
                    lineFrom[count] = k;
                    count++;
                    cells[xy[0]][xy[1]] = null;
                }
            }
            int outK = 0, i = 0;
            while (i < count) {
                cell(dir, line, outK, xy);
                int toX = xy[0], toY = xy[1];
                Tile a = lineTiles[i];
                int mergedValue = i + 1 < count ? Rune.merge(a.value, lineTiles[i + 1].value) : 0;
                if (mergedValue != 0) {
                    Tile b = lineTiles[i + 1];
                    Tile merged = new Tile(nextId++, mergedValue);
                    cells[toX][toY] = merged;
                    record(dir, line, a.id, lineFrom[i], outK, toX, toY, result);
                    record(dir, line, b.id, lineFrom[i + 1], outK, toX, toY, result);
                    result.merges.add(new TileMerge(a.id, b.id, merged, toX, toY));
                    if (merged.value > 0) result.scoreGained += merged.value; // joining rune parts scores nothing
                    if (merged.value > result.maxValue) result.maxValue = merged.value;
                    i += 2; // one merge per tile per move
                } else {
                    cells[toX][toY] = a;
                    record(dir, line, a.id, lineFrom[i], outK, toX, toY, result);
                    if (a.value > result.maxValue) result.maxValue = a.value;
                    i += 1;
                }
                outK++;
            }
        }

        private void record(Dir dir, int line, int id, int fromK, int toK, int toX, int toY, MoveResult r) {
            if (fromK == toK) return;
            int[] xy = new int[2];
            cell(dir, line, fromK, xy);
            r.moves.add(new TileMove(id, xy[0], xy[1], toX, toY));
        }

        private void cell(Dir dir, int line, int k, int[] xy) {
            switch (dir) {
                case LEFT: xy[0] = k; xy[1] = line; break;
                case RIGHT: xy[0] = size - 1 - k; xy[1] = line; break;
                case UP: xy[0] = line; xy[1] = k; break;
                default: xy[0] = line; xy[1] = size - 1 - k; break; // DOWN
            }
        }

        /** A full copy with the same tile ids (for undo). */
        Board copy() {
            Board b = new Board(size);
            for (int x = 0; x < size; x++) System.arraycopy(cells[x], 0, b.cells[x], 0, size);
            b.nextId = nextId;
            return b;
        }

        /** Values row by row from the top-left, 0 = empty (the save format). */
        int[] toValues() {
            int[] v = new int[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                v[y * size + x] = cells[x][y] == null ? 0 : cells[x][y].value;
            return v;
        }

        static Board fromValues(int size, int[] values) {
            if (values.length != size * size) throw new IllegalArgumentException("cells");
            Board b = new Board(size);
            for (int i = 0; i < values.length; i++) if (values[i] != 0) b.place(i % size, i / size, values[i]);
            return b;
        }
    }

    /**
     * A uniformly random empty cell; 4 with a 10% chance, otherwise 2. On the hard level (the classic 4x4,
     * TileSpawner2048.Helpful) it helps without lowering the goal: the new tile lands next to an equal tile
     * when it can, and after a move that merged, no tile comes with a 25% chance.
     */
    static final class Spawner {
        static final double FOUR_CHANCE = 0.1, SKIP_AFTER_MERGE_CHANCE = 0.25;
        private final Random rng;
        Spawner(Random rng) { this.rng = rng; }

        Spawn spawn(Board board) { return spawn(board, false); }

        Spawn spawn(Board board, boolean afterMerge) {
            int empty = board.emptyCount();
            if (empty == 0) return null;
            boolean help = getsHelp(board.size);
            if (help && afterMerge && rng.nextDouble() < SKIP_AFTER_MERGE_CHANCE) return null;
            int pick = rng.nextInt(empty);
            int value = rng.nextDouble() < FOUR_CHANCE ? 4 : 2;
            if (help) {
                int paired = 0;
                for (int y = 0; y < board.size; y++) for (int x = 0; x < board.size; x++)
                    if (board.isEmpty(x, y) && touches(board, x, y, value)) paired++;
                if (paired > 0) {
                    pick = rng.nextInt(paired);
                    for (int y = 0; y < board.size; y++) for (int x = 0; x < board.size; x++)
                        if (board.isEmpty(x, y) && touches(board, x, y, value) && pick-- == 0)
                            return new Spawn(board.place(x, y, value), x, y);
                }
            }
            for (int y = 0; y < board.size; y++) for (int x = 0; x < board.size; x++) {
                if (!board.isEmpty(x, y)) continue;
                if (pick-- == 0) return new Spawn(board.place(x, y, value), x, y);
            }
            return null;
        }

        Spawn spawnValue(Board board, int value) {
            int pick = rng.nextInt(Math.max(1, board.emptyCount()));
            for (int y = 0; y < board.size; y++) for (int x = 0; x < board.size; x++)
                if (board.isEmpty(x, y) && pick-- == 0) return new Spawn(board.place(x, y, value), x, y);
            return null;
        }

        /**
         * A thaw: puts parts a and b in a random pair of empty cells in different rows and columns with a cell
         * between them, so the next move cannot join them. Null (nothing placed) when there is no such pair.
         */
        Spawn[] spawnApart(Board board, int a, int b) {
            int cells = board.size * board.size, pairs = 0, n = board.size;
            for (int i = 0; i < cells; i++) for (int j = 0; j < cells; j++) if (apart(board, i, j)) pairs++;
            if (pairs == 0) return null;
            int pick = rng.nextInt(pairs);
            for (int i = 0; i < cells; i++) for (int j = 0; j < cells; j++)
                if (apart(board, i, j) && pick-- == 0)
                    return new Spawn[]{new Spawn(board.place(i % n, i / n, a), i % n, i / n),
                            new Spawn(board.place(j % n, j / n, b), j % n, j / n)};
            return null;
        }

        private static boolean apart(Board board, int i, int j) {
            int n = board.size, x1 = i % n, y1 = i / n, x2 = j % n, y2 = j / n;
            return x1 != x2 && y1 != y2 && (Math.abs(x1 - x2) >= 2 || Math.abs(y1 - y2) >= 2)
                    && board.isEmpty(x1, y1) && board.isEmpty(x2, y2);
        }

        /** While the rune plays: a copy of the smallest number touching an empty cell, next to it (never game over). */
        Spawn spawnBlessed(Board board) {
            int value = Integer.MAX_VALUE, count = 0;
            for (int y = 0; y < board.size; y++) for (int x = 0; x < board.size; x++) {
                if (!board.isEmpty(x, y)) continue;
                int v = smallestNeighbour(board, x, y);
                if (v < value) { value = v; count = 0; }
                if (v == value) count++;
            }
            if (count == 0) return null;
            if (value == Integer.MAX_VALUE) return spawnValue(board, 2);
            int pick = rng.nextInt(count);
            for (int y = 0; y < board.size; y++) for (int x = 0; x < board.size; x++)
                if (board.isEmpty(x, y) && smallestNeighbour(board, x, y) == value && pick-- == 0)
                    return new Spawn(board.place(x, y, value), x, y);
            return null;
        }

        private static int smallestNeighbour(Board b, int x, int y) {
            return Math.min(Math.min(numberAt(b, x - 1, y), numberAt(b, x + 1, y)), Math.min(numberAt(b, x, y - 1), numberAt(b, x, y + 1)));
        }

        private static int numberAt(Board b, int x, int y) {
            return x >= 0 && y >= 0 && x < b.size && y < b.size && b.get(x, y) != null && b.get(x, y).value > 0
                    ? b.get(x, y).value : Integer.MAX_VALUE;
        }

        private static boolean touches(Board b, int x, int y, int value) {
            return is(b, x - 1, y, value) || is(b, x + 1, y, value) || is(b, x, y - 1, value) || is(b, x, y + 1, value);
        }

        private static boolean is(Board b, int x, int y, int value) {
            return x >= 0 && y >= 0 && x < b.size && y < b.size && b.get(x, y) != null && b.get(x, y).value == value;
        }
    }

    static final class Undo {
        final Board board;
        final int score, moves, runeStep, runeTimer;
        final boolean runeDone, rune2Done, rune3Done, runeApplied;
        Undo(GameState s, Board board) {
            this.board = board; score = s.score; moves = s.moves; runeStep = s.runeStep; runeTimer = s.runeTimer;
            runeDone = s.runeDone; rune2Done = s.rune2Done; rune3Done = s.rune3Done; runeApplied = s.runeApplied;
        }
    }

    /** One game: board, score, best score and flags. */
    static final class GameState {
        static final int WIN_VALUE = 2048, START_TILES = 2;

        Board board;
        int score, best, moves;
        boolean wonShown, isOver;
        /** Undos used in this game: the first is free, later ones cost a gem. */
        int undos;
        /** This game beat the best score it started with (earns a gem once, at that move). */
        boolean newBest;
        Undo undo;
        /** Rune schedule step, moves since it, which runes are whole, and whether completion plays by itself. */
        int runeStep, runeTimer;
        boolean runeDone, rune2Done, rune3Done, runeApplied;
        /** The second part that came with the last move (two at once on 6x6 and 8x8). */
        Spawn extraSpawn;

        GameState(Board board, int score, int best, int moves, boolean wonShown) {
            this.board = board;
            this.score = score;
            this.best = Math.max(best, score);
            this.moves = moves;
            this.wonShown = wonShown;
            this.isOver = !board.hasMoves();
        }

        boolean canUndo() { return undo != null; }

        static GameState newGame(Spawner spawner, int best, int size) {
            Board b = new Board(size);
            for (int i = 0; i < START_TILES; i++) spawner.spawn(b);
            return new GameState(b, 0, best, 0, false);
        }

        /** Move, score, spawn, game-over check. Returns null for an invalid move (nothing changes). */
        boolean tryMove(Dir dir, Spawner spawner, MoveResult result, Spawn[] spawned) {
            spawned[0] = null;
            if (isOver) { result.clear(); return false; }
            boolean auto = autoplayDue();
            Board before = board.copy();
            board.move(dir, result);
            if (!result.moved) return false;
            undo = new Undo(this, before);
            score += result.scoreGained;
            if (score > best) { best = score; newBest = true; }
            moves++;
            runeTimer++;
            if (Rune.made(result, Rune.FULL)) {
                runeDone = true;
                if (Rune.count(board.size) == 1) runeApplied = true; // level 1: the rune works at once
            }
            if (Rune.made(result, Rune.R2_FULL)) rune2Done = true;
            if (Rune.made(result, Rune.R3_FULL)) rune3Done = true;
            extraSpawn = null;
            int[] parts = Rune.due(board.size, runeStep, board.maxValue(), score, runeTimer, board);
            if (parts != null && board.emptyCount() >= parts.length) { // else the parts wait for a move with room
                spawned[0] = spawner.spawnValue(board, parts[0]);
                if (parts.length > 1) extraSpawn = spawner.spawnValue(board, parts[1]);
                runeStep++;
                runeTimer = 0;
            } else spawned[0] = auto ? spawner.spawnBlessed(board) : spawner.spawn(board, !result.merges.isEmpty());
            isOver = !board.hasMoves();
            return true;
        }

        /** The level has a rune that is not whole yet, so the goal tile alone does not win. */
        boolean runeMissing() {
            int n = Rune.count(board.size);
            return (n >= 1 && !runeDone) || (n >= 2 && !rune2Done) || (n >= 3 && !rune3Done);
        }

        /** The rune of completion plays the moves until the goal tile appears. */
        boolean autoplayDue() {
            return runeApplied && !board.contains(Rune.FULL) && !board.contains(Rune.R2_FULL) && !board.contains(Rune.R3_FULL)
                    && board.maxValue() < goal();
        }

        /**
         * Thaws the frozen tile at (x, y) for THAW_PRICE points: its two parts come back apart (Spawner.spawnApart).
         * The undo step is dropped. Null (nothing changes) without the points, a frozen tile there, or room.
         */
        Spawn[] thaw(int x, int y, Spawner spawner) {
            Tile t = board.get(x, y);
            if (score < Rune.THAW_PRICE || t == null || !Rune.isClash(t.value)) return null;
            int[] parts = Rune.unfreeze(t.value);
            board.remove(x, y);
            Spawn[] placed = spawner.spawnApart(board, parts[0], parts[1]);
            if (placed == null) { board.place(x, y, t.value); return null; }
            score -= Rune.THAW_PRICE;
            undo = null;
            isOver = !board.hasMoves();
            return placed;
        }

        void removeFullRunes() {
            for (int y = 0; y < board.size; y++) for (int x = 0; x < board.size; x++) {
                Tile t = board.get(x, y);
                if (t != null && (t.value == Rune.FULL || t.value == Rune.R2_FULL || t.value == Rune.R3_FULL)) board.remove(x, y);
            }
            isOver = !board.hasMoves();
        }

        Tile useTransformRune(int x, int y) {
            Tile raised = board.upgrade(x, y);
            if (raised == null) return null;
            undo = null;
            isOver = !board.hasMoves();
            return raised;
        }

        boolean useMoveRune(int fx, int fy, int tx, int ty) {
            if (!board.relocate(fx, fy, tx, ty)) return false;
            undo = null;
            isOver = !board.hasMoves();
            return true;
        }

        /** The tile that wins this game: depends on the board size. */
        int goal() { return goalFor(board.size); }

        /** The level is passed the first time: the goal tile is there and every rune of the level is whole. */
        boolean shouldShowWin() { return !wonShown && board.maxValue() >= goal() && !runeMissing(); }

        boolean tryUndo() {
            if (undo == null) return false;
            board = undo.board;
            score = undo.score;
            moves = undo.moves;
            runeStep = undo.runeStep;
            runeTimer = undo.runeTimer;
            runeDone = undo.runeDone;
            rune2Done = undo.rune2Done;
            rune3Done = undo.rune3Done;
            runeApplied = undo.runeApplied;
            undo = null;
            isOver = !board.hasMoves();
            return true;
        }
    }

    /** The first game with comments under the board; ends with "Make 2048!". */
    static final class Tutorial {
        enum Step { MOVE, NEW_TILE, MERGE, SCORE, GOAL }

        Step current = Step.MOVE;

        boolean reachedGoal() { return current == Step.GOAL; }

        String text() {
            switch (current) {
                case MOVE: return "Swipe or press the arrow keys: all tiles slide to that side.";
                case NEW_TILE: return "After every move a new 2 or 4 appears. Move again.";
                case MERGE: return "Two equal tiles merge into one. Push two equal tiles together.";
                case SCORE: return "Each merge adds the new tile to your score. Keep going!";
                default: return "Make 2048!";
            }
        }

        /** After every valid move. Returns true when the comment changes. */
        boolean onValidMove(MoveResult r) {
            boolean merged = !r.merges.isEmpty();
            Step next;
            switch (current) {
                case MOVE: next = Step.NEW_TILE; break;
                case NEW_TILE: next = merged ? Step.SCORE : Step.MERGE; break;
                case MERGE: next = merged ? Step.SCORE : Step.MERGE; break;
                default: next = Step.GOAL; break;
            }
            if (next == current) return false;
            current = next;
            return true;
        }
    }
}

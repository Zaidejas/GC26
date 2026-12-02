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

    /** The Levels screen (Levels2048): board sizes; a bigger board asks for a bigger tile. 5 = Zodiac. */
    static final int ZODIAC_SIZE = 5;
    static final int[] LEVELS = {4, 6, 8, ZODIAC_SIZE};

    /** The Zodiac level: a tile shows its sign icon, 2 = Aries ... 4096 = Pisces (the goal). */
    static final String[] SIGNS = {"Aries", "Taurus", "Gemini", "Cancer", "Leo", "Virgo",
            "Libra", "Scorpio", "Sagittarius", "Capricorn", "Aquarius", "Pisces"};

    static boolean isZodiac(int size) { return size == ZODIAC_SIZE; }

    /** The hard levels (4x4 and Zodiac) get help from the spawner; the goal stays the same. */
    static boolean getsHelp(int size) { return size == 4 || isZodiac(size); }

    static int goalFor(int size) { return size >= 8 ? 8192 : size >= 6 || isZodiac(size) ? 4096 : 2048; }

    static String goalName(int size) { return isZodiac(size) ? "Pisces" : String.valueOf(goalFor(size)); }

    static String levelCaption(int size) {
        return (isZodiac(size) ? "Zodiac " : "") + size + " x " + size + "  (" + goalName(size) + ")";
    }

    /** 2 -> 0 (Aries) ... 4096 -> 11 (Pisces); after Pisces a new year begins: 8192 -> 0 again. */
    static int signIndex(int value) { return step(value) % 12; }

    /** 1 for 2 ... 4096, 2 for the next twelve tiles, and so on. */
    static int signYear(int value) { return step(value) / 12 + 1; }

    private static int step(int value) { // value = 2^(step+1)
        int k = 0;
        while ((2 << k) < value) k++;
        return k;
    }

    static boolean isPowerOfTwo(int v) { return v >= 2 && (v & (v - 1)) == 0; }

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
            if (!isPowerOfTwo(value)) throw new IllegalArgumentException("value " + value);
            if (cells[x][y] != null) throw new IllegalStateException("cell not empty");
            Tile t = new Tile(nextId++, value);
            cells[x][y] = t;
            return t;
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
                if (x + 1 < size && cells[x + 1][y] != null && cells[x + 1][y].value == t.value) return true;
                if (y + 1 < size && cells[x][y + 1] != null && cells[x][y + 1].value == t.value) return true;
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
                if (i + 1 < count && lineTiles[i + 1].value == a.value) {
                    Tile b = lineTiles[i + 1];
                    Tile merged = new Tile(nextId++, a.value * 2);
                    cells[toX][toY] = merged;
                    record(dir, line, a.id, lineFrom[i], outK, toX, toY, result);
                    record(dir, line, b.id, lineFrom[i + 1], outK, toX, toY, result);
                    result.merges.add(new TileMerge(a.id, b.id, merged, toX, toY));
                    result.scoreGained += merged.value;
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
     * A uniformly random empty cell; 4 with a 10% chance, otherwise 2. On the hard levels (4x4 and Zodiac,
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

        private static boolean touches(Board b, int x, int y, int value) {
            return is(b, x - 1, y, value) || is(b, x + 1, y, value) || is(b, x, y - 1, value) || is(b, x, y + 1, value);
        }

        private static boolean is(Board b, int x, int y, int value) {
            return x >= 0 && y >= 0 && x < b.size && y < b.size && b.get(x, y) != null && b.get(x, y).value == value;
        }
    }

    static final class Undo {
        final Board board;
        final int score, moves;
        Undo(Board board, int score, int moves) { this.board = board; this.score = score; this.moves = moves; }
    }

    /** One game: board, score, best score and flags. */
    static final class GameState {
        static final int WIN_VALUE = 2048, START_TILES = 2;

        Board board;
        int score, best, moves;
        boolean wonShown, isOver;
        /** Undos used in this game: the first is free, later ones cost a gem. */
        int undos;
        /** This game beat the best score it started with (a loss then still earns a gem). */
        boolean newBest;
        Undo undo;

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
            Board before = board.copy();
            board.move(dir, result);
            if (!result.moved) return false;
            undo = new Undo(before, score, moves);
            score += result.scoreGained;
            if (score > best) { best = score; newBest = true; }
            moves++;
            spawned[0] = spawner.spawn(board, !result.merges.isEmpty());
            isOver = !board.hasMoves();
            return true;
        }

        /** The tile that wins this game: depends on the board size. */
        int goal() { return goalFor(board.size); }

        boolean shouldShowWin(MoveResult r) { return !wonShown && r.moved && r.maxValue >= goal(); }

        boolean tryUndo() {
            if (undo == null) return false;
            board = undo.board;
            score = undo.score;
            moves = undo.moves;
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

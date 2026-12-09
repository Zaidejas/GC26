package com.gc26.colours;

import android.app.Activity;
import android.content.Context;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Canvas;
import android.graphics.ColorFilter;
import android.graphics.LinearGradient;
import android.graphics.Matrix;
import android.graphics.Paint;
import android.graphics.PorterDuff;
import android.graphics.PorterDuffColorFilter;
import android.graphics.RadialGradient;
import android.graphics.RectF;
import android.graphics.Shader;
import android.graphics.Typeface;
import android.os.Build;
import android.os.SystemClock;
import android.text.Layout;
import android.text.StaticLayout;
import android.text.TextPaint;
import android.util.SparseArray;
import android.view.KeyEvent;
import android.view.MotionEvent;
import android.view.View;
import android.view.WindowInsets;

import java.io.InputStream;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Random;

/**
 * The whole game on one Canvas: the game loop of Game2048Nastya (input → model → view, overlays, saves),
 * the board animations of BoardView2048, the HUD of Hud2048 and the screens of Overlays2048.
 * Layout is in reference units of a 1080×1920 portrait screen, like the Unity canvas.
 */
final class GameView extends View {
    static final String VERSION = "1.0.22";

    enum Kind { NONE, WIN, GAME_OVER, PAUSE, MENU, SETTINGS, THEMES, DEBUG, GOAL, LEVELS }

    private final Activity activity;
    private final Store save;
    private final Sfx sfx;
    private final Model.Spawner spawner = new Model.Spawner(new Random());
    private final Model.MoveResult result = new Model.MoveResult();
    private final Model.Spawn[] spawned = new Model.Spawn[1];

    private Model.GameState state;
    private Theme theme = Theme.ALL[0];
    private Model.Dir buffered;
    private Model.Tutorial tutorial;
    private boolean canContinue;
    private String hint; // the line under the board; null = hidden

    // Overlays and the "Are you sure?" dialog
    private Kind open = Kind.NONE;
    private float openedAt;
    private boolean openFades;
    private boolean confirmOpen;
    private String confirmTitle, confirmMessage, confirmYes;
    private Runnable onConfirm, onDecline;

    // The runes: a tile to pick for rune II or III, and the pace of rune I playing by itself
    private enum Pick { NONE, TRANSFORM, MOVE_TILE, MOVE_TARGET }
    private Pick pick = Pick.NONE;
    private int moveFromX, moveFromY;
    private float autoplayAt;
    private static final float AUTOPLAY_PAUSE = 0.1f;

    // The whole rune over the whole screen (port of RuneFx2048): dim, the strokes fly in, glow, fade
    private static final float FX_DIM = 0.3f, FX_STROKE = 0.4f, FX_GLOW = 1.4f, FX_FADE = 0.4f;
    private static final float FX_TOTAL = FX_DIM + 3 * FX_STROKE + FX_GLOW + FX_FADE;
    private static final float[][] FX_FROM = {{0f, -1.2f}, {-1.2f, 1f}, {1.2f, -1f}}; // each part from its own side, y up
    private final List<Integer> fxQueue = new ArrayList<>();
    private float fxStart = -1f;
    private int fxRune;
    private Runnable fxDone;

    // Splash: holds 1.2 s (blocking), then fades out in 0.4 s (the game is already usable)
    private static final float SPLASH_HOLD = 1.2f, SPLASH_FADE = 0.4f, OVERLAY_FADE = 0.4f;
    private boolean splashOn;
    private float splashStart;

    // Move animation (slides, then merge pops and the spawn)
    private boolean animating;
    private float animStart;
    private final List<float[]> slides = new ArrayList<>(); // fromX, fromY, toX, toY, value
    private final List<Integer> popIds = new ArrayList<>();
    private int spawnId;
    private static final int ICE = 0xFF5FA8D3;
    private static final float MERGE_POP = 1.2f;

    // Invalid move bump
    private float bumpStart = -1f;
    private Model.Dir bumpDir;

    // Layout
    private float s = 1f, insetTop, insetBottom, insetLeft, insetRight;
    private final RectF boardRect = new RectF();

    // Input
    private final List<Btn> buttons = new ArrayList<>();
    private Btn pressed;
    private final Btn pressedCopy = new Btn(); // pooled buttons change every frame: keep what was pressed
    private boolean swiping;
    private float swipeX, swipeY;

    // Drawing
    private final Paint fill = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint stroke = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final TextPaint text = new TextPaint(Paint.ANTI_ALIAS_FLAG);
    private final Paint iconPaint = new Paint(Paint.ANTI_ALIAS_FLAG | Paint.FILTER_BITMAP_FLAG);
    private final Map<String, Bitmap> icons = new HashMap<>();
    private final RectF tmp = new RectF();
    // Per-frame caches: the screen redraws every frame while anything moves or glows, and garbage makes the GC stutter
    private final Paint.FontMetrics fm = new Paint.FontMetrics();
    private final Map<String, StaticLayout> layouts = new HashMap<>();
    private final SparseArray<RadialGradient> glows = new SparseArray<>();
    private final SparseArray<ColorFilter> iconFilters = new SparseArray<>();
    private final SparseArray<String> numbers = new SparseArray<>();
    private final Matrix glowMatrix = new Matrix();
    private final List<Btn> btnPool = new ArrayList<>();
    private LinearGradient titleShader;
    private float titleL = Float.NaN, titleW;
    private int titleColors;

    static final class Btn {
        final RectF r = new RectF();
        Runnable action;
        boolean enabled = true;
    }

    GameView(Activity activity, Store save, Sfx sfx) {
        super(activity);
        this.activity = activity;
        this.save = save;
        this.sfx = sfx;
        setFocusable(true);
        setFocusableInTouchMode(true);
        // Our own font from the APK (the one the Unity build uses), so the game looks the same on every phone.
        text.setTypeface(Typeface.create(Typeface.createFromAsset(activity.getAssets(), "fonts/LiberationSans.ttf"),
                Typeface.BOLD));
        stroke.setStyle(Paint.Style.STROKE);
        for (String n : new String[]{"Undo", "NewGame", "Pause", "Exit", "Settings", "SoundOn", "SoundOff"}) icons.put(n, loadIcon(activity, n));
        applySound();
        loadOrStartGame(true);
    }

    private static Bitmap loadIcon(Context c, String name) {
        try (InputStream in = c.getAssets().open("icons/gc26_2048_nastya_" + name + "Icon.png")) {
            return BitmapFactory.decodeStream(in);
        } catch (Exception e) {
            return null;
        }
    }

    private static float now() { return SystemClock.uptimeMillis() / 1000f; }

    private static float progress(float elapsed, float duration) {
        return duration <= 0f ? 1f : Math.max(0f, Math.min(1f, elapsed / duration));
    }

    private static float easeOut(float t) { float u = 1f - Math.max(0f, Math.min(1f, t)); return 1f - u * u * u; }

    private static float hump(float t) { return (float) Math.sin(Math.max(0f, Math.min(1f, t)) * Math.PI); }

    // =====================================================================================================
    // Game loop (Game2048Nastya)
    // =====================================================================================================

    // ---------- gems (Gems2048) ----------

    private static final int UNDO_PRICE = 1;
    private static final String[] PAID_THEMES = {"Synthwave", "Darksynth", "Nu Disco", "Sun Runes", "Neon Runes"};
    private static final int[] THEME_PRICES = {5, 10, 15, 5, 5};
    private static final int GEM_COLOR = 0xFF59E6FF;
    private static final float TOAST_TIME = 2f;
    private String toast;
    private float toastStart = -1f;

    private static int themePrice(String name) {
        for (int i = 0; i < PAID_THEMES.length; i++) if (PAID_THEMES[i].equals(name)) return THEME_PRICES[i];
        return 0;
    }

    /** Reaching the goal tile: smaller boards are harder, so they pay more. */
    private static int winReward(int size) { return size == 4 ? 15 : size == 6 ? 10 : size == 8 ? 5 : 0; }

    private boolean owns(String themeName) { return themePrice(themeName) == 0 || save.ownsTheme(themeName); }

    /** Adds the reward of a finished game and floats "+N gems" over the win / game over window. */
    private void addGems(int amount) {
        if (amount <= 0) return;
        save.setGems(save.gems() + amount);
        toast = "+" + amount + " gems";
        toastStart = now();
        invalidate();
    }

    private boolean canPlay() { return boardOpen() && pick == Pick.NONE; }

    /** Nothing covers the board: taps on it may pick a tile for a rune or thaw the ice. */
    private boolean boardOpen() { return state != null && open == Kind.NONE && !confirmOpen && !runePlaying(); }

    private boolean runePlaying() { return fxStart >= 0f; }

    /** Plays the big runes one after the other (0 completion, 1 transformation, 2 movement), then done. */
    private void playRunes(List<Integer> runes, Runnable done) {
        fxQueue.clear();
        fxQueue.addAll(runes);
        fxDone = done;
        nextRune();
    }

    private void nextRune() {
        if (fxQueue.isEmpty()) {
            fxStart = -1f;
            Runnable done = fxDone;
            fxDone = null;
            if (done != null) done.run();
            invalidate();
            return;
        }
        fxRune = fxQueue.remove(0);
        fxStart = now();
        invalidate();
    }

    private void stopRunes() {
        fxQueue.clear();
        fxStart = -1f;
        fxDone = null;
    }

    private boolean splashBlocking() { return splashOn && now() - splashStart < SPLASH_HOLD; }

    /** Continue the saved game, or start a new one; then the start menu, or the tutorial at the first launch. */
    private void loadOrStartGame(boolean withSplash) {
        tutorial = null;
        hint = null;
        hideAll();
        closeConfirm();
        buffered = null;

        applyTheme(savedTheme());
        RuneThemes.use(savedRuneTheme());
        Model.GameState saved = save.loadGame(0); // with the best score of its own level
        canContinue = saved != null;
        if (saved != null) show(saved);
        else startNewGame();

        if (save.tutorialDone()) showOverlay(Kind.MENU, false);
        else beginTutorial();
        if (withSplash) { splashOn = true; splashStart = now(); }
        invalidate();
    }

    /** "New Game" in the start menu: asks first when it would replace a saved game. */
    private void menuNewGame() {
        if (canContinue && state.moves > 0) askNewGame();
        else startNewGame();
    }

    private void startTutorial() {
        if (open != Kind.MENU && open != Kind.SETTINGS) return;
        if (canContinue && state.moves > 0)
            showConfirm("Start the tutorial?", "It starts a new game. The current game will be lost.", "Start",
                    this::startTutorialGame);
        else startTutorialGame();
    }

    private void startTutorialGame() {
        save.setLevel(Model.Board.DEFAULT_SIZE); // the tutorial always teaches the classic 4x4
        startNewGame();
        beginTutorial();
    }

    private void beginTutorial() {
        hideAll();
        tutorial = new Model.Tutorial();
        hint = tutorial.text();
    }

    private void advanceTutorial() {
        if (tutorial == null || !tutorial.onValidMove(result)) return;
        if (!tutorial.reachedGoal()) { hint = tutorial.text(); return; }
        buffered = null;
        hint = null;
        showOverlay(Kind.GOAL, true);
    }

    /** "Let's Go" on the "Make 2048!" window: the tutorial is over. */
    private void finishTutorial() {
        if (tutorial == null) return;
        tutorial = null;
        hint = null;
        save.setTutorialDone(true);
        if (open == Kind.GOAL) hideAll();
    }

    private void continueGame() {
        if (open != Kind.MENU || !canContinue) return;
        hideAll();
    }

    private void startNewGame() {
        int size = save.level();
        int best = save.loadBest(size);
        if (state != null && state.board.size == size) best = Math.max(best, state.best);
        show(Model.GameState.newGame(spawner, best, size));
        save.saveGame(state);
    }

    private void show(Model.GameState s) {
        hideAll();
        closeConfirm();
        buffered = null;
        animating = false;
        bumpStart = -1f;
        pick = Pick.NONE;
        stopRunes();
        state = s;
        save.setLevel(s.board.size); // the board on screen is the current level
        invalidate();
    }

    /** Input buffer: one direction waits during an animation; a second one finishes it at once. */
    void onMoveInput(Model.Dir dir) {
        if (!canPlay() || splashBlocking() || state.autoplayDue()) return; // the rune plays, the player watches
        if (animating && buffered != null) finishNow();
        if (!canPlay()) return;
        if (animating) buffered = dir;
        else move(dir);
    }

    private boolean move(Model.Dir dir) {
        if (!canPlay()) return false;
        finishNow();
        if (!canPlay()) return false;
        boolean hadNewBest = state.newBest;
        if (!state.tryMove(dir, spawner, result, spawned)) {
            if (!state.isOver) {
                bumpDir = dir;
                bumpStart = now();
                sfx.invalid();
                invalidate();
            }
            return false;
        }
        if (spawned[0] != null && Model.Rune.isRune(spawned[0].tile.value) && tutorial == null)
            hint = runeHint(spawned[0].tile.value, Model.Rune.count(state.board.size));
        if (Model.Rune.madeClash(result) && tutorial == null)
            hint = "Different runes froze! Tap the ice to thaw it for " + Model.Rune.THAW_PRICE + " points.";
        if (!hadNewBest && state.newBest) addGems(1); // once per game, play goes on
        save.saveGame(state); // a finished game removes the save instead
        playMoveSound();
        startAnimation(state.undo.board, spawned[0]);
        return true;
    }

    private void finishAnimation() {
        buffered = null;
        finishNow();
    }

    /** Completes the running move animation at once and runs what follows it. */
    private void finishNow() {
        if (!animating) return;
        animating = false;
        onMoveShown();
    }

    /** After the move animation: tutorial comment, win, game over, then the buffered move. */
    private void onMoveShown() {
        advanceTutorial();
        if (open == Kind.GOAL) return;
        if (Model.Rune.made(result, Model.Rune.FULL) || Model.Rune.made(result, Model.Rune.R2_FULL)
                || Model.Rune.made(result, Model.Rune.R3_FULL)) {
            useRune();
            return;
        }
        if (result.moved && tryShowWin()) return;
        if (state.isOver) { showGameOver(); return; }
        if (buffered == null) return;
        Model.Dir next = buffered;
        buffered = null;
        move(next);
    }

    /** The level is passed the first time: the win window, once per game, and its gems. */
    private boolean tryShowWin() {
        if (!state.shouldShowWin()) return false;
        state.wonShown = true;
        buffered = null;
        save.saveGame(state);
        sfx.win();
        showOverlay(Kind.WIN, true);
        addGems(winReward(state.board.size));
        return true;
    }

    // ---------- the runes (port of Game2048Nastya) ----------

    /** The line under the board when rune parts appear; runes is the level's rune count. */
    private static String runeHint(int part, int runes) {
        if (runes == 1) {
            if (part == Model.Rune.PART1) return "A rune part! Join the rune parts in the order they appear.";
            if (part == Model.Rune.PART2) return "The second rune part! Join it with the first one.";
            return "The last rune part! Join it to the first two to finish the rune.";
        }
        if (part == Model.Rune.PART1) return "A part of the rune of completion! Join rune parts in the order they appear.";
        if (part == Model.Rune.PART2) return "The rune of transformation comes too! Join parts only with their own rune: mixed runes freeze.";
        if (part == Model.Rune.PART3) return "The last part of the rune of completion, and a new part of the rune of transformation!";
        if (part == Model.Rune.R2_PART3) return runes == 2 ? "The last part of the rune of transformation!"
                : "The last part of the rune of transformation, and the rune of movement comes!";
        if (part == Model.Rune.R3_PART2) return "The second part of the rune of movement!";
        return "The last part of the rune of movement!";
    }

    /** A rune is whole: it leaves the board, then the level may be passed or the runes offered. */
    private void useRune() {
        buffered = null;
        state.removeFullRunes();
        state.undo = null; // undo would bring the parts back
        save.saveGame(state);
        hint = null;
        sfx.win();
        List<Integer> runes = new ArrayList<>();
        for (int rune = 0; rune < 3; rune++) if (Model.Rune.made(result, Model.Rune.fullOf(rune))) runes.add(rune);
        playRunes(runes, this::afterRune);
    }

    /**
     * Level 1 plays itself to the goal (rune I). Levels 2 and 3 wait until all their runes are whole, then offer them
     * one by one, each with yes or no: III, movement (level 3), then II, transformation, then I, completion.
     */
    private void afterRune() {
        if (tryShowWin()) return;
        if (state.autoplayDue()) hint = "The rune of completion plays to " + state.goal() + " for you!";
        else if (state.runeMissing()) hint = "A rune is whole! Now finish the others.";
        else if (!state.runeApplied && state.board.maxValue() < state.goal()) {
            if (Model.Rune.count(state.board.size) >= 3) askMove();
            else askTransform();
        }
    }

    private void askMove() {
        showConfirm("Use the rune of movement?", "Tap a tile, then an empty cell: the tile jumps there.", "Use",
                () -> startPicking(Pick.MOVE_TILE, "Tap the tile to move."), this::askTransform);
    }

    private void askTransform() {
        showConfirm("Use the rune of transformation?", "Tap a tile and it becomes the next number: 8 becomes 16, 32 becomes 64.",
                "Use", () -> startPicking(Pick.TRANSFORM, "Tap a tile to raise it to the next number."), this::askCompletion);
    }

    private void askCompletion() {
        if (state.runeApplied || state.board.maxValue() >= state.goal()) return;
        showConfirm("Use the rune of completion?", "It plays the game to " + state.goal() + " for you. Or finish it yourself.",
                "Use", this::applyRune);
    }

    /** "Use" on the rune of completion: from now on it plays the moves (tick). */
    private void applyRune() {
        state.runeApplied = true;
        save.saveGame(state);
        hint = "The rune of completion plays to " + state.goal() + " for you!";
        invalidate();
    }

    private void startPicking(Pick p, String text) {
        pick = p;
        hint = text;
        invalidate();
    }

    /**
     * A tap on cell (x, y) while a rune waits. Transformation: that number becomes the next one. Movement: first the
     * tile (another tile changes the choice), then an empty cell. Taps that fit nothing are ignored.
     */
    private void pickTile(int x, int y) {
        boolean empty = state.board.isEmpty(x, y);
        if (pick == Pick.TRANSFORM) {
            Model.Tile raised = state.useTransformRune(x, y);
            if (raised == null) return;
            sfx.merge(raised.value);
            finishPicking();
            if (!tryShowWin()) askCompletion(); // the raised tile may be the goal
        } else if (pick == Pick.MOVE_TILE || !empty) {
            if (empty) return;
            moveFromX = x;
            moveFromY = y;
            startPicking(Pick.MOVE_TARGET, "Now tap an empty cell.");
        } else {
            if (!state.useMoveRune(moveFromX, moveFromY, x, y)) return;
            sfx.slide();
            finishPicking();
            askTransform();
        }
    }

    private void finishPicking() {
        pick = Pick.NONE;
        hint = null;
        save.saveGame(state);
        invalidate();
    }

    /** Back while a tile is to be picked: that rune is not used, the next one is offered. */
    private void cancelPicking() {
        boolean moving = pick != Pick.TRANSFORM;
        pick = Pick.NONE;
        hint = null;
        if (moving) askTransform();
        else askCompletion();
    }

    private void showGameOver() {
        buffered = null;
        sfx.lose();
        showOverlay(Kind.GAME_OVER, true);
    }

    /** One step back; a new game or a resumed game has nothing to undo. */
    private void undo() {
        if (!canPlay() || !state.canUndo() || state.autoplayDue()) return;
        if (state.undos == 0) { doUndo(); return; }
        int gems = save.gems();
        if (gems < UNDO_PRICE) showConfirm("Not enough gems", "An undo costs 1 gem. You have " + gems + ".", "OK", null);
        else showConfirm("Undo for 1 gem?", "You have " + gems + " gems.", "Undo", this::paidUndo);
    }

    private void paidUndo() {
        if (save.gems() < UNDO_PRICE) return;
        if (doUndo()) save.setGems(save.gems() - UNDO_PRICE);
    }

    private boolean doUndo() {
        if (!canPlay()) return false;
        finishAnimation();
        if (!canPlay() || !state.tryUndo()) return false;
        state.undos++;
        save.saveGame(state);
        invalidate();
        return true;
    }

    private void onNewGameRequested() {
        if (state == null || open != Kind.NONE || runePlaying()) return;
        if (state.moves > 0 && !state.isOver) askNewGame();
        else startNewGame();
    }

    private void onOverlayNewGame() {
        Kind from = open;
        hideAll();
        if (from == Kind.WIN) startNewGame();
        else onNewGameRequested();
    }

    private void keepGoing() {
        if (open != Kind.WIN) return;
        hideAll();
        if (state.isOver) showGameOver();
    }

    /** Esc / the phone's Back button / the Pause button: closes a dialog, steps back, or toggles the pause. */
    void pause() {
        if (state == null) return;
        if (splashBlocking()) { skipSplash(); return; }
        if (runePlaying()) return; // the big rune finishes first
        if (confirmOpen) { decline(); return; }
        if (pick != Pick.NONE && open == Kind.NONE) { cancelPicking(); return; }
        switch (open) {
            case PAUSE: resume(); return;
            case SETTINGS:
            case LEVELS: showOverlay(Kind.MENU, false); return;
            case DEBUG:
            case THEMES: showOverlay(Kind.SETTINGS, false); return;
            case MENU: askQuit(); return;
            case NONE: break;
            default: return; // win, game over and the goal window have their own buttons
        }
        finishAnimation();
        if (open != Kind.NONE) return;
        showOverlay(Kind.PAUSE, false);
        save.saveGame(state);
    }

    private void resume() {
        if (open != Kind.PAUSE) return;
        hideAll();
    }

    private void playMoveSound() {
        int biggest = 0;
        for (Model.TileMerge m : result.merges) if (m.tile.value > biggest) biggest = m.tile.value;
        if (biggest > 0) sfx.merge(biggest);
        else sfx.slide();
    }

    private void toggleSound() {
        save.setSoundOn(!save.soundOn());
        applySound();
    }

    private void applySound() {
        sfx.muted = !save.soundOn();
        invalidate();
    }

    private void askNewGame() {
        showConfirm("Start a new game?", "The current game will be lost.", "New Game", this::startNewGame);
    }

    private void askQuit() {
        showConfirm("Quit the game?", "Are you sure? Your game is saved.", "Quit", this::quit);
    }

    private void onToMenuClicked() {
        if (open == Kind.PAUSE) confirmLeave();
        else exitToMenu();
    }

    /** The door icon on the game screen: back to the menu, asking first. */
    private void askLeave() {
        if (state == null || splashBlocking() || open != Kind.NONE || confirmOpen) return;
        confirmLeave();
    }

    private void confirmLeave() {
        showConfirm("Leave the game?", "Are you sure? Your game is saved.", "To Menu", this::exitToMenu);
    }

    /** As the standalone Unity build: save, then launch again from the save (the start menu). */
    private void exitToMenu() {
        if (state == null) return;
        finishAnimation();
        save.saveGame(state);
        loadOrStartGame(false);
    }

    private void quit() {
        saveNow();
        activity.finish();
    }

    void saveNow() {
        if (state != null) save.saveGame(state);
    }

    // ---------- themes ----------

    private void chooseTheme(int index) {
        String name = Theme.ALL[index].name;
        if (!owns(name)) {
            int price = themePrice(name), gems = save.gems();
            if (gems < price) showConfirm("Not enough gems", name + " costs " + price + " gems. You have " + gems + ".", "OK", null);
            else showConfirm("Buy " + name + "?", "It costs " + price + " gems. You have " + gems + ".", "Buy", () -> buyTheme(index));
            return;
        }
        save.setThemeName(name);
        applyTheme(Theme.ALL[index]);
        showOverlay(Kind.MENU, false);
    }

    private void buyTheme(int index) {
        String name = Theme.ALL[index].name;
        int price = themePrice(name);
        if (save.gems() < price) return;
        save.setGems(save.gems() - price);
        save.setOwnsTheme(name);
        chooseTheme(index);
    }

    private Theme savedTheme() {
        String name = save.themeName();
        for (Theme t : Theme.ALL) if (t.name.equals(name) && owns(name)) return t;
        return Theme.ALL[0];
    }

    private void chooseRuneTheme(int index) {
        String name = RuneThemes.NAMES[index];
        if (!owns(name)) {
            int price = themePrice(name), gems = save.gems();
            if (gems < price) showConfirm("Not enough gems", name + " costs " + price + " gems. You have " + gems + ".", "OK", null);
            else showConfirm("Buy " + name + "?", "It costs " + price + " gems. You have " + gems + ".", "Buy", () -> buyRuneTheme(index));
            return;
        }
        save.setRuneThemeName(name);
        RuneThemes.use(index);
        invalidate();
    }

    private void buyRuneTheme(int index) {
        String name = RuneThemes.NAMES[index];
        int price = themePrice(name);
        if (save.gems() < price) return;
        save.setGems(save.gems() - price);
        save.setOwnsTheme(name);
        chooseRuneTheme(index);
    }

    private int savedRuneTheme() {
        String name = save.runeThemeName();
        for (int i = 0; i < RuneThemes.NAMES.length; i++) if (RuneThemes.NAMES[i].equals(name) && owns(name)) return i;
        return 0;
    }

    private void applyTheme(Theme t) {
        theme = t;
        sfx.use(t);
        if (activity instanceof MainActivity) ((MainActivity) activity).onThemeColor(t.background);
        invalidate();
    }

    // ---------- levels: 4x4, 6x6, 8x8 ----------

    /** A button in the Levels screen: a new game on that board, asking first when progress would be lost. */
    private void chooseLevel(int index) {
        if (open != Kind.LEVELS) return;
        final int size = Model.LEVELS[index];
        if (state != null && state.moves > 0 && !state.isOver)
            showConfirm("Start a new game?", "The current game will be lost.", "New Game", () -> playLevel(size));
        else playLevel(size);
    }

    private void playLevel(int size) {
        save.setLevel(size);
        startNewGame();
    }

    // ---------- debug menu ----------

    private void debugAlmostWin() {
        // Left makes 2048 and joins the last rune parts: the rune glows, then the level is passed (as DebugAlmostWin)
        debugSetBoard(new int[]{1024, 1024, 0, 0, 512, 256, 128, 64,
                Model.Rune.PART12, Model.Rune.PART3, 0, 0, 2, 0, 0, 0}, false);
    }

    private void debugAlmostGameOver() {
        debugSetBoard(new int[]{0, 8, 16, 8, 32, 64, 32, 64, 128, 256, 128, 256, 512, 1024, 512, 1024},
                state != null && state.wonShown);
    }

    private void debugSetBoard(int[] values, boolean wonShown) {
        if (state == null) return;
        finishAnimation();
        int size = (int) Math.round(Math.sqrt(values.length));
        Model.GameState s = new Model.GameState(Model.Board.fromValues(size, values), state.score, state.best, state.moves, wonShown);
        s.runeStep = Model.Rune.steps(size); // every rune step done: no more parts come, and the runes are not whole yet
        show(s);
        save.saveGame(state);
    }

    private void askResetProgress() {
        showConfirm("Reset all progress?", "The saved game, best score and settings will be deleted.", "Reset",
                this::resetProgress);
    }

    private void resetProgress() {
        save.deleteAll();
        state = null; // the best score must not come back from the old game
        applySound();
        loadOrStartGame(true);
    }

    // ---------- overlays ----------

    private void showOverlay(Kind kind, boolean fade) {
        open = kind;
        openedAt = now();
        openFades = fade;
        invalidate();
    }

    private void hideAll() {
        open = Kind.NONE;
        invalidate();
    }

    private void showConfirm(String title, String message, String yes, Runnable onYes) {
        showConfirm(title, message, yes, onYes, null);
    }

    /** onNo runs on Cancel or Back (the next rune is offered); null closes the dialog only. */
    private void showConfirm(String title, String message, String yes, Runnable onYes, Runnable onNo) {
        confirmTitle = title;
        confirmMessage = message;
        confirmYes = yes;
        onConfirm = onYes;
        onDecline = onNo;
        confirmOpen = true;
        invalidate();
    }

    private void closeConfirm() {
        onConfirm = null;
        onDecline = null;
        confirmOpen = false;
        invalidate();
    }

    private void decline() {
        Runnable a = onDecline;
        closeConfirm();
        if (a != null) a.run();
    }

    private void confirm() {
        Runnable a = onConfirm;
        closeConfirm();
        if (a != null) a.run();
    }

    private void skipSplash() {
        splashOn = false;
        invalidate();
    }

    // =====================================================================================================
    // Input
    // =====================================================================================================

    @Override
    public boolean onTouchEvent(MotionEvent e) {
        float x = e.getX(), y = e.getY();
        switch (e.getActionMasked()) {
            case MotionEvent.ACTION_DOWN:
                pressed = null;
                swiping = false;
                if (splashBlocking()) { skipSplash(); return true; } // a tap on the splash ends it
                for (int i = buttons.size() - 1; i >= 0; i--) {
                    Btn b = buttons.get(i);
                    if (b.enabled && b.r.contains(x, y)) {
                        pressedCopy.r.set(b.r);
                        pressedCopy.action = b.action;
                        pressedCopy.enabled = true;
                        pressed = pressedCopy;
                        break;
                    }
                }
                if (pressed == null && boardOpen()) { swiping = true; swipeX = x; swipeY = y; }
                invalidate();
                return true;
            case MotionEvent.ACTION_UP:
                if (pressed != null) {
                    Btn b = pressed;
                    pressed = null;
                    if (b.r.contains(x, y)) { sfx.click(); b.action.run(); }
                    invalidate();
                } else if (swiping) {
                    swiping = false;
                    float dx = x - swipeX, dy = y - swipeY;
                    float min = Math.min(getWidth(), getHeight()) * 0.05f;
                    if (dx * dx + dy * dy < min * min) tapCell(x, y);
                    else if (pick != Pick.NONE) return true; // no swipes while a tile is to be picked
                    else
                        onMoveInput(Math.abs(dx) >= Math.abs(dy)
                                ? (dx >= 0 ? Model.Dir.RIGHT : Model.Dir.LEFT)
                                : (dy >= 0 ? Model.Dir.DOWN : Model.Dir.UP));
                }
                return true;
            case MotionEvent.ACTION_CANCEL:
                pressed = null;
                swiping = false;
                invalidate();
                return true;
        }
        return true;
    }

    /** A tap on the board: a frozen tile there offers a thaw for THAW_PRICE points. */
    private void tapCell(float px, float py) {
        if (!boardOpen() || splashBlocking() || animating) return;
        int n = state.board.size;
        float half = cell() / 2;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) {
            if (Math.abs(px - cellX(x)) > half || Math.abs(py - cellY(y)) > half) continue;
            if (pick != Pick.NONE) { pickTile(x, y); return; }
            if (state.autoplayDue()) return;
            Model.Tile t = state.board.get(x, y);
            if (t == null || !Model.Rune.isClash(t.value)) return;
            final int fx = x, fy = y;
            if (state.score < Model.Rune.THAW_PRICE)
                showConfirm("Not enough points", "A thaw costs " + Model.Rune.THAW_PRICE + " points. You have " + state.score + ".", "OK", null);
            else
                showConfirm("Thaw the runes?", "It costs " + Model.Rune.THAW_PRICE + " points. The two parts come back apart from each other.",
                        "Thaw", () -> thaw(fx, fy));
            return;
        }
    }

    private void thaw(int x, int y) {
        if (state.thaw(x, y, spawner) == null) {
            showConfirm("No room", "The parts need two free cells apart from each other. Make some room first.", "OK", null);
            return;
        }
        if (tutorial == null) hint = null;
        save.saveGame(state);
        sfx.click();
        if (state.isOver) showGameOver();
        invalidate();
    }

    /** Keyboard (emulator, Chromebook, a phone with a keyboard): arrows / WASD, Esc, N, U. */
    boolean onKey(int code) {
        if (splashBlocking()) { skipSplash(); return true; }
        switch (code) {
            case KeyEvent.KEYCODE_DPAD_UP: case KeyEvent.KEYCODE_W: onMoveInput(Model.Dir.UP); return true;
            case KeyEvent.KEYCODE_DPAD_DOWN: case KeyEvent.KEYCODE_S: onMoveInput(Model.Dir.DOWN); return true;
            case KeyEvent.KEYCODE_DPAD_LEFT: case KeyEvent.KEYCODE_A: onMoveInput(Model.Dir.LEFT); return true;
            case KeyEvent.KEYCODE_DPAD_RIGHT: case KeyEvent.KEYCODE_D: onMoveInput(Model.Dir.RIGHT); return true;
            case KeyEvent.KEYCODE_ESCAPE: case KeyEvent.KEYCODE_BACK: pause(); return true;
            case KeyEvent.KEYCODE_N: if (open == Kind.NONE) onNewGameRequested(); return true;
            case KeyEvent.KEYCODE_U: if (open == Kind.NONE) undo(); return true;
        }
        return false;
    }

    @Override
    public WindowInsets onApplyWindowInsets(WindowInsets in) {
        insetTop = in.getSystemWindowInsetTop();
        insetBottom = in.getSystemWindowInsetBottom();
        insetLeft = in.getSystemWindowInsetLeft();
        insetRight = in.getSystemWindowInsetRight();
        if (Build.VERSION.SDK_INT >= 28 && in.getDisplayCutout() != null) {
            insetTop = Math.max(insetTop, in.getDisplayCutout().getSafeInsetTop());
            insetBottom = Math.max(insetBottom, in.getDisplayCutout().getSafeInsetBottom());
            insetLeft = Math.max(insetLeft, in.getDisplayCutout().getSafeInsetLeft());
            insetRight = Math.max(insetRight, in.getDisplayCutout().getSafeInsetRight());
        }
        invalidate();
        return in;
    }

    // =====================================================================================================
    // Drawing
    // =====================================================================================================

    // Safe area in pixels
    private float L, T, R, B, W, H;

    @Override
    protected void onDraw(Canvas c) {
        float t = now();
        tick(t);

        W = getWidth();
        H = getHeight();
        L = insetLeft; T = insetTop; R = W - insetRight; B = H - insetBottom;
        s = Math.min((R - L) / 1080f, (B - T) / 1920f);
        buttons.clear();

        c.drawColor(theme.background);
        boolean full = open == Kind.MENU || open == Kind.SETTINGS || open == Kind.THEMES || open == Kind.LEVELS;
        if (!full) drawGame(c, t);

        if (open != Kind.NONE) {
            buttons.clear(); // the overlay blocks the game behind it
            float a = openFades ? easeOut(progress(t - openedAt, OVERLAY_FADE)) : 1f;
            int layer = a < 1f ? c.saveLayerAlpha(0, 0, W, H, Math.round(a * 255)) : -1;
            drawOverlay(c);
            if (layer >= 0) c.restoreToCount(layer);
        }
        if (toast != null && toastStart >= 0) {
            float p = (t - toastStart) / TOAST_TIME;
            if (p >= 1f) toastStart = -1f;
            else {
                int alpha = Math.round(255 * (p < 0.7f ? 1f : 1f - (p - 0.7f) / 0.3f));
                text.setFakeBoldText(true);
                drawFit(c, toast, W / 2f, T + (B - T) * 0.28f - 120 * s * easeOut(p), 80 * s,
                        (alpha << 24) | (GEM_COLOR & 0xFFFFFF), (R - L) * 0.9f);
                text.setFakeBoldText(false);
            }
        }
        if (runePlaying()) {
            buttons.clear(); // blocks the buttons while it plays
            drawRuneFx(c, t);
        }
        if (confirmOpen) {
            buttons.clear();
            drawDialog(c, confirmTitle, confirmMessage, new String[]{confirmYes, "Cancel"},
                    new Runnable[]{this::confirm, this::decline});
        }
        if (splashOn) drawSplash(c, t);

        if (needsFrames(t)) postInvalidateOnAnimation();
    }

    /** The big rune: the screen dims, the three strokes fly in one by one, the rune glows and breathes, then fades. */
    private void drawRuneFx(Canvas c, float t) {
        float e = t - fxStart, glowAt = FX_DIM + 3 * FX_STROKE, fadeAt = glowAt + FX_GLOW;
        float group = e < FX_DIM ? e / FX_DIM : e >= fadeAt ? Math.max(0f, 1f - (e - fadeAt) / FX_FADE) : 1f;
        float pulse = e >= glowAt && e < fadeAt ? 0.5f - 0.5f * (float) Math.cos((e - glowAt) / FX_GLOW * 4f * Math.PI) : 0f;
        float scale = e >= fadeAt ? 1f + 0.3f * Math.min(1f, (e - fadeAt) / FX_FADE) : 1f + 0.08f * pulse;

        fill.setColor((Math.round(0.85f * group * 255) << 24) | 0x0A051A);
        c.drawRect(0, 0, W, H, fill);

        int ink = RuneThemes.glow(fxRune);
        float side = Math.min(W, H) * 0.6f, w = side * 0.09f, cx = W / 2f, cy = H / 2f;
        for (int i = 0; i < 3; i++) {
            float arrive = FX_DIM + i * FX_STROKE;
            if (e < arrive) continue;
            float k = easeOut(progress(e - arrive, FX_STROKE));
            float[] st = RuneThemes.STROKES[fxRune][i];
            float x = (st[0] + FX_FROM[i][0] * (1f - k)) * side * scale, y = (st[1] + FX_FROM[i][1] * (1f - k)) * side * scale;
            float haloA = (e >= glowAt ? 0.3f + 0.5f * pulse : 0.35f * k) * group;
            int strokeColor = Theme.lerp(0xFFFFFFFF, ink, pulse);
            float strokeA = (e >= glowAt ? 1f : k) * group;
            c.save();
            c.translate(cx + x, cy - y); // y up in the stroke table
            c.rotate(-st[3]);
            float h = side * st[2] / 2 * scale, sw = w * scale;
            fill.setColor((Math.round(haloA * 255) << 24) | (ink & 0xFFFFFF));
            tmp.set(-sw * 1.5f, -h * 1.15f, sw * 1.5f, h * 1.15f);
            c.drawRoundRect(tmp, sw * 1.5f, sw * 1.5f, fill);
            fill.setColor((Math.round(strokeA * 255) << 24) | (strokeColor & 0xFFFFFF));
            tmp.set(-sw / 2, -h, sw / 2, h);
            c.drawRoundRect(tmp, sw / 2, sw / 2, fill);
            c.restore();
        }
    }

    private void tick(float t) {
        if (animating && t - animStart >= Theme.SLIDE + Math.max(Theme.POP, Theme.SPAWN)) {
            animating = false;
            onMoveShown();
        }
        if (splashOn && t - splashStart >= SPLASH_HOLD + SPLASH_FADE) splashOn = false;
        if (bumpStart >= 0 && t - bumpStart >= Theme.BUMP) bumpStart = -1f;
        if (runePlaying() && t - fxStart >= FX_TOTAL) nextRune();
        // The rune of completion plays one move after another by itself.
        if (canPlay() && !splashBlocking() && !animating && state.autoplayDue() && t - autoplayAt >= AUTOPLAY_PAUSE) {
            autoplayAt = t;
            Model.Dir dir = Model.Rune.autoMove(state.board);
            if (dir != null) move(dir);
        }
    }

    private boolean needsFrames(float t) {
        if (animating || splashOn || bumpStart >= 0 || runePlaying()) return true;
        if (openFades && open != Kind.NONE && t - openedAt < OVERLAY_FADE) return true;
        if (toastStart >= 0) return true;
        if (canPlay() && state.autoplayDue()) return true;
        return state != null && open == Kind.NONE && state.board.maxValue() >= Model.GameState.WIN_VALUE; // glow pulse
    }

    // ---------- game screen ----------

    private void drawGame(Canvas c, float t) {
        float pad = 48 * s;
        float left = L + Math.max(pad, ((R - L) - 1080 * s) / 2 + pad), right = R - (left - L);
        float iw = right - left;

        // HUD: score, best, then the Undo, New game and Pause icon buttons, all in one row
        float hudTop = T + 40 * s, hudH = 170 * s;
        scoreBox(c, "SCORE", state.score, left, hudTop, left + iw * 0.255f, hudTop + hudH);
        scoreBox(c, "BEST", state.best, left + iw * 0.275f, hudTop, left + iw * 0.53f, hudTop + hudH);
        float bw = (iw * 0.45f - iw * 0.04f) / 3f, bx = left + iw * 0.55f;
        iconButton(c, "Undo", bx, hudTop, bx + bw, hudTop + hudH, state.canUndo() && !state.isOver && !state.autoplayDue(), this::undo);
        bx += bw + iw * 0.02f;
        iconButton(c, "NewGame", bx, hudTop, bx + bw, hudTop + hudH, true, this::onNewGameRequested);
        bx += bw + iw * 0.02f;
        iconButton(c, "Pause", bx, hudTop, bx + bw, hudTop + hudH, true, this::pause);

        // Bottom band: the exit door on the left, the sound headphones on the right
        float door = 140 * s;
        float doorTop = B - 40 * s - door;
        iconButton(c, "Exit", left, doorTop, left + door, doorTop + door, true, this::askLeave);
        iconButton(c, save.soundOn() ? "SoundOn" : "SoundOff", right - door, doorTop, right, doorTop + door, true,
                this::toggleSound);

        // Board, centred between the HUD and the hint band
        float hintH = 170 * s;
        float areaTop = hudTop + hudH + 50 * s, areaBottom = doorTop - 30 * s - hintH;
        float side = Math.min(iw, areaBottom - areaTop);
        float bl = left + (iw - side) / 2f, bt = areaTop + Math.max(0, (areaBottom - areaTop - side) / 2f);
        boardRect.set(bl, bt, bl + side, bt + side);
        drawBoard(c, t);

        if (hint != null) {
            float size = 40 * s;
            StaticLayout lay;
            do {
                text.setTextSize(size);
                lay = layout(hint, iw, Layout.Alignment.ALIGN_CENTER);
                size -= 2 * s;
            } while (lay.getHeight() > hintH && size > 24 * s);
            text.setColor(theme.hudText);
            c.save();
            c.translate(left, boardRect.bottom + 30 * s + (hintH - lay.getHeight()) / 2f);
            lay.draw(c);
            c.restore();
        }
    }

    private void scoreBox(Canvas c, String caption, int value, float l, float t, float r, float b) {
        fill.setColor(theme.board);
        tmp.set(l, t, r, b);
        c.drawRoundRect(tmp, 24 * s, 24 * s, fill);
        drawFit(c, caption, (l + r) / 2, t + (b - t) * 0.3f, 34 * s, theme.hudMuted, (r - l) * 0.9f);
        drawFit(c, number(value), (l + r) / 2, t + (b - t) * 0.68f, 64 * s, theme.hudText, (r - l) * 0.9f);
    }

    private float cell() {
        float side = boardRect.width();
        int n = state.board.size;
        return Math.max(0f, (side * (1f - 2f * 0.03f) - side * 0.025f * (n - 1)) / n);
    }

    /** Centre of cell (x, y) in pixels; y = 0 is the top row. */
    private float cellX(float x) {
        float side = boardRect.width();
        return boardRect.left + side * 0.03f + cell() / 2 + x * (cell() + side * 0.025f);
    }

    private float cellY(float y) {
        float side = boardRect.width();
        return boardRect.top + side * 0.03f + cell() / 2 + y * (cell() + side * 0.025f);
    }

    private void drawBoard(Canvas c, float t) {
        c.save();
        if (bumpStart >= 0) {
            float off = 15 * s * hump(progress(t - bumpStart, Theme.BUMP));
            float dx = bumpDir == Model.Dir.LEFT ? -off : bumpDir == Model.Dir.RIGHT ? off : 0;
            float dy = bumpDir == Model.Dir.UP ? -off : bumpDir == Model.Dir.DOWN ? off : 0;
            c.translate(dx, dy);
        }
        float side = boardRect.width(), cs = cell();
        fill.setColor(theme.board);
        c.drawRoundRect(boardRect, side * 0.04f, side * 0.04f, fill);
        fill.setColor(theme.emptyCell);
        int n = state.board.size;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++) {
                tmp.set(cellX(x) - cs / 2, cellY(y) - cs / 2, cellX(x) + cs / 2, cellY(y) + cs / 2);
                c.drawRoundRect(tmp, cs * 0.1f, cs * 0.1f, fill);
            }

        float e = t - animStart;
        if (animating && e < Theme.SLIDE) {
            // 1. Slides, all in parallel (merge sources included)
            float k = easeOut(progress(e, Theme.SLIDE));
            for (float[] sl : slides)
                drawTile(c, (int) sl[4], sl[0] + (sl[2] - sl[0]) * k, sl[1] + (sl[3] - sl[1]) * k, 1f, t);
        } else {
            // 2. The board after the move; merged tiles pop, the new tile grows
            float pe = animating ? e - Theme.SLIDE : 1e3f;
            float pop = 1f + (MERGE_POP - 1f) * hump(progress(pe, Theme.POP));
            float grow = easeOut(progress(pe, Theme.SPAWN));
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++) {
                    Model.Tile tile = state.board.get(x, y);
                    if (tile == null) continue;
                    float scale = tile.id == spawnId ? grow : popIds.contains(tile.id) ? pop : 1f;
                    drawTile(c, tile.value, x, y, scale, t);
                }
            if (pick == Pick.MOVE_TARGET) { // the tile to move is lifted: a frame around it
                float lc = cell(), cx = cellX(moveFromX), cy = cellY(moveFromY), h = lc * 0.56f;
                stroke.setColor(theme.hudText);
                stroke.setStrokeWidth(8 * s);
                tmp.set(cx - h, cy - h, cx + h, cy + h);
                c.drawRoundRect(tmp, lc * 0.12f, lc * 0.12f, stroke);
            }
        }
        c.restore();
    }

    private void drawTile(Canvas c, int value, float gx, float gy, float scale, float t) {
        if (scale <= 0.001f) return;
        if (Model.Rune.isClash(value)) { // two runes froze: an ice tile with an X, a tap thaws it
            float cx = cellX(gx), cy = cellY(gy), cs = cell(), half = cs * scale / 2;
            fill.setColor(ICE);
            tmp.set(cx - half, cy - half, cx + half, cy + half);
            c.drawRoundRect(tmp, cs * 0.1f * scale, cs * 0.1f * scale, fill);
            drawFit(c, "X", cx, cy, 110f * cs / 220f * scale, 0xFFFFFFFF, cs * 0.9f * scale);
            return;
        }
        if (Model.Rune.isRune(value)) { drawRune(c, value, gx, gy, scale); return; }
        int i = theme.styleIndex(value);
        float cx = cellX(gx), cy = cellY(gy), cs = cell(), half = cs * scale / 2;
        float glow = theme.tileGlow[i];
        int color = theme.tileColor[i];
        if (glow > 0f) {
            float a = glow * 0.75f;
            if (value >= Model.GameState.WIN_VALUE) // 2048 and above: the glow breathes
                a *= 1f - 0.45f * (0.5f + 0.5f * (float) Math.cos(t * 2f * Math.PI / 1.2f));
            RadialGradient g = glows.get(color);
            if (g == null) { // unit circle at full alpha: the paint alpha and a matrix make each tile's glow
                g = new RadialGradient(0f, 0f, 1f,
                        new int[]{0xFF000000 | color, 0x80000000 | (color & 0xFFFFFF), color & 0xFFFFFF},
                        new float[]{0.55f, 0.75f, 1f}, Shader.TileMode.CLAMP);
                glows.put(color, g);
            }
            float radius = half * 1.45f;
            glowMatrix.setScale(radius, radius);
            glowMatrix.postTranslate(cx, cy);
            g.setLocalMatrix(glowMatrix);
            fill.setShader(g);
            fill.setColor(0xFF000000);
            fill.setAlpha(Math.round(a * 255));
            c.drawCircle(cx, cy, radius, fill);
            fill.setShader(null);
            fill.setAlpha(255);
        }
        fill.setColor(color);
        tmp.set(cx - half, cy - half, cx + half, cy + half);
        c.drawRoundRect(tmp, cs * 0.1f * scale, cs * 0.1f * scale, fill);
        if (glow > 0f) { // light outline, also for colour-blind players
            stroke.setColor((Math.round(glow * 0.6f * 255) << 24) | 0xFFFFFF);
            stroke.setStrokeWidth(Math.max(1f, 5f * glow * cs / 220f * scale));
            c.drawRoundRect(tmp, cs * 0.1f * scale, cs * 0.1f * scale, stroke);
        }
        float size = (value < 100 ? 110f : value < 1000 ? 92f : value < 10000 ? 72f : 56f) * cs / 220f * scale;
        drawFit(c, number(value), cx, cy, size, theme.tileText[i], cs * 0.9f * scale);
    }

    /** A rune part or a whole rune: its rune's tile in the rune theme, an ink outline and the strokes it holds. */
    private void drawRune(Canvas c, int value, float gx, float gy, float scale) {
        int rune = Model.Rune.which(value), parts = Model.Rune.parts(value);
        float cx = cellX(gx), cy = cellY(gy), cs = cell(), half = cs * scale / 2, r = cs * 0.1f * scale;
        int ink = RuneThemes.ink(rune);
        fill.setColor(parts == 7 ? RuneThemes.full(rune) : RuneThemes.part(rune));
        tmp.set(cx - half, cy - half, cx + half, cy + half);
        c.drawRoundRect(tmp, r, r, fill);
        stroke.setColor((0xCC << 24) | (ink & 0xFFFFFF));
        stroke.setStrokeWidth(Math.max(1f, 5f * cs / 220f * scale));
        c.drawRoundRect(tmp, r, r, stroke);

        float side = cs * scale * 0.8f, w = side * 0.09f;
        fill.setColor(ink);
        for (int i = 0; i < 3; i++) {
            if ((parts & (1 << i)) == 0) continue;
            float[] st = RuneThemes.STROKES[rune][i];
            c.save();
            c.translate(cx + st[0] * side, cy - st[1] * side); // y up in the stroke table, down on the canvas
            c.rotate(-st[3]);
            float h = side * st[2] / 2;
            tmp.set(-w / 2, -h, w / 2, h);
            c.drawRoundRect(tmp, w / 2, w / 2, fill);
            c.restore();
        }
    }

    private void startAnimation(Model.Board before, Model.Spawn spawn) {
        slides.clear();
        popIds.clear();
        Map<Integer, Model.TileMove> moved = new HashMap<>();
        for (Model.TileMove m : result.moves) moved.put(m.id, m);
        for (int y = 0; y < before.size; y++)
            for (int x = 0; x < before.size; x++) {
                Model.Tile tile = before.get(x, y);
                if (tile == null) continue;
                Model.TileMove m = moved.get(tile.id);
                slides.add(new float[]{x, y, m == null ? x : m.toX, m == null ? y : m.toY, tile.value});
            }
        for (Model.TileMerge m : result.merges) popIds.add(m.tile.id);
        spawnId = spawn == null ? 0 : spawn.tile.id;
        animStart = now();
        animating = true;
        invalidate();
    }

    // ---------- overlays ----------

    private void drawOverlay(Canvas c) {
        switch (open) {
            case MENU: drawMenu(c); break;
            case SETTINGS:
                drawScreen(c, "Settings", new String[]{soundLabel(), "Themes", "Debug Menu"}, null,
                        new Runnable[]{this::toggleSound, () -> showOverlay(Kind.THEMES, false),
                                () -> showOverlay(Kind.DEBUG, false)}, -1,
                        () -> showOverlay(Kind.MENU, false));
                break;
            case THEMES: {
                String[] names = new String[Theme.ALL.length];
                Runnable[] actions = new Runnable[names.length];
                for (int i = 0; i < names.length; i++) {
                    final int index = i;
                    names[i] = Theme.ALL[i].name;
                    if (!owns(names[i])) names[i] += "  ·  " + themePrice(names[i]) + " gems";
                    actions[i] = () -> chooseTheme(index);
                }
                int selected = 0;
                for (int i = 0; i < Theme.ALL.length; i++) if (Theme.ALL[i] == theme) selected = i;
                drawThemes(c, names, actions, selected);
                break;
            }
            case LEVELS: {
                String[] captions = new String[Model.LEVELS.length];
                Runnable[] actions = new Runnable[captions.length];
                int selected = -1;
                for (int i = 0; i < captions.length; i++) {
                    final int index = i;
                    captions[i] = Model.levelCaption(Model.LEVELS[i]);
                    actions[i] = () -> chooseLevel(index);
                    if (state != null && state.board.size == Model.LEVELS[i]) selected = i;
                }
                drawScreen(c, "Levels", captions, null, actions, selected, () -> showOverlay(Kind.MENU, false));
                break;
            }
            case DEBUG:
                drawDialog(c, "Debug Menu", "Test boards: press Left after choosing one.",
                        new String[]{"Board: One Move to 2048", "Board: One Move to Game Over", "Reset All Progress", "Back"},
                        new Runnable[]{this::debugAlmostWin, this::debugAlmostGameOver, this::askResetProgress,
                                () -> showOverlay(Kind.SETTINGS, false)});
                break;
            case GOAL:
                drawDialog(c, "Make 2048!", "Join tiles until one of them reaches 2048.\nTip: keep your biggest tile in a corner.",
                        new String[]{"Let's Go"}, new Runnable[]{this::finishTutorial});
                break;
            case WIN:
                drawDialog(c, "You made " + state.goal() + "!", "Keep going for a bigger tile?", new String[]{"Keep Going", "New Game"},
                        new Runnable[]{this::keepGoing, this::onOverlayNewGame});
                break;
            case GAME_OVER:
                drawDialog(c, "No more moves", "Score  " + state.score + "\nBest  " + state.best,
                        new String[]{"Try Again", "To Menu"}, new Runnable[]{this::startNewGame, this::onToMenuClicked});
                break;
            case PAUSE:
                drawDialog(c, "Paused", null, new String[]{"Resume", "New Game", "To Menu"},
                        new Runnable[]{this::resume, this::onOverlayNewGame, this::onToMenuClicked});
                break;
            default: break;
        }
    }

    private String soundLabel() { return save.soundOn() ? "Sound Effects: On" : "Sound Effects: Off"; }

    /** Start menu: New Game / Continue / Levels / Tutorial centered, the gear, the door and the version (no title). */
    private void drawMenu(Canvas c) {
        c.drawColor(theme.background); // opaque in every theme: nothing behind the menu (splash title) shows through
        float cx = (L + R) / 2;
        float bw = 760 * s, bh = 150 * s, gap = 40 * s, y = (T + B) / 2 - (4 * bh + 3 * gap) / 2;
        button(c, "New Game", cx - bw / 2, y, cx + bw / 2, y + bh, theme.menuNewGame, theme.menuNewGameText, true,
                this::menuNewGame, false);
        y += bh + gap;
        button(c, "Continue", cx - bw / 2, y, cx + bw / 2, y + bh, theme.menuContinue, theme.menuContinueText,
                canContinue, this::continueGame, false);
        y += bh + gap;
        button(c, "Levels", cx - bw / 2, y, cx + bw / 2, y + bh, theme.button, theme.hudText, true,
                () -> showOverlay(Kind.LEVELS, false), false);
        y += bh + gap;
        button(c, "Tutorial", cx - bw / 2, y, cx + bw / 2, y + bh, theme.menuTutorial, theme.menuTutorialText, true,
                this::startTutorial, false);

        float icon = 140 * s, pad = 48 * s;
        iconButton(c, "Settings", R - pad - icon, T + 40 * s, R - pad, T + 40 * s + icon, true,
                () -> showOverlay(Kind.SETTINGS, false));
        iconButton(c, "Exit", L + pad, B - 40 * s - icon, L + pad + icon, B - 40 * s, true, this::askQuit);
        drawGems(c, L + pad, T + 40 * s, icon);
        text.setTextSize(32 * s);
        text.setColor(theme.hudMuted);
        text.setTextAlign(Paint.Align.RIGHT);
        c.drawText("v" + VERSION, R - pad, B - 40 * s - icon / 2 + 12 * s, text);
        text.setTextAlign(Paint.Align.LEFT);
    }

    /** Start menu, top-left corner: a gem (a turned square) and the number of gems. */
    private void drawGems(Canvas c, float left, float top, float h) {
        float gem = h * 0.4f, cx = left + h / 2, cy = top + h / 2;
        c.save();
        c.rotate(45f, cx, cy);
        fill.setColor(GEM_COLOR);
        c.drawRoundRect(new RectF(cx - gem / 2, cy - gem / 2, cx + gem / 2, cy + gem / 2), 8 * s, 8 * s, fill);
        c.restore();
        text.setTextSize(64 * s);
        text.setColor(theme.hudText);
        text.setFakeBoldText(true);
        text.setTextAlign(Paint.Align.LEFT);
        c.drawText(String.valueOf(save.gems()), left + h, cy + 22 * s, text);
        text.setFakeBoldText(false);
    }

    /** A full-screen page (Settings, Themes): a title, a column of buttons and the door back. */
    private void drawScreen(Canvas c, String title, String[] labels, Theme[] looks, Runnable[] actions, int selected,
                            Runnable back) {
        float cx = (L + R) / 2;
        drawFit(c, title, cx, T + (B - T) * 0.2f, 110 * s, theme.hudText, (R - L) * 0.9f);
        float bw = 760 * s, bh = 140 * s, gap = 36 * s;
        float y = T + (B - T) * 0.32f;
        for (int i = 0; i < labels.length; i++) {
            Theme look = looks == null ? theme : looks[i];
            int bg = looks == null ? theme.button : look.menuNewGame, fg = looks == null ? theme.hudText : look.menuNewGameText;
            button(c, labels[i], cx - bw / 2, y, cx + bw / 2, y + bh, bg, fg, true, actions[i], i == selected);
            y += bh + gap;
        }
        float icon = 140 * s, pad = 48 * s;
        iconButton(c, "Exit", L + pad, B - 40 * s - icon, L + pad + icon, B - 40 * s, true, back);
    }

    /** The Themes screen: the game themes, then under "Runes" one button per rune theme in its rune I colours. */
    private void drawThemes(Canvas c, String[] names, Runnable[] actions, int selected) {
        float cx = (L + R) / 2;
        drawFit(c, "Themes", cx, T + (B - T) * 0.14f, 110 * s, theme.hudText, (R - L) * 0.9f);
        float bw = 760 * s, bh = 112 * s, gap = 26 * s;
        float y = T + (B - T) * 0.22f;
        for (int i = 0; i < names.length; i++) {
            Theme look = Theme.ALL[i];
            button(c, names[i], cx - bw / 2, y, cx + bw / 2, y + bh, look.menuNewGame, look.menuNewGameText, true, actions[i], i == selected);
            y += bh + gap;
        }
        y += 20 * s;
        drawFit(c, "Runes", cx, y + 40 * s, 64 * s, theme.hudMuted, bw);
        y += 100 * s;
        for (int i = 0; i < RuneThemes.NAMES.length; i++) {
            final int index = i;
            String label = RuneThemes.NAMES[i];
            if (!owns(label)) label += "  ·  " + themePrice(label) + " gems";
            button(c, label, cx - bw / 2, y, cx + bw / 2, y + bh, RuneThemes.buttonColor(i), RuneThemes.buttonText(i), true,
                    () -> chooseRuneTheme(index), i == RuneThemes.current);
            y += bh + gap;
        }
        float icon = 140 * s, pad = 48 * s;
        iconButton(c, "Exit", L + pad, B - 40 * s - icon, L + pad + icon, B - 40 * s, true, () -> showOverlay(Kind.SETTINGS, false));
    }

    /** A window over the dimmed screen: title, message and a column of buttons (OverlayPanel in the builder). */
    private void drawDialog(Canvas c, String title, String message, String[] labels, Runnable[] actions) {
        fill.setColor((0xD8 << 24) | (theme.background & 0xFFFFFF));
        c.drawRect(0, 0, W, H, fill);
        float dw = Math.min((R - L) - 80 * s, 900 * s), pad = 56 * s, bh = 130 * s, gap = 28 * s;
        float inner = dw - 2 * pad;
        text.setTextSize(72 * s);
        StaticLayout titleLay = layout(title, inner, Layout.Alignment.ALIGN_CENTER);
        StaticLayout msgLay = null;
        if (message != null) {
            text.setTextSize(40 * s);
            msgLay = layout(message, inner, Layout.Alignment.ALIGN_CENTER);
        }
        float h = pad + titleLay.getHeight() + (msgLay != null ? 30 * s + msgLay.getHeight() : 0)
                + 50 * s + labels.length * bh + (labels.length - 1) * gap + pad;
        float l = (W - dw) / 2, t = Math.max(T + 20 * s, (T + B - h) / 2);
        fill.setColor(theme.board);
        tmp.set(l, t, l + dw, t + h);
        c.drawRoundRect(tmp, 40 * s, 40 * s, fill);

        float y = t + pad;
        text.setTextSize(72 * s);
        text.setColor(theme.hudText);
        c.save();
        c.translate(l + pad, y);
        titleLay.draw(c);
        c.restore();
        y += titleLay.getHeight();
        if (msgLay != null) {
            y += 30 * s;
            text.setTextSize(40 * s);
            text.setColor(theme.hudMuted);
            c.save();
            c.translate(l + pad, y);
            msgLay.draw(c);
            c.restore();
            y += msgLay.getHeight();
        }
        y += 50 * s;
        for (int i = 0; i < labels.length; i++) {
            button(c, labels[i], l + pad, y, l + dw - pad, y + bh, theme.button, theme.hudText, true, actions[i], false);
            y += bh + gap;
        }
    }

    private void drawSplash(Canvas c, float t) {
        float e = t - splashStart;
        float a = e < SPLASH_HOLD ? 1f : 1f - easeOut(progress(e - SPLASH_HOLD, SPLASH_FADE));
        int layer = c.saveLayerAlpha(0, 0, W, H, Math.round(a * 255));
        c.drawColor(theme.background);
        drawTitle(c, (L + R) / 2, (T + B) / 2 - 120 * s);
        c.restoreToCount(layer);
    }

    /** "Runes of", and "2048" on the next line right-aligned to the end of "Runes of", in the title gradient. */
    private void drawTitle(Canvas c, float cx, float top) {
        float size = 230 * s;
        text.setTextSize(size);
        float w = text.measureText("Runes of");
        if (w > (R - L) * 0.85f) { size *= (R - L) * 0.85f / w; text.setTextSize(size); w = text.measureText("Runes of"); }
        float l = cx - w / 2;
        int colors = theme.titleStart * 31 * 31 + theme.titleMiddle * 31 + theme.titleEnd;
        if (titleShader == null || l != titleL || w != titleW || colors != titleColors) {
            titleShader = new LinearGradient(l, 0, l + w, 0, new int[]{theme.titleStart, theme.titleMiddle, theme.titleEnd},
                    new float[]{0f, 0.5f, 1f}, Shader.TileMode.CLAMP);
            titleL = l; titleW = w; titleColors = colors;
        }
        text.setShader(titleShader);
        c.drawText("Runes of", l, top + size, text);
        c.drawText("2048", l + w - text.measureText("2048"), top + size * 2.05f, text);
        text.setShader(null);
    }

    // ---------- widgets ----------

    private void button(Canvas c, String label, float l, float t, float r, float b, int bg, int fg, boolean enabled,
                        Runnable action, boolean frame) {
        Btn btn = obtainBtn();
        btn.r.set(l, t, r, b);
        btn.action = action;
        btn.enabled = enabled;
        buttons.add(btn);
        boolean down = pressed != null && pressed.r.equals(btn.r);
        fill.setColor(down ? Theme.lerp(bg, 0xFF000000, 0.2f) : bg);
        fill.setAlpha(enabled ? 255 : 110);
        c.drawRoundRect(btn.r, (b - t) * 0.22f, (b - t) * 0.22f, fill);
        fill.setAlpha(255);
        if (frame) { // the chosen theme
            stroke.setColor(theme.hudText);
            stroke.setStrokeWidth(8 * s);
            tmp.set(l - 10 * s, t - 10 * s, r + 10 * s, b + 10 * s);
            c.drawRoundRect(tmp, (b - t) * 0.28f, (b - t) * 0.28f, stroke);
        }
        int textColor = enabled ? fg : (fg & 0xFFFFFF) | (140 << 24);
        drawFit(c, label, (l + r) / 2, (t + b) / 2, 46 * s, textColor, (r - l) * 0.88f);
    }

    private void iconButton(Canvas c, String icon, float l, float t, float r, float b, boolean enabled, Runnable action) {
        Btn btn = obtainBtn();
        btn.r.set(l, t, r, b);
        btn.action = action;
        btn.enabled = enabled;
        buttons.add(btn);
        boolean down = pressed != null && pressed.r.equals(btn.r);
        fill.setColor(down ? Theme.lerp(theme.button, 0xFF000000, 0.2f) : theme.button);
        c.drawRoundRect(btn.r, 28 * s, 28 * s, fill);
        Bitmap bmp = icons.get(icon);
        if (bmp == null) return;
        float side = Math.min(r - l, b - t) * 0.56f, cx = (l + r) / 2, cy = (t + b) / 2;
        ColorFilter filter = iconFilters.get(theme.hudText);
        if (filter == null) {
            filter = new PorterDuffColorFilter(theme.hudText, PorterDuff.Mode.SRC_IN);
            iconFilters.put(theme.hudText, filter);
        }
        iconPaint.setColorFilter(filter);
        iconPaint.setAlpha(enabled ? 255 : 90); // dimmed when there is nothing to undo
        tmp.set(cx - side / 2, cy - side / 2, cx + side / 2, cy + side / 2);
        c.drawBitmap(bmp, null, tmp, iconPaint);
    }

    /** A Btn from the pool: buttons are rebuilt every frame, the objects are reused. */
    private Btn obtainBtn() {
        int i = buttons.size();
        if (i == btnPool.size()) btnPool.add(new Btn());
        return btnPool.get(i);
    }

    private String number(int value) {
        String str = numbers.get(value);
        if (str == null) { str = String.valueOf(value); numbers.put(value, str); }
        return str;
    }

    /** One line, centred on (cx, cy), shrunk to fit maxWidth. */
    private void drawFit(Canvas c, String str, float cx, float cy, float size, int color, float maxWidth) {
        text.setTextSize(size);
        float w = text.measureText(str);
        if (w > maxWidth && w > 0) text.setTextSize(size * maxWidth / w);
        text.setColor(color);
        text.setTextAlign(Paint.Align.CENTER);
        text.getFontMetrics(fm);
        c.drawText(str, cx, cy - (fm.ascent + fm.descent) / 2, text);
        text.setTextAlign(Paint.Align.LEFT);
    }

    /** Cached: a text layout is costly, and the hint and dialogs are laid out every frame. Draw it at the same text size. */
    private StaticLayout layout(String str, float width, Layout.Alignment align) {
        int w = Math.max(1, (int) width);
        String key = str + '' + text.getTextSize() + '' + w + '' + align.ordinal();
        StaticLayout lay = layouts.get(key);
        if (lay == null) {
            if (layouts.size() > 64) layouts.clear();
            lay = StaticLayout.Builder.obtain(str, 0, str.length(), text, w)
                    .setAlignment(align).setLineSpacing(0f, 1.1f).build();
            layouts.put(key, lay);
        }
        return lay;
    }
}

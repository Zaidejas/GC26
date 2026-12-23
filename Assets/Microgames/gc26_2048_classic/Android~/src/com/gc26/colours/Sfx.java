package com.gc26.colours;

import android.content.Context;
import android.content.res.AssetFileDescriptor;
import android.media.AudioAttributes;
import android.media.SoundPool;

import java.util.HashMap;
import java.util.Map;

/** Sound effects, as in Sfx2048: per-theme clips, volume 0.8, merges pitched up for bigger tiles. */
final class Sfx {
    private static final float VOLUME = 0.8f, MAX_MERGE_PITCH = 1.6f;
    private static final String[] NAMES = {"Slide", "Merge", "Invalid", "Win", "Lose", "Click"};

    private final SoundPool pool;
    private final Map<String, Integer> ids = new HashMap<>();
    private String prefix = "";
    boolean muted;

    Sfx(Context context) {
        pool = new SoundPool.Builder().setMaxStreams(6).setAudioAttributes(new AudioAttributes.Builder()
                .setUsage(AudioAttributes.USAGE_GAME).setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION).build())
                .build();
        for (Theme t : Theme.ALL) {
            for (String n : NAMES) {
                String file = "sfx/gc26_2048_classic_" + t.soundPrefix + n + ".wav";
                try (AssetFileDescriptor fd = context.getAssets().openFd(file)) {
                    ids.put(t.soundPrefix + n, pool.load(fd, 1));
                } catch (Exception ignored) {
                    // a missing sound stays silent
                }
            }
        }
    }

    void use(Theme theme) { prefix = theme.soundPrefix; }

    void slide() { play("Slide", 1f); }
    void invalid() { play("Invalid", 1f); }
    void win() { play("Win", 1f); }
    void lose() { play("Lose", 1f); }
    void click() { play("Click", 1f); }

    /** Merge sound for the largest tile a move created: pitch 1 + 0.05·log2(value), at most 1.6. */
    void merge(int value) {
        float pitch = value < 2 ? 1f : Math.min(MAX_MERGE_PITCH, 1f + 0.05f * (float) (Math.log(value) / Math.log(2)));
        play("Merge", pitch);
    }

    private void play(String name, float pitch) {
        if (muted) return;
        Integer id = ids.get(prefix + name);
        if (id == null) id = ids.get(name);
        if (id != null) pool.play(id, VOLUME, VOLUME, 1, 0, pitch);
    }

    void release() { pool.release(); }
}

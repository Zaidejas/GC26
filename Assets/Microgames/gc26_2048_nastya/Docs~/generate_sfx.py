"""Generates the sound effects of Colours (gc26_2048_nastya) from scratch.

Pure synthesis (sine waves, noise, envelopes); no samples or third-party audio, so the sounds are ours.
Run from the game folder:  python Docs~/generate_sfx.py
Writes Audio/gc26_2048_nastya_*.wav (mono, 44.1 kHz, 16-bit): six sounds per theme. Basic Theme (the original
theme) has no prefix; the others are gc26_2048_nastya_<Theme>_<Sound>.wav.
"""
import math
import os
import random
import struct
import wave

RATE = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Audio')


def silence(seconds):
    return [0.0] * int(RATE * seconds)


def tone(freq, seconds, decay=8.0, harmonics=((1, 1.0),), attack=0.004, glide=0.0):
    """A plucked/bell-like tone: sum of harmonics with an exponential decay and a short attack.
    glide: relative pitch change over the note (negative = falls)."""
    n = int(RATE * seconds)
    out = []
    phase = [0.0] * len(harmonics)
    for i in range(n):
        t = i / RATE
        f = freq * (1.0 + glide * t / seconds)
        env = math.exp(-decay * t) * min(1.0, t / attack if attack > 0 else 1.0)
        v = 0.0
        for k, (mult, amp) in enumerate(harmonics):
            phase[k] += 2 * math.pi * f * mult / RATE
            v += amp * math.sin(phase[k])
        out.append(v * env)
    return out


def noise_burst(seconds, decay=40.0, smooth=0.85, seed=1):
    """Soft filtered noise: a 'whoosh' when long, a 'tick' when short."""
    rng = random.Random(seed)
    n = int(RATE * seconds)
    out, prev = [], 0.0
    for i in range(n):
        t = i / RATE
        prev = smooth * prev + (1 - smooth) * rng.uniform(-1, 1)
        env = math.exp(-decay * t) * min(1.0, t / 0.003)
        out.append(prev * env)
    return out


def mix(*tracks):
    n = max(len(t) for t in tracks)
    return [sum(t[i] for t in tracks if i < len(t)) for i in range(n)]


def concat(*parts):
    out = []
    for p in parts:
        out += p
    return out


def offset(track, seconds):
    return silence(seconds) + track


def gain(track, k):
    return [s * k for s in track]


def drive(track, amount):
    """Soft clipping (tanh): the darker, dirtier sound of darksynth."""
    return [math.tanh(s * amount) for s in track]


def echo(track, delay, feedback=0.45, repeats=3):
    """Delay repeats, the classic synthwave space."""
    out = list(track)
    for r in range(1, repeats + 1):
        out = mix(out, offset(gain(track, feedback ** r), delay * r))
    return out


def lowpass(track, smooth):
    """One-pole low-pass: 0 = no change, closer to 1 = darker."""
    out, prev = [], 0.0
    for s in track:
        prev = smooth * prev + (1 - smooth) * s
        out.append(prev)
    return out


def chord(freqs, seconds, spread, **kw):
    """Notes started one after another, <spread> seconds apart (an arpeggio, or a strum when small)."""
    return mix(*[offset(tone(f, seconds - i * spread, **kw), i * spread) for i, f in enumerate(freqs)])


def finish(samples, peak=0.8, fade=0.006):
    """Normalize and fade the very end so nothing clicks."""
    m = max(1e-9, max(abs(s) for s in samples))
    samples = [s * peak / m for s in samples]
    f = int(RATE * fade)
    for i in range(min(f, len(samples))):
        samples[-1 - i] *= i / f
    return samples


def write(name, samples, peak):
    path = os.path.join(OUT, 'gc26_2048_nastya_' + name + '.wav')
    data = finish(samples, peak)
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b''.join(struct.pack('<h', int(max(-1, min(1, s)) * 32767)) for s in data))
    print(f'{path}  {len(data) / RATE:.2f} s')


BELL = ((1, 1.0), (2, 0.35), (3, 0.12), (4.2, 0.05))
SAW = tuple((k, 1.0 / k) for k in range(1, 9))              # bright and buzzy: synth leads
SQUARE = tuple((k, 1.0 / k) for k in range(1, 12, 2))       # hollow: synth bass, clavinet
DETUNED = ((1, 1.0), (1.006, 0.8), (2, 0.4), (2.012, 0.3), (3, 0.2), (4, 0.1))  # two slightly detuned oscillators
SOFT = ((1, 1.0), (2, 0.2))
C5, E5, G5, C6 = 523.25, 659.25, 783.99, 1046.5
G4, E4, C4, A3 = 392.0, 329.63, 261.63, 220.0


def note(n):
    """MIDI note number to Hz (69 = A4)."""
    return 440.0 * 2 ** ((n - 69) / 12)


def coast():

    # Slide: a short soft swish, quiet (it plays on every move).
    write('Slide', noise_burst(0.09, decay=45, smooth=0.92, seed=3), peak=0.35)

    # Merge: a round pluck. The game raises its pitch for bigger tiles (TDD 10).
    write('Merge', mix(tone(C5, 0.22, decay=16, harmonics=BELL),
                       noise_burst(0.02, decay=200, smooth=0.5, seed=5)), peak=0.7)

    # Invalid move: a dull low bump that falls in pitch.
    write('Invalid', tone(150, 0.14, decay=22, harmonics=SOFT, glide=-0.35), peak=0.6)

    # Win: a bright rising arpeggio with a held top note.
    write('Win', mix(tone(C5, 0.5, decay=7, harmonics=BELL),
                     offset(tone(E5, 0.45, decay=7, harmonics=BELL), 0.09),
                     offset(tone(G5, 0.4, decay=7, harmonics=BELL), 0.18),
                     offset(tone(C6, 0.7, decay=4, harmonics=BELL), 0.27)), peak=0.75)

    # Game over: a soft falling line.
    write('Lose', mix(tone(G4, 0.45, decay=6, harmonics=SOFT),
                      offset(tone(E4, 0.45, decay=6, harmonics=SOFT), 0.16),
                      offset(tone(C4, 0.45, decay=6, harmonics=SOFT), 0.32),
                      offset(tone(A3, 0.8, decay=4, harmonics=SOFT, glide=-0.04), 0.48)), peak=0.7)

    # Button: a tiny click.
    write('Click', mix(tone(1800, 0.035, decay=120, harmonics=SOFT),
                       noise_burst(0.015, decay=300, smooth=0.3, seed=7)), peak=0.4)


def synthwave():
    """Synthwave: detuned saw synths with echo, A minor; an 80s night drive."""
    p = 'Synthwave_'
    # Slide: a short filtered noise sweep with a tail.
    write(p + 'Slide', echo(noise_burst(0.07, decay=50, smooth=0.8, seed=11), 0.06, 0.3, 2), peak=0.35)
    # Merge: a detuned saw pluck (A4), the game raises its pitch for bigger tiles.
    write(p + 'Merge', echo(lowpass(tone(note(69), 0.2, decay=14, harmonics=DETUNED), 0.3), 0.09, 0.35, 2), peak=0.7)
    # Invalid: a low square bump that falls.
    write(p + 'Invalid', lowpass(tone(110, 0.15, decay=20, harmonics=SQUARE, glide=-0.3), 0.6), peak=0.55)
    # Win: A minor add9 arpeggio rising to the high A, with echo.
    win = chord([note(57), note(60), note(64), note(71), note(69 + 12)], 0.9, 0.09, decay=4, harmonics=DETUNED)
    write(p + 'Win', echo(lowpass(win, 0.35), 0.18, 0.4, 3), peak=0.75)
    # Lose: a falling saw line, slow and dark.
    lose = chord([note(64), note(62), note(60), note(57)], 1.1, 0.18, decay=4, harmonics=SAW, glide=-0.02)
    write(p + 'Lose', echo(lowpass(lose, 0.55), 0.2, 0.35, 2), peak=0.7)
    # Click: a tiny bright blip.
    write(p + 'Click', tone(note(93), 0.04, decay=100, harmonics=DETUNED), peak=0.35)


def darksynth():
    """Darksynth: distorted low saws, minor and heavy; a midnight chase."""
    p = 'Darksynth_'
    # Slide: a low dark whoosh.
    write(p + 'Slide', lowpass(noise_burst(0.1, decay=35, smooth=0.95, seed=21), 0.5), peak=0.4)
    # Merge: a driven saw stab (D4) with a sub octave.
    stab = mix(tone(note(62), 0.2, decay=15, harmonics=SAW), gain(tone(note(50), 0.2, decay=12), 0.7))
    write(p + 'Merge', drive(lowpass(stab, 0.4), 3.0), peak=0.7)
    # Invalid: a heavy distorted thud.
    write(p + 'Invalid', drive(tone(70, 0.18, decay=18, harmonics=SQUARE, glide=-0.4), 4.0), peak=0.6)
    # Win: rising D minor power chords, distorted.
    hits = [offset(drive(mix(tone(note(n), 0.35, decay=6, harmonics=SAW), tone(note(n + 7), 0.35, decay=6, harmonics=SAW)), 2.5), i * 0.14)
            for i, n in enumerate((50, 53, 57, 62))]
    write(p + 'Win', lowpass(mix(*hits), 0.3), peak=0.75)
    # Lose: a long falling drone into the low D.
    drone = mix(tone(note(50), 1.4, decay=2.2, harmonics=SAW, glide=-0.12), gain(tone(note(38), 1.4, decay=2, glide=-0.12), 0.8))
    write(p + 'Lose', drive(lowpass(drone, 0.6), 2.0), peak=0.7)
    # Click: a short hard tick.
    write(p + 'Click', drive(noise_burst(0.012, decay=400, smooth=0.2, seed=23), 3.0), peak=0.35)


def nu_disco():
    """Nu Disco: funky clav plucks, hi-hats, a cowbell and a major-7th sparkle; a mirror ball."""
    p = 'NuDisco_'
    # Slide: a crisp open hi-hat.
    write(p + 'Slide', noise_burst(0.08, decay=40, smooth=0.05, seed=31), peak=0.3)
    # Merge: a clavinet-like square pluck (G4), short and funky.
    write(p + 'Merge', mix(tone(note(67), 0.16, decay=22, harmonics=SQUARE), gain(tone(note(55), 0.16, decay=18), 0.5)), peak=0.7)
    # Invalid: a muted bass thump.
    write(p + 'Invalid', lowpass(tone(98, 0.12, decay=28, harmonics=SQUARE, glide=-0.2), 0.7), peak=0.6)
    # Win: a C major 7 strum up to the high E, with bell sparkle.
    strum = chord([note(60), note(64), note(67), note(71), note(76)], 0.8, 0.06, decay=5, harmonics=SQUARE)
    sparkle = offset(chord([note(84), note(88), note(91)], 0.5, 0.05, decay=8, harmonics=BELL), 0.3)
    write(p + 'Win', mix(lowpass(strum, 0.25), gain(sparkle, 0.6)), peak=0.75)
    # Lose: a walking bass line down to the low A, groovy rather than sad.
    walk = [offset(tone(note(n), 0.3, decay=9, harmonics=SQUARE), i * 0.15) for i, n in enumerate((52, 50, 48, 45))]
    write(p + 'Lose', lowpass(mix(*walk), 0.5), peak=0.7)
    # Click: a cowbell (two inharmonic squares).
    write(p + 'Click', mix(tone(540, 0.05, decay=60, harmonics=SQUARE), tone(800, 0.05, decay=60, harmonics=SQUARE)), peak=0.35)


def main():
    os.makedirs(OUT, exist_ok=True)
    coast()
    synthwave()
    darksynth()
    nu_disco()


if __name__ == '__main__':
    main()

"""Generates the sound effects of Colours (gc26_2048_classic) from scratch.

Pure synthesis (sine waves, noise, envelopes); no samples or third-party audio, so the sounds are ours.
Run from the game folder:  python Docs~/generate_sfx.py
Writes Audio/gc26_2048_classic_*.wav (mono, 44.1 kHz, 16-bit): the six sounds of the Basic Theme, soft rustles of
paper and light knocks of wood. The other themes have no sounds for now.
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



def offset(track, seconds):
    return silence(seconds) + track


def gain(track, k):
    return [s * k for s in track]




def lowpass(track, smooth):
    """One-pole low-pass: 0 = no change, closer to 1 = darker."""
    out, prev = [], 0.0
    for s in track:
        prev = smooth * prev + (1 - smooth) * s
        out.append(prev)
    return out



def finish(samples, peak=0.8, fade=0.006):
    """Normalize and fade the very end so nothing clicks."""
    m = max(1e-9, max(abs(s) for s in samples))
    samples = [s * peak / m for s in samples]
    f = int(RATE * fade)
    for i in range(min(f, len(samples))):
        samples[-1 - i] *= i / f
    return samples


def write(name, samples, peak):
    path = os.path.join(OUT, 'gc26_2048_classic_' + name + '.wav')
    data = finish(samples, peak)
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b''.join(struct.pack('<h', int(max(-1, min(1, s)) * 32767)) for s in data))
    print(f'{path}  {len(data) / RATE:.2f} s')


WOOD = ((1, 1.0), (2.76, 0.35), (5.4, 0.12))   # a small wooden bar: inharmonic modes, they die fast


def coef(fc):
    """One-pole smoothing for a cut-off frequency in Hz."""
    return math.exp(-2 * math.pi * fc / RATE)


def band(track, low, high):
    """Keeps roughly low..high Hz: high-pass (track minus its low-pass), then low-pass."""
    hp = [s - l for s, l in zip(track, lowpass(track, coef(low)))]
    return lowpass(hp, coef(high))


def rustle(seconds, grains, low=1500, high=7000, swell=0.35, seed=1):
    """Paper: band-passed noise heard only in many tiny random crackles, under a soft swell (rise, then fade).
    grains: crackles per second; swell: where the loudest point is, as a part of the length."""
    rng = random.Random(seed)
    n = int(RATE * seconds)
    env = [0.0] * n
    for _ in range(max(1, int(grains * seconds))):
        at = int(rng.uniform(0, 0.95) * n)
        amp = rng.uniform(0.2, 1.0) ** 2
        tau = rng.uniform(0.002, 0.008) * RATE
        for i in range(at, min(n, at + int(tau * 5))):
            env[i] += amp * math.exp(-(i - at) / tau)
    peak_at = max(1, int(swell * n))
    shape = [(i / peak_at) if i < peak_at else ((n - i) / (n - peak_at)) ** 1.5 for i in range(n)]
    noise = band([rng.uniform(-1, 1) for _ in range(n)], low, high)
    return [noise[i] * (0.25 + env[i]) * shape[i] for i in range(n)]


def knock(freq, seconds=0.12, decay=45.0, seed=1):
    """Wood: a short modal tone with a muffled tap of noise on top."""
    tap = band(noise_burst(0.01, decay=500, smooth=0.0, seed=seed), 300, 3000)
    return mix(tone(freq, seconds, decay=decay, harmonics=WOOD, attack=0.001), gain(tap, 0.5))


def basic():
    # Slide: a quick brush of paper over paper; quiet, it plays on every move.
    write('Slide', rustle(0.16, grains=140, low=1800, high=8000, swell=0.3, seed=3), peak=0.35)

    # Merge: a soft wooden tok with a crinkle. The game raises its pitch for bigger tiles (TDD 10).
    write('Merge', mix(knock(620, 0.14, decay=40, seed=5),
                       gain(rustle(0.1, grains=200, low=2000, high=7000, swell=0.1, seed=6), 0.35)), peak=0.65)

    # Invalid move: a dull knock on thick wood, muffled.
    write('Invalid', lowpass(knock(180, 0.14, decay=38, seed=9), coef(1200)), peak=0.55)

    # Win: a page turned with a flourish, and three light wooden knocks going up.
    page = rustle(0.55, grains=90, low=1200, high=7000, swell=0.45, seed=13)
    knocks = mix(*[offset(knock(f, 0.25, decay=22, seed=14 + i), 0.12 + i * 0.11)
                   for i, f in enumerate((523.25, 659.25, 783.99))])
    write('Win', mix(gain(page, 0.6), knocks), peak=0.7)

    # Game over: a slow sheet of paper sliding away, and two low knocks going down.
    sheet = rustle(0.8, grains=60, low=900, high=5000, swell=0.25, seed=17)
    down = mix(offset(knock(330, 0.3, decay=16, seed=18), 0.1), offset(knock(247, 0.45, decay=12, seed=19), 0.32))
    write('Lose', mix(gain(sheet, 0.7), lowpass(down, coef(2500))), peak=0.6)

    # Button: the tiny tick of a fingertip on card.
    write('Click', mix(band(noise_burst(0.02, decay=350, smooth=0.0, seed=7), 1500, 6000),
                       gain(tone(1400, 0.025, decay=160, harmonics=WOOD), 0.4)), peak=0.35)


def main():
    os.makedirs(OUT, exist_ok=True)
    basic()


if __name__ == '__main__':
    main()

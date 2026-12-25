"""Replace Pawtchwork's instrument-like UI sounds (bells, marimba, kalimba, vibraphone, harp) with
voices and natural sounds: choir 'Ah!' stars, 'woo-hoo!' / 'mm-hm!' wishes, a curious 'hmm?' hint,
a vocal 'ah' swell for level start, and bubble plinks for sparkles / rotate / tidy."""
import os
import sys
import wave

import numpy as np
from scipy import signal

import vox
from vox import SR, Voice, P, render, make_ir

OUT = sys.argv[1] if len(sys.argv) > 1 else 'sfx_out'
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(17)


def t_axis(sec):
    return np.arange(int(sec * SR)) / SR


def bandpass(x, lo, hi, order=2):
    return signal.sosfilt(signal.butter(order, [lo, hi], 'bandpass', fs=SR, output='sos'), x)


def lowpass(x, f, order=2):
    return signal.sosfilt(signal.butter(order, f, 'lowpass', fs=SR, output='sos'), x)


def place(parts, length=None):
    n = max(int(round(t * SR)) + len(x) for x, t, g in parts)
    if length:
        n = max(n, int(length * SR))
    y = np.zeros(n)
    for x, t, g in parts:
        i = int(round(t * SR))
        y[i:i + len(x)] += x * g
    return y


def voices_mix(specs, length):
    """specs: list of (notes, Voice, gain). Renders and sums to one mono buffer starting at t=-0.7 s."""
    head = 0.8
    n = int((length + head + 1.5) * SR)
    y = np.zeros(n)
    for notes, V, g in specs:
        for t0, x in render(notes, V):
            i = int(round((t0 + head) * SR))
            if i < 0:
                x = x[-i:]
                i = 0
            m = min(len(x), n - i)
            y[i:i + m] += x[:m] * g
    return y[int(head * SR):]


def bubble(f0, rise=1.35, dur=0.09, decay=0.028, sweep=0.016):
    t = t_axis(dur)
    u = np.clip(t / sweep, 0, 1)
    f = f0 * (1 + (rise - 1) * (1 - (1 - u) ** 2))
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(ph) * np.minimum(1, t / 0.0015) * np.exp(-t / decay)
    return x


def room(x, rt=0.55, wet=0.22, seed=3):
    ir = make_ir(rt=(rt * 1.1, rt, rt * 0.7, rt * 0.4), length=rt * 2.2, predelay=0.008, seed=seed, er=0.5)[0]
    w = signal.fftconvolve(x, ir)
    y = np.pad(x, (0, len(w) - len(x)))
    return y + wet * w


def finish(x, rms_db, peak_db=-1.5, tail_db=-48):
    x = x - np.mean(x)
    x = signal.sosfilt(signal.butter(2, 70, 'highpass', fs=SR, output='sos'), x)
    win = int(0.3 * SR)
    c = np.cumsum(np.concatenate([[0], x ** 2]))
    r = np.sqrt(np.max((c[win:] - c[:-win]) / win)) if len(x) > win else np.sqrt(np.mean(x ** 2))
    x = x * 10 ** (rms_db / 20) / (r + 1e-12)
    pk = np.max(np.abs(x))
    lim = 10 ** (peak_db / 20)
    if pk > lim:                                   # soft-knee: keep it clean, never clip
        x = np.tanh(x / lim * 0.9) / np.tanh(0.9) * lim if pk > lim * 1.4 else x * lim / pk
    thr = 10 ** (tail_db / 20) * np.max(np.abs(x))
    idx = np.where(np.abs(x) > thr)[0]
    x = x[: idx[-1] + int(0.01 * SR)]
    f = min(len(x) // 4, int(0.06 * SR))
    x[-f:] *= np.linspace(1, 0, f) ** 2
    x[:16] *= np.linspace(0, 1, 16)
    return x


def save(name, x):
    x = np.clip(x, -1, 1)
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype('<i2').tobytes())
    print(f'{name:12s} {len(x) / SR:.2f}s')


def nt(t, d, p, ph='ah', v=0.85, **kw):
    n = dict(t=t, d=d, p=P(p) if isinstance(p, str) else p, v=v, ph=ph)
    n.update(kw)
    return n


def tenor(seed, **kw):
    d = dict(kind='T', tilt=-8.5, h1=1.5, breath=-26, vib_depth=0.22, vib_rate=5.6, vib_delay=0.12, vib_ramp=0.2,
             port=0.05, scoop=0.3, attack=0.03, release=0.28, seed=seed, fcap=9000, bscale=1.4, ring=1.2)
    d.update(kw)
    return Voice(**d)


# --------------------------------------------------------------------------- stars: choir "Ah!"
for i, p in enumerate(['C4', 'E4', 'G4']):
    specs = []
    for k in range(3):
        specs.append(([nt(0.0, 0.42, P(p), 'ah', 0.9)], tenor(100 + 10 * i + k, detune=rng.uniform(-8, 8),
                                                              fscale=rng.uniform(0.97, 1.03), timing=0.01), 0.45))
    for k in range(2):
        specs.append(([nt(0.0, 0.42, P(p) - 12, 'ah', 0.85)],
                      tenor(150 + 10 * i + k, kind='B', detune=rng.uniform(-6, 6), timing=0.01), 0.4))
    specs.append(([nt(0.02, 0.4, P(p) + 7, 'oo', 0.6)], tenor(190 + i, tilt=-12, h1=5, breath=-20, vib_depth=0.15), 0.25))
    x = voices_mix(specs, 1.0)
    save(f'star_{i + 1:02d}', finish(room(x, 0.7, 0.3, seed=i), -12.0))

# --------------------------------------------------------------------------- wishes
# "woo-hoo!" in a light falsetto pair
specs = []
for k in range(2):
    V = tenor(300 + k, tilt=-11, h1=4, breath=-21, vib_depth=0.18, detune=(-5, 6)[k], fscale=(1.0, 1.03)[k],
              port=0.06, scoop=0.5)
    specs.append(([nt(0.0, 0.15, 'G4', 'oo', 0.75, on='w'), nt(0.2, 0.42, 'C5', 'oo', 0.95, on='h', sc=True)], V, 0.5))
save('wish_01', finish(room(voices_mix(specs, 1.0), 0.6, 0.25, seed=7), -13.0))
# "mm-HM!" affirmative hum
specs = []
for k in range(2):
    V = tenor(320 + k, tilt=-9, breath=-24, vib_depth=0.1, detune=(-4, 5)[k], port=0.05, scoop=0.2)
    specs.append(([nt(0.0, 0.14, 'C4', 'm', 0.75), nt(0.19, 0.36, 'F4', 'm', 0.95, on='h')], V, 0.55))
save('wish_02', finish(room(voices_mix(specs, 0.9), 0.55, 0.22, seed=8), -12.5))

# --------------------------------------------------------------------------- hint: curious "hmm?"
V = tenor(400, tilt=-9, breath=-23, vib_depth=0.06, port=0.22, scoop=0.0, release=0.22)
x = voices_mix([([nt(0.0, 0.2, 'D4', 'm', 0.8, on='h'), nt(0.2, 0.34, 'G4', 'm', 0.85, nosc=True)], V, 0.7),
                ([nt(0.0, 0.2, 'D4', 'm', 0.7, on='h'), nt(0.2, 0.34, 'G4', 'm', 0.75)],
                 tenor(401, kind='T', tilt=-10, detune=7, port=0.24, scoop=0.0, release=0.22, vib_depth=0.05), 0.35)],
               0.9)
save('hint_01', finish(room(x, 0.55, 0.22, seed=9), -12.5))

# --------------------------------------------------------------------------- level start: choir "ah" bloom
specs = []
for k, (p, kind, d) in enumerate([('C3', 'B', 0.0), ('G3', 'B', 0.06), ('C4', 'T', 0.12), ('E4', 'T', 0.18), ('G4', 'T', 0.24)]):
    for j in range(2):
        V = tenor(500 + 10 * k + j, kind=kind, tilt=-10 if kind == 'T' else -9.5, h1=3, breath=-24, attack=0.08,
                  release=0.45, vib_depth=0.14, detune=rng.uniform(-8, 8), fscale=rng.uniform(0.97, 1.03), scoop=0.15)
        specs.append(([nt(d + j * 0.012, 0.8 - d, p, 'ah', 0.8)], V, 0.3))
save('start_01', finish(room(voices_mix(specs, 1.6), 0.9, 0.35, seed=10), -14.5))

# --------------------------------------------------------------------------- bubbles (no bells)
pent = [P(n) for n in ['E6', 'G6', 'A6', 'C7', 'D7', 'E7']]
for i in range(3):
    notes = np.sort(rng.choice(pent, size=4, replace=False))
    parts = [(bubble(vox.midi_hz(n) * 0.75, rise=1.4, dur=0.12, decay=0.03 + 0.006 * k), 0.05 * k, 0.6 + 0.12 * k)
             for k, n in enumerate(notes)]
    air = bandpass(rng.standard_normal(int(0.35 * SR)), 3500, 9500) * np.sin(np.pi * np.clip(t_axis(0.35) / 0.35, 0, 1)) ** 2
    parts.append((air * 0.05, 0.0, 1.0))
    save(f'sparkle_{i + 1:02d}', finish(room(place(parts), 0.5, 0.25, seed=20 + i), -14.0))

for i, (a, b) in enumerate([(560, 840), (620, 930)]):
    sw = bandpass(rng.standard_normal(int(0.14 * SR)), 900, 3500) * np.sin(np.pi * np.clip(t_axis(0.14) / 0.14, 0, 1))
    parts = [(bubble(a, 1.5, 0.16, 0.04, 0.03), 0.0, 0.9), (bubble(b, 1.5, 0.2, 0.05, 0.03), 0.06, 1.0), (sw, 0.0, 0.12)]
    save(f'rotate_{i + 1:02d}', finish(room(place(parts), 0.45, 0.2, seed=30 + i), -14.0))

t = t_axis(0.5)
poof = lowpass(rng.standard_normal(len(t)), 1400) * np.minimum(1, t / 0.01) * np.exp(-t / 0.09) * 0.8
poof2 = bandpass(rng.standard_normal(len(t)), 1500, 5000) * np.minimum(1, t / 0.005) * np.exp(-t / 0.04) * 0.3
parts = [(poof, 0, 1.0), (poof2, 0, 1.0)] + [(bubble(vox.midi_hz(n) * 0.5, 1.4, 0.1, 0.025), 0.06 + k * 0.045, 0.35)
                                           for k, n in enumerate([P('G6'), P('C7'), P('E7')])]
save('tidy_01', finish(room(place(parts), 0.5, 0.2, seed=40), -13.5))

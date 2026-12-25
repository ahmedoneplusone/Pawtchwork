"""Meowsaic: a cat dance track.  Chopped meows carry the riff, purr is the kick and the rumble, hiss is the snare,
hats and the build-up noise.  Only cat recordings, no instruments, original tune."""
import os, sys
import numpy as np
from scipy import signal
from vox import mel, P, save_wav, lufs
from real import Mix, SR
from catband import Band, sing, _norm

def kick(B):
    n = int(0.22 * SR); a = int(B.rng.integers(0, len(B.purr) - n - 1)); t = np.arange(n) / SR
    x = signal.sosfilt(signal.butter(4, 160, 'lowpass', fs=SR, output='sos'), B.purr[a:a + n])
    x = np.tanh(6 * _norm(x)) * np.minimum(1, t / 0.002) * np.exp(-t / 0.07)
    click = signal.sosfilt(signal.butter(2, [800, 3000], 'bandpass', fs=SR, output='sos'), B.purr[a:a + n]) * np.exp(-t / 0.006)
    return _norm(x + 0.25 * _norm(click))

def rumble(B, dur):
    """a low purr growl, gated, for under the drop"""
    n = int(dur * SR); a = int(B.rng.integers(0, len(B.purr) - n - 1)); t = np.arange(n) / SR
    x = signal.sosfilt(signal.butter(2, [60, 500], 'bandpass', fs=SR, output='sos'), B.purr[a:a + n])
    return _norm(np.tanh(3 * _norm(x)) * np.minimum(1, t / 0.01) * np.minimum(1, (dur - t) / 0.03))

def riser(B, dur):
    n = int(dur * SR); h = np.resize(B.hiss, n); t = np.arange(n) / n
    sos = signal.butter(2, 2500, 'highpass', fs=SR, output='sos')
    return _norm(signal.sosfilt(sos, h) * t ** 2)

TONES = {'Am': (69, 72, 76, 81), 'F': (65, 69, 72, 77), 'C': (72, 76, 79, 84), 'G': (67, 71, 74, 79)}
RIFF_A = "r.ro.r.f r.t.f.o."; RIFF_B = "r.rt.f.o o.f.trr."; RIFF_C = "rrr.t.t. f.f.o.or"

def riff(M, B, bar, chord, pat, cat, gain=0.2, up=0):
    tones = dict(zip('rtfo', TONES[chord]))
    for i, ch in enumerate(pat.replace(' ', '')):
        if ch == '.': continue
        M.add(M.b(bar, i * 0.25), cat.note(tones[ch] + up, 0.09, 0.14), gain * (1.0 if i % 4 == 0 else 0.8), (-0.3, 0.3)[i % 2] * 0.6, 0.15)

def drums(M, B, bars, four=True, hats=True, snare=True, g=1.0):
    for bar in bars:
        for bt in ((0, 1, 2, 3) if four else (0, 2.5)): M.add(M.b(bar, bt), kick(B), 0.55 * g, 0.0, 0.03)
        if snare:
            for bt in (1, 3): M.add(M.b(bar, bt), B.pick(B.snares), 0.2 * g, 0.0, 0.2)
        if hats:
            for bt in (.5, 1.5, 2.5, 3.5): M.add(M.b(bar, bt), B.pick(B.hats), 0.11 * g, 0.3, 0.08)

def dance():
    bpm = 128; M = Mix(bpm, 32); B = Band(11)
    prog = ['Am', 'Am', 'F', 'F', 'C', 'C', 'G', 'G']
    # 1-4: purr, hats, single mews
    for bar in range(1, 5):
        drums(M, B, [bar], four=False, snare=False, hats=bar > 2, g=0.8)
        riff(M, B, bar, prog[bar - 1], "r....... ....t..." if bar < 3 else "r...r.t. ..f...o.", B.pip, 0.18)
    # 5-12: riff A
    for k in range(8):
        bar = 5 + k; riff(M, B, bar, prog[k], RIFF_A if k % 2 == 0 else RIFF_B, B.pip); drums(M, B, [bar])
        for bt in (0.5, 1.5, 2.5, 3.5): M.add(M.b(bar, bt), rumble(B, 0.2), 0.16, 0.0, 0.02)
    M.add(M.b(12, 3), B.trill, 0.2, 0.3, 0.3)
    # 13-16: build: the mew climbs, hisses roll faster, noise rises, then a gap and a yowl
    for k in range(4):
        bar = 13 + k; div = (2, 2, 4, 8)[k]
        for i in range(4 * div):
            if bar == 16 and i >= 3 * div: break
            M.add(M.b(bar, i / div), B.pick(B.snares), 0.1 + 0.03 * k, 0.0, 0.15)
            if i % (div // 2 or 1) == 0: M.add(M.b(bar, i / div), B.pip.note(69 + 3 * k + (i * 2 // div), 0.08, 0.12), 0.17, (-0.3, 0.3)[i % 2], 0.2)
        if k < 3: M.add(M.b(bar, 0), kick(B), 0.5, 0, 0.03)
    M.add(M.b(13, 0), riser(B, 15 * M.spb), 0.16, 0.0, 0.2)
    M.add(M.b(16, 3), B.yowl[:int(0.9 * SR)], 0.3, 0.0, 0.3)
    # 17-24: drop: long meows sing over the riff
    lead = ("E5:1.5 D5:.5 C5:1 A4:1 | C5:1.5 D5:.5 E5:2 | F5:1.5 E5:.5 C5:1 A4:1 | C5:1 D5:1 C5:2 | "
            "G5:1.5 E5:.5 C5:1 E5:1 | G5:1.5 A5:.5 G5:2 | D5:1.5 B4:.5 G4:1 B4:1 | D5:1 E5:1 D5:2").replace('|', ' ')
    n = mel(lead, 64, bpm, v=0.9)
    sing(M, B, B.mia, n[:len(n) // 2], 0.3, -0.1, 0.25, maxlen=0.7); sing(M, B, B.tom, n[len(n) // 2:], 0.3, 0.1, 0.25, maxlen=0.7)
    sing(M, B, B.kit, [q for q in n if q['d'] > 0.6], 0.13, 0.4, 0.3, tr=12, maxlen=0.35)
    for k in range(8):
        bar = 17 + k; riff(M, B, bar, prog[k], RIFF_C if k % 2 == 0 else RIFF_B, B.pip, 0.15); drums(M, B, [bar])
        for bt in (0.5, 1.5, 2.5, 3.5): M.add(M.b(bar, bt), rumble(B, 0.22), 0.2, 0.0, 0.02)
        if k % 2: M.add(M.b(bar, 3.5), B.chirp, 0.1, -0.35, 0.25)
    # 25-28: breather: purr and two cats calling
    t = M.b(25, 0); seg = B.purr[:int(16 * M.spb * SR)].copy(); f = int(0.3 * SR); seg[:f] *= np.linspace(0, 1, f); seg[-f:] *= np.linspace(1, 0, f)
    M.add(t, seg, 0.12, 0.0, 0.1)
    sing(M, B, B.zed, mel("A5:2 r:2 E5:2 r:2 G5:2 r:2 E5:1 D5:1 r:2", 96, bpm, v=0.8), 0.28, -0.3, 0.4, maxlen=1.0)
    sing(M, B, B.kit, mel("r:2 C6:1 A5:1 r:2 A5:1 E5:1 r:2 B5:1 G5:1 r:2 r:2", 96, bpm, v=0.8), 0.17, 0.35, 0.4, maxlen=0.5)
    drums(M, B, range(25, 29), four=False, snare=False, hats=False, g=0.7)
    # 29-32: riff back, into the loop
    for k in range(4):
        bar = 29 + k; riff(M, B, bar, prog[k + 4], RIFF_A if k % 2 == 0 else RIFF_B, B.pip); drums(M, B, [bar])
        for bt in (0.5, 1.5, 2.5, 3.5): M.add(M.b(bar, bt), rumble(B, 0.2), 0.16, 0.0, 0.02)
    M.add(M.b(32, 3), B.trill, 0.2, 0.3, 0.3)
    return M.render(wet=0.16, target=-14.0)

if __name__ == '__main__':
    os.makedirs('cat_out', exist_ok=True)
    x = dance(); save_wav('cat_out/dance.wav', x)
    print('dance', round(x.shape[1] / SR, 1), 'lufs', round(lufs(x), 1), 'peak', round(float(np.abs(x).max()), 2))

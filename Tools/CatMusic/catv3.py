"""Meowsaic cat track v3.  Measured from the owner's reference: a non-stop stream of short, complete, bright meows
on every eighth note (about 3.6 a second) carries the tune; the low end bounces on the beat; it never lets up.
Here: every note is a WHOLE meow squeezed in time (so 'mi-a-ow' survives and stays recognisable), brightened;
low 'mrow' on the beats, three-cat 'mew' chords on the off-beats, long natural meows in the second section.
Original tune in F major.  Only cat recordings."""
import os, sys, warnings
import numpy as np, librosa
from scipy import signal
warnings.simplefilter('ignore')
from vox import mel, P, save_wav, lufs
from real import Mix, SR
from vs_scan import load, pitch_track
from catband import Band, _norm
from catedm import kick
CATS = '/home/claude/dl/cats/wav/'

def bright(x, amt=1.0):
    """lift the top of a dull recording: a high shelf plus a little of its own overtones"""
    hs = signal.sosfilt(signal.butter(2, 3000, 'highpass', fs=SR, output='sos'), x)
    ex = signal.sosfilt(signal.butter(2, 4000, 'highpass', fs=SR, output='sos'), np.tanh(4 * _norm(x)))
    return _norm(x + amt * (1.6 * hs + 0.35 * ex * np.abs(x).max()))

class Meow:
    def __init__(self, file, a=None, b=None):
        x = load(CATS + file)
        f0, conf, rms = pitch_track(x, hop=441, win=2048, fmin=200, fmax=1500)
        ok = (conf > 0.6) & (rms > 0.12 * rms.max()); idx = np.where(ok)[0]
        self.midi = float(np.median(69 + 12 * np.log2(f0[ok] / 440)))
        s = max(0, idx[0] * 441 - 800) if a is None else int(a * SR); e = min(len(x), idx[-1] * 441 + 3000) if b is None else int(b * SR)
        x = x[s:e].copy(); x -= x.mean(); self.x = bright(_norm(x)); self.cache = {}
    def note(self, midi, dur):
        """the whole meow, tuned, then squeezed (or left) to last 'dur' seconds"""
        key = (round(midi), round(dur, 3))
        if key not in self.cache:
            ratio = 2 ** ((midi - self.midi) / 12)
            x = signal.resample(self.x, int(len(self.x) / ratio)) if abs(ratio - 1) > 1e-3 else self.x.copy()
            n = int(dur * SR)
            if len(x) > n * 1.08: x = librosa.effects.time_stretch(x.astype(np.float32), rate=len(x) / n, n_fft=1024, hop_length=128)[:n]
            x = x.copy(); r = min(len(x) // 3, int(0.02 * SR)); x[-r:] *= np.linspace(1, 0, r); x[:100] *= np.linspace(0, 1, 100)
            self.cache[key] = _norm(x)
        return self.cache[key]

def band():
    return dict(a=Meow('cat-sfx_Cat_5.wav'), b=Meow('cat-sfx_Cat_6.wav'), c=Meow('cat-purr-meow_cat_mewfood.wav'), d=Meow('cat-sfx_Cat_7.wav'),
                e=Meow('meow_Meow.wav'), k=Meow('kitten-mew_kitten_mew-1.wav'), lo=Meow('cat-sfx_Cat_1.wav'),
                big=Meow('cat-sfx_Cat_4.wav', 0.1, 1.25))

TUNE = ("A5 A5 C6 A5 F5 F5 A5 C6 | D6 C6 A5 F5 G5 A5 F5 - | F5 F5 A5 F5 D5 D5 F5 A5 | D6 C6 A5 F5 E5 F5 D5 - | "
        "A#5 A#5 D6 A#5 G5 G5 A#5 D6 | D6 C6 A#5 G5 A5 A#5 G5 - | G5 G5 C6 G5 E5 E5 G5 C6 | E6 D6 C6 A#5 A5 G5 E5 -").split('|')
LONG = ("A5:2 C6:2 | A5:3 r:1 | F5:2 A5:2 | D5:3 r:1 | A#5:2 D6:2 | A#5:3 r:1 | G5:2 C6:2 | E6:1 D6:1 C6:2").replace('|', ' ')
CH = {'F': ('F3', 'C4', 'F4 A4 C5'), 'Dm': ('D3', 'A3', 'F4 A4 D5'), 'Bb': ('A#3', 'F3', 'F4 A#4 D5'), 'C': ('C4', 'G3', 'E4 G4 C5')}
PROG = ['F', 'F', 'Dm', 'Dm', 'Bb', 'Bb', 'C', 'C']

def track():
    bpm = 108; M = Mix(bpm, 32); C = band(); B = Band(31); spb = M.spb; e8 = spb / 2
    rng = np.random.default_rng(5)
    def stream(bar0, voices, gain=0.3, third=None, thin=False):
        for i, line in enumerate(TUNE):
            v = voices[i % len(voices)]
            for j, nm in enumerate(line.split()):
                if nm == '-' or (thin and j % 2 == 0): continue
                t = M.b(bar0 + i, j * 0.5); p = P(nm)
                if j == 5 and i % 2 == 0:            # a quick double, as the reference does
                    for q in range(2): M.add(t + q * e8 / 2, v.note(p, e8 * 0.5), gain * 0.9, (-0.3, 0.3)[i % 2], 0.14)
                else:
                    M.add(t, v.note(p, e8 * 0.96), gain * (1.0 if j % 2 == 0 else 0.85) * rng.uniform(0.92, 1.05), (-0.3, 0.3)[i % 2], 0.14)
                if third is not None and j % 2 == 0: M.add(t, third.note(p - (3 if PROG[i] in ('Dm',) else 4), e8 * 0.96), gain * 0.5, (0.3, -0.3)[i % 2], 0.16)
    def oompah(bar, g=1.0):
        r, f, tri = CH[PROG[(bar - 1) % 8]]
        for bt in range(4):
            M.add(M.b(bar, bt), C['big'].note(P(r if bt % 2 == 0 else f), spb * 0.5), 0.3 * g, 0.0, 0.05)
            M.add(M.b(bar, bt), kick(B), 0.62 * g, 0.0, 0.02)
            for j, nm in enumerate(tri.split()):
                M.add(M.b(bar, bt + 0.5), C['e'].note(P(nm), e8 * 0.7), 0.075 * g, (-0.5, 0.5, 0.0)[j], 0.14)
        for bt in (1, 3): M.add(M.b(bar, bt), B.pick(B.snares), 0.14 * g, 0.0, 0.12)
    for bar in range(1, 33): oompah(bar)
    stream(1, [C['a'], C['b']]); stream(9, [C['c'], C['d']], third=C['k'] if False else None, thin=True, gain=0.22)
    n = mel(LONG, 32, bpm, v=0.9)                                   # bars 9-16: long, natural, unsqueezed meows
    for q in n: M.add(q['t'], C['lo'].note(q['p'], min(q['d'], 1.1)), 0.3 * q['v'], 0.0, 0.25)
    stream(17, [C['a'], C['d']], third=C['e']); stream(25, [C['b'], C['c']], third=C['e'], gain=0.3)
    n = mel(LONG, 96, bpm, v=0.9)
    for q in n: M.add(q['t'], C['k'].note(q['p'] + 12 if q['p'] < 80 else q['p'], min(q['d'], 0.6)), 0.14, 0.4, 0.3)
    for bar in (8, 16, 24, 32): M.add(M.b(bar, 3.5), bright(B.trill), 0.18, 0.3, 0.25)
    return M.render(wet=0.14, target=-14.0)

if __name__ == '__main__':
    x = track(); save_wav('cat_out/v3.wav', x)
    print('v3', round(x.shape[1] / SR, 1), 'lufs', round(lufs(x), 1), 'peak', round(float(np.abs(x).max()), 2))

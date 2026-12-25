"""Meowsaic music, all cats: famous old tunes (all long out of copyright) meowed by real cats, the way the
'Jingle Cats' records did it.  Tune, harmony, bass and drums are all cat recordings: meows tuned to the notes,
a big cat pitched down for the bass, purr bursts for the kick, hiss bursts for snare and hats.
Recordings: OpenGameArt (CC0; 'Cat SFX' by Dan Knoflicek, CC BY 3.0) and Wikimedia Commons (cat hiss, CC0)."""
import os, sys, time, warnings
import numpy as np
from scipy import signal
warnings.simplefilter('ignore')
from vox import mel, P, save_wav, lufs
from vs_scan import load
from real import Mix, SR
from meow import Cat, CATS

def _norm(x): return (x / (np.abs(x).max() + 1e-9)).astype(np.float32)

class Band:
    def __init__(self, seed=1):
        self.rng = np.random.default_rng(seed)
        c = lambda f, **k: Cat(f, **k)
        self.mia = c('cat-purr-meow_cat_mewfood.wav'); self.tom = c('cat-sfx_Cat_6.wav'); self.tab = c('cat-sfx_Cat_5.wav')
        self.zed = c('cat-sfx_Cat_7.wav', gain=0.8); self.low = c('cat-sfx_Cat_1.wav'); self.kit = c('kitten-mew_kitten_mew-1.wav')
        self.pip = c('meow_Meow.wav')
        self.choir = [self.mia, self.tom, self.tab, self.zed]
        # the big cat: the long steady middle of a deep 'mrrraow'
        big = load(CATS + 'cat-sfx_Cat_4.wav')[int(0.12 * SR):int(1.25 * SR)]
        self.big = Cat.__new__(Cat); self.big.x = _norm(big - big.mean()); self.big.midi = 60.7; self.big.gain = 1.0
        self.yowl = _norm(load(CATS + 'cat-sfx_Cat_3.wav')); self.chirp = _norm(load(CATS + 'cat-sfx_Cat_8.wav'))
        self.trill = _norm(load(CATS + 'cat-purr-meow_cat_mewpurr.wav')[:int(0.9 * SR)])
        purr = load(CATS + 'cat-purr-meow_cat_purractive_loop.wav'); self.purr = _norm(purr)
        hiss = load(CATS + 'wm_hiss.wav')[int(0.95 * SR):int(1.95 * SR)]; self.hiss = _norm(hiss)
        self.kicks = [self._kick(i) for i in range(6)]; self.snares = [self._snare(i) for i in range(6)]; self.hats = [self._hat(i) for i in range(8)]

    def _env(self, n, a, d):
        t = np.arange(n) / SR
        return np.minimum(1, t / a) * np.exp(-t / d)
    def _kick(self, i):        # a purr burst: 'brrp'
        n = int(0.16 * SR); a = int(self.rng.integers(0, len(self.purr) - n - 1))
        x = signal.sosfilt(signal.butter(2, 420, 'lowpass', fs=SR, output='sos'), self.purr[a:a + n]) * self._env(n, 0.003, 0.05)
        return _norm(x)
    def _snare(self, i):       # a spat hiss: 'kht!'
        n = int(0.17 * SR); a = int(self.rng.integers(0, len(self.hiss) - n - 1))
        x = signal.sosfilt(signal.butter(2, [900, 9000], 'bandpass', fs=SR, output='sos'), self.hiss[a:a + n]) * self._env(n, 0.002, 0.045)
        return _norm(x)
    def _hat(self, i):         # the tip of a hiss: 'ts'
        n = int(0.06 * SR); a = int(self.rng.integers(0, len(self.hiss) - n - 1))
        x = signal.sosfilt(signal.butter(2, 5000, 'highpass', fs=SR, output='sos'), self.hiss[a:a + n]) * self._env(n, 0.002, 0.013)
        return _norm(x)
    def pick(self, lst): return lst[int(self.rng.integers(0, len(lst)))]

def sing(M, B, cat, notes, gain, pan=0.0, send=0.22, tr=0, hold=1.0, maxlen=0.8, mixed=False):
    """mixed: every note by a different cat of the choir, as on the old cat records"""
    for n in notes:
        c = B.pick(B.choir) if mixed else cat
        M.add(n['t'], c.note(n['p'] + tr, n['d'] * hold, maxlen), gain * n.get('v', 0.8) * (0.9 + 0.2 * B.rng.random()), pan + (B.rng.uniform(-0.25, 0.25) if mixed else 0), send)

def oom(M, B, bars, roots, beats, pah=None, chords=None, bass_gain=0.34, pah_gain=0.075, hold=0.9):
    """big-cat bass on the given beats; little 'mew' chords on the pah beats"""
    for bar, r in zip(bars, roots):
        pass
        if pah and chords:
            for bt in pah:
                for j, nm in enumerate(chords[r].split()):
                    M.add(M.b(bar, bt), B.pip.note(P(nm), 0.18), pah_gain, (-0.45, 0.45, 0.0)[j % 3], 0.22)

def beat(M, B, bars, pat, gain=1.0):
    for bar in bars:
        for (bt, k, v) in pat:
            x = B.pick({'K': B.kicks, 'S': B.snares, 'H': B.hats}[k]) if k in 'KSH' else {'C': B.chirp, 'T': B.trill, 'Y': B.yowl}[k]
            g = {'K': 0.5, 'S': 0.26, 'H': 0.12, 'C': 0.12, 'T': 0.2, 'Y': 0.22}[k]
            M.add(M.b(bar, bt), x, g * v * gain, {'H': 0.3, 'C': -0.35, 'T': 0.3, 'Y': -0.2}.get(k, 0.0), 0.1 if k in 'KH' else 0.25)

CH = {'C3': 'E4 G4 C5', 'G2': 'D4 G4 B4', 'G3': 'D4 G4 B4', 'F3': 'F4 A4 C5', 'F2': 'F4 A4 C5', 'A2': 'E4 A4 C5', 'A3': 'E4 A4 C5', 'D3': 'F4 A4 D5', 'E3': 'E4 G4 B4', 'B2': 'D4 G4 B4', 'D4': 'F4 A4 D5', 'C4': 'E4 G4 C5', 'E2': 'E4 G4 B4'}

def M4(bpm, bars, beats=4): return Mix(bpm, bars, beats)

def title():
    """Offenbach's Can-can (1858), 2/4 at a gallop."""
    bpm = 152; M = M4(bpm, 48, 2); B = Band(1)
    A = "C5:1 r:1 | D5:.5 F5:.5 E5:.5 D5:.5 | G5:1 G5:1 | G5:.5 A5:.5 E5:.5 F5:.5 | D5:1 D5:1 | D5:.5 F5:.5 E5:.5 D5:.5 | C5:.5 C6:.5 B5:.5 A5:.5 | G5:.5 F5:.5 E5:.5 D5:.5"
    rootsA = ['C3', 'G3', 'G3', 'G3', 'G3', 'G3', 'C3', 'G3']
    kick2 = [(0, 'K', 1.0), (1, 'S', .9), (1.5, 'H', .7), (.5, 'H', .6)]
    def A_at(bar, lead, kit=False, mixed=False, g=0.3):
        n = mel(A.replace('|', ' '), (bar - 1) * 2, bpm, v=0.85)
        sing(M, B, lead, n, g, 0.0, 0.2, maxlen=0.5, mixed=mixed)
        if kit: sing(M, B, B.kit, [q for q in n if q['d'] >= 0.5 * 60 / bpm * 1.9], 0.17, 0.35, 0.3, tr=12, maxlen=0.4)
        oom(M, B, range(bar, bar + 8), rootsA, [0], [1], CH)
        beat(M, B, range(bar, bar + 8), kick2)
    beat(M, B, range(1, 5), [(0, 'K', 1.0), (1, 'H', .7), (1.5, 'H', .5)]); beat(M, B, [4], [(1, 'T', 1.0)])
    oom(M, B, range(1, 5), ['C3', 'C3', 'G3', 'G3'], [0], [1], CH)
    A_at(5, B.mia); M.add(M.b(12, 1.5), B.pip.note(84, 0.3), 0.2, 0.2, 0.3)
    A_at(13, B.tom, kit=True)
    # middle: the big cat has the tune, low and grumpy, with chirps
    low = mel(A.replace('|', ' '), 40, bpm, v=0.85)
    sing(M, B, B.low, low, 0.3, 0.0, 0.2, tr=0, maxlen=0.45)
    beat(M, B, range(21, 29), [(0, 'K', 1.0), (1, 'C', .8), (1.5, 'H', .6)])
    for bar in range(21, 29): 
        for j, nm in enumerate(CH[rootsA[bar - 21]].split()): M.add(M.b(bar, 1), B.pip.note(P(nm) + 12, 0.16), 0.07, (-0.45, 0.45, 0.0)[j], 0.22)
    A_at(29, None, kit=True, mixed=True, g=0.3)
    A_at(37, None, kit=True, mixed=True, g=0.32)
    # tail: stomp, stomp, yowl
    oom(M, B, range(45, 49), ['C3', 'G3', 'C3', 'C3'], [0], [1], CH); beat(M, B, range(45, 48), kick2)
    sing(M, B, B.mia, mel("C5:1 E5:1 G5:1 E5:1 C6:2", 88, bpm, v=0.9), 0.3, 0.0, 0.25, maxlen=0.6)
    M.add(M.b(47, 0), B.yowl[:int(1.2 * SR)] * np.linspace(1, 0.2, int(1.2 * SR)), 0.14, -0.3, 0.3)
    return M.render(wet=0.2, target=-15.0)

def morning():
    """Grieg's Morning Mood (1875), 6/8, unhurried."""
    bpm = 104; M = M4(bpm, 24, 3); B = Band(2)        # a bar = six eighths = 3 beats
    T = "G5:.5 E5:.5 D5:.5 C5:.5 D5:.5 E5:.5 | G5:.5 E5:.5 D5:.5 C5:.5 D5:.25 E5:.25 G5:.25 E5:.25 | G5:.5 A5:.5 E5:.5 A5:.5 G5:.5 E5:.5 | D5:.5 C5:2 r:.5"
    def T_at(bar, lead, tr=0, g=0.3, mixed=False, kit=False):
        n = mel(T.replace('|', ' '), (bar - 1) * 3, bpm, v=0.8, tr=tr)
        sing(M, B, lead, n, g, -0.1, 0.3, maxlen=0.9, mixed=mixed)
        if kit: sing(M, B, B.kit, n[-2:] + n[12:14], 0.16, 0.4, 0.35, tr=12 if tr == 0 else 19, maxlen=0.6)
    roots = ['C3', 'C3', 'F3', 'C3']
    for k, bar in enumerate(range(1, 25, 4)):
        tr = (0, 0, -7, -7, 0, 0)[k]; rr = roots if tr == 0 else ['F3', 'F3', 'A3', 'F3']
        T_at(bar, (B.mia, B.tom, B.low, B.low, B.tab, None)[k], tr=tr, mixed=k == 5, kit=k >= 1)
        ch = dict(CH); ch['A3'] = 'F4 A4 D5'
        oom(M, B, range(bar, bar + 4), rr, [0], [1, 2] if k >= 1 else None, ch, bass_gain=0.3, pah_gain=0.055, hold=1.6)
        if k >= 2: beat(M, B, range(bar, bar + 4), [(0, 'K', .8), (1, 'H', .6), (2, 'H', .5)], 0.8)
    # a purr underneath the whole morning
    t = 0.0
    while t < M.L - 1:
        seg = B.purr[:int(min(len(B.purr) / SR, M.L - t) * SR)].copy(); f = int(0.4 * SR); seg[:f] *= np.linspace(0, 1, f); seg[-f:] *= np.linspace(1, 0, f)
        M.add(t, seg, 0.045, 0.0, 0.1); t += len(B.purr) / SR - 0.4
    return M.render(wet=0.3, target=-16.0)

SONGS = dict(title=title, morning=morning)
if __name__ == '__main__':
    os.makedirs('cat_out', exist_ok=True)
    for nm in sys.argv[1:] or list(SONGS):
        t = time.time(); x = SONGS[nm]()
        save_wav(f'cat_out/{nm}.wav', x)
        print(nm, round(x.shape[1] / SR, 1), 'lufs', round(lufs(x), 1), 'peak', round(float(np.abs(x).max()), 2), round(time.time() - t), 's', flush=True)

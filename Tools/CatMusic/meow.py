"""Meowsaic music: real cats sing the tunes over a human beatbox.
Cats: OpenGameArt recordings (CC0, and 'Cat SFX' by Dan Knoflicek, CC BY 3.0).  Mouth drums: AVP dataset (CC BY 4.0).
Bass: VocalSet singers (CC BY 4.0).  Every sound is a cut from a recording; notes are tuned by resampling."""
import os, sys, time, warnings
import numpy as np
from scipy import signal
warnings.simplefilter('ignore')
from vox import mel, P, save_wav, lufs
from vs_scan import load, pitch_track
from real import Mix, Kit, KITS, Singer, drums, bass, SR
CATS = '/home/claude/dl/cats/wav/'

class Cat:
    """one recorded meow used as an instrument"""
    def __init__(self, file, gain=1.0, trim=(0.0, None)):
        x = load(CATS + file)
        f0, conf, rms = pitch_track(x, hop=441, win=2048, fmin=200, fmax=1500)
        ok = (conf > 0.6) & (rms > 0.12 * rms.max())
        idx = np.where(ok)[0]
        self.midi = float(np.median(69 + 12 * np.log2(f0[ok] / 440)))
        a = max(0, idx[0] * 441 - 1500); b = min(len(x), idx[-1] * 441 + 6000)
        if trim[1]: b = min(b, a + int(trim[1] * SR))
        a += int(trim[0] * SR)
        x = x[a:b].copy(); x -= x.mean()
        self.x = x / np.abs(x).max(); self.gain = gain
    def note(self, midi, dur=None, maxlen=1.0):
        ratio = 2 ** ((midi - self.midi) / 12)
        x = signal.resample(self.x, int(len(self.x) / ratio)) if abs(ratio - 1) > 1e-3 else self.x.copy()
        n = len(x) if dur is None else min(len(x), int((dur + 0.04) * SR))
        n = min(n, int(maxlen * SR)); x = x[:n].copy()
        r = min(n // 2, int(0.06 * SR)); x[-r:] *= np.linspace(1, 0, r) ** 1.5; x[:200] *= np.linspace(0, 1, 200)
        return x * self.gain

def cats():
    return dict(
        mia=Cat('cat-purr-meow_cat_mewfood.wav'),            # clear, steady 'meeew'
        tom=Cat('cat-sfx_Cat_6.wav'), tab=Cat('cat-sfx_Cat_5.wav'), zed=Cat('cat-sfx_Cat_7.wav', 0.8),
        low=Cat('cat-sfx_Cat_1.wav'),
        kit=Cat('kitten-mew_kitten_mew-1.wav'),               # tiny kitten
        pip=Cat('meow_Meow.wav'),                             # short 'mew!' with a little upward flick
    )

def sing(M, cat, notes, gain, pan=0.0, send=0.2, tr=0, hold=1.0, maxlen=0.9):
    for n in notes:
        M.add(n['t'], cat.note(n['p'] + tr, n['d'] * hold, maxlen), gain * n.get('v', 0.8), pan, send)

def purr(M, file, gain=0.05):
    x = load(CATS + file); x = x / np.abs(x).max()
    t = 0.0
    while t < M.L:
        seg = x[:int(min(len(x) / SR, M.L - t) * SR)].copy(); f = int(0.3 * SR)
        if len(seg) > 2 * f: seg[:f] *= np.linspace(0, 1, f); seg[-f:] *= np.linspace(1, 0, f)
        M.add(t, seg, gain, 0.0, 0.1); t += len(x) / SR - 0.3

BEAT = [(0, 'K', 1.0), (.5, 'H', .55), (1, 'S', .9), (1.5, 'H', .55), (1.75, 'K', .55), (2, 'H', .45), (2.5, 'K', .85), (3, 'S', .9), (3.5, 'H', .55)]
BEATB = [(0, 'K', 1.0), (.5, 'H', .55), (.75, 'K', .5), (1, 'S', .9), (1.5, 'H', .55), (2, 'K', .85), (2.5, 'K', .7), (3, 'S', .9), (3.5, 'O', .6)]
LIGHT = [(0, 'K', .9), (1, 'H', .5), (2, 'K', .7), (2.5, 'H', .45), (3, 'S', .7)]
FILL = [(0, 'K', 1.0), (1, 'S', .9), (2, 'K', .8), (2.5, 'S', .6), (3, 'S', .75), (3.5, 'S', .9), (3.75, 'K', .7)]

def title(kit='crisp'):
    """'Paws Up': C major, 108 bpm, 24 bars: beat in, the cats' hook, a kitten answer, a break, hook again."""
    bpm = 108; M = Mix(bpm, 24); K = Kit(KITS[kit]); C = cats(); B = Singer('male8', 3)
    hook = ("E5:.5 r:.5 G5:.5 E5:.5 C5:1 r:1 | D5:.5 r:.5 F5:.5 D5:.5 G4:1 r:1 | "
            "E5:.5 r:.5 G5:.5 A5:.5 G5:1 E5:.5 D5:.5 | C5:1.5 r:2.5")
    answer = "r:2 C6:.5 r:.5 G5:1 | r:2 B5:.5 r:.5 G5:1 | r:3 G5:.5 A5:.5 | r:1.5 G5:.5 E5:.5 C6:1 r:.5"
    low = "C4:2 r:2 | G3:2 r:2 | A3:2 r:2 | F3:1 G3:1 C4:1.5 r:.5"
    for k, bar in enumerate((5, 9, 17, 21)):
        sing(M, C['mia'] if k % 2 == 0 else C['tom'], mel(hook.replace('|', ' '), (bar - 1) * 4, bpm, v=0.85), 0.33, -0.12 if k % 2 == 0 else 0.12, 0.22)
        if k % 2: sing(M, C['kit'], mel(answer.replace('|', ' '), (bar - 1) * 4, bpm, v=0.7), 0.2, 0.4, 0.3, maxlen=0.6)
        if k >= 2: sing(M, C['low'], mel(low.replace('|', ' '), (bar - 1) * 4, bpm, v=0.6), 0.16, -0.4, 0.3, maxlen=1.1)
    # off-beat 'mew' chords
    prog = ['E5 G5 C6', 'D5 G5 B5', 'E5 A5 C6', 'F5 A5 C6'] * 6
    for bar, v in enumerate(prog, start=1):
        if bar <= 2 or 13 <= bar <= 14: continue
        for bt in (1.5, 3.5):
            for j, nm in enumerate(v.split()):
                M.add(M.b(bar, bt), C['pip'].note(P(nm) - 12, 0.2), 0.085, (-0.5, 0.5, 0.0)[j], 0.25)
    roots = ['C3', 'G2', 'A2', 'F2'] * 6
    groove = [(0, .45, 'R', 1.0), (1.5, .25, 'R', .7), (2, .4, 'O', .8), (2.75, .2, 'R', .65), (3.5, .3, 'F', .75)]
    for bar, r in enumerate(roots, start=1):
        if bar in (13, 14): continue
        bass(_Bar(M, bar), B, [r], groove, 0.46)
    drums(M, K, [1, 2, 3, 5, 6, 7, 9, 10, 11], BEAT, sw=0.1); drums(M, K, [17, 18, 19, 21, 22, 23], BEATB, sw=0.1)
    drums(M, K, [4, 8, 12, 16, 20, 24], FILL); drums(M, K, [13, 14, 15], LIGHT)
    # the break: one cat, slowly, then the kitten
    sing(M, C['zed'], mel("G5:2 E5:2 A5:2 G5:2", 48, bpm, v=0.8), 0.3, 0.0, 0.35, maxlen=1.2)
    sing(M, C['kit'], mel("r:14 G5:.5 A5:.5 C6:1", 48, bpm, v=0.8), 0.24, 0.3, 0.3)
    return M.render(wet=0.22, target=-15.0)

class _Bar:
    """lets bass() write one bar at a given place"""
    def __init__(self, M, bar): self.M = M; self.bar = bar; self.spb = M.spb
    def b(self, bar, beat=0.0): return self.M.b(self.bar, beat)
    def add(self, *a, **k): self.M.add(*a, **k)

def level(kit='crisp'):
    """'Nap Hop': F major, 88 bpm, 16 bars: lazy beat, purring underneath, two cats trading sleepy phrases."""
    bpm = 88; M = Mix(bpm, 16); K = Kit(KITS[kit]); C = cats(); B = Singer('male8', 5)
    a = "A5:1 r:1 F5:.5 G5:.5 A5:1 | C6:1.5 r:.5 A5:1 r:1 | G5:1 r:1 E5:.5 F5:.5 G5:1 | F5:2 r:2"
    b = "r:2.5 C5:.5 F5:1 | r:2.5 D5:.5 E5:1 | r:2.5 C5:.5 D5:.5 E5:.5 | r:2 C5:.5 A4:.5 F4:1"
    for k, bar in enumerate((1, 5, 9, 13)):
        if k != 1: sing(M, C['mia'] if k < 2 else C['tab'], mel(a.replace('|', ' '), (bar - 1) * 4, bpm, v=0.8), 0.3, -0.15, 0.3, maxlen=1.1)
        if k >= 1: sing(M, C['low'], mel(b.replace('|', ' '), (bar - 1) * 4, bpm, v=0.7), 0.24, 0.3, 0.3, tr=0, maxlen=1.0)
    purr(M, 'cat-purr-meow_cat_purrsleepy_loop.wav', 0.07)
    roots = ['F2', 'D3', 'A2', 'C3'] * 4
    groove = [(0, .6, 'R', 1.0), (1.75, .25, 'R', .6), (2, .5, 'F', .75), (3.5, .3, 'R', .6)]
    bass(M, B, roots, groove, 0.44)
    pat = [(0, 'K', .9), (.5, 'H', .4), (1, 'S', .75), (1.5, 'H', .4), (2, 'H', .35), (2.5, 'K', .7), (3, 'S', .75), (3.5, 'H', .4)]
    drums(M, K, [k for k in range(1, 17) if k % 4], pat, sw=0.2, gain=0.42); drums(M, K, [4, 8, 12, 16], LIGHT, gain=0.42)
    return M.render(wet=0.26, target=-16.0)

SONGS = dict(title=title, level=level)
if __name__ == '__main__':
    os.makedirs('meow_out', exist_ok=True)
    for nm in sys.argv[1:] or list(SONGS):
        t = time.time(); x = SONGS[nm]()
        save_wav(f'meow_out/{nm}.wav', x)
        print(nm, round(x.shape[1] / SR, 1), 'lufs', round(lufs(x), 1), 'peak', round(float(np.abs(x).max()), 2), round(time.time() - t), 's', flush=True)

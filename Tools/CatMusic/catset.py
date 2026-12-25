"""The Meowsaic soundtrack: six cat tracks in the style the owner approved (v3).  Only cat recordings.
python3 catset.py [menu morning afternoon night clear jingle]  ->  set_out/<name>.wav and .ogg"""
import os, sys, subprocess
import numpy as np
from vox import mel, P, save_wav, lufs
from real import Mix, SR
from catband import Band
from catedm import kick
from catv3 import Meow, band, bright

NOTE = {'C': 0, 'C#': 1, 'D': 2, 'D#': 3, 'E': 4, 'F': 5, 'F#': 6, 'G': 7, 'G#': 8, 'A': 9, 'A#': 10, 'B': 11}
def chord(name):
    """-> (low root, low fifth, three chord notes), as midi; the low notes sit where the big cat sounds natural"""
    minor = name.endswith('m'); r = NOTE[name[:-1] if minor else name]
    root = 48 + r if r >= 5 else 60 + r            # F3..B3, C4..E4
    fifth = root + 7 if root + 7 <= 62 else root - 5
    tri = sorted(64 + ((r + iv - 64 % 12) % 12) for iv in (0, 3 if minor else 4, 7))
    return root, fifth, tri

def build(bpm, prog, tune, long_, plan, seed=1, step=0.5, target=-18.0, soft=False, purr=0.0, wet=0.14, doubles=True):
    """prog: 8 chords (one a bar); tune: 8 bars of notes, one per 'step' beats; long_: 8 bars of long notes;
    plan: a list of 8-bar sections, each a set of layers: 's' stream, 't' thin stream (off-beats only),
    'l' long meows, 'o' low octave under the stream, 'k' kitten on the long notes"""
    bars = 8 * len(plan); M = Mix(bpm, bars); C = band(); B = Band(seed); spb = M.spb; rng = np.random.default_rng(seed)
    lead = [C['a'], C['b'], C['c'], C['d']]
    pool = [C['big'], C['lo'], C['a'], C['c'], C['b'], C['e'], C['d']]
    def near(p, turn=0):
        ranked = sorted(pool, key=lambda v: abs(p - v.midi))
        ok = [v for v in ranked if abs(p - v.midi) <= abs(p - ranked[0].midi) + 1.5]
        return ok[turn % len(ok)]
    DOWN = 12
    per = int(round(4 / step)); nd = step * spb
    for bar in range(1, bars + 1):
        root, fifth, tri = chord(prog[(bar - 1) % 8])
        for bt in range(4):
            if soft and bt % 2: continue
            M.add(M.b(bar, bt), C['big'].note(root if bt % 2 == 0 else fifth, spb * (0.9 if soft else 0.5)), (0.2 if soft else 0.3), 0.0, 0.08)
            M.add(M.b(bar, bt), kick(B), 0.4 if soft else 0.62, 0.0, 0.02)
        for bt in ((1.5, 3.5) if soft else (0.5, 1.5, 2.5, 3.5)):
            for j, p in enumerate(tri): M.add(M.b(bar, bt), C['e'].note(p, spb * 0.35), 0.05 if soft else 0.075, (-0.5, 0.5, 0.0)[j], 0.2 if soft else 0.14)
        if not soft:
            for bt in (1, 3): M.add(M.b(bar, bt), B.pick(B.snares), 0.14, 0.0, 0.12)
    for s, layers in enumerate(plan):
        bar0 = 1 + 8 * s; v1, v2 = lead[(2 * s) % 4], lead[(2 * s + 1) % 4]
        if 's' in layers or 't' in layers:
            thin = 't' in layers and 's' not in layers
            for i, line in enumerate(tune):
                v = (v1, v2)[i % 2]
                for j, nm in enumerate(line.split()):
                    if nm == '-' or (thin and j % 2 == 0): continue
                    t = M.b(bar0 + i, j * step); p = P(nm) - DOWN; v = near(p, i + s); g = (0.22 if thin else 0.3) * (0.8 if soft else 1.0)
                    if doubles and j == per - 3 and i % 2 == 0 and not soft:
                        for q in range(2): M.add(t + q * nd / 2, v.note(p, nd * 0.5), g * 0.9, (-0.3, 0.3)[i % 2], 0.14)
                    else:
                        M.add(t, v.note(p, nd * 0.96), g * (1.0 if j % 2 == 0 else 0.85) * rng.uniform(0.92, 1.05), (-0.3, 0.3)[i % 2], 0.2 if soft else 0.14)
                    if 'o' in layers and j % 2 == 0: M.add(t, near(p, i + s + 1).note(p, nd * 0.96), g * 0.4, (0.3, -0.3)[i % 2], 0.16)
        if 'l' in layers:
            for q in mel(long_, (bar0 - 1) * 4, bpm, v=0.9): M.add(q['t'], near(q['p'] - DOWN, s).note(q['p'] - DOWN, min(q['d'], 1.1)), 0.3 * q['v'] * (0.85 if soft else 1.0), 0.0, 0.25)
        if 'k' in layers:
            for q in mel(long_, (bar0 - 1) * 4, bpm, v=0.9):       # the kitten joins only where the note is its own natural pitch
                if abs(q['p'] - C['k'].midi) <= 3: M.add(q['t'], C['k'].note(q['p'], min(q['d'], 0.6)), 0.14, 0.4, 0.3)
        M.add(M.b(bar0 + 7, 3.5), bright(B.trill), 0.18 * (0.6 if soft else 1.0), 0.3, 0.25)
    if purr > 0:
        t = 0.0
        while t < M.L - 1:
            seg = B.purr[:int(min(len(B.purr) / SR, M.L - t) * SR)].copy(); f = int(0.4 * SR); seg[:f] *= np.linspace(0, 1, f); seg[-f:] *= np.linspace(1, 0, f)
            M.add(t, seg, purr, 0.0, 0.1); t += len(B.purr) / SR - 0.4
    return M.render(wet=wet, target=target)

L = lambda s: s.replace('|', ' ')
def menu():
    tune = ("A5 A5 C6 A5 F5 F5 A5 C6 | D6 C6 A5 F5 G5 A5 F5 - | F5 F5 A5 F5 D5 D5 F5 A5 | D6 C6 A5 F5 E5 F5 D5 - | "
            "A#5 A#5 D6 A#5 G5 G5 A#5 D6 | D6 C6 A#5 G5 A5 A#5 G5 - | G5 G5 C6 G5 E5 E5 G5 C6 | E6 D6 C6 A#5 A5 G5 E5 -").split('|')
    long_ = L("A5:2 C6:2 | A5:3 r:1 | F5:2 A5:2 | D5:3 r:1 | A#5:2 D6:2 | A#5:3 r:1 | G5:2 C6:2 | E6:1 D6:1 C6:2")
    return build(108, ['F', 'F', 'Dm', 'Dm', 'A#', 'A#', 'C', 'C'], tune, long_, ['s', 'tl', 'so', 'sok'], seed=31)
def morning():
    tune = ("B5 B5 D6 - G5 G5 B5 D6 | E6 D6 B5 G5 A5 B5 G5 - | G5 G5 B5 - E5 E5 G5 B5 | E6 D6 B5 G5 F#5 G5 E5 - | "
            "E5 G5 C6 - E5 G5 C6 E6 | D6 C6 A5 G5 E5 G5 C6 - | F#5 A5 D6 - F#5 A5 C6 A5 | D6 C6 A5 F#5 A5 C6 D6 -").split('|')
    long_ = L("B5:2 D6:2 | B5:3 r:1 | G5:2 B5:2 | E5:3 r:1 | C6:2 E6:2 | C6:3 r:1 | A5:2 D6:2 | F#5:1 A5:1 D6:2")
    return build(104, ['G', 'G', 'Em', 'Em', 'C', 'C', 'D', 'D'], tune, long_, ['s', 'sk', 'tl', 'so'], seed=41)
def afternoon():
    tune = ("F#5 A5 D6 A5 - A5 F#5 A5 | D6 - A5 F#5 E5 F#5 A5 - | D5 F#5 B5 F#5 - F#5 D5 F#5 | B5 - F#5 D5 C#5 D5 F#5 - | "
            "G5 B5 D6 B5 - B5 G5 B5 | D6 - B5 G5 F#5 G5 B5 - | E5 A5 C#6 A5 - A5 E5 A5 | E6 C#6 A5 E5 G5 A5 C#6 -").split('|')
    long_ = L("F#5:3 A5:1 | D6:3 r:1 | D5:3 F#5:1 | B5:3 r:1 | G5:3 B5:1 | D6:3 r:1 | E5:2 A5:2 | C#6:1 B5:1 A5:2")
    return build(98, ['D', 'D', 'Bm', 'Bm', 'G', 'G', 'A', 'A'], tune, long_, ['s', 'tl', 'sk', 'so'], seed=51)
def night():
    tune = ("E5 G5 C6 G5 | E6 D6 C6 - | C5 E5 A5 E5 | C6 B5 A5 - | A5 C6 F5 A5 | C6 A5 F5 - | B5 D6 G5 B5 | D6 B5 G5 -").split('|')
    long_ = L("G5:3 E5:1 | C6:3 r:1 | E5:3 C5:1 | A5:3 r:1 | F5:3 A5:1 | C6:3 r:1 | D5:2 G5:2 | B5:1 A5:1 G5:2")
    return build(74, ['C', 'C', 'Am', 'Am', 'F', 'F', 'G', 'G'], tune, long_, ['s', 'l', 'sk'], seed=61, step=1.0, target=-20.0, soft=True, purr=0.07, wet=0.3)
def clear():
    tune = ("E5 G5 C6 G5 E5 G5 C6 E6 | E6 E6 D6 C6 G5 C6 E6 - | F5 A5 C6 A5 F5 A5 C6 D6 | D6 D6 C6 A5 F5 A5 C6 - | "
            "G5 B5 D6 B5 G5 B5 D6 E6 | E6 D6 B5 G5 B5 D6 G5 - | C6 C6 E6 C6 G5 G5 C6 E6 | E6 D6 C6 G5 C6 - C6 -").split('|')
    long_ = L("E5:2 G5:2 | C6:3 r:1 | F5:2 A5:2 | C6:3 r:1 | G5:2 B5:2 | D6:3 r:1 | E6:1 D6:1 C6:2 | C6:3 r:1")
    return build(116, ['C', 'C', 'F', 'F', 'G', 'G', 'C', 'C'], tune, long_, ['s', 'sk'], seed=71)
def jingle():
    """five seconds: four quick meows up the chord, then three cats land together and a trill"""
    bpm = 120; M = Mix(bpm, 6); C = band(); B = Band(81); spb = M.spb
    for i, (nm, v) in enumerate((('G4', 'lo'), ('C5', 'a'), ('D5', 'b'), ('E5', 'd'))): M.add(i * spb / 2, C[v].note(P(nm), spb * 0.48), 0.3, (-0.3, 0.3)[i % 2], 0.2)
    for nm, v, pn in (('C5', 'c', 0.0), ('C6', 'k', 0.4), ('G4', 'lo', -0.4)): M.add(2 * spb, C[v].note(P(nm), 1.0), 0.3 if v != 'k' else 0.2, pn, 0.3)
    M.add(2 * spb, kick(B), 0.5, 0, 0.02); M.add(3.6 * spb, bright(B.trill), 0.2, 0.2, 0.3)
    x = M.render(wet=0.25, target=-16.0)[:, :int(5.0 * SR)]
    f = int(0.5 * SR); x[:, -f:] *= np.linspace(1, 0, f) ** 2
    return x

SONGS = dict(menu=menu, morning=morning, afternoon=afternoon, night=night, clear=clear, jingle=jingle)
if __name__ == '__main__':
    os.makedirs('set_out', exist_ok=True)
    for nm in sys.argv[1:] or list(SONGS):
        x = SONGS[nm](); save_wav(f'set_out/{nm}.wav', x)
        subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-i', f'set_out/{nm}.wav', '-c:a', 'libvorbis', '-q:a', '6', f'set_out/{nm}.ogg'], check=True)
        print(nm, round(x.shape[1] / SR, 1), 's  lufs', round(lufs(x), 1), ' peak', round(float(np.abs(x).max()), 2), flush=True)

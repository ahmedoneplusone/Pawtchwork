"""Same six tracks, same places, but every meow is the actual recording: not squeezed, not brightened, and only
nudged to the nearest note (a couple of semitones at most).  python3 catraw.py [names]"""
import os, sys, subprocess
import numpy as np
from scipy import signal
from vox import mel, P, save_wav, lufs
from real import Mix, SR
from vs_scan import load, pitch_track
from catband import Band, _norm
from catedm import kick
import catset
CATS = '/home/claude/dl/cats/wav/'

WOBBLE = os.environ.get('WOBBLE', '1') == '1'
class Raw:
    rng = np.random.default_rng(2026)
    """a recorded meow exactly as it is; note() only plays it slightly faster or slower to land on a note"""
    def __init__(self, file, a=None, b=None):
        x = load(CATS + file)
        f0, conf, rms = pitch_track(x, hop=441, win=2048, fmin=200, fmax=1500)
        ok = (conf > 0.6) & (rms > 0.12 * rms.max()); idx = np.where(ok)[0]
        self.midi = float(np.median(69 + 12 * np.log2(f0[ok] / 440)))
        s = max(0, idx[0] * 441 - 1200) if a is None else int(a * SR); e = min(len(x), idx[-1] * 441 + 5000) if b is None else int(b * SR)
        x = x[s:e].copy(); x -= x.mean(); self.x = _norm(x); self.len = len(x) / SR
    def note(self, midi, maxlen=1.2):
        ratio = 2 ** ((midi - self.midi) / 12)
        x = signal.resample(self.x, int(len(self.x) / ratio)) if abs(ratio - 1) > 1e-3 else self.x.copy()
        if WOBBLE:
            # no two meows alike: each is a touch sharp or flat, wavers a little in its own way, and starts a hair differently
            rng = Raw.rng; n0 = len(x); t = np.arange(n0) / SR
            det = rng.uniform(-0.3, 0.3); depth = rng.uniform(0.1, 0.3); rate = rng.uniform(3.0, 6.5); ph = rng.uniform(0, 6.283); slide = rng.uniform(-0.25, 0.25)
            semis = det + depth * np.sin(2 * np.pi * rate * t + ph) + slide * (t / max(t[-1], 1e-3) - 0.5)
            pos = np.cumsum(2 ** (semis / 12)); pos = pos[pos < n0 - 1]
            x = np.interp(pos, np.arange(n0), x)[int(rng.integers(0, 500)):]
            x = x * rng.uniform(0.85, 1.0)
        n = min(len(x), int(maxlen * SR)); x = x[:n].copy()
        r = min(n // 4, int(0.08 * SR)); x[-r:] *= np.linspace(1, 0, r); x[:150] *= np.linspace(0, 1, 150)
        return x

def heard(x):
    """a purr is nearly all deep rumble that a phone speaker cannot play: bring up the part of it that can be heard"""
    mid = signal.sosfilt(signal.butter(2, [110, 1400], 'bandpass', fs=SR, output='sos'), x)
    return x * 0.5 + 5.0 * mid

def cats():
    return dict(big=Raw('cat-sfx_Cat_4.wav', 0.0, 1.9), deep=Raw('cat-sfx_Cat_2.wav'), lo=Raw('cat-sfx_Cat_1.wav'), a=Raw('cat-sfx_Cat_5.wav'),
                c=Raw('cat-purr-meow_cat_mewfood.wav'), b=Raw('cat-sfx_Cat_6.wav'), e=Raw('meow_Meow.wav'), d=Raw('cat-sfx_Cat_7.wav'),
                k=Raw('kitten-mew_kitten_mew-1.wav'))

LIMIT = 2.6          # never retune a meow by more than this many semitones
PURR = float(os.environ.get('PURR', '1'))     # how much purr: 1 = as first made
DEEP = float(os.environ.get('DEEP', '0'))     # sing this many semitones below the recording's own pitch, on average
ONE = os.environ.get('ONE_CAT')        # use this one recording for every meow in the track
def build(bpm, prog, tune, long_, plan, seed=1, step=0.5, target=-18.0, soft=False, purr=0.0, wet=0.14, doubles=True):
    bpm = round(bpm * float(os.environ.get('TEMPO', '1')), 1)
    bars = 8 * len(plan); M = Mix(bpm, bars); C = cats(); B = Band(seed); spb = M.spb; rng = np.random.default_rng(seed)
    pool = [C[k] for k in ('big', 'deep', 'lo', 'a', 'c', 'b', 'e', 'd', 'k')]
    lim = LIMIT
    if ONE: pool = [C[ONE]]; lim = 6.5
    def near(p, turn=0, only=None):
        if ONE: only = pool
        """the cat (and octave) that needs the least retuning for this note"""
        best = []
        for v in (only or pool):
            for o in (-12, 0, 12, 24):
                d = abs(p + o - (v.midi - DEEP))
                if d <= lim: best.append((d, id(v), v, p + o))
        if not best: return None, None
        best.sort(key=lambda z: z[0]); ok = [z for z in best if z[0] <= best[0][0] + 1.0]
        z = ok[turn % len(ok)]; return z[2], z[3]
    per = int(round(4 / step)); nd = step * spb; used = 0; skipped = 0
    mrrp = [_norm(load(CATS + 'cat-purr-meow_cat_mewpurr.wav')[:int(0.9 * SR)]), _norm(load(CATS + 'cat-purr-meow_cat_mewpurr2.wav')[int(0.1 * SR):int(1.5 * SR)])]
    for bar in range(1, bars + 1):
        root, fifth, tri = catset.chord(prog[(bar - 1) % 8])
        for bt in ((0,) if soft else (0, 2)):                       # the deep cat on the strong beats, whole
            v, p = near(root if bt == 0 else fifth, bar, only=[C['big'], C['deep']])
            if v and not ONE: M.add(M.b(bar, bt), v.note(p, spb * 1.9), 0.2 if soft else 0.24, 0.0, 0.1)
        for bt in range(4):
            if soft and bt % 2: continue
            M.add(M.b(bar, bt), kick(B), 0.4 if soft else 0.6, 0.0, 0.02)
        for i, bt in enumerate((1.5, 3.5) if soft else (0.5, 1.5, 2.5, 3.5)):     # one short real 'mew' on the off-beats, on a chord note
            v, p = near(tri[(bar + i) % 3], 0, only=[C['e']])
            if v: M.add(M.b(bar, bt), v.note(p, 0.45), 0.1 if soft else 0.13, (-0.45, 0.45)[i % 2], 0.2 if soft else 0.14)
        if not soft:
            for bt in (1, 3): M.add(M.b(bar, bt), B.pick(B.snares), 0.12, 0.0, 0.12)
    for s, layers in enumerate(plan):
        bar0 = 1 + 8 * s
        if 's' in layers or 't' in layers:
            thin = 't' in layers and 's' not in layers
            for i, line in enumerate(tune):
                for j, nm in enumerate(line.split()):
                    if nm == '-': continue
                    onbeat = (j * step) % 1 == 0
                    if thin and onbeat: continue
                    t = M.b(bar0 + i, j * step)
                    # whole long meows on the beats; between the beats only the short 'mew' (a long one there would smear)
                    v, p = near(P(nm) - 12, i + s + j) if onbeat else near(P(nm) - 12, 0, only=[C['e'], C['k']])
                    if v is None: skipped += 1; continue
                    used += 1
                    g = (0.3 if onbeat else 0.2) * (0.8 if soft else 1.0) * (0.75 if thin else 1.0) * rng.uniform(0.9, 1.05)
                    M.add(max(0.0, t + rng.uniform(-0.012, 0.012)), v.note(p, 1.0 if onbeat else 0.45), g, (-0.35, 0.35)[(i + j // 2) % 2], 0.22 if soft else 0.15)
        if 'l' in layers or 'k' in layers:
            for q in mel(long_, (bar0 - 1) * 4, bpm, v=0.9):
                v, p = near(q['p'] - 12, s) if 'l' in layers else near(q['p'], 0, only=[C['k']])
                if v: M.add(q['t'], v.note(p, 1.3), (0.3 if 'l' in layers else 0.16) * (0.85 if soft else 1.0), 0.0 if 'l' in layers else 0.4, 0.25)
        M.add(M.b(bar0 + 7, 3.5), B.trill, 0.16 * (0.6 if soft else 1.0), 0.3, 0.25)
    purrs = [_norm(heard(load(CATS + f))) for f in ('cat-purr-meow_cat_purractive_loop.wav', 'cat-purr-meow_cat_purrsleepy_loop.wav')]
    def purr_at(t, dur, gain, which=0, pan=0.0):
        src = purrs[which % 2]; n = int(dur * SR); a = int(rng.integers(0, max(1, len(src) - n - 1))); seg = np.resize(src[a:], n).copy()
        f = min(n // 3, int(0.25 * SR)); seg[:f] *= np.linspace(0, 1, f); seg[-f:] *= np.linspace(1, 0, f)
        M.add(t, seg, gain * PURR, pan, 0.08)
    t = 0.0; k = 0
    while t < M.L - 1:                                              # the bed
        d = min(5.0, M.L - t); purr_at(t, d, (0.11 if soft else 0.085) + purr, k); t += d - 0.3; k += 1
    every = 2 if PURR > 1.2 else 4
    for bar in range(every, bars + 1, every):                       # a swell to close every few bars
        purr_at(M.b(bar, 2), 2 * spb, 0.2 if soft else 0.17, bar // every, (-0.3, 0.3)[(bar // every) % 2])
    if PURR > 1.2:
        for bar in range(1, bars + 1):                              # and a short purr answering on the last beat of every bar
            if bar % every: purr_at(M.b(bar, 3), spb * 0.9, 0.13, bar, (0.3, -0.3)[bar % 2])
    for s_, layers in enumerate(plan):                              # and a short purr wherever the tune takes a breath
        for i, line in enumerate(tune):
            for j, nm in enumerate(line.split()):
                if nm == '-': purr_at(M.b(1 + 8 * s_ + i, j * step), step * spb * 0.95, 0.2, i, (0.35, -0.35)[i % 2])
    for bar in range(2, bars + 1, 8): M.add(M.b(bar, 3), mrrp[(bar // 8) % 2], 0.13, 0.3, 0.25)
    print('   meows placed %d, left out (no cat near that note) %d' % (used, skipped))
    return M.render(wet=wet, target=target)

def jingle():
    bpm = 120; M = Mix(bpm, 6); C = cats(); B = Band(81); spb = M.spb
    if ONE:
        k = C[ONE]
        for i, nm in enumerate(('G5', 'A5', 'C6', 'D6')): M.add(i * spb / 2, k.note(P(nm) - DEEP, 0.4), 0.28, (-0.3, 0.3)[i % 2], 0.2)
        for nm, pn in (('C6', 0.0), ('E6', 0.4), ('G5', -0.4)): M.add(2 * spb, k.note(P(nm) - DEEP, 1.3), 0.26, pn, 0.3)
        pr = _norm(heard(load(CATS + 'cat-purr-meow_cat_purractive_loop.wav')))[:int(2.6 * SR)].copy(); f = int(0.3 * SR); pr[:f] *= np.linspace(0, 1, f); M.add(2 * spb, pr, 0.2 * PURR, 0.0, 0.1)
        M.add(2 * spb, kick(B), 0.5, 0, 0.02)
        x = M.render(wet=0.25, target=-16.0)[:, :int(5.0 * SR)]; f = int(0.5 * SR); x[:, -f:] *= np.linspace(1, 0, f) ** 2
        return x
    for i, v in enumerate(('lo', 'a', 'b', 'd')): M.add(i * spb / 2, C[v].x[:int(0.5 * SR)] * np.linspace(1, 0.3, int(0.5 * SR)), 0.28, (-0.3, 0.3)[i % 2], 0.2)   # four cats, as they are
    for v, pn in (('c', 0.0), ('k', 0.4), ('big', -0.4)): M.add(2 * spb, C[v].x[:int(1.3 * SR)], 0.3 if v != 'k' else 0.2, pn, 0.3)
    M.add(2 * spb, kick(B), 0.5, 0, 0.02); M.add(3.8 * spb, B.trill, 0.2, 0.2, 0.3)
    x = M.render(wet=0.25, target=-16.0)[:, :int(5.0 * SR)]
    f = int(0.5 * SR); x[:, -f:] *= np.linspace(1, 0, f) ** 2
    return x

catset.build = build
SONGS = dict(menu=catset.menu, morning=catset.morning, afternoon=catset.afternoon, night=catset.night, clear=catset.clear, jingle=jingle)
if __name__ == '__main__':
    os.makedirs('raw_out', exist_ok=True)
    C = cats(); print('cats, natural note and length:', ', '.join('%s %.1f/%.2fs' % (k, v.midi, v.len) for k, v in C.items()))
    for nm in sys.argv[1:] or list(SONGS):
        x = SONGS[nm](); save_wav(f'raw_out/{nm}.wav', x)
        subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-i', f'raw_out/{nm}.wav', '-c:a', 'libvorbis', '-q:a', '6', f'raw_out/{nm}.ogg'], check=True)
        print(nm, round(x.shape[1] / SR, 1), 's  lufs', round(lufs(x), 1), ' peak', round(float(np.abs(x).max()), 2), flush=True)

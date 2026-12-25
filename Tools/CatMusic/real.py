"""Meowsaic music from real recorded voices.  Mouth drums: AVP dataset (CC BY 4.0).  Sung notes: VocalSet (CC BY 4.0).
Nothing is synthesized: every sound is a cut from a recording, moved in time and (for notes) tuned by resampling."""
import os, sys, pickle, time, warnings
import numpy as np, scipy.io.wavfile as wf
from scipy import signal
warnings.simplefilter('ignore')
import vox
from vox import mel, P, make_ir, master, save_wav, lufs
from kits import takes
from vs_scan import load
SR = 44100
BANK = pickle.load(open('vs_bank.pkl', 'rb'))
_files = {}

def audio(p):
    if p not in _files: _files[p] = load(p)
    return _files[p]

VOW = {'ah': 'a', 'oo': 'u', 'oh': 'o', 'eh': 'e', 'ee': 'i', 'm': 'u'}

class Singer:
    def __init__(self, name, seed=0):
        self.notes = BANK[name]; self.rng = np.random.default_rng(seed); self.last = None
    def note(self, midi, dur, vowel='a', maxshift=3.5):
        need = dur + 0.03
        cand = []
        for q in self.notes:
            sh = midi - q['midi']
            if abs(sh) > maxshift: continue
            ln = (q['b'] - q['a']) / SR - 0.05
            cost = abs(sh) * 1.0 + (0 if q['vowel'] == vowel else 3.0) + max(0, need - ln) * 14 + q['dev'] * 2 + (2 if q is self.last else 0)
            cand.append((cost, id(q), q))
        if not cand: return None
        cand.sort(key=lambda c: c[0])
        q = cand[int(self.rng.integers(0, min(3, len(cand))))][2]; self.last = q
        x = audio(q['file'])[q['a'] + 900:q['b'] - 600]
        ratio = 2 ** ((midi - q['midi']) / 12)          # >1 = higher = shorter
        if abs(ratio - 1) > 1e-3:
            n = int(len(x) / ratio); x = signal.resample(x, n)
        n = min(len(x), int(need * SR)); x = x[:n].copy()
        a = int(0.008 * SR); r = min(n // 2, int(0.045 * SR))
        x[:a] *= np.linspace(0, 1, a); x[-r:] *= np.linspace(1, 0, r) ** 1.5
        return x / (np.abs(x).max() + 1e-9)

class Mix:
    def __init__(self, bpm, bars, beats=4):
        self.spb = 60 / bpm; self.L = bars * beats * self.spb; self.n = int(round(self.L * SR)); self.beats = beats
        self.dry = np.zeros((2, self.n + SR * 3), np.float32); self.send = np.zeros_like(self.dry)
    def b(self, bar, beat=0.0): return ((bar - 1) * self.beats + beat) * self.spb
    def add(self, t, x, gain=1.0, pan=0.0, send=0.1):
        if x is None: return
        i = int(t * SR); l = np.cos((pan + 1) * np.pi / 4) * gain * 1.414; r = np.sin((pan + 1) * np.pi / 4) * gain * 1.414
        seg = slice(i, i + len(x))
        self.dry[0, seg] += x * l; self.dry[1, seg] += x * r
        self.send[0, seg] += x * l * send; self.send[1, seg] += x * r * send
    def render(self, wet=0.25, target=-15.0):
        n = self.n
        def fold(b):       # what rings past the end comes back at the start, so the loop is seamless
            y = b[:, :n].copy(); tail = b[:, n:]; y[:, :tail.shape[1]] += tail[:, :n]; return y
        ir = make_ir(rt=(0.8, 0.7, 0.5, 0.3), length=1.4, seed=9)
        snd = self.send
        wl = signal.fftconvolve(snd[0], ir[0])[:snd.shape[1]]; wr = signal.fftconvolve(snd[1], ir[1])[:snd.shape[1]]
        mix = fold(self.dry + wet * np.stack([wl, wr]))
        sos = signal.butter(2, 45, 'highpass', fs=SR, output='sos'); mix = signal.sosfilt(sos, mix, axis=1)
        return master(mix.astype(np.float32), target, loop=True)

class Kit:
    def __init__(self, spec, seed=1):
        """spec: letter -> (participant, class[, gain])"""
        self.s = {}; self.g = {}; self.i = {}
        for k, v in spec.items():
            self.s[k] = takes(v[0], v[1]); self.g[k] = v[2] if len(v) > 2 else 1.0; self.i[k] = 0
            if not self.s[k]: raise SystemExit('no takes for ' + str(v))
    def hit(self, k):
        t = self.s[k][self.i[k] % len(self.s[k])]; self.i[k] += 1
        return t, self.g[k]

KITS = {
    # crisp beatbox: lip kick, 'kh' snare, 'ts' hats
    'crisp': dict(K=(9, 'Kick', 1.0), S=(22, 'Snare', .8), H=(22, 'HHclosed', .5), O=(2, 'HHopened', .5), C=(16, 'HHclosed', .45)),
    # sung syllables: 'poo - cha - pee - too'
    'poocha': dict(K=(5, 'Kick', 1.0), S=(5, 'Snare', 1.0), H=(5, 'HHclosed', .8), O=(5, 'HHopened', .8), C=(11, 'HHopened', .6)),
    # 'joo - poo - s - tss'
    'joopoo': dict(K=(3, 'Kick', 1.0), S=(3, 'Snare', .8), H=(3, 'HHclosed', .45), O=(3, 'HHopened', .4), C=(18, 'HHclosed', .6)),
    # 'po - che - ta'
    'poche': dict(K=(6, 'Kick', 1.0), S=(6, 'Snare', 1.0), H=(14, 'HHclosed', .45), O=(6, 'HHclosed', .7), C=(11, 'Snare', .6)),
}

BEAT = [(0, 'K', 1.0), (.5, 'H', .6), (1, 'S', 1.0), (1.5, 'H', .6), (1.75, 'K', .6), (2, 'H', .5), (2.5, 'K', .9), (3, 'S', 1.0), (3.5, 'H', .6), (3.75, 'C', .5)]
BEAT2 = [(0, 'K', 1.0), (.5, 'H', .6), (.75, 'K', .55), (1, 'S', 1.0), (1.5, 'H', .6), (2, 'K', .9), (2.5, 'K', .8), (3, 'S', 1.0), (3.5, 'O', .7)]
FILL = [(0, 'K', 1.0), (1, 'S', 1.0), (2, 'K', .8), (2.5, 'S', .7), (2.75, 'S', .75), (3, 'S', .8), (3.25, 'C', .6), (3.5, 'S', 1.0), (3.75, 'K', .8)]

def drums(M, kit, bars, pat, sw=0.0, gain=0.5):
    for bar in bars:
        for (bt, k, v) in pat:
            off = sw * 0.25 if abs((bt * 4) % 2 - 1) < 1e-6 else 0.0
            x, g = kit.hit(k)
            M.add(M.b(bar, bt + off) - 220 / SR if M.b(bar, bt + off) > 0.01 else 0, x, gain * g * v, pan={'H': .25, 'O': .25, 'C': -.3}.get(k, 0), send=0.05 if k == 'K' else 0.12)

def line(M, singer, notes, gain, pan=0.0, send=0.18, tr=0, stacc=1.0):
    for n in notes:
        x = singer.note(n['p'] + tr, min(n['d'] * stacc, 0.9), VOW.get(n.get('ph', 'ah'), 'a'))
        M.add(n['t'], x, gain * n.get('v', 0.8), pan, send)

def bass(M, singer, roots, groove, gain=0.5):
    for bar, r in enumerate(roots, start=1):
        R = P(r)
        for (bt, d, w, v) in groove:
            p = {'R': R, 'F': R + 7, 'O': R + 12}[w]
            x = singer.note(p, d * M.spb, 'u', maxshift=6)
            M.add(M.b(bar, bt), x, gain * v, 0.0, 0.04)

def title(kit='crisp', lead='male3', bassman='male8', bpm=112):
    M = Mix(bpm, 16); K = Kit(KITS[kit])
    hook = ("A3:.5:ah r:.25 A3:.25:ah C4:.5:ah A3:.5:ah G3:.5:ah E3:.5:ah G3:.75:ah r:.25 "
            "A3:.5:ah r:.25 A3:.25:ah C4:.5:ah D4:.5:ah E4:1:ah r:1 "
            "A3:.5:ah r:.25 A3:.25:ah C4:.5:ah A3:.5:ah G3:.5:ah E3:.5:ah D3:.75:ah r:.25 "
            "E3:.5:oo G3:.5:oo A3:.5:oo C4:.5:oo A3:1.5:ah r:.5")
    resp = ("r:2 E4:.5:oo D4:.5:oo C4:.5:oo A3:.5:oo r:2 G3:.5:oo A3:.5:oo C4:1:oh "
            "r:2 E4:.5:oo D4:.5:oo C4:.5:oo D4:.5:oo E4:1:oh D4:.5:oh C4:.5:oh A3:1.5:oh r:.5")
    L = Singer(lead, 1); L2 = Singer('male5' if lead != 'male5' else 'male2', 2); B = Singer(bassman, 3)
    for k in range(4):
        n = mel(hook, k * 16, bpm, v=0.85)
        line(M, L, n, 0.42, 0.0, 0.16, stacc=0.9)
        if k % 2: line(M, L2, mel(resp, k * 16, bpm, v=0.7), 0.3, -0.35, 0.25)
    prog = ['E3 A3 C4', 'D3 G3 B3', 'C3 F3 A3', 'E3 G3 B3'] * 4
    tri = [Singer('male2', 4), Singer('male4', 5), Singer('male11', 6)]
    for bar, v in enumerate(prog, start=1):
        for bt in (1.5, 2.5, 3.5):
            for j, nm in enumerate(v.split()):
                M.add(M.b(bar, bt), tri[j].note(P(nm), 0.2, 'a'), 0.16, (-0.5, 0.5, 0.1)[j], 0.2)
    groove = [(0, .45, 'R', 1.0), (.75, .22, 'R', .7), (1.5, .3, 'O', .75), (2, .22, 'R', .75), (2.5, .4, 'R', .95), (3.25, .22, 'F', .7), (3.5, .28, 'O', .75)]
    bass(M, B, ['A2', 'G2', 'F2', 'E2'] * 4, groove, 0.5)
    drums(M, K, [1, 2, 3, 5, 6, 7], BEAT, sw=0.12); drums(M, K, [9, 10, 11, 13, 14, 15], BEAT2, sw=0.12); drums(M, K, [4, 8, 12, 16], FILL)
    return M.render()

if __name__ == '__main__':
    os.makedirs('demo', exist_ok=True)
    for kit in sys.argv[1:] or list(KITS):
        t = time.time(); x = title(kit)
        save_wav(f'demo/title_{kit}.wav', x)
        print(kit, round(x.shape[1] / SR, 1), 'lufs', round(lufs(x), 1), 'peak', round(float(np.abs(x).max()), 2), round(time.time() - t), 's', flush=True)

"""song.py - score helpers on top of vox: parts, all-male choirs, harmony, vocal bass, mouth
percussion, seamless loop seams, mixdown and export."""
import numpy as np
from scipy import signal

import vox
from vox import SR, Voice, P, mel as _mel, chords, render, make_ir, master, save_wav, to_ogg, lufs


def mel(text, beat0, bpm, **kw):
    return _mel(text.replace('|', ' '), beat0, bpm, **kw)


# ----------------------------------------------------------------------------------- voices
def lead(seed, kind='T', **kw):
    d = dict(kind=kind, tilt=-8.0, h1=1.0, breath=-27, vib_depth=0.32, vib_rate=5.5, vib_delay=0.24,
             vib_ramp=0.35, port=0.07, scoop=0.45, attack=0.07, release=0.32, inhale=-27, seed=seed,
             fcap=9500, drift=0.045, jitter=0.02, bscale=1.4)
    d.update(kw)
    return Voice(**d)


def double(seed, kind='T', **kw):
    d = dict(kind=kind, tilt=-9.0, h1=1.5, breath=-27, vib_depth=0.24, vib_rate=5.15, vib_delay=0.3, bscale=1.45,
             port=0.075, scoop=0.35, attack=0.08, release=0.32, inhale=-99, seed=seed, detune=6.0,
             fscale=1.025, timing=0.01, fcap=9000)
    d.update(kw)
    return Voice(**d)


def choir_voice(kind, rng, **kw):
    d = dict(kind=kind, tilt=-9.5, h1=3.0, breath=-28, bscale=1.6, ring=1.5, vib_depth=0.16, vib_rate=rng.uniform(4.7, 5.9),
             vib_delay=0.35, detune=rng.uniform(-9, 9), fscale=rng.uniform(0.955, 1.045),
             attack=0.22, release=0.5, scoop=0.15, timing=0.022, seed=int(rng.integers(1 << 30)),
             fcap=6500, port=0.085, drift=0.05)
    d.update(kw)
    return Voice(**d)


def vbass_voice(seed, **kw):
    d = dict(kind='B', tilt=-9.5, h1=3.0, breath=-28, bscale=1.4, vib_depth=0.02, vib_delay=0.5, port=0.03,
             scoop=0.7, attack=0.012, release=0.09, fcap=5000, seed=seed, drift=0.03, gap=0.03,
             fscale=0.97)
    d.update(kw)
    return Voice(**d)


# ----------------------------------------------------------------------------------- harmony
SCALES = {
    'major': [0, 2, 4, 5, 7, 9, 11],
    'minor': [0, 2, 3, 5, 7, 8, 10],
    'harm': [0, 2, 3, 5, 7, 8, 11],
}


def harm(notes, tonic, mode='major', steps=-2, ph=None, v=None, **kw):
    """Diatonic parallel harmony (steps=-2: a third below)."""
    pcs = [(tonic + s) % 12 for s in SCALES[mode]]
    sp = sorted(o * 12 + pc for o in range(1, 9) for pc in pcs)
    out = []
    for n in notes:
        p = int(round(n['p']))
        i = max(j for j, s in enumerate(sp) if s <= p)
        q = dict(n)
        q['p'] = float(sp[i + steps])
        if ph:
            q['ph'] = ph
        if v is not None:
            q['v'] = v
        q.update(kw)
        out.append(q)
    return out


# ----------------------------------------------------------------------------------- mouth percussion
def perc_sound(kind, rng):
    """Soft mouth sounds: 'tk' tongue click, 'ch' breathy shaker, 'ts' short hiss, 'pf' lip puff."""
    if kind == 'tk':
        n = int(0.06 * SR)
        t = np.arange(n) / SR
        z = rng.standard_normal(n)
        sos = signal.butter(2, [1100, 3800], 'bandpass', fs=SR, output='sos')
        burst = signal.sosfilt(sos, z) * np.exp(-t / 0.0018)
        f = rng.uniform(1150, 1450)
        ping = np.sin(2 * np.pi * f * t * (1 - 0.12 * t / 0.06)) * np.exp(-t / 0.008) * 0.6
        x = burst * 0.8 + ping
    elif kind == 'ch':
        n = int(0.16 * SR)
        t = np.arange(n) / SR
        z = rng.standard_normal(n)
        sos = signal.butter(2, [2600, 9000], 'bandpass', fs=SR, output='sos')
        env = np.minimum(1, t / 0.006) * np.exp(-t / 0.045)
        x = signal.sosfilt(sos, z) * env
    elif kind == 'ts':
        n = int(0.09 * SR)
        t = np.arange(n) / SR
        z = rng.standard_normal(n)
        sos = signal.butter(2, [4500, 11000], 'bandpass', fs=SR, output='sos')
        x = signal.sosfilt(sos, z) * np.minimum(1, t / 0.003) * np.exp(-t / 0.02)
    elif kind == 'pf':
        n = int(0.14 * SR)
        t = np.arange(n) / SR
        z = rng.standard_normal(n)
        sos = signal.butter(2, 900, 'lowpass', fs=SR, output='sos')
        thump = np.sin(2 * np.pi * (95 - 35 * np.minimum(1, t / 0.05)) * t) * np.exp(-t / 0.035)
        x = signal.sosfilt(sos, z) * np.exp(-t / 0.01) * 0.6 + thump * 0.8
    else:
        raise ValueError(kind)
    x = x / (np.max(np.abs(x)) + 1e-9)
    x[-int(0.004 * SR):] *= np.linspace(1, 0, int(0.004 * SR))
    return x.astype(np.float32)


# ----------------------------------------------------------------------------------- song
class Song:
    def __init__(self, bpm, bars, beats=4, loop=True, roll_beats=None, xfade=0.45, seed=1):
        self.bpm = bpm
        self.spb = 60.0 / bpm
        self.beats = beats
        self.bars = bars
        self.Lbeats = bars * beats
        self.L = self.Lbeats * self.spb
        self.loop = loop
        self.roll = (roll_beats if roll_beats is not None else 2 * beats) * self.spb
        self.xfade = xfade
        self.parts = []
        self.percs = []
        self.rng = np.random.default_rng(seed)

    def b(self, bar, beat=0.0):
        """beat index of (1-based bar, beat offset)"""
        return (bar - 1) * self.beats + beat

    def _extend(self, notes):
        if not self.loop:
            return notes
        L, R = self.L, self.roll
        pre = [dict(n, t=n['t'] - L) for n in notes if n['t'] + n['d'] > L - R - 2.0]
        post = [dict(n, t=n['t'] + L) for n in notes if n['t'] < R + 0.5]
        return pre + list(notes) + post

    def part(self, notes, voices, gains, pans, send=0.3, haas=0.0):
        if not isinstance(voices, (list, tuple)):
            voices = [voices]
        if not isinstance(gains, (list, tuple)):
            gains = [gains] * len(voices)
        if not isinstance(pans, (list, tuple)):
            pans = [pans] * len(voices)
        self.parts.append((list(notes), voices, gains, pans, send, haas))

    def choir(self, parts4, kinds=('B', 'B', 'T', 'T'), n=3, gain=0.17, pans=(0.12, -0.3, 0.3, -0.12),
              spread=0.28, send=0.5, fs=(0.95, 1.0, 1.0, 1.04), **kw):
        for j, notes in enumerate(parts4):
            if not notes:
                continue
            for k in range(n):
                vc = choir_voice(kinds[j], self.rng, **kw)
                vc.fscale *= fs[j]
                pan = pans[j] + self.rng.uniform(-spread, spread)
                self.part(notes, vc, gain, pan, send, haas=self.rng.uniform(-0.006, 0.006))

    def perc(self, t, kind, gain=0.1, pan=0.0, send=0.2):
        self.percs.append((t, kind, gain, pan, send))

    def render(self, ir_kw=None, wet=0.45, target=-16.5):
        roll = self.roll + 2.5 if self.loop else 1.0
        tr = vox.Track(self.L, loop=False, head=roll, tail=roll + 6.0)
        for (notes, voices, gains, pans, send, haas) in self.parts:
            ext = self._extend(notes)
            for vc, g, pn in zip(voices, gains, pans):
                tr.add_voice(render(ext, vc), gain=g, pan=pn, send=send, haas=haas)
        rng = np.random.default_rng(77)
        for (t, kind, g, pn, send) in self.percs:
            times = [t] if not self.loop else [t - self.L, t, t + self.L]
            for tt in times:
                tr.add(tt, perc_sound(kind, rng), gain=g, pan=pn, send=send)
        H, n = tr.H, int(round(self.L * SR))
        if self.loop:
            X = int(self.xfade * SR)
            u = np.linspace(0, 1, X)
            c, s = np.cos(u * np.pi / 2), np.sin(u * np.pi / 2)

            def seam(buf):
                y = buf[:, H:H + n].copy()
                y[:, :X] = buf[:, H + n:H + n + X] * c + buf[:, H:H + X] * s
                return y
            dry, snd = seam(tr.dry), seam(tr.send)
        else:
            dry, snd = tr.dry[:, H:], tr.send[:, H:]
        ir = make_ir(**(ir_kw or {}))
        mono = 0.5 * (snd[0] + snd[1])
        side = 0.5 * (snd[0] - snd[1])
        wl = signal.fftconvolve(mono, ir[0]) + 0.35 * signal.fftconvolve(side, ir[2])
        wr = signal.fftconvolve(mono, ir[1]) - 0.35 * signal.fftconvolve(side, ir[2])
        if self.loop:
            wl, wr = vox._fold_circ(wl, n), vox._fold_circ(wr, n)
            mix = dry + wet * np.stack([wl, wr])
        else:
            m = dry.shape[1]
            mix = dry + wet * np.stack([wl[:m], wr[:m]])
            # trim silence at the end
            e = np.max(np.abs(mix), axis=0)
            idx = np.where(e > 10 ** (-46 / 20) * e.max())[0]
            mix = mix[:, :idx[-1] + int(0.05 * SR)]
            f = int(0.7 * SR)
            mix[:, -f:] *= np.linspace(1, 0, f) ** 2
        return master(mix, target, loop=self.loop)

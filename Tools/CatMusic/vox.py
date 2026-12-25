"""vox.py - a small a-cappella voice synthesizer for Pawtchwork's nasheed-style music.

Voices are additive: every harmonic of a breathy glottal source is weighted by a cascade formant
(vocal tract) model evaluated at its exact frequency, with the tract's minimum phase, so vowels,
humming and simple consonants (m n l d b y h) come out as voices, not synth pads.  Vibrato with a
delayed onset, scoops, glides, drift, jitter, shimmer, breath noise and inhales make it human.
Choirs are ensembles of independently humanized singers.  Everything renders into loop-safe
stereo tracks with a synthetic hall reverb and a BS.1770 loudness master.
"""
import re
import subprocess
from dataclasses import dataclass, replace

import numpy as np
from scipy import signal
from scipy.ndimage import maximum_filter1d, minimum_filter1d

SR = 44100
HOP = 128
CR = SR / HOP
RAMP = (np.arange(HOP, dtype=np.float32) / HOP)
TAU = 2 * np.pi


def midi_hz(m):
    return 440.0 * 2.0 ** ((np.asarray(m, dtype=np.float64) - 69.0) / 12.0)


# ----------------------------------------------------------------------------------- formants
# Singing formant frequencies / bandwidths (Hz) per voice type, a e i o u.
BASE = {
    'S': {'a': ((800, 1150, 2900, 3900, 4950), (80, 90, 120, 130, 140)),
          'e': ((350, 2000, 2800, 3600, 4950), (60, 100, 120, 150, 200)),
          'i': ((270, 2140, 2950, 3900, 4950), (60, 90, 100, 120, 120)),
          'o': ((450, 800, 2830, 3800, 4950), (70, 80, 100, 130, 135)),
          'u': ((325, 700, 2700, 3800, 4950), (50, 60, 170, 180, 200))},
    'A': {'a': ((800, 1150, 2800, 3500, 4950), (80, 90, 120, 130, 140)),
          'e': ((400, 1600, 2700, 3300, 4950), (60, 80, 120, 150, 200)),
          'i': ((350, 1700, 2700, 3700, 4950), (50, 100, 120, 150, 200)),
          'o': ((450, 800, 2830, 3500, 4950), (70, 80, 100, 130, 135)),
          'u': ((325, 700, 2530, 3500, 4950), (50, 60, 170, 180, 200))},
    'T': {'a': ((650, 1080, 2650, 2900, 3250), (80, 90, 120, 130, 140)),
          'e': ((400, 1700, 2600, 3200, 3580), (70, 80, 100, 120, 120)),
          'i': ((290, 1870, 2800, 3250, 3540), (40, 90, 100, 120, 120)),
          'o': ((400, 800, 2600, 2800, 3000), (40, 80, 100, 120, 120)),
          'u': ((350, 600, 2700, 2900, 3300), (40, 60, 100, 120, 120))},
    'B': {'a': ((600, 1040, 2250, 2450, 2750), (60, 70, 110, 120, 130)),
          'e': ((400, 1620, 2400, 2800, 3100), (40, 80, 100, 120, 120)),
          'i': ((250, 1750, 2600, 3050, 3340), (60, 90, 100, 120, 120)),
          'o': ((400, 750, 2400, 2600, 2900), (40, 80, 100, 120, 120)),
          'u': ((350, 600, 2400, 2675, 2950), (40, 80, 100, 120, 130))},
}
KSCALE = {'S': 1.17, 'A': 1.1, 'T': 1.0, 'B': 0.93}

# consonants: time before the beat (pre), after (post), voiced level (dB)
CONS = {
    'm': dict(pre=0.075, post=0.0, db=-6.0),
    'n': dict(pre=0.065, post=0.0, db=-6.0),
    'l': dict(pre=0.055, post=0.0, db=-4.5),
    'y': dict(pre=0.05, post=0.035, db=-2.5),
    'w': dict(pre=0.05, post=0.03, db=-3.5),
    'd': dict(pre=0.04, post=0.0, db=-20.0),
    'b': dict(pre=0.04, post=0.0, db=-20.0),
    'h': dict(pre=0.085, post=0.0, db=-32.0),
}
CODA_DB = {'m': -5.0, 'n': -5.0}


def _mixf(p, q, w):
    return (np.exp(np.log(p[0]) * (1 - w) + np.log(q[0]) * w),
            np.exp(np.log(p[1]) * (1 - w) + np.log(q[1]) * w))


_PH_CACHE = {}


def phoneme(kind, ph):
    """-> (F[5], B[5], nasal, Fz, loud_db)"""
    key = (kind, ph)
    if key in _PH_CACHE:
        return _PH_CACHE[key]
    T = {k: (np.array(v[0], float), np.array(v[1], float)) for k, v in BASE[kind].items()}
    s = KSCALE[kind]
    nas, fz, loud = 0.0, 1000.0, 0.0
    if ph in ('a', 'e', 'i', 'o', 'u'):
        F, B = T[ph]
    elif ph == 'ah':                       # warm choir "ah"
        F, B = _mixf(T['a'], T['o'], 0.3)
    elif ph == 'oh':
        F, B = _mixf(T['o'], T['u'], 0.2)
    elif ph == 'oo':                       # choir "ooh"
        F, B = _mixf(T['o'], T['u'], 0.45)
    elif ph == 'eh':
        F, B = _mixf(T['e'], T['a'], 0.35)
    elif ph == 'm':                        # hum: lips closed, nasal murmur
        F, B = T['u'][0].copy(), T['u'][1] * 1.6
        nas, fz, loud = 1.0, 1050.0, -4.0
    elif ph == 'n':
        F, B = T['e'][0].copy(), T['e'][1] * 1.4
        nas, fz, loud = 1.0, 1650.0, -4.0
    elif ph == 'l':
        F = np.array([360, 1250, 2650, 3200, 3700]) * s
        B = np.array([90, 160, 170, 220, 260.0])
    elif ph == 'y':
        F, B = T['i']
    elif ph == 'w':
        F, B = T['u']
    elif ph == 'd':
        F = np.array([250, 1750, 2650, 3300, 3800]) * s
        B = np.array([90, 140, 180, 220, 260.0])
    elif ph == 'b':
        F = np.array([250, 850, 2300, 3100, 3700]) * s
        B = np.array([90, 140, 180, 220, 260.0])
    elif ph == 'h':
        F, B = _mixf(T['a'], T['e'], 0.4)
    else:
        raise ValueError(ph)
    out = (np.asarray(F, float), np.asarray(B, float), nas, fz, loud)
    _PH_CACHE[key] = out
    return out


_HPC = {}
HPC_F = np.arange(0, SR / 2 + 10, 5.0)


def hpc_curve(scale):
    """Higher-pole correction: the tube resonances above F5 (k = 6..70, spaced like a ~18.5 cm
    tract) that a 5-formant cascade leaves out.  Without them the spectrum falls off a cliff
    above ~3.5 kHz and voices sound muffled."""
    key = round(scale, 3)
    if key not in _HPC:
        f = HPC_F
        acc = np.zeros_like(f)
        for k in range(6, 71):
            Fk = (4300.0 + 1000.0 * (k - 6)) * scale
            Bk = 300.0 + 50.0 * (k - 5)
            acc += np.log(Fk * Fk / np.sqrt((Fk * Fk - f * f) ** 2 + (f * Bk) ** 2))
        _HPC[key] = np.exp(acc)
    return _HPC[key]


def tract(f, F, B, nas, Fz, Fp):
    """Cascade vocal-tract magnitude and phase at frequencies f.
    f: (..., n) ; F, B: (5, n) ; nas, Fz, Fp: (n,).  Returns |H|, arg(H)."""
    mag = np.ones_like(f)
    ph = np.zeros_like(f)
    f2 = f * f
    for i in range(F.shape[0]):
        Fi2 = F[i] * F[i]
        re_ = Fi2 - f2
        im = f * B[i]
        mag *= Fi2 / np.sqrt(re_ * re_ + im * im)
        ph -= np.arctan2(im, re_)
    # nasal pole/zero pair: cancel when nas=0
    Fp_ = np.exp(np.log(420.0) * (1 - nas) + np.log(Fp) * nas)
    Fz_ = np.exp(np.log(420.0) * (1 - nas) + np.log(Fz) * nas)
    Bp, Bz = 110.0, 140.0
    rp, ip = Fp_ * Fp_ - f2, f * Bp
    rz, iz = Fz_ * Fz_ - f2, f * Bz
    mag *= (Fp_ * Fp_ / np.sqrt(rp * rp + ip * ip)) * (np.sqrt(rz * rz + iz * iz) / (Fz_ * Fz_))
    ph += -np.arctan2(ip, rp) + np.arctan2(iz, rz)
    return mag, ph


# ----------------------------------------------------------------------------------- voices
@dataclass
class Voice:
    kind: str = 'T'
    tilt: float = -8.0        # source slope dB/oct
    h1: float = 2.0           # extra dB on the fundamental (soft / breathy)
    breath: float = -21.0     # breath noise dB re voiced
    vib_rate: float = 5.3
    vib_depth: float = 0.28   # semitones peak
    vib_delay: float = 0.28
    vib_ramp: float = 0.4
    drift: float = 0.05
    jitter: float = 0.022
    shimmer: float = 0.25
    detune: float = 0.0       # cents
    fscale: float = 1.0
    bscale: float = 1.3
    port: float = 0.075       # glide time (s) to ~90%
    scoop: float = 0.4        # semitones below at phrase starts
    attack: float = 0.1
    release: float = 0.25
    fcap: float = 9000.0
    gap: float = 0.09
    inhale: float = -99.0     # dB re phrase level (lead singers only)
    timing: float = 0.0       # humanize timing std (s)
    ring: float = 1.0         # extra F3-F5 bandwidth (>1 = less 'ring')
    seed: int = 0


def lp_noise(n, fc, rng, cr=CR):
    pad = int(2 * cr / max(fc, 0.05)) + 8
    w = rng.standard_normal(n + pad)
    b, a = signal.butter(2, min(0.99, fc / (cr / 2)))
    y = signal.lfilter(b, a, w)[pad:]
    return y / (np.std(y) + 1e-9)


def smooth1(x, tc, cr=CR):
    a = np.exp(-1.0 / (tc * cr))
    zi = signal.lfilter_zi([1 - a], [1, -a]) * x[0]
    y, _ = signal.lfilter([1 - a], [1, -a], x, zi=zi)
    return y


def ramp(a):
    a = np.asarray(a, dtype=np.float32)
    return (a[:-1, None] + (a[1:] - a[:-1])[:, None] * RAMP[None, :]).reshape(-1)


def _split_phrases(notes, gap):
    notes = sorted(notes, key=lambda n: n['t'])
    out, cur = [], []
    for n in notes:
        if cur and (n['t'] - (cur[-1]['t'] + cur[-1]['d']) > gap or n.get('brk')):
            out.append(cur)
            cur = []
        cur.append(n)
    if cur:
        out.append(cur)
    return out


def render(notes, V):
    """Render one singer.  Returns list of (t_start_seconds, mono float32 array)."""
    rng = np.random.default_rng(V.seed)
    if V.timing > 0:
        off = rng.normal(0, V.timing * 0.6)
        notes = [dict(n, t=n['t'] + off + rng.normal(0, V.timing * 0.5)) for n in notes]
    out = []
    phrases = _split_phrases(notes, V.gap)
    prev_end = -99.0
    for ph in phrases:
        rest_before = ph[0]['t'] - prev_end
        out.append(_render_phrase(ph, V, rng, rest_before))
        prev_end = ph[-1]['t'] + ph[-1]['d']
    return out


def _render_phrase(notes, V, rng, rest_before):
    first, last = notes[0], notes[-1]
    on0 = first.get('on')
    pre0 = CONS[on0]['pre'] if on0 else 0.0
    ts0 = first['t'] - pre0                      # first sound
    use_inhale = V.inhale > -60 and rest_before > 0.7
    t0 = ts0 - (0.62 if use_inhale else 0.08)
    t_end = last['t'] + last['d']
    t1 = t_end + V.release * 4.5 + 0.05
    nf = int(np.ceil((t1 - t0) * CR)) + 2
    tf = t0 + np.arange(nf) / CR
    dt = 1.0 / CR

    def fi(t):
        return int(np.clip(round((t - t0) * CR), 0, nf - 1))

    # ---------------- pitch
    ptgt = np.full(nf, float(first['p']))
    glide = np.full(nf, V.port)
    for i, n in enumerate(notes):
        a = fi(n['t'] - 0.022)
        ptgt[a:] = n['p']
        g = V.port
        if i > 0:
            g = min(g, 0.45 * min(n['d'], notes[i - 1]['d']))
            if n.get('sc'):                       # scooped attack inside a phrase
                b = fi(n['t'] + 0.03)
                ptgt[a:b] = n['p'] - V.scoop * 0.8
        glide[a:] = max(g, 0.018)
    wn = 3.9 / glide
    zeta = 0.78
    x = float(first['p']) - (V.scoop if not first.get('nosc') else 0.0)
    v = 0.0
    psm = np.empty(nf)
    for i in range(nf):
        w = wn[i]
        acc = w * w * (ptgt[i] - x) - 2 * zeta * w * v
        v += acc * dt
        x += v * dt
        psm[i] = x

    # vibrato with delayed onset per note
    venv = np.zeros(nf)
    for i, n in enumerate(notes):
        a = fi(n['t'])
        b = fi(notes[i + 1]['t']) if i + 1 < len(notes) else nf
        tau = (tf[a:b] - n['t'] - V.vib_delay) / V.vib_ramp
        e = np.clip(tau, 0, 1)
        venv[a:b] = e * e * (3 - 2 * e) * n.get('vib', 1.0)
    venv = smooth1(venv, 0.07)
    rate = V.vib_rate * (1 + 0.045 * lp_noise(nf, 0.5, rng))
    vph = np.cumsum(rate) * TAU / CR + rng.uniform(0, TAU)
    depth = V.vib_depth * (1 + 0.15 * lp_noise(nf, 0.4, rng))
    pitch = (psm + venv * depth * np.sin(vph) + V.drift * lp_noise(nf, 0.45, rng)
             + V.jitter * lp_noise(nf, 22.0, rng) + V.detune / 100.0)
    f0 = midi_hz(pitch)

    # ---------------- phoneme segments, levels
    segs = []
    noise_boost = np.zeros(nf)
    bursts = []
    for i, n in enumerate(notes):
        ts = n['t']
        te = notes[i + 1]['t'] if i + 1 < len(notes) else t1
        vow = n.get('ph', 'oo')
        on = n.get('on')
        cs = ts
        if on:
            c = CONS[on]
            segs.append((ts - c['pre'], ts + c['post'], on, c['db']))
            cs = ts + c['post']
            if on in ('d', 'b'):
                bursts.append((ts - 0.004, on))
            if on == 'h':
                noise_boost[fi(ts - c['pre']):fi(ts + 0.02)] = 12.0
        ve = te
        if i + 1 < len(notes) and notes[i + 1].get('on'):
            ve = te - CONS[notes[i + 1]['on']]['pre']
        coda = n.get('coda')
        if coda:
            nend = min(ve, n['t'] + n['d'])
            cl = min(0.13, 0.4 * max(0.02, nend - cs))
            segs.append((cs, nend - cl, vow, 0.0))
            segs.append((nend - cl, ve, coda, CODA_DB[coda]))
        else:
            segs.append((cs, ve, vow, 0.0))
    kinds = []
    seg_idx = np.zeros(nf, dtype=int)
    seg_db = np.zeros(nf)
    lut = {}
    for k, (a_, b_, p_, db_) in enumerate(segs):
        if p_ not in lut:
            lut[p_] = len(kinds)
            kinds.append(p_)
        ia, ib = fi(a_), fi(b_)
        if k == 0:
            ia = 0
        if k == len(segs) - 1:
            ib = nf
        seg_idx[ia:ib] = lut[p_]
        seg_db[ia:ib] = db_
    # inhale shape (uses an open "ah/h" tract)
    if use_inhale:
        if 'h' not in lut:
            lut['h'] = len(kinds)
            kinds.append('h')
        ia, ib = fi(ts0 - 0.55), fi(ts0 - 0.1)
        seg_idx[:ib] = lut['h']

    PH = [phoneme(V.kind, p) for p in kinds]
    Ftab = np.array([p[0] for p in PH])          # (np, 5)
    Btab = np.array([p[1] for p in PH])
    ntab = np.array([p[2] for p in PH])
    ztab = np.array([p[3] for p in PH])
    ldtab = np.array([p[4] for p in PH])
    tcf = 0.02
    nform = Ftab.shape[1]
    logF = np.stack([smooth1(np.log(Ftab[seg_idx, j] * V.fscale), tcf) for j in range(nform)])
    bmul = np.array([1.0, 1.0, V.ring, V.ring, V.ring])[:nform]
    logB = np.stack([smooth1(np.log(Btab[seg_idx, j] * V.bscale * bmul[j]), tcf) for j in range(nform)])
    F = np.exp(logF)
    B = np.exp(logB)
    nas = np.clip(smooth1(ntab[seg_idx], tcf), 0, 1)
    Fz = np.exp(smooth1(np.log(ztab[seg_idx]), tcf))
    Fp = np.full(nf, 280.0 * KSCALE[V.kind] * V.fscale)
    loud = smooth1(ldtab[seg_idx], tcf)

    # note dynamics
    lvl = np.full(nf, -90.0)
    for i, n in enumerate(notes):
        a = fi(n['t'] - (CONS[n['on']]['pre'] if n.get('on') else 0.0))
        b = fi(notes[i + 1]['t']) if i + 1 < len(notes) else nf
        L = 20 * np.log10(max(n.get('v', 0.8), 1e-3))
        seg = np.full(b - a, L)
        if n['d'] > 0.7:                          # messa di voce on long notes
            u = np.clip((tf[a:b] - n['t']) / n['d'], 0, 1)
            seg += n.get('swell', 1.6) * np.sin(np.pi * np.clip(u * 1.15, 0, 1)) - 0.8 * u
        lvl[a:b] = seg
        if i == 0:
            lvl[:a] = L
    # legato re-articulation dips
    for i in range(1, len(notes)):
        n = notes[i]
        if n.get('on'):
            continue
        same = abs(n['p'] - notes[i - 1]['p']) < 0.01
        depth_db = 10.0 if same else (n.get('art', 1.6))
        sig = 0.022 if same else 0.018
        lvl -= depth_db * np.exp(-0.5 * ((tf - n['t'] + 0.006) / sig) ** 2)
    lvl += seg_db + loud + V.shimmer * lp_noise(nf, 18.0, rng)
    amp = smooth1(10 ** (lvl / 20), 0.011)
    # phrase envelope: attack and release
    att = V.attack if not on0 else min(V.attack, 0.035)
    u = np.clip((tf - ts0) / att, 0, 1)
    env = u * u * (3 - 2 * u)
    rel = np.where(tf > t_end, np.exp(-(tf - t_end) / V.release), 1.0)
    env *= rel
    env[-12:] *= np.linspace(1, 0, 12)
    amp = amp * env

    # ---------------- voiced: additive harmonics
    nsamp = (nf - 1) * HOP
    f0a = ramp(f0).astype(np.float64)
    theta = np.mod(np.cumsum(f0a) * (TAU / SR) + rng.uniform(0, TAU), TAU).astype(np.float32)
    fcap = min(V.fcap, 0.46 * SR)
    K = int(fcap / max(f0.min(), 30.0))
    K = max(1, min(K, 160))
    ks = np.arange(1, K + 1, dtype=np.float64)[:, None]
    fk = ks * f0[None, :]                          # (K, nf)
    mag, phs = _tract_K(fk, F, B, nas, Fz, Fp)
    hgrid = hpc_curve(KSCALE[V.kind] * V.fscale)
    mag = mag * np.interp(fk, HPC_F, hgrid)
    src = ks ** (V.tilt / 6.02)
    src[0] *= 10 ** (V.h1 / 20)
    taper = np.clip((fcap - fk) / (0.25 * fcap), 0, 1)
    mag = mag * src * taper ** 2
    pw = np.sqrt(np.sum(mag * mag, axis=0)) + 1e-12
    mag = (mag / pw[None, :]) * amp[None, :]
    mmax = mag.max()
    y = np.zeros(nsamp, dtype=np.float32)
    for k in range(K):
        mk = mag[k]
        if mk.max() < 2e-4 * mmax:
            continue
        y += ramp(mk) * np.sin(np.float32(k + 1) * theta + ramp(phs[k]))

    # ---------------- breath / aspiration noise (STFT-shaped by the same tract)
    nl = 10 ** (V.breath / 20) * amp * 10 ** (noise_boost / 20)
    if use_inhale:
        ia, ib = fi(ts0 - 0.55), fi(ts0 - 0.1)
        w = np.zeros(nf)
        if ib > ia + 4:
            u = np.linspace(0, 1, ib - ia)
            w[ia:ib] = np.sin(np.pi * u) ** 1.5 * (0.6 + 0.4 * u)
        ref = 10 ** (20 * np.log10(max(first.get('v', 0.8), 1e-3)) / 20)
        nl = nl + w * ref * 10 ** (V.inhale / 20)
    if nl.max() > 1e-5:
        g = 0.35 + 0.65 * (0.5 + 0.5 * np.cos(theta)) ** 2     # pitch-synchronous breath
        y += _shaped_noise(nsamp, nl, F, B, nas, Fz, Fp, rng, hgrid, g)

    # consonant bursts
    for (tb, kind) in bursts:
        i0 = int((tb - t0) * SR)
        n = int(0.008 * SR)
        if i0 < 0 or i0 + n >= nsamp:
            continue
        z = rng.standard_normal(n)
        if kind == 'd':
            sos = signal.butter(2, [1800, 5500], 'bandpass', fs=SR, output='sos')
            g = 0.055
        else:
            sos = signal.butter(2, 1400, 'lowpass', fs=SR, output='sos')
            g = 0.05
        z = signal.sosfilt(sos, z) * np.exp(-np.arange(n) / (0.0018 * SR))
        lev = amp[min(nf - 1, fi(tb + 0.05))] + 1e-6
        y[i0:i0 + n] += (z * g * lev * 3).astype(np.float32)
    return t0, y


def _tract_K(fk, F, B, nas, Fz, Fp):
    mag = np.ones_like(fk)
    ph = np.zeros_like(fk)
    f2 = fk * fk
    for i in range(F.shape[0]):
        Fi2 = (F[i] * F[i])[None, :]
        re_ = Fi2 - f2
        im = fk * B[i][None, :]
        mag *= Fi2 / np.sqrt(re_ * re_ + im * im)
        ph -= np.arctan2(im, re_)
    Fp_ = np.exp(np.log(420.0) * (1 - nas) + np.log(Fp) * nas)[None, :]
    Fz_ = np.exp(np.log(420.0) * (1 - nas) + np.log(Fz) * nas)[None, :]
    rp, ip = Fp_ * Fp_ - f2, fk * 110.0
    rz, iz = Fz_ * Fz_ - f2, fk * 140.0
    mag *= (Fp_ * Fp_ / np.sqrt(rp * rp + ip * ip)) * (np.sqrt(rz * rz + iz * iz) / (Fz_ * Fz_))
    ph += -np.arctan2(ip, rp) + np.arctan2(iz, rz)
    return mag, ph


def _shaped_noise(nsamp, level, F, B, nas, Fz, Fp, rng, hgrid=None, gmod=None):
    """White noise shaped per control frame by the tract (own STFT: hop = HOP, frame j centred on
    control frame j)."""
    nper = 512
    nf = F.shape[1]
    z = rng.standard_normal(nf * HOP + nper).astype(np.float32)
    if gmod is not None:
        m = min(len(gmod), len(z) - nper // 2)
        z[nper // 2:nper // 2 + m] *= gmod[:m]
    win = np.hanning(nper + 1)[:-1].astype(np.float32)
    freqs = np.fft.rfftfreq(nper, 1 / SR)
    hp = np.clip((freqs - 300) / 900, 0, 1)[:, None] * (1 + freqs[:, None] / 2500.0) ** -1.0
    if hgrid is not None:
        hp = hp * np.interp(freqs, HPC_F, hgrid)[:, None]
    out = np.zeros(nf * HOP + nper, np.float32)
    CH = 1500
    for c in range(0, nf, CH):
        sl = np.arange(c, min(nf, c + CH))
        idx = sl[:, None] * HOP + np.arange(nper)[None, :]
        fr = z[idx] * win[None, :]
        S = np.fft.rfft(fr, axis=1).T                      # (bins, frames)
        f = np.repeat(freqs[:, None], len(sl), axis=1)
        mag, _ = _tract_K(f, F[:, sl], B[:, sl], nas[sl], Fz[sl], Fp[sl])
        mag = mag * hp
        pw = np.sqrt(np.mean(mag * mag, axis=0)) + 1e-12
        S = S * (mag / pw) * level[sl][None, :]
        y = np.fft.irfft(S.T, n=nper, axis=1).astype(np.float32) * win[None, :]
        np.add.at(out, idx, y) if False else _ola(out, y, sl[0] * HOP)
    out /= 1.5
    return out[nper // 2: nper // 2 + nsamp] * 0.9


def _ola(out, frames, start):
    nper = frames.shape[1]
    for k in range(nper // HOP):
        seg = frames[:, k * HOP:(k + 1) * HOP].reshape(-1)
        a = start + k * HOP
        out[a:a + len(seg)] += seg


# ----------------------------------------------------------------------------------- notation
NAMES = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}


def P(name):
    """'F#4' -> midi, 'Bb3' -> midi. Quarter-tone: 'Eq4' = E half-flat."""
    m = re.fullmatch(r'([A-G])(#|b|q)?(-?\d)', name)
    if not m:
        raise ValueError(name)
    v = NAMES[m.group(1)] + 12 * (int(m.group(3)) + 1)
    acc = m.group(2)
    if acc == '#':
        v += 1
    elif acc == 'b':
        v -= 1
    elif acc == 'q':
        v -= 0.5
    return float(v)


def mel(text, beat0, bpm, ph='oo', v=0.8, on=None, tr=0, **kw):
    """Melody string -> notes.  Token: NOTE:beats[:vowel[:onset]] with optional flags after the
    note name: ^ scoop, ! accent, ~ no vibrato, , softer.  'r:beats' is a rest."""
    spb = 60.0 / bpm
    t = beat0
    out = []
    for tok in text.split():
        parts = tok.split(':')
        nm, d = parts[0], float(parts[1])
        if nm == 'r':
            t += d
            continue
        flags = ''
        while nm and nm[-1] in '^!~,':
            flags += nm[-1]
            nm = nm[:-1]
        n = dict(t=t * spb, d=d * spb, p=P(nm) + tr, v=v, ph=ph)
        n.update(kw)
        if len(parts) > 2 and parts[2]:
            n['ph'] = parts[2]
        if len(parts) > 3 and parts[3]:
            n['on'] = parts[3] if parts[3] != '-' else None
        elif on:
            n['on'] = on
        if len(parts) > 4 and parts[4]:
            n['coda'] = parts[4]
        if '^' in flags:
            n['sc'] = True
        if '!' in flags:
            n['v'] = min(1.0, v * 1.25)
        if ',' in flags:
            n['v'] = v * 0.75
        if '~' in flags:
            n['vib'] = 0.15
        out.append(n)
        t += d
    return out


def chords(prog, beat0, bpm, ph='oo', v=0.6, on=None, tie=True, coda=None, dur=None):
    """prog: list of (beats, 'B T A S' names, optional vowel).  Returns 4 parts (B, T, A, S);
    repeated pitches tie, '-' rests a part."""
    spb = 60.0 / bpm
    parts = [[], [], [], []]
    t = beat0
    for item in prog:
        d, names = item[0], item[1].split()
        vow = item[2] if len(item) > 2 else ph
        for j, nm in enumerate(names):
            if nm in ('-', 'r'):
                continue
            p = P(nm)
            prev = parts[j][-1] if parts[j] else None
            if tie and prev is not None and abs(prev['p'] - p) < 0.01 and abs(prev['t'] + prev['d'] - t * spb) < 1e-6 \
                    and prev['ph'] == vow:
                prev['d'] += d * spb
            else:
                n = dict(t=t * spb, d=(dur if dur else d) * spb, p=p, v=v, ph=vow)
                if on:
                    n['on'] = on
                if coda:
                    n['coda'] = coda
                parts[j].append(n)
        t += d
    return parts


# ----------------------------------------------------------------------------------- track / mix
def pan_gains(p):
    a = (np.clip(p, -1, 1) + 1) * np.pi / 4
    return np.cos(a), np.sin(a)


class Track:
    def __init__(self, length, loop=True, head=2.0, tail=7.0):
        self.loop = loop
        self.L = int(round(length * SR))
        self.H = int(head * SR)
        self.T = int(tail * SR)
        n = self.H + self.L + self.T
        self.dry = np.zeros((2, n), np.float32)
        self.send = np.zeros((2, n), np.float32)

    def add(self, t, x, gain=1.0, pan=0.0, send=0.25, haas=0.0):
        i0 = self.H + int(round(t * SR))
        n = len(x)
        if i0 < 0:
            x = x[-i0:]
            n = len(x)
            i0 = 0
        n = min(n, self.dry.shape[1] - i0)
        if n <= 0:
            return
        x = x[:n] * gain
        gl, gr = pan_gains(pan)
        dl = int(abs(haas) * SR)
        if haas >= 0:
            self.dry[0, i0:i0 + n] += x * gl
            j = i0 + dl
            m = min(n, self.dry.shape[1] - j)
            self.dry[1, j:j + m] += x[:m] * gr
        else:
            self.dry[1, i0:i0 + n] += x * gr
            j = i0 + dl
            m = min(n, self.dry.shape[1] - j)
            self.dry[0, j:j + m] += x[:m] * gl
        self.send[0, i0:i0 + n] += x * gl * send
        self.send[1, i0:i0 + n] += x * gr * send

    def add_voice(self, rendered, gain=1.0, pan=0.0, send=0.25, haas=0.0):
        for (t, y) in rendered:
            self.add(t, y, gain, pan, send, haas)

    def _fold(self, x):
        H, L, T = self.H, self.L, self.T
        if not self.loop:
            return x[:, H:].copy()
        y = x[:, H:H + L].copy()
        y[:, :T] += x[:, H + L:H + L + T]
        y[:, L - H:] += x[:, :H]
        return y

    def mixdown(self, ir, wet=1.0):
        dry = self._fold(self.dry)
        snd = self._fold(self.send)
        mono = 0.5 * (snd[0] + snd[1])
        side = 0.5 * (snd[0] - snd[1])
        wl = signal.fftconvolve(mono, ir[0]) + 0.35 * signal.fftconvolve(side, ir[2])
        wr = signal.fftconvolve(mono, ir[1]) - 0.35 * signal.fftconvolve(side, ir[2])
        n = dry.shape[1]
        if self.loop:
            wl = _fold_circ(wl, n)
            wr = _fold_circ(wr, n)
        else:
            dry = np.pad(dry, ((0, 0), (0, len(wl) - n)))
        return dry + wet * np.stack([wl[:dry.shape[1]], wr[:dry.shape[1]]])


def _fold_circ(x, n):
    y = np.zeros(n)
    for s in range(0, len(x), n):
        seg = x[s:s + n]
        y[:len(seg)] += seg
    return y


def make_ir(rt=(2.4, 2.1, 1.3, 0.7), length=3.8, predelay=0.024, seed=3, er=0.35):
    """Stereo hall impulse response (L, R, side) with frequency-dependent decay and early taps."""
    rng = np.random.default_rng(seed)
    n = int(length * SR)
    nper = 1024
    irs = []
    for ch in range(3):
        z = rng.standard_normal(n)
        f, t, Z = signal.stft(z, fs=SR, nperseg=nper, noverlap=nper * 3 // 4)
        rt_f = np.interp(f, [0, 250, 1000, 4000, 9000, 22050], [rt[0], rt[0], rt[1], rt[2], rt[3], rt[3] * 0.6])
        Z *= np.exp(-6.91 * t[None, :] / rt_f[:, None])
        _, x = signal.istft(Z, fs=SR, nperseg=nper, noverlap=nper * 3 // 4)
        x = x[:n]
        tt = np.arange(n) / SR
        x *= (1 - np.exp(-tt / 0.035))              # diffuse build-up
        # early reflections
        for k in range(14):
            d = rng.uniform(0.006, 0.075)
            g = er * rng.uniform(0.3, 1.0) * np.exp(-d / 0.05) * (1 if rng.random() > 0.3 else -1)
            i = int(d * SR)
            x[i] += g * 6.0
        x = np.concatenate([np.zeros(int(predelay * SR)), x])
        b, a = signal.butter(1, 9000, 'lowpass', fs=SR)
        x = signal.lfilter(b, a, x)
        irs.append(x / np.sqrt(np.sum(x * x)))
    return irs


# ----------------------------------------------------------------------------------- master
def k_weight(x):
    G, f0, Q = 3.999843853973347, 1681.974450955533, 0.7071752369554196
    K = np.tan(np.pi * f0 / SR)
    Vh, Vb = 10 ** (G / 20), (10 ** (G / 20)) ** 0.4996667741545416
    a0 = 1 + K / Q + K * K
    b = [(Vh + Vb * K / Q + K * K) / a0, 2 * (K * K - Vh) / a0, (Vh - Vb * K / Q + K * K) / a0]
    a = [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]
    y = signal.lfilter(b, a, x, axis=-1)
    f0, Q = 38.13547087602444, 0.5003270373238773
    K = np.tan(np.pi * f0 / SR)
    a = [1, 2 * (K * K - 1) / (1 + K / Q + K * K), (1 - K / Q + K * K) / (1 + K / Q + K * K)]
    return signal.lfilter([1, -2, 1], a, y, axis=-1)


def lufs(x):
    y = k_weight(x)
    blk, hop = int(0.4 * SR), int(0.1 * SR)
    pw = []
    for s in range(0, y.shape[1] - blk, hop):
        pw.append(np.sum(np.mean(y[:, s:s + blk] ** 2, axis=1)))
    pw = np.array(pw)
    ld = -0.691 + 10 * np.log10(pw + 1e-12)
    g = pw[ld > -70]
    if len(g) == 0:
        return -70.0
    rel = -0.691 + 10 * np.log10(np.mean(g)) - 10
    g2 = pw[(ld > -70) & (ld > rel)]
    return -0.691 + 10 * np.log10(np.mean(g2))


def master(x, target=-16.5, loop=True, ceiling_db=-1.2, warmth=True):
    n = x.shape[1]
    y = np.concatenate([x, x], axis=1) if loop else x.copy()
    sos = signal.butter(2, 45, 'highpass', fs=SR, output='sos')
    y = signal.sosfilt(sos, y, axis=1)
    if warmth:
        # soften the top a touch and add a tiny low-mid body
        b, a = signal.butter(1, 11000, 'lowpass', fs=SR)
        y = 0.75 * y + 0.25 * signal.lfilter(b, a, y, axis=1)
    # gentle bus compressor (stereo-linked RMS)
    rms = np.sqrt(smooth_env(np.mean(y * y, axis=0), 0.06) + 1e-12)
    lvl = 20 * np.log10(rms)
    ref = np.percentile(lvl[lvl > -60], 90) if np.any(lvl > -60) else -20
    thr = ref - 4.0
    over = np.maximum(lvl - thr, 0)
    gdb = -over * (1 - 1 / 1.7)
    gdb = smooth_env(gdb, 0.18)
    y = y * 10 ** (gdb / 20)
    seg = y[:, n:] if loop else y
    gain = 10 ** ((target - lufs(seg)) / 20)
    y *= gain
    y = limiter(y, ceiling_db)
    out = y[:, n:] if loop else y
    return out.astype(np.float32)


def smooth_env(x, tc):
    a = np.exp(-1.0 / (tc * SR))
    zi = signal.lfilter_zi([1 - a], [1, -a]) * x[0]
    y, _ = signal.lfilter([1 - a], [1, -a], x, zi=zi)
    return y


def limiter(y, ceiling_db=-1.2, look=0.006, hold=0.03):
    """Look-ahead brickwall: min-filtered gain, Hann-smoothed so it never clicks."""
    c = 10 ** (ceiling_db / 20)
    pk = np.max(np.abs(y), axis=0)
    g = np.minimum(1.0, c / (pk + 1e-9))
    w = int(hold * SR)
    g = minimum_filter1d(g, 2 * w + 1)
    win = np.hanning(2 * w + 3)[1:-1]
    win /= win.sum()
    g = signal.fftconvolve(g, win, mode='same')
    g = np.minimum(g, 1.0)
    return y * g[None, :]


def save_wav(path, x):
    import wave
    x = np.clip(x, -1, 1)
    with wave.open(path, 'wb') as w:
        w.setnchannels(x.shape[0])
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x.T * 32767).astype('<i2').tobytes())


def to_ogg(wav, ogg, q=6):
    subprocess.run(['ffmpeg', '-y', '-hide_banner', '-loglevel', 'error', '-i', wav, '-c:a', 'libvorbis',
                    '-q:a', str(q), ogg], check=True)

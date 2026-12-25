"""Cut one-shots out of the AVP recordings (CC BY 4.0): for a participant and a sound, the cleanest takes."""
import glob, csv, sys, os
import numpy as np, scipy.io.wavfile as wf, warnings
warnings.simplefilter('ignore')
ROOT = '/home/claude/dl/avp/AVP_Dataset'
SR = 44100

def load(p):
    sr, x = wf.read(p); x = x.astype(np.float32) / 32768.0
    return x if x.ndim == 1 else x.mean(axis=1)

def takes(pid, cls, mode='Personal', n=5, maxlen=0.42):
    w = glob.glob(f'{ROOT}/{mode}/Participant_{pid}/*_{cls}_{mode}.wav')[0]
    c = glob.glob(f'{ROOT}/{mode}/Participant_{pid}/*_{cls}_{mode}.csv')[0]
    x = load(w); on = [float(r[0]) for r in csv.reader(open(c, encoding='utf-8')) if r]
    out = []
    for i, t in enumerate(on):
        nxt = on[i + 1] if i + 1 < len(on) else t + maxlen
        a = int(t * SR) - 220; b = int(min(nxt - 0.01, t + maxlen) * SR)
        if a < 0 or b - a < 2500: continue
        s = x[a:b].copy()
        s -= s.mean()
        out.append(s)
    if not out: return []
    rms = np.array([np.sqrt((s ** 2).mean()) for s in out]); ln = np.array([len(s) for s in out])
    med = np.median(rms); ok = [i for i in range(len(out)) if 0.6 * med < rms[i] < 1.8 * med and ln[i] >= np.median(ln) * 0.7]
    ok = sorted(ok, key=lambda i: abs(rms[i] - med))[:n]
    res = []
    for i in ok:
        s = out[i]
        e = np.abs(s); pk = e.max()
        # trim the tail where it falls under -40 dB for good
        idx = np.where(e > pk * 0.01)[0]; s = s[:min(len(s), idx[-1] + 1500)]
        f = min(len(s) // 3, int(0.03 * SR)); s[-f:] *= np.linspace(1, 0, f) ** 2
        s[:120] *= np.linspace(0, 1, 120)
        res.append((s / pk * 0.9).astype(np.float32))
    return res

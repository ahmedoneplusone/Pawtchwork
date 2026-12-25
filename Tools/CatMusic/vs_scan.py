"""Find the sung notes in VocalSet files (CC BY 4.0): track pitch, cut where it settles on a semitone."""
import glob, sys, os, pickle, warnings
import numpy as np, scipy.io.wavfile as wf
from scipy import signal
warnings.simplefilter('ignore')
SR = 44100
def load(p):
    sr, x = wf.read(p)
    x = x.astype(np.float32) / (32768.0 if x.dtype == np.int16 else 1.0)
    if x.ndim > 1: x = x.mean(axis=1)
    if sr != SR: x = signal.resample_poly(x, SR, sr)
    return x
def pitch_track(x, hop=441, win=2048, fmin=70, fmax=700):
    n = (len(x) - win) // hop
    f0 = np.zeros(n); conf = np.zeros(n); rms = np.zeros(n)
    w = np.hanning(win); lo = int(SR / fmax); hi = int(SR / fmin)
    for i in range(n):
        s = x[i * hop:i * hop + win] * w
        rms[i] = np.sqrt((s ** 2).mean())
        if rms[i] < 1e-3: continue
        X = np.fft.rfft(s, 2 * win); ac = np.fft.irfft(np.abs(X) ** 2)[:hi + 2]
        ac /= ac[0] + 1e-12
        k = lo + int(np.argmax(ac[lo:hi])); 
        # prefer the shortest lag that is nearly as good (octave errors)
        best = ac[k]
        for d in (2, 3):
            kk = int(round(k / d))
            if kk >= lo and ac[kk - 1:kk + 2].max() > 0.9 * best: k = kk - 1 + int(np.argmax(ac[kk - 1:kk + 2])); break
        if 1 <= k < hi:
            a, b, c = ac[k - 1], ac[k], ac[k + 1]; dd = 0.5 * (a - c) / (a - 2 * b + c + 1e-12)
            f0[i] = SR / (k + dd); conf[i] = ac[k]
    return f0, conf, rms
def notes(x, hop=441):
    f0, conf, rms = pitch_track(x, hop)
    ok = (conf > 0.75) & (rms > 0.15 * rms.max())
    m = np.where(ok, 69 + 12 * np.log2(np.maximum(f0, 1) / 440.0), np.nan)
    out = []; i = 0; n = len(m)
    while i < n:
        if np.isnan(m[i]): i += 1; continue
        j = i; ref = m[i]
        while j + 1 < n and not np.isnan(m[j + 1]) and abs(m[j + 1] - np.nanmedian(m[i:j + 1])) < 0.6: j += 1
        if j - i >= 8:           # at least 90 ms
            seg = m[i:j + 1]; med = float(np.nanmedian(seg))
            out.append(dict(a=i * hop, b=(j + 1) * hop + 1024, midi=med, dev=float(np.nanstd(seg)), rms=float(rms[i:j + 1].mean())))
        i = j + 1
    return out
if __name__ == '__main__':
    bank = {}
    for p in sorted(glob.glob('/home/claude/dl/vocalset/FULL/male*/*/*/*.wav')):
        parts = p.split('/'); singer, ctx, tech = parts[-4], parts[-3], parts[-2]
        if tech == 'lip_trill': continue
        vowel = os.path.basename(p)[:-4].split('_')[-1]
        if vowel not in 'aeiou': continue
        x = load(p); ns = notes(x)
        for q in ns: q.update(file=p, singer=singer, tech=tech, ctx=ctx, vowel=vowel)
        bank.setdefault(singer, []).extend(ns)
    pickle.dump(bank, open('vs_bank.pkl', 'wb'))
    for s in sorted(bank, key=lambda z: int(z[4:])):
        ms = np.array([q['midi'] for q in bank[s]]); ln = np.array([(q['b'] - q['a']) / SR for q in bank[s]])
        print(s, len(ms), 'range %.0f-%.0f' % (ms.min(), ms.max()), 'median %.0f' % np.median(ms), 'len med %.2f' % np.median(ln), 'dev %.2f' % np.median([q['dev'] for q in bank[s]]))

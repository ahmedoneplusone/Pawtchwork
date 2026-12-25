"""Fit the owner's six cat tracks to the game: trim the dead air at the end, remove rumble, tame harsh treble a
little, and set the loudness for where each one plays."""
import sys, subprocess, warnings, os
import numpy as np, librosa, scipy.io.wavfile as w
from scipy import signal
warnings.simplefilter('ignore')
from vox import lufs, save_wav
SR = 44100
def shelf(x, f, db):
    """high shelf: add (or remove) the part above f"""
    hp = signal.sosfilt(signal.butter(1, f, 'highpass', fs=SR, output='sos'), x, axis=1)
    return x + (10 ** (db / 20) - 1) * hp
def limit(x, ceil=0.89):
    pk = np.abs(x).max()
    if pk <= ceil: return x
    k = 0.7 * ceil                       # leave the body alone, round off only the tops
    y = x.copy(); a = np.abs(x) > k
    y[a] = np.sign(x[a]) * (k + (ceil - k) * np.tanh((np.abs(x[a]) - k) / (ceil - k)))
    return y
def fit(src, out, target, treble=0.0):
    sr, x = w.read(src); x = x.astype(np.float32).T / 32768.0
    m = x.mean(axis=0)
    # Keep the whole piece, its own ending included: it plays through, breathes for a moment, and starts again.
    # (Cutting it to loop mid-phrase would need an ear to place the cut; the natural ending is the safe join.)
    hop = SR // 20; rms = np.array([np.sqrt((m[i:i + hop] ** 2).mean()) for i in range(0, len(m) - hop, hop)])
    alive = np.where(rms > rms.max() * 10 ** (-46 / 20))[0]
    end = min(len(m), (alive[-1] + 1) * hop + int(0.7 * SR))       # the last audible moment, plus a short breath
    loop = x[:, :end].copy()
    f = int(0.25 * SR); loop[:, -f:] *= np.linspace(1, 0, f); loop[:, :400] *= np.linspace(0, 1, 400)
    y22 = librosa.resample(m, orig_sr=SR, target_sr=22050)
    tempo = float(np.atleast_1d(librosa.beat.beat_track(y=y22, sr=22050)[0])[0])
    loop = signal.sosfilt(signal.butter(2, 45, 'highpass', fs=SR, output='sos'), loop, axis=1)
    if treble: loop = shelf(loop, 6500, treble)
    g = 10 ** ((target - lufs(loop)) / 20); loop = limit(loop * g)
    save_wav(out + '.wav', loop.astype(np.float32))
    subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-i', out + '.wav', '-c:a', 'libvorbis', '-q:a', '6', out + '.ogg'], check=True)
    L = loop.shape[1]
    print('%-12s about %.0f bpm | kept %.1f of %.1f s | lufs %.1f peak %.2f' % (os.path.basename(out), tempo, L / SR, len(m) / SR, lufs(loop), np.abs(loop).max()))
if __name__ == '__main__':
    O = 'own_out'; os.makedirs(O, exist_ok=True); S = '/home/claude/own/s%d.wav'
    #   source                       game slot              loudness  treble
    fit(S % 5, O + '/menu',          -18.0, -2.5)     # More Cats Remix       -> title screen
    fit(S % 3, O + '/morning',       -18.0, -1.5)     # Sunrise Stretch       -> morning levels
    fit(S % 4, O + '/morning_2',     -18.0, -1.5)     # Breakfast Bounce      -> morning levels, alternates
    fit(S % 6, O + '/afternoon',     -18.5, -1.0)     # Cozy Hums Remix       -> afternoon levels
    fit(S % 1, O + '/night',         -21.0, -3.0)     # Midnight Windowsill   -> night levels
    fit(S % 2, O + '/night_2',       -21.0, -3.0)     # Sleepy Lullaby        -> night levels, alternates

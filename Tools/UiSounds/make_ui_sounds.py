# Meowsaic UI sounds: soft kalimba taps, cushion "pomf"s and little chimes, made from scratch (no samples).
# Writes 44.1 kHz 16-bit mono WAVs to out/ and a preview mp3 with every sound in a row.
import numpy as np, soundfile as sf, os, subprocess

SR = 44100
rng = np.random.default_rng(7)
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'out')
os.makedirs(OUT, exist_ok=True)


def t_(dur):
    return np.arange(int(SR * dur)) / SR


def fade(y, ms=18.0):
    k = min(len(y), int(SR * ms / 1000))
    y = y.copy(); y[-k:] *= 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, k))
    return y


def note(f, dur=0.5, decay=0.16, bright=1.0, click=0.12, glide=0.025):
    """a kalimba-like tine: fundamental + soft octave + the tine's inharmonic partials, a tiny attack tick"""
    t = t_(dur)
    # a quick pitch settle at the onset makes it sound plucked rather than electronic
    fm = f * (1 + glide * np.exp(-t / 0.012))
    ph = 2 * np.pi * np.cumsum(fm) / SR
    y = np.sin(ph) * np.exp(-t / decay)
    y += 0.18 * np.sin(2 * ph + 0.3) * np.exp(-t / (decay * 0.55))
    y += 0.22 * bright * np.sin(5.4 * ph + 1.1) * np.exp(-t / (decay * 0.18))
    y += 0.07 * bright * np.sin(12.1 * ph + 0.4) * np.exp(-t / (decay * 0.07))
    att = np.minimum(1, t / 0.0025)
    y *= att
    if click > 0:
        n = rng.standard_normal(len(t)) * np.exp(-t / 0.0018)
        n = np.convolve(n, [1, -0.85], 'same')          # high-passed tick
        y += click * n
    return fade(y)


def pomf(dur=0.12, level=0.5, low=110.0):
    """a soft cushion press: muffled noise puff and a small low thump"""
    t = t_(dur)
    n = rng.standard_normal(len(t))
    # one-pole low-pass, run twice for a soft, felt-like puff
    a = np.exp(-2 * np.pi * 650 / SR)
    for _ in range(2):
        z = np.zeros_like(n); acc = 0.0
        for i in range(len(n)):
            acc = (1 - a) * n[i] + a * acc; z[i] = acc
        n = z
    n /= (np.abs(n).max() + 1e-9)
    env = np.minimum(1, t / 0.004) * np.exp(-t / 0.035)
    th = np.sin(2 * np.pi * np.cumsum(low * (1 + 0.6 * np.exp(-t / 0.02))) / SR) * np.exp(-t / 0.045)
    return fade(level * (0.55 * n * env + 0.7 * th * np.minimum(1, t / 0.003)), 30)


def whoosh(dur=0.26, f0=500, f1=2600, level=0.25):
    t = t_(dur)
    n = rng.standard_normal(len(t))
    fc = f0 * (f1 / f0) ** (t / dur)
    y = np.zeros_like(n); s1 = s2 = 0.0
    for i in range(len(n)):                               # a simple resonant band-pass that sweeps up
        g = 2 * np.sin(np.pi * fc[i] / SR); q = 0.35
        s1 += g * (n[i] - s2 - q * s1); s2 += g * s1; y[i] = s1
    y /= (np.abs(y).max() + 1e-9)
    env = np.sin(np.pi * np.minimum(1, t / dur)) ** 1.6
    return fade(level * y * env)


def mix(*parts):
    n = max(len(p[1]) + int(p[0] * SR) for p in parts)
    y = np.zeros(n)
    for off, s in parts:
        i = int(off * SR); y[i:i + len(s)] += s
    return y


def fin(y, peak=0.8, tail=0.03):
    y = np.concatenate([y, np.zeros(int(SR * tail))])
    k = int(SR * 0.01)
    y[-k:] *= np.linspace(1, 0, k)
    return y * (peak / (np.abs(y).max() + 1e-9))


def save(name, y, peak=0.8):
    sf.write(os.path.join(OUT, name + '.wav'), fin(y, peak), SR, subtype='PCM_16')
    return fin(y, peak)


def hz(semis_from_c5):
    return 523.25 * 2 ** (semis_from_c5 / 12)


sounds = []
# taps: a soft cushion press under a little kalimba note (pentatonic, so any mix of taps sounds nice)
for i, s in enumerate([7, 9, 12, 14]):                   # G5 A5 C6 D6
    sounds.append(('ui_tap_%02d' % (i + 1), save('ui_tap_%02d' % (i + 1), mix((0, pomf(0.11, 0.42)), (0.004, 0.7 * note(hz(s), 0.32, 0.075, 0.8, 0.06))), 0.62)))
# back / close: a lower, falling pair
sounds.append(('ui_back_01', save('ui_back_01', mix((0, pomf(0.11, 0.45, 95)), (0.0, 0.62 * note(hz(4), 0.3, 0.07, 0.7, 0.05)), (0.06, 0.55 * note(hz(0), 0.34, 0.09, 0.6, 0.03))), 0.6)))
# go (Play, Next level, Resume): a bright rising pair
sounds.append(('ui_go_01', save('ui_go_01', mix((0, pomf(0.11, 0.45)), (0.0, 0.7 * note(hz(7), 0.3, 0.08, 0.9, 0.06)), (0.075, 0.75 * note(hz(12), 0.5, 0.15, 1.0, 0.05)), (0.15, 0.5 * note(hz(16), 0.5, 0.16, 1.0, 0.03))), 0.68)))
# a panel opens: a soft swish and a rising pair; and closes: the pair falls
sounds.append(('ui_open_01', save('ui_open_01', mix((0, whoosh(0.22, 450, 2200, 0.35)), (0.05, 0.6 * note(hz(0), 0.3, 0.09, 0.8, 0.04)), (0.11, 0.62 * note(hz(7), 0.42, 0.12, 0.9, 0.04))), 0.55)))
sounds.append(('ui_close_01', save('ui_close_01', mix((0, whoosh(0.18, 2000, 500, 0.3)), (0.02, 0.55 * note(hz(7), 0.28, 0.08, 0.8, 0.04)), (0.08, 0.5 * note(hz(0), 0.34, 0.1, 0.7, 0.03))), 0.5)))
# toggles
sounds.append(('toggle_on', save('toggle_on', mix((0, pomf(0.1, 0.4)), (0.0, 0.6 * note(hz(4), 0.25, 0.07, 0.8, 0.05)), (0.055, 0.66 * note(hz(9), 0.36, 0.1, 0.9, 0.04))), 0.62)))
sounds.append(('toggle_off', save('toggle_off', mix((0, pomf(0.1, 0.42, 95)), (0.0, 0.55 * note(hz(9), 0.25, 0.06, 0.7, 0.05)), (0.055, 0.55 * note(hz(4), 0.32, 0.08, 0.6, 0.03))), 0.58)))
# talk blips for the cat's speech bubble (tiny, high, very short)
for i, s in enumerate([12, 14, 16, 19, 21, 24]):
    sounds.append(('ui_blip_%02d' % (i + 1), save('ui_blip_%02d' % (i + 1), 0.6 * note(hz(s), 0.09, 0.028, 0.5, 0.0, 0.06), 0.42)))
# paw stamps on the win card: a firm cushion stamp and a ringing chime, higher for each paw
for i, s in enumerate([12, 16, 19]):
    ch = mix((0, note(hz(s), 1.0, 0.32, 1.1, 0.04)), (0, 0.45 * note(hz(s + 12), 0.8, 0.22, 0.8, 0.0)))
    sounds.append(('ui_stamp_%02d' % (i + 1), save('ui_stamp_%02d' % (i + 1), mix((0, pomf(0.14, 0.75, 85)), (0.01, 0.6 * ch)), 0.75)))
# a gentle "no": a muted low wooden bonk
sounds.append(('ui_bonk_01', save('ui_bonk_01', mix((0, pomf(0.12, 0.55, 80)), (0, 0.7 * note(hz(-8), 0.2, 0.045, 0.35, 0.08, 0.0)), (0.07, 0.55 * note(hz(-11), 0.22, 0.05, 0.3, 0.05, 0.0))), 0.6)))

# preview: every sound with a little gap
gap = np.zeros(int(SR * 0.35))
prev = np.concatenate([np.concatenate([y, gap]) for _, y in sounds])
pw = os.path.join(OUT, 'ui_sounds_preview.wav')
sf.write(pw, prev, SR, subtype='PCM_16')
subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', pw, '-b:a', '160k', os.path.join(OUT, 'ui_sounds_preview.mp3')], check=True)
print('\n'.join('%s %.3fs' % (n, len(y) / SR) for n, y in sounds))

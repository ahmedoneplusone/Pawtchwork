"""Pawtchwork a-cappella soundtrack: original nasheed-style pieces for an all-male voice ensemble
(lead tenor, doubled lead, TTBB choir, vocal bass, soft mouth percussion).  No instruments."""
import sys
import time

import numpy as np

from song import Song, mel, chords, harm, lead, double, vbass_voice, choir_voice, lufs, save_wav, to_ogg, P

OUT = 'out'


# ======================================================================================= MENU
def menu():
    """'Home' - D major, 72 bpm, A (hummed) - B (sung, Hijaz turn) - A' (with harmony)."""
    S = Song(72, 24, seed=11)
    bpm = 72
    b = S.b
    A1 = ("F#4:1.5 E4:.5 F#4:1 A4:1 | G4:.5 F#4:.5 E4:.5 D4:.5 E4:1.5 r:.5 | "
          "F#4:1.5 E4:.5 F#4:1 B4:1 | A4:.5 G4:.5 F#4:.5 E4:.5 D4:1.5 r:.5")
    A2 = ("G4:1.5 F#4:.5 G4:1 A4:1 | B4:.5 A4:.5 G4:.5 F#4:.5 A4:1.5 r:.5 | "
          "G4:.5 F#4:.5 E4:1 F#4:.5 E4:.5 D4:1 |")
    lead_n = []
    lead_n += mel(A1, b(1), bpm, ph='m', v=0.62)
    lead_n += mel(A2 + " C#4:.5 D4:.5 E4:2.5 r:.5", b(5), bpm, ph='oo', v=0.7)
    Bm = ("D4:.5:ah:y E4:.5 F#4:1.5 G4:.5 F#4:1 | G4:.5 A#4:.5 B4!:1 A#4:.25 B4:.25 A#4:.5 G4:.5 F#4:.5 | "
          "B4^:1.5:ah:l A4:.5 G4:.5 F#4:.5 E4:.5 D4:.5 | C#4:.5 D4:.5 E4:.5 D4:.5 C#4:1.5 r:.5 | "
          "D4:.5:ah:y E4:.5 G4:1.5 F#4:.5 G4:1 | A4!:1.5:ah:l G4:.5 F#4:1 D4:1 | "
          "E4:.5:oh F#4:.5 G4:1 F#4:.5 E4:.5 D4:.5 E4:.5 | E4:2 r:1 A3:.5:oh:n D4:.5")
    lead_n += mel(Bm, b(9), bpm, ph='ah', v=0.84)
    Ap = mel(A1.replace('F#4:1.5 E4:.5', 'F#4:1.5:oh:n E4:.5', 1), b(17), bpm, ph='oh', v=0.72) + \
        mel(A2 + " C#4:.5 D4:.5 E4:2 A3:.5:oo:m D4:.5", b(21), bpm, ph='oh', v=0.74)
    lead_n += Ap
    S.part(lead_n, [lead(101), double(102)], [0.5, 0.26], [0.0, 0.14], send=0.42)
    # baritone harmony a third below in A'
    S.part(harm(Ap, 2, 'major', -2, ph='oo', v=0.5), [double(103, kind='B', detune=-4, fscale=1.0)],
           [0.3], [-0.22], send=0.5)

    # choir (bass, baritone, tenor2, tenor1)
    A_prog = [(4, 'D3 F#3 A3 -'), (4, 'C#3 E3 A3 -'), (4, 'B2 D3 F#3 -'), (4, 'A2 D3 F#3 -'),
              (4, 'G2 D3 B3 -'), (4, 'F#2 D3 A3 -'), (4, 'E2 D3 G3 -'), (2, 'A2 E3 D4 -'), (2, 'A2 E3 C#4 -')]
    B_prog = [(4, 'B2 F#3 B3 D4'), (4, 'F#2 C#3 A#3 C#4'), (4, 'B2 F#3 B3 D4'), (4, 'F#2 C#3 A#3 E4'),
              (4, 'G2 D3 B3 D4'), (4, 'F#2 D3 A3 D4'), (4, 'E2 D3 G3 B3'), (2, 'A2 E3 A3 D4'), (2, 'A2 E3 A3 C#4')]
    Ap_prog = [(4, 'D3 A3 D4 F#4'), (4, 'C#3 A3 C#4 E4'), (4, 'B2 B3 D4 F#4'), (4, 'A2 A3 D4 F#4'),
               (4, 'G2 B3 D4 G4'), (4, 'F#2 A3 D4 F#4'), (4, 'E2 B3 D4 G4'), (2, 'A2 A3 D4 E4'), (2, 'A2 A3 C#4 E4')]
    cA = chords(A_prog, b(1), bpm, ph='oo', v=0.44)
    cB = chords(B_prog, b(9), bpm, ph='ah', v=0.6)
    cAp = chords(Ap_prog, b(17), bpm, ph='oo', v=0.5)
    parts = [cA[j] + cB[j] + cAp[j] for j in range(4)]
    S.choir(parts, n=3, gain=0.15)
    return S.render(ir_kw=dict(rt=(2.8, 2.4, 1.4, 0.75)), wet=0.5, target=-16.5)



# ======================================================================================= helpers
def vbass(S, roots, pattern, v=0.7, ph='oo', on='d', coda='m', seed=500, gain=0.42, pan=0.0, send=0.18,
          skip=()):
    """Vocal bass 'dm' groove.  roots: list per bar of root note names; pattern: (beat, dur, 'R'|'F'|'O', vel)."""
    notes = []
    for bar, r in enumerate(roots, start=1):
        if r is None or bar in skip:
            continue
        R = P(r)
        F = R + 7 if R + 7 <= P('E3') else R - 5
        for (bt, d, w, vv) in pattern:
            p = {'R': R, 'F': F, 'O': R + 12}[w]
            n = dict(t=S.b(bar, bt) * S.spb, d=d * S.spb, p=p, v=v * vv, ph=ph, on=on)
            if coda:
                n['coda'] = coda
            notes.append(n)
    S.part(notes, [vbass_voice(seed), vbass_voice(seed + 1, detune=-5, fscale=1.03, timing=0.006)],
           [gain, gain * 0.55], [pan - 0.05, pan + 0.08], send=send)


def perc_pattern(S, bars, pattern):
    for bar in bars:
        for (bt, kind, g, pn) in pattern:
            S.perc(S.b(bar, bt) * S.spb, kind, gain=g, pan=pn, send=0.22)


def stabs(S, prog, beats_at, beat_len, bars_from, ph='ah', on='b', v=0.55):
    """Choir rhythm stabs: prog = list of 3-note upper voicings per bar."""
    parts = [[], [], []]
    for i, voicing in enumerate(prog):
        bar = bars_from + i
        for bt in beats_at:
            for j, nm in enumerate(voicing.split()):
                parts[j].append(dict(t=S.b(bar, bt) * S.spb, d=beat_len * S.spb, p=P(nm), v=v, ph=ph, on=on))
    return parts


# ======================================================================================= MORNING
def morning():
    """'Sunlit Paws' - G major, 92 bpm: bright 'la / na / ya' melody, vocal-bass groove, light clicks."""
    bpm = 92
    S = Song(bpm, 24, seed=21)
    b = S.b
    A = ("G4:1:ah:l E4:.5 G4:.5 A4:1 G4:1 | E4:.5 D4:.5 E4:.5 G4:.5 E4:1.5 r:.5 | "
         "B3:.5:ah:n D4:.5 E4:1 D4:.5 E4:.5 G4:1 | A4:.5 G4:.5 F#4:.5 E4:.5 D4:1.5 r:.5 | "
         "E4:1:ah:l G4:.5 E4:.5 A4:1 G4:1 | D4:.5 E4:.5 G4:1 D4:1.5 r:.5 | "
         "C4:.5:ah:y D4:.5 E4:.5 G4:.5 A4:.5 G4:.5 E4:.5 D4:.5 | D4:2.5 r:1 D4:.5:ah:l")
    B = ("B4!:1.5:ah:y A4:.5 G4:1 E4:1 | G4:1.5 E4:.5 D4:1 C4:1 | D4:1:oh G4:1 B4:1.5 A4:.5 | A4:3 r:1 | "
         "B4:1:ah:l A4:.5 G4:.5 A4:1 G4:1 | E4:1 G4:.5 E4:.5 D4:1.5 r:.5 | "
         "C4:.5:ah:n D4:.5 E4:.5 D4:.5 C4:.5 A3:.5 C4:.5 D4:.5 | D4:3 r:.5 D4:.5:ah:l")
    nA = mel(A, b(1), bpm, ph='ah', v=0.74)
    nB = mel(B, b(9), bpm, ph='ah', v=0.82)
    nAp = mel(A, b(17), bpm, ph='ah', v=0.76)
    S.part(nA + nB + nAp, [lead(201)], [0.52], [0.0], send=0.34)
    S.part(nB, [double(202)], [0.27], [0.15], send=0.38)
    S.part(harm(nAp, 7, 'major', -2, ph='oh', v=0.5), [double(203, kind='B', detune=-4, fscale=1.0)],
           [0.28], [-0.2], send=0.42)
    cA = [(4, '- D3 G3 B3'), (4, '- E3 G3 C4'), (4, '- E3 G3 B3'), (2, '- D3 G3 A3'), (2, '- D3 F#3 A3'),
          (4, '- E3 G3 C4'), (4, '- D3 G3 B3'), (4, '- E3 G3 C4'), (2, '- D3 G3 A3'), (2, '- D3 F#3 A3')]
    cB = [(4, '- G3 B3 E4'), (4, '- G3 C4 E4'), (4, '- G3 B3 D4'), (4, '- F#3 A3 D4'), (4, '- G3 B3 E4'),
          (4, '- G3 C4 E4'), (4, '- A3 C4 E4'), (2, '- G3 A3 D4'), (2, '- F#3 A3 D4')]
    pA = chords(cA, b(1), bpm, ph='oo', v=0.5)
    pB = chords(cB, b(9), bpm, ph='ah', v=0.56)
    pAp = chords(cA, b(17), bpm, ph='oo', v=0.52)
    S.choir([pA[j] + pB[j] + pAp[j] for j in range(4)], n=3, gain=0.15)
    rootsA = ['G2', 'C3', 'E2', 'D3', 'C3', 'B2', 'A2', 'D3']
    rootsB = ['E2', 'C3', 'G2', 'D3', 'E2', 'C3', 'A2', 'D3']
    groove = [(0, .45, 'R', 1.0), (1.5, .3, 'R', 0.7), (2, .45, 'F', 0.9), (3.5, .3, 'R', 0.65)]
    vbass(S, rootsA + rootsB + rootsA, groove, v=0.72, seed=210)
    perc_pattern(S, range(1, 25), [(1, 'tk', 0.06, 0.18), (3, 'tk', 0.055, -0.15)])
    perc_pattern(S, range(9, 17), [(3.5, 'ch', 0.05, 0.25), (1.5, 'ts', 0.035, -0.3)])
    return S.render(ir_kw=dict(rt=(2.1, 1.85, 1.15, 0.6), seed=5), wet=0.4, target=-16.5)


# ======================================================================================= AFTERNOON
def afternoon():
    """'Golden Hour' - 6/8, D minor (Nahawand / Hijaz on A) turning to F major, lilting."""
    bpm = 174                                     # eighth notes; dotted quarter = 58
    S = Song(bpm, 32, beats=6, seed=31)
    b = S.b
    A = ("D4:2:ah:l E4:1 F4:2 E4:1 | D4:2 E4:1 F4:1 G4:1 A4:1 | Bb4!:3 A4:1 G4:1 A4:1 | "
         "G4:1 F4:1 E4:1 D4:1 C#4:1 Bb3:1 | A3:3:oh:n D4:1 E4:1 F4:1 | F4:2 G4:1 F4:2 D4:1 | "
         "Bb3:1 C4:1 D4:1 E4:1 F4:1 G4:1 | E4:5 r:1")
    B = ("C4:1:ah:y F4:1 A4:1 G4:2 F4:1 | E4:2 G4:1 C4:2 r:1 | D4:1:ah:l F4:1 A4:1 Bb4:2 A4:1 | "
         "A4:3 G4:1 F4:1 E4:1 | F4:1:oh:l G4:1 F4:1 D4:3 | C4:1 F4:1 A4:1 G4:1 F4:1 E4:1 | "
         "D4:3 E4:1 F4:1 G4:1 | E4:4 r:1 A3:1:ah:n")
    nA, nB = mel(A, b(1), bpm, ph='ah', v=0.74), mel(B, b(9), bpm, ph='ah', v=0.8)
    nAp, nBp = mel(A, b(17), bpm, ph='oh', v=0.76), mel(B, b(25), bpm, ph='ah', v=0.82)
    S.part(nA + nB + nAp + nBp, [lead(301, vib_rate=5.2)], [0.52], [0.0], send=0.4)
    S.part(nBp, [double(302)], [0.26], [0.15], send=0.42)
    S.part(harm(nAp, 2, 'harm', -2, ph='oo', v=0.48), [double(303, kind='B', detune=-4, fscale=1.0)],
           [0.27], [-0.2], send=0.45)
    S.part(harm(nBp, 5, 'major', -2, ph='ah', v=0.48), [double(304, kind='B', detune=3, fscale=1.01)],
           [0.25], [-0.22], send=0.45)
    cA = [(6, '- F3 A3 D4'), (6, '- F3 A3 D4'), (6, '- G3 Bb3 D4'), (6, '- E3 A3 C#4'),
          (6, '- F3 A3 D4'), (6, '- F3 Bb3 D4'), (6, '- G3 Bb3 D4'), (6, '- E3 A3 C#4')]
    cB = [(6, '- A3 C4 F4'), (6, '- G3 C4 E4'), (6, '- A3 D4 F4'), (6, '- A3 C4 E4'),
          (6, '- Bb3 D4 F4'), (6, '- A3 C4 F4'), (6, '- Bb3 D4 G4'), (6, '- G3 C#4 E4')]
    rock = lambda prog: [(3, it[1]) for it in prog for _ in (0, 1)]
    pA = chords(rock(cA), b(1), bpm, ph='oo', v=0.5, tie=False)
    pB = chords(rock(cB), b(9), bpm, ph='ah', v=0.55, tie=False)
    pAp = chords(rock(cA), b(17), bpm, ph='oo', v=0.5, tie=False)
    pBp = chords(rock(cB), b(25), bpm, ph='ah', v=0.56, tie=False)
    S.choir([pA[j] + pB[j] + pAp[j] + pBp[j] for j in range(4)], n=3, gain=0.14)
    rootsA = ['D3', 'D3', 'G2', 'A2', 'D3', 'Bb2', 'G2', 'A2']
    rootsB = ['F2', 'C3', 'D3', 'A2', 'Bb2', 'F2', 'G2', 'A2']
    groove = [(0, 1.5, 'R', 1.0), (3, 1.1, 'F', 0.8), (5, .5, 'R', 0.55)]
    vbass(S, rootsA + rootsB + rootsA + rootsB, groove, v=0.68, seed=310)
    perc_pattern(S, range(1, 33), [(2, 'tk', 0.05, 0.2), (5, 'tk', 0.042, -0.2)])
    return S.render(ir_kw=dict(rt=(2.5, 2.2, 1.3, 0.7), seed=7), wet=0.46, target=-16.8)


# ======================================================================================= NIGHT
def night():
    """'Moon Over the Quilt' - Bb major lullaby in 3/4, hummed, with a Hijaz-on-D middle."""
    bpm = 63
    S = Song(bpm, 24, beats=3, seed=41)
    b = S.b
    A = ("F4:2 D4:1 | Eb4:1 F4:1 G4:1 | F4:2 D4:1 | C4:2.5 r:.5 | D4:1 Eb4:1 F4:1 | G4:2 F4:1 | "
         "Eb4:1 D4:1 C4:1 | D4:2.5 r:.5")
    B = ("D4:1 G4:1 A4:1 | A4:1 G4:1 F#4:1 | G4:2 D4:1 | F#4:1 Eb4:1 D4:1 | Eb4:1 G4:1 Bb4:1 | "
         "F4:2 D4:1 | Eb4:1 D4:1 C4:1 | C4:2.5 r:.5")
    nA = mel(A, b(1), bpm, ph='m', v=0.66)
    nB = mel(B, b(9), bpm, ph='oo', v=0.7, on=None)
    nAp = mel(A, b(17), bpm, ph='m', v=0.66)
    hum = dict(tilt=-9.5, vib_depth=0.2, vib_rate=5.0, vib_delay=0.35, breath=-26, scoop=0.3, attack=0.12,
               release=0.45)
    S.part(nA + nB + nAp, [lead(401, **hum)], [0.5], [0.0], send=0.5)
    S.part(nA + nB + nAp, [double(402, tilt=-10.5, vib_depth=0.16, release=0.45)], [0.22], [0.12], send=0.52)
    # falsetto descant a third above in A'
    S.part(harm(nAp, 10, 'major', 2, ph='oo', v=0.42),
           [double(403, kind='T', tilt=-13, h1=6, breath=-20, vib_depth=0.14, fscale=1.04, detune=0)],
           [0.2], [-0.25], send=0.6)
    cA = [(3, 'Bb2 D3 F3 Bb3'), (3, 'Bb2 Eb3 G3 Bb3'), (3, 'Bb2 D3 F3 Bb3'), (3, 'A2 C3 F3 A3'),
          (3, 'G2 D3 G3 Bb3'), (3, 'G2 Eb3 G3 Bb3'), (3, 'F2 C3 F3 A3'), (3, 'Bb2 D3 F3 Bb3')]
    cB = [(3, 'G2 D3 G3 Bb3'), (3, 'F#2 D3 F#3 A3'), (3, 'G2 D3 G3 Bb3'), (3, 'A2 D3 F#3 A3'),
          (3, 'G2 Eb3 G3 Bb3'), (3, 'D3 F3 Bb3 D4'), (3, 'C3 Eb3 G3 Bb3'), (3, 'F2 Eb3 A3 C4')]
    pA = chords(cA, b(1), bpm, ph='oo', v=0.42)
    pB = chords(cB, b(9), bpm, ph='oo', v=0.46)
    pAp = chords(cA, b(17), bpm, ph='oo', v=0.42)
    S.choir([pA[j] + pB[j] + pAp[j] for j in range(4)], n=3, gain=0.14, attack=0.35, release=0.7,
            vib_depth=0.13)
    return S.render(ir_kw=dict(rt=(3.0, 2.6, 1.5, 0.8), seed=9), wet=0.55, target=-18.0)


# ======================================================================================= CLEAR
def clear():
    """'Purrfect!' - C major, 100 bpm: happy 'la-la' melody, 'ba' choir stabs, vocal bass groove."""
    bpm = 100
    S = Song(bpm, 16, seed=51)
    b = S.b
    M = ("E4:1:ah:l G4:1 E4:.5 D4:.5 C4:1 | F4:1:ah:l A4:1 G4:.5 F4:.5 E4:1 | D4:1:ah:l G4:1 F4:.5 E4:.5 D4:1 | "
         "E4:.5 D4:.5 C4:2.5 r:.5 | C4:1:ah:y E4:1 A4!:1.5 G4:.5 | F4:1 A4:.5 G4:.5 F4:1 C4:1 | "
         "D4:.5 E4:.5 F4:.5 E4:.5 D4:1 B3:1 | C4:3 r:1 | "
         "A4!:1.5:ah:l G4:.5 F4:1 A4:1 | G4:1.5 E4:.5 C4:1 E4:1 | F4:1:oh:l E4:.5 D4:.5 C4:1 D4:1 | "
         "B3:.5 C4:.5 D4:.5 E4:.5 D4:2 | A4:1:ah:l G4:.5 F4:.5 E4:1 F4:1 | G4:1 E4:.5 D4:.5 C4:1 E4:1 | "
         "F4:1 E4:1 D4:1 B3:1 | C4:3 r:1")
    nM = mel(M, b(1), bpm, ph='ah', v=0.8)
    S.part(nM, [lead(501), double(502)], [0.5, 0.25], [0.0, 0.14], send=0.32)
    S.part(harm(nM[len(nM) // 2:], 0, 'major', -2, ph='ah', v=0.5), [double(503, kind='B', detune=-3)],
           [0.26], [-0.2], send=0.36)
    up = ['E3 G3 C4', 'F3 A3 C4', 'D3 G3 B3', 'E3 G3 C4', 'E3 A3 C4', 'F3 A3 C4', 'D3 G3 B3', 'E3 G3 C4',
          'F3 A3 C4', 'E3 G3 C4', 'F3 A3 C4', 'D3 G3 B3', 'F3 A3 C4', 'E3 G3 C4', 'F3 A3 B3', 'E3 G3 C4']
    st = stabs(S, up, (1, 3), 0.55, 1)
    S.choir([[]] + st, n=3, gain=0.13, attack=0.025, release=0.14, scoop=0.08, vib_depth=0.04, timing=0.012)
    pads = chords([(4, '- ' + u) for u in up[8:]], b(9), bpm, ph='oo', v=0.4)
    S.choir(pads, n=2, gain=0.11)
    roots = ['C3', 'F2', 'G2', 'C3', 'A2', 'F2', 'G2', 'C3', 'F2', 'C3', 'D3', 'G2', 'F2', 'E2', 'D3', 'C3']
    groove = [(0, .45, 'R', 1.0), (1.5, .3, 'R', 0.7), (2, .45, 'F', 0.9), (3.5, .3, 'R', 0.65)]
    vbass(S, roots, groove, v=0.75, seed=510)
    perc_pattern(S, range(1, 17), [(1, 'tk', 0.062, 0.18), (3, 'tk', 0.058, -0.15), (3.5, 'ch', 0.04, 0.25),
                                   (0.5, 'ts', 0.03, -0.3), (2.5, 'ts', 0.03, -0.3)])
    return S.render(ir_kw=dict(rt=(1.9, 1.7, 1.05, 0.6), seed=11), wet=0.36, target=-17.0)


# ======================================================================================= JINGLE
def jingle():
    """Quilt-clear fanfare: a rising 'ah' choir that blooms into C major under a held tenor note."""
    bpm = 120
    S = Song(bpm, 3, loop=False, seed=61)
    b = S.b
    nl = mel("G3:.5:ah:l C4:.5 E4:.5 F4:.25 E4:.25 G4!:3.2", b(1), bpm, ph='ah', v=0.85)
    S.part(nl, [lead(601, vib_delay=0.18, release=0.45), double(602, release=0.45)], [0.55, 0.26], [0, 0.14],
           send=0.5)
    parts = [[dict(t=0.0, d=2.6, p=P('C3'), v=0.6, ph='ah')],
             [dict(t=0.25, d=2.35, p=P('G3'), v=0.58, ph='ah')],
             [dict(t=0.5, d=2.1, p=P('C4'), v=0.58, ph='ah')],
             [dict(t=0.75, d=1.85, p=P('E4'), v=0.56, ph='ah')]]
    S.choir(parts, n=3, gain=0.16, attack=0.12, release=0.55, timing=0.012)
    S.part([dict(t=0.0, d=0.5, p=P('C3'), v=0.8, ph='oo', on='d', coda='m')], [vbass_voice(610)], [0.45], [0],
           send=0.25)
    return S.render(ir_kw=dict(rt=(2.6, 2.2, 1.3, 0.7), seed=13), wet=0.5, target=-15.5)


SONGS = {'menu': menu, 'morning': morning, 'afternoon': afternoon, 'night': night, 'clear': clear,
         'jingle': jingle}

if __name__ == '__main__':
    import os
    os.makedirs(OUT, exist_ok=True)
    names = sys.argv[1:] or list(SONGS)
    for nm in names:
        t = time.time()
        x = SONGS[nm]()
        wav = f'{OUT}/{nm}.wav'
        save_wav(wav, x)
        to_ogg(wav, f'{OUT}/{nm}.ogg')
        print(f'{nm}: {x.shape[1] / 44100:.2f}s  lufs {lufs(x):.1f}  peak {np.abs(x).max():.3f}  '
              f'render {time.time() - t:.1f}s', flush=True)

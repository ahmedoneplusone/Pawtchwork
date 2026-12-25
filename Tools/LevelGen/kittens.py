"""Chapter 11, Kitten Days: one-square kittens that must nap right next to their mums.
Run:  python3 kittens.py <level numbers...>   (writes ch11_<n>.json; finished ones are skipped)"""
import sys, os, json, time, random, math
import levelgen as G
from levelgen import W, C3, C4, ALLW1, ALLW2, top_row_flap, side_flap
import specs2

TITLES = ['Kitten Days', 'Mum Knows Best', 'Little Paws', 'Tiny Toes', 'Snuggle Pile',
          'Nursery Rhymes', 'Whisker Twins', 'Baby Steps', 'Big Family', 'Family Nap']
TIPS = {
    1: 'Kittens are tiny: one square each. A kitten wants to nap right next to its mum.',
    2: 'Two kittens can have the same mum. Keep them both beside her.',
}
K = ['M1']


def kcats(a, kmin, kmax, lo=3.6, hi=4.8):
    return (math.ceil((a - kmax) / hi) + kmin, math.floor((a - kmin) / lo) + kmax)


def kitten_spec(n):
    rnd = random.Random(11000 + n * 17)
    d = dict(id='11-%d' % n, title=TITLES[n - 1])
    if n in TIPS:
        d['tip'] = TIPS[n]
    if n == 1:
        d.update(w=4, h=4, shapes=C3 + K, kittens=(1, 1), wishtypes=W('SUN', 'SHADE'), target=3, maxw=1, sun=[(2, 2)])
        d['cats'] = (5, 5)
        return d
    if n == 2:
        d.update(w=5, h=4, shapes=C3 + K, kittens=(2, 2), same_mum=True, wishtypes=W('SUN', 'SHADE', 'PILLOW', 'FRIEND', 'AVOID'),
                 target=3, maxw=1, pillows=1)
        d['cats'] = (6, 7)
        return d
    sizes = [(5, 5), (5, 5), (6, 5), (6, 5), (6, 5), (6, 6), (6, 6), (6, 6)]
    w, h = sizes[n - 3]
    if rnd.random() < 0.35 and w != h:
        w, h = h, w
    d.update(w=w, h=h)
    blocked = 0
    if rnd.random() < 0.8:
        d['sun'] = [rnd.choice([(2, 2), (2, 3), (3, 2)])]
    if rnd.random() < 0.45:
        d['pillows'] = 1
    if rnd.random() < 0.45:
        d['yarn'] = 1; blocked += 1
    if rnd.random() < 0.25:
        d['books'] = 1; blocked += 1
    if rnd.random() < 0.45:
        decoy = rnd.choice([0, 1])
        d['clutter'] = (1, decoy); blocked += decoy
    if n >= 6 and rnd.random() < 0.4:
        d['toys'] = (1, 2)
    kmin, kmax = [(1, 2), (2, 2), (2, 3), (2, 3), (2, 3), (2, 3), (3, 3), (3, 3)][n - 3]
    d['kittens'] = (kmin, kmax)
    d['max_same'] = 3 if kmax >= 3 else 2
    d['same_mum'] = n in (5, 9)
    d['shapes'] = C4 + K
    d['wishtypes'] = W(*ALLW2)
    d['maxw'] = 2
    d['target'] = 2
    d['time'] = 40 + 6 * n
    d['budget'] = 1500
    d['cats'] = kcats(w * h - blocked, kmin, kmax)
    return d


if __name__ == '__main__':
    for a in sys.argv[1:]:
        n = int(a)
        specs2.run([kitten_spec(n)], 'ch11_%d.json' % n)

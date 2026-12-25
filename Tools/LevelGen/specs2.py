"""Chapters 5 to 10 and the Daily Quilt pool. Run:  python3 specs2.py <chapter number | daily> [shard of]"""
import sys, os, json, time, random, math
import levelgen as G
from levelgen import W, C3, C4, C5, ALLW1, ALLW2, top_row_flap, side_flap

TITLES = {
    5: ['Night-Light', 'A Little Glow', 'Yarn To Go', 'The Long Scarf', 'Bright Ideas', 'Glow and Tell',
        'Tangled Up', 'Light Sleepers', 'Scarf Weather', 'Lights Out'],
    6: ['Sunday Morning', 'Breakfast in Bed', 'Sun Catchers', 'Pillow Fort', 'Crumbs', 'Window Seat',
        'Toast and Jam', 'Slow Start', 'Morning Stretch', 'Lie-In'],
    7: ['Golden Hour', 'Warm Sand', 'Shady Spot', 'Picnic Basket', 'Tea Time', 'Long Shadows',
        'Sea Breeze', 'Paper Fan', 'Daydreams', 'Sundown'],
    8: ['Lantern Light', 'Night Owls', 'Marshmallows', 'Shooting Star', 'Hush', 'Moon Bath',
        'Ember Glow', 'Cricket Song', 'Deep Sleep', 'Midnight Feast'],
    9: ['Full House', 'Elbow Room', 'Squeeze In', 'Musical Beds', 'Standing Room', 'Cat Tetris',
        'Sardines', 'Wall to Wall', 'One More', 'No Vacancy'],
    10: ['Dream Team', 'Forty Winks', 'Patch by Patch', 'The Big Sleep', 'Counting Sheep', 'Nine Lives',
         'Cloud Nine', 'Sweet Dreams', 'Grand Nap', 'Meowsaic'],
}
TIPS = {
    '5-1': 'A night-light! It lights its own square and the four around it. That counts as a warm spot.',
    '5-2': 'Cats that like the dark want to stay away from the night-light.',
    '5-3': 'This cat carries a yarn ball. It counts as yarn for every other cat.',
    '5-4': 'A long scarf takes two squares. Like every toy, it does not count as the cat.',
}


def area_cats(w, h, blocked, lo_size=3.4, hi_size=4.6):
    a = w * h - blocked
    return (max(2, math.ceil(a / hi_size)), max(2, math.floor(a / lo_size)))


def spec_for(ch, n):
    """Level n (1..10) of chapter ch. Difficulty climbs inside a chapter and from chapter to chapter."""
    rnd = random.Random(ch * 1000 + n * 17)
    t = (n - 1) / 9.0                               # 0 .. 1 inside the chapter
    d = dict(id='%d-%d' % (ch, n), title=TITLES[ch][n - 1])
    if ('%d-%d' % (ch, n)) in TIPS:
        d['tip'] = TIPS['%d-%d' % (ch, n)]
    if ch == 5 and n <= 4:
        if n == 1:
            d.update(w=4, h=4, shapes=C3, toys=(1, 1), powers={'light': 1}, power_demo=['light'],
                     wishtypes=W('SUN', 'FRIEND'), target=4)
        elif n == 2:
            d.update(w=5, h=4, shapes=C3, toys=(1, 2), powers={'light': 1}, power_demo=['light'],
                     wishtypes=W('SUN', 'SHADE'), require=W('SHADE'), target=3)
        elif n == 3:
            d.update(w=5, h=4, shapes=C3, toys=(1, 2), powers={'yarn': 1}, power_demo=['yarn'],
                     wishtypes=W('YARN', 'FRIEND', 'AVOID'), target=3)
        else:
            d.update(w=5, h=5, books=1, shapes=C4, toys=(0, 1), powers={'scarf': 1},
                     wishtypes=W('SNUG', 'FRIEND', 'AVOID'), target=3)
        blocked = d.get('books', 0)
        d['cats'] = area_cats(d['w'], d['h'], blocked)
        return d
    # board size by chapter and place in the chapter
    sizes = {5: [(5, 5), (6, 5), (6, 6)], 6: [(5, 5), (6, 5), (6, 6)], 7: [(5, 5), (6, 6), (6, 7)],
             8: [(6, 5), (6, 6), (7, 6)], 9: [(6, 6), (7, 6), (7, 7)], 10: [(6, 6), (7, 6), (7, 7)]}[ch]
    w, h = sizes[min(2, int(t * 3))]
    if rnd.random() < 0.3:
        w, h = h, w
        if w > 7:
            w, h = h, w
    d.update(w=w, h=h)
    blocked = 0
    # features
    if rnd.random() < 0.75:
        d['sun'] = [rnd.choice([(2, 2), (2, 3), (3, 2), (3, 3)] if w * h >= 30 else [(2, 2)])]
    if rnd.random() < 0.45:
        d['pillows'] = 1 if rnd.random() < 0.7 else 2
    if rnd.random() < 0.5:
        d['yarn'] = 1; blocked += 1
    if rnd.random() < 0.3:
        d['books'] = 1; blocked += 1
    if rnd.random() < 0.3:
        d['teapots'] = 1; blocked += 1
    if rnd.random() < 0.55:
        used = 1 if rnd.random() < 0.75 else 2
        decoy = rnd.choice([0, 1, 1])
        d['clutter'] = (used, decoy); blocked += decoy
    if rnd.random() < 0.3 and w * h >= 30:
        holes = rnd.sample([(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)], rnd.choice([1, 2]))
        d['holes'] = holes; blocked += len(holes)
    if rnd.random() < 0.3 and 'pillows' not in d:
        intended = rnd.random() < 0.6
        if rnd.random() < 0.5:
            cells = top_row_flap(w, h, 1, w - 2) if w > 4 else top_row_flap(w, h)
        else:
            cells = side_flap(w, h, rnd.choice('LR'), 1, min(3, h - 2))
        cells = [c for c in cells if c not in d.get('holes', [])]
        d['flaps'] = [(cells, intended)]
        if not intended:
            blocked += len(cells)
    d['shapes'] = C4 if ch < 8 else C5
    ntoy = 1 + int(t * 2) + (1 if ch >= 9 else 0)
    d['toys'] = (max(1, ntoy - 1), ntoy + 1)
    if ch == 5 or rnd.random() < 0.45:
        kind = rnd.choice(['light', 'yarn', 'scarf'] if ch != 5 else [['light'], ['yarn'], ['scarf'], ['light', 'yarn'], ['light', 'scarf'], ['yarn', 'scarf']][n - 5])
        kinds = kind if isinstance(kind, list) else [kind]
        d['powers'] = {k: 1 for k in kinds}
        d['toys'] = (d['toys'][0] + len([k for k in kinds if k != 'scarf']), d['toys'][1] + 1)
        if 'yarn' in kinds and 'yarn' in d and rnd.random() < 0.5:
            del d['yarn']; blocked -= 1
    d['wishtypes'] = W(*ALLW2)
    d['maxw'] = 2
    d['target'] = 2 if (ch < 9 or t < 0.6) else rnd.choice([1, 2])
    d['time'] = 35 + int(45 * t) + (20 if ch >= 9 else 0)
    d['cats'] = area_cats(w, h, blocked, 3.9, 4.9)
    return d


def daily_spec(n):
    """Daily Quilt number n (1-based): a mid-sized quilt with a bit of everything, always with a bonus wish."""
    rnd = random.Random(90000 + n * 31)
    w, h = rnd.choice([(5, 5), (5, 5), (6, 5), (5, 6), (6, 6), (6, 6)])
    d = dict(id='D-%03d' % n, title='Daily Quilt', w=w, h=h, shapes=C4, wishtypes=W(*ALLW2), maxw=2, target=2, time=25)
    blocked = 0
    d['sun'] = [rnd.choice([(2, 2), (2, 3), (3, 2)])]
    if rnd.random() < 0.4:
        d['pillows'] = 1
    if rnd.random() < 0.5:
        d['yarn'] = 1; blocked += 1
    if rnd.random() < 0.25:
        d['books'] = 1; blocked += 1
    if rnd.random() < 0.25:
        d['teapots'] = 1; blocked += 1
    if rnd.random() < 0.5:
        decoy = rnd.choice([0, 1])
        d['clutter'] = (1, decoy); blocked += decoy
    if rnd.random() < 0.6:
        d['toys'] = (1, 3)
        if rnd.random() < 0.5:
            k = rnd.choice(['light', 'yarn', 'scarf'])
            d['powers'] = {k: 1}
            if k != 'scarf':
                d['toys'] = (2, 3)
    d['cats'] = area_cats(w, h, blocked, 3.8, 4.8)
    return d


def run(specs, out_path):
    out = {}
    if os.path.exists(out_path):
        out = json.load(open(out_path))
    for spec in specs:
        if spec['id'] in out:
            continue
        t0 = time.time()
        res = None
        base = sum(ord(ch) * (i + 1) for i, ch in enumerate(spec['id']))
        tries = 0
        for seed in range(1, 4000):
            tries += 1
            sp = spec
            # a spec that keeps failing is loosened a little: one more answer allowed, then fewer extras
            if tries > 20:
                sp = dict(spec, target=spec.get('target', 2) + 1)
            if tries > 50:
                sp = dict(sp); sp.pop('powers', None); sp.pop('power_demo', None)
            res = G.generate(sp, seed * 7919 + base)
            if res and spec['id'].startswith('D-') and not res.get('bonus'):
                res = None
            if res or time.time() - t0 > spec.get('budget', 900):
                break
        if not res:
            print(spec['id'], 'FAILED', round(time.time() - t0), flush=True)
            continue
        res['id'] = spec['id']; res['title'] = spec['title']; res['tip'] = spec.get('tip', '')
        out[spec['id']] = res
        nw = sum(len(c['wishes']) for c in res['cats'])
        pw = [c.get('power') or ('scarf' if c.get('toy2') else '') for c in res['cats'] if c.get('power') or c.get('toy2')]
        print(f"{spec['id']:6s} {spec['title']:18s} cats={len(res['cats'])} wishes={nw} paws={res['paws']} sols={res['solutions']} "
              f"bonus={res.get('bonus')} powers={pw} tries={tries} {time.time() - t0:.1f}s", flush=True)
        json.dump(out, open(out_path, 'w'), indent=1, default=list)


if __name__ == '__main__':
    what = sys.argv[1]
    if what == 'daily':
        shard, of = int(sys.argv[2]), int(sys.argv[3])
        N = int(os.environ.get('DAILY_N', '120'))
        run([daily_spec(n) for n in range(1, N + 1) if n % of == shard], 'daily_%d.json' % shard)
    else:
        ch = int(what)
        only = [int(x) for x in sys.argv[2:]]
        run([spec_for(ch, n) for n in range(1, 11) if not only or n in only], 'ch%d.json' % ch)

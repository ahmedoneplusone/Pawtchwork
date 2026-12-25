"""Chapter 13, Cat Piles: kittens (one or two squares) nap on a grown cat's back, never on the blanket.
A kitten on top lies over body squares of one grown cat, one kitten per back. For a kitten, touching means lying on
each other: FRIEND(kitten, cat) = it lies on that cat, AVOID = it does not (also the other way round). Its other wishes
(sun, shade, snug, pillow, yarn) look at the squares under it.
Answers are counted as (grown cats' arrangement, which cat each kitten lies on): where exactly on that back is free.
Run:  python3 piles.py <level numbers...>   (writes ch13_<n>.json)"""
import sys, json, os, time, random, itertools
import levelgen as G
from levelgen import W, C3, C4, ALLW2, SUN, SHADE, PILLOW, FRIEND, AVOID, YARN, SNUG, PAIR

TITLES = ['Piggyback', "Mum's Back", 'Sunny Backs', 'Pile On', 'Cozy Stack', 'Kitten Hill', 'Nap Heap', 'Purr Pile',
          'Lap of Luxury', 'The Big Pile']
TIPS = {
    1: "Cat piles! Kittens nap on a grown cat's back, never on the blanket. Drop the kitten on its mum.",
    2: 'One kitten per back. Each kitten wants its own mum.',
    3: 'A kitten on a back still feels the sun or the shade of the square under it.',
}


def pile_spec(n):
    rnd = random.Random(13000 + n * 31)
    d = dict(id='13-%d' % n, title=TITLES[n - 1], wishtypes=W(*ALLW2), maxw=2, target=2, time=60)
    if n in TIPS:
        d['tip'] = TIPS[n]
    if n == 1:
        d.update(w=4, h=4, shapes=C3, tops=(1, 1), top_shapes=['M1'], mums=True, wishtypes=W('SUN', 'SHADE', 'FRIEND', 'AVOID'), maxw=1, target=3)
    elif n == 2:
        d.update(w=5, h=4, shapes=C3, tops=(2, 2), top_shapes=['M1'], mums=True, wishtypes=W('SUN', 'SHADE', 'FRIEND', 'AVOID'), maxw=1, target=3)
        d['sun'] = [(2, 1)]
    elif n == 3:
        d.update(w=5, h=5, shapes=C3, tops=(2, 2), top_shapes=['M1', 'I2'], top_wishes=W('SUN', 'SHADE'), wishtypes=W('SUN', 'SHADE', 'FRIEND', 'AVOID'), target=3)
        d['sun'] = [(2, 2)]
    else:
        sizes = {4: (5, 5), 5: (5, 5), 6: (6, 5), 7: (6, 5), 8: (6, 5), 9: (6, 6), 10: (6, 6)}
        w, h = sizes[n]
        if rnd.random() < 0.4 and w != h:
            w, h = h, w
        d.update(w=w, h=h, shapes=C4 if n >= 6 else C3, tops=(2, 3) if n >= 6 else (2, 2), top_shapes=['M1', 'I2'])
        # always a sunbeam: kittens with sun or shade wishes are what makes a pile a puzzle
        d['sun'] = [rnd.choice([(2, 2), (2, 3), (3, 2)])]
        if rnd.random() < 0.45:
            d['pillows'] = 1
        if rnd.random() < 0.4:
            d['yarn'] = 1
        if rnd.random() < 0.35:
            d['clutter'] = (1, rnd.choice([0, 1]))
    blocked = d.get('yarn', 0) + (d.get('clutter', (0, 0))[1])
    small = d['shapes'] == C3
    d['cats'] = __import__('specs2').area_cats(d['w'], d['h'], blocked, 3.0 if small else 3.9, 4.0 if small else 4.9)
    return d


def top_placements(shape, body):
    """Ways a kitten of this shape lies inside one grown cat's body squares: (anchor, rot, cells), head first."""
    bs = set(body)
    out, seen = [], set()
    for k in range(4):
        rc = [G.rot(s, k) for s in G.SHAPES[shape]]
        for t in body:
            for s in rc:
                ax, az = t[0] - s[0], t[1] - s[1]
                cells = tuple((ax + x, az + z) for (x, z) in rc)
                key = (frozenset(cells), cells[0])
                if key in seen or not all(c in bs for c in cells):
                    continue
                seen.add(key)
                out.append(((ax, az), k, cells))
    return out


def top_ok(wt, cells, B, bnd):
    return G.unary_ok(wt, list(cells), B, bnd)


class Pile:
    def __init__(self, B, bnd, bottom, tops):
        self.B, self.bnd, self.bottom, self.tops = B, bnd, bottom, tops
        self.nb = len(bottom)

    def feasible(self, ti, bodies, extra=None):
        """bases the kitten ti may lie on in this arrangement of the grown cats (its wishes and the pile wishes)"""
        top = self.tops[ti]
        idx = self.nb + ti
        wishes = list(top['wishes'])
        if extra and extra[0] == idx:
            wishes.append((extra[1], extra[2]))
        res = []
        for j, body in enumerate(bodies):
            ok = True
            for (wt, o) in wishes:
                if wt == FRIEND and o != j:
                    ok = False
                elif wt == AVOID and o == j:
                    ok = False
            # the grown cats' own wishes about this kitten
            for (bj, wt, o) in self.pair_from_bottom(extra):
                if o != idx:
                    continue
                if wt == FRIEND and bj != j:
                    ok = False
                if wt == AVOID and bj == j:
                    ok = False
            if not ok:
                continue
            unary = [wt for (wt, o) in wishes if wt not in PAIR]
            if any(all(top_ok(wt, cells, self.B, self.bnd) for wt in unary) for (_, _, cells) in top_placements(top['shape'], body)):
                res.append(j)
        return res

    def pair_from_bottom(self, extra=None):
        out = []
        for j, c in enumerate(self.bottom):
            for (wt, o) in c['wishes']:
                if o >= self.nb:
                    out.append((j, wt, o))
        if extra and extra[0] < self.nb and extra[2] >= self.nb:
            out.append(extra)
        return out

    def count(self, bodies, extra=None):
        """kittens to backs, one kitten per back"""
        options = [self.feasible(t, bodies, extra) for t in range(len(self.tops))]
        n = 0
        for combo in itertools.product(*options):
            if len(set(combo)) == len(combo):
                n += 1
        return n


def bottom_view(cats):
    """the grown cats with only the wishes among themselves (the solver knows nothing of kittens)"""
    nb = len(cats)
    return [{'shape': c['shape'], 'toy': c.get('toy'), 'wishes': [(wt, o) for (wt, o) in c['wishes'] if o < nb]} for c in cats]


def generate(spec, seed):
    rng = random.Random(seed)
    built = None
    for _ in range(60):
        built = G.build_level(spec, rng)
        if built:
            break
    if not built:
        return None
    rows, tiling, paws, intended_clear, intended_flaps, marks = built
    B = G.Board(rows, marks)
    folded = set(frozenset().union(*B.flaps)) if B.flaps else set()
    for f in intended_flaps:
        folded -= f
    bnd = B.boundary(folded)
    bottom = [{'shape': t[0], 'wishes': [], 'toy': None} for t in tiling]
    nb = len(bottom)
    bodies0 = [t[3] for t in tiling]
    # the kittens and the backs they lie on in the stored answer
    kmin, kmax = spec['tops']
    k = rng.randint(kmin, kmax)
    bases = rng.sample(range(nb), min(k, nb))
    tops, top_til = [], []
    for j in bases:
        shapes = list(spec['top_shapes'])
        rng.shuffle(shapes)
        for sh in shapes:
            pl = top_placements(sh, bodies0[j])
            if pl:
                anc, r, cells = rng.choice(pl)
                tops.append({'shape': sh, 'wishes': [], 'top': True, 'mum': j})
                top_til.append((sh, anc, r, cells))
                break
    if len(tops) < kmin:
        return None
    P = Pile(B, bnd, bottom, tops)
    # teaching levels: every kitten wants to nap on its mum
    if spec.get('mums'):
        for ti, t in enumerate(tops):
            t['wishes'].append((FRIEND, t['mum']))
    top_wishes = set(spec.get('top_wishes', []))
    target = spec.get('target', 2)
    maxw = spec.get('maxw', 2)
    deadline = time.time() + spec.get('time', 60)
    allowed = set(spec.get('wishtypes', []))
    stored_base = {ti: t['mum'] for ti, t in enumerate(tops)}

    def holds_stored(i, wt, o):
        """the wish holds in the stored answer"""
        if i < nb:
            if o >= nb:
                return (stored_base[o - nb] == i) == (wt == FRIEND)
            if wt in PAIR:
                return G.adjacent(bodies0[i], bodies0[o]) == (wt == FRIEND)
            return G.unary_ok(wt, bodies0[i], B, bnd)
        ti = i - nb
        if wt in PAIR:
            return (stored_base[ti] == o) == (wt == FRIEND)
        return top_ok(wt, top_til[ti][3], B, bnd)

    try:
        while True:
            if time.time() > deadline:
                return None
            sols = G.solve(rows, bottom_view(bottom), paws, cap=400, rng=random.Random(rng.random()), deadline=deadline, marks=marks)
            if not sols:
                return None
            sl = list(sols.values())
            allbodies = [[p[2][:G.body_count(bottom[j])] for j, p in enumerate(s[0])] for s in sl]
            counts = [P.count(bd) for bd in allbodies]
            total = sum(counts)
            if total <= target and len(sols) < 400:
                break
            # candidates: the grown cats' usual wishes, the kittens' own, and who lies on whom
            cands = []
            for (i, wt, o) in G.candidate_wishes(rows, tiling, bottom_view(bottom), spec, folded, marks):
                cands.append((i, wt, o))
            for ti, t in enumerate(tops):
                i = nb + ti
                if len(t['wishes']) >= maxw:
                    continue
                have = {w for (w, o) in t['wishes']}
                for wt in (SUN, SHADE, SNUG, PILLOW, YARN):
                    if wt in (allowed | top_wishes) and wt not in have and holds_stored(i, wt, -1):
                        if (wt == SUN and SHADE in have) or (wt == SHADE and SUN in have):
                            continue
                        cands.append((i, wt, -1))
                if FRIEND not in have:
                    cands.append((i, FRIEND, stored_base[ti]))
                for j in range(nb):
                    if j != stored_base[ti] and AVOID in allowed:
                        cands.append((i, AVOID, j))
                        if len(bottom[j]['wishes']) < maxw:
                            cands.append((j, AVOID, i))
            cands = [c for c in cands if holds_stored(*c)]
            if not cands:
                return None
            scored = []
            for (i, wt, o) in cands:
                if i < nb and o < nb:
                    # a wish among grown cats: the arrangements it breaks, weighted by their kitten count
                    if wt in PAIR:
                        broke = sum(c for bd, c in zip(allbodies, counts) if G.adjacent(bd[i], bd[o]) != (wt == FRIEND))
                    else:
                        broke = sum(c for bd, c in zip(allbodies, counts) if not G.unary_ok(wt, bd[i], B, bnd))
                else:
                    broke = total - sum(P.count(bd, (i, wt, o)) for bd in allbodies)
                if broke <= 0:
                    continue
                cat = bottom[i] if i < nb else tops[i - nb]
                scored.append((broke * (1.0 if not cat['wishes'] else 0.7) + rng.random() * 0.5, i, wt, o))
            if not scored:
                return None
            scored.sort(reverse=True)
            _, i, wt, o = scored[0]
            (bottom[i] if i < nb else tops[i - nb])['wishes'].append((wt, o))
    except TimeoutError:
        return None
    # final exact count
    try:
        sols = G.solve(rows, bottom_view(bottom), paws, cap=2000, deadline=time.time() + 120, marks=marks)
    except TimeoutError:
        return None
    total = sum(P.count([p[2][:G.body_count(bottom[j])] for j, p in enumerate(s[0])]) for s in sols.values())
    if total == 0 or total > target or len(sols) >= 2000:
        return None
    for i in range(nb + len(tops)):
        cat = bottom[i] if i < nb else tops[i - nb]
        for (wt, o) in cat['wishes']:
            if not holds_stored(i, wt, o):
                return None
    return {'rows': rows, 'marks': marks, 'paws': paws, 'cats': bottom + tops, 'tiling': list(tiling) + top_til,
            'solutions': total, 'seed': seed, 'bonus': None, 'nb': nb}


def run(specs, out_path):
    out = json.load(open(out_path)) if os.path.exists(out_path) else {}
    for spec in specs:
        if spec['id'] in out:
            continue
        t0 = time.time()
        res = None
        base = sum(ord(ch) * (i + 1) for i, ch in enumerate(spec['id']))
        for seed in range(1, 3000):
            sp = spec if seed < 25 else dict(spec, target=spec.get('target', 2) + 1)
            res = generate(sp, seed * 7919 + base)
            if res or time.time() - t0 > spec.get('budget', 900):
                break
        if not res:
            print(spec['id'], 'FAILED', round(time.time() - t0), flush=True)
            continue
        res['id'] = spec['id']; res['title'] = spec['title']; res['tip'] = spec.get('tip', '')
        out[spec['id']] = res
        nw = sum(len(c['wishes']) for c in res['cats'])
        print(f"{spec['id']:6s} {spec['title']:16s} cats={res['nb']}+{len(res['cats']) - res['nb']} wishes={nw} sols={res['solutions']} seed={seed} {time.time() - t0:.1f}s", flush=True)
        json.dump(out, open(out_path, 'w'), indent=1, default=list)


if __name__ == '__main__':
    for a in sys.argv[1:]:
        n = int(a)
        run([pile_spec(n)], 'ch13_%d.json' % n)

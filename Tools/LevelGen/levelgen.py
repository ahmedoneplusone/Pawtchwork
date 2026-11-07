#!/usr/bin/env python3
"""Pawtchwork level generator + solver.

Board chars (rows listed top first):
  '#' no quilt        '.' plain patch     's' sunny patch
  'p' pillow          'q' pillow in sun
  'b' book stack      't' teapot          'y' yarn ball      (fixed, blocked)
  'c' clutter         'C' clutter in sun  (blocked until tidied with a Helping Paw)
  'f' folded flap     'F' folded flap in sun (whole flap group unfolds for a Helping Paw)

Rotation step: (x, z) -> (z, -x)   (clockwise seen from above, Unity +90 deg about Y)
"""
import itertools
import json
import random
import sys
import time

SHAPES = {
    'M1': [(0, 0)],
    'I2': [(0, 1), (0, 0)],
    'I3': [(0, 1), (0, 0), (0, -1)],
    'L3': [(0, 1), (0, 0), (1, 0)],
    'I4': [(0, 2), (0, 1), (0, 0), (0, -1)],
    'L4': [(0, 1), (0, 0), (0, -1), (1, -1)],
    'J4': [(0, 1), (0, 0), (0, -1), (-1, -1)],
    'T4': [(0, 1), (0, 0), (1, 0), (-1, 0)],
    'S4': [(0, 1), (0, 0), (1, 0), (1, -1)],
    'Z4': [(0, 1), (0, 0), (-1, 0), (-1, -1)],
    'O4': [(0, 1), (0, 0), (1, 0), (1, 1)],
    'I5': [(0, 2), (0, 1), (0, 0), (0, -1), (0, -2)],
    'L5': [(0, 2), (0, 1), (0, 0), (0, -1), (1, -1)],
    'J5': [(0, 2), (0, 1), (0, 0), (0, -1), (-1, -1)],
    'U5': [(-1, 1), (-1, 0), (0, 0), (1, 0), (1, 1)],
    'V5': [(-1, 2), (-1, 1), (-1, 0), (0, 0), (1, 0)],
    'N5': [(1, 2), (1, 1), (0, 1), (0, 0), (0, -1)],
    'N5r': [(-1, 2), (-1, 1), (0, 1), (0, 0), (0, -1)],
    'W5': [(-1, 1), (-1, 0), (0, 0), (0, -1), (1, -1)],
    'P5': [(0, 1), (0, 0), (0, -1), (1, -1), (1, 0)],
    'P5r': [(0, 1), (0, 0), (0, -1), (-1, -1), (-1, 0)],
    'Z5': [(-1, 1), (0, 1), (0, 0), (0, -1), (1, -1)],
    'S5': [(1, 1), (0, 1), (0, 0), (0, -1), (-1, -1)],
}

SUN, SHADE, PILLOW, FRIEND, AVOID, YARN, SNUG = range(7)
WNAMES = ['SUN', 'SHADE', 'PILLOW', 'FRIEND', 'AVOID', 'YARN', 'SNUG']
WCS = ['Sun', 'Shade', 'Pillow', 'Friend', 'Avoid', 'Yarn', 'Snug']
PAIR = (FRIEND, AVOID)


def rot(c, k):
    x, z = c
    for _ in range(k % 4):
        x, z = z, -x
    return (x, z)


NB4 = ((1, 0), (-1, 0), (0, 1), (0, -1))


class Board:
    def __init__(self, rows):
        self.rows = rows
        self.H = len(rows)
        self.W = len(rows[0])
        self.cells = {}
        for i, row in enumerate(rows):
            z = self.H - 1 - i
            for x, ch in enumerate(row):
                if ch != '#':
                    self.cells[(x, z)] = ch
        self.sun = {c for c, ch in self.cells.items() if ch in 'sqCF'}
        self.pillow = {c for c, ch in self.cells.items() if ch in 'pq'}
        self.yarn = {c for c, ch in self.cells.items() if ch == 'y'}
        self.clutter = sorted(c for c, ch in self.cells.items() if ch in 'cC')
        self.base_free = {c for c, ch in self.cells.items() if ch in '.spq'}
        flap = {c for c, ch in self.cells.items() if ch in 'fF'}
        self.flaps = []
        seen = set()
        for c in sorted(flap):
            if c in seen:
                continue
            grp, st = set(), [c]
            while st:
                a = st.pop()
                if a in grp:
                    continue
                grp.add(a)
                for d in NB4:
                    n = (a[0] + d[0], a[1] + d[1])
                    if n in flap and n not in grp:
                        st.append(n)
            seen |= grp
            self.flaps.append(frozenset(grp))
        self.yarn_adj = set()
        for y in self.yarn:
            for d in NB4:
                self.yarn_adj.add((y[0] + d[0], y[1] + d[1]))

    def boundary(self, folded):
        active = set(self.cells) - folded
        out = set()
        for c in active:
            for d in NB4:
                if (c[0] + d[0], c[1] + d[1]) not in active:
                    out.add(c)
                    break
        return out


def placements_for(shape, free):
    """All (anchor, rot, cells) placements of shape fully inside free."""
    res = []
    seen = set()
    sc = SHAPES[shape]
    for k in range(4):
        rc = [rot(s, k) for s in sc]
        for t in free:
            for s in rc:
                ax, az = t[0] - s[0], t[1] - s[1]
                cells = tuple((ax + x, az + z) for (x, z) in rc)
                key = (frozenset(cells), cells[0])
                if key in seen:
                    continue
                if all(c in free for c in cells):
                    seen.add(key)
                    res.append(((ax, az), k, cells))
    return res


def unary_ok(wt, cells, B, boundary):
    if wt == SUN:
        return any(c in B.sun for c in cells)
    if wt == SHADE:
        return not any(c in B.sun for c in cells)
    if wt == PILLOW:
        return cells[0] in B.pillow
    if wt == YARN:
        return any(c in B.yarn_adj for c in cells)
    if wt == SNUG:
        return not any(c in boundary for c in cells)
    return True


def adjacent(ca, cb):
    sb = set(cb)
    for c in ca:
        for d in NB4:
            if (c[0] + d[0], c[1] + d[1]) in sb:
                return True
    return False


def solve(rows, cats, paws, cap=1000, rng=None, deadline=None):
    """Return dict solution_key -> (placements, combo). Each placement = (anchor, rot, cells)."""
    B = Board(rows)
    has_pillow = bool(B.pillow)
    options = [('c', c) for c in B.clutter] + [('f', i) for i in range(len(B.flaps))]
    sizes = [len(SHAPES[c['shape']]) for c in cats]
    total = sum(sizes)
    S = B.W + 2
    pairs = []
    for i, c in enumerate(cats):
        for (wt, o) in c['wishes']:
            if wt in PAIR:
                pairs.append((i, o, wt))
    sols = {}
    all_flap_cells = frozenset().union(*B.flaps) if B.flaps else frozenset()

    def bit(c):
        return 1 << ((c[1] + 1) * S + (c[0] + 1))

    for k in range(0, min(paws, len(options)) + 1):
        for combo in itertools.combinations(options, k):
            free = set(B.base_free)
            folded = set(all_flap_cells)
            must_cover = 0
            flap_groups = []
            for kind, v in combo:
                if kind == 'c':
                    free.add(v)
                    must_cover |= bit(v)
                else:
                    free |= B.flaps[v]
                    folded -= B.flaps[v]
                    flap_groups.append(sum(bit(c) for c in B.flaps[v]))
            if len(free) < total:
                continue
            spare = len(free) - total
            bnd = B.boundary(folded)
            FREE = 0
            for c in free:
                FREE |= bit(c)
            # placements per cat, bucketed by lowest bit
            by_low = []
            for i, cat in enumerate(cats):
                bucket = {}
                pl = placements_for(cat['shape'], free)
                if rng:
                    rng.shuffle(pl)
                for (anc, r, cells) in pl:
                    ok = True
                    for (wt, o) in cat['wishes']:
                        if wt not in PAIR and not unary_ok(wt, cells, B, bnd):
                            ok = False
                            break
                    if not ok:
                        continue
                    if has_pillow:
                        pass
                    m = 0
                    for c in cells:
                        m |= bit(c)
                    nb = ((m << 1) | (m >> 1) | (m << S) | (m >> S)) & ~m
                    low = (m & -m).bit_length() - 1
                    bucket.setdefault(low, []).append((m, nb, (anc, r, cells)))
                by_low.append(bucket)
            n = len(cats)
            min_size_left = lambda rem: min((sizes[i] for i in rem), default=99)
            placed = [None] * n

            def dfs(covered, remaining, spare_left):
                if deadline and time.time() > deadline:
                    raise TimeoutError
                if len(sols) >= cap:
                    return
                U = FREE & ~covered
                if U == 0:
                    if remaining:
                        return
                    # flap must have at least one covered-by-cat cell: check via placed masks
                    catmask = 0
                    for p in placed:
                        catmask |= p[0]
                    for fg in flap_groups:
                        if not (catmask & fg):
                            return
                    if must_cover & ~catmask:
                        return
                    key = tuple((frozenset(p[2][2]), p[2][2][0] if has_pillow else None) for p in placed)
                    if key not in sols:
                        sols[key] = ([p[2] for p in placed], combo)
                    return
                # isolated-cell pruning
                if min_size_left(remaining) > 1:
                    nbu = (U << 1) | (U >> 1) | (U << S) | (U >> S)
                    iso = U & ~nbu
                    if iso:
                        if bin(iso).count('1') > spare_left or (iso & must_cover):
                            return
                low = (U & -U).bit_length() - 1
                for i in list(remaining):
                    for (m, nb, info) in by_low[i].get(low, ()):
                        if m & covered:
                            continue
                        ok = True
                        for (a, b, wt) in pairs:
                            if a == i and placed[b] is not None:
                                adj = (m & placed[b][1]) != 0
                            elif b == i and placed[a] is not None:
                                adj = (m & placed[a][1]) != 0
                            else:
                                continue
                            if (wt == FRIEND and not adj) or (wt == AVOID and adj):
                                ok = False
                                break
                        if not ok:
                            continue
                        placed[i] = (m, nb, info)
                        remaining.discard(i)
                        dfs(covered | m, remaining, spare_left)
                        remaining.add(i)
                        placed[i] = None
                        if len(sols) >= cap:
                            return
                lowbit = 1 << low
                if spare_left > 0 and not (lowbit & must_cover):
                    dfs(covered | lowbit, remaining, spare_left - 1)

            dfs(0, set(range(n)), spare)
            if len(sols) >= cap:
                return sols
    return sols


# ---------------------------------------------------------------- generation

def random_tiling(free, shapes, rng, ncat_range, max_same=2, budget=20000):
    cells = sorted(free, key=lambda c: (c[1], c[0]))
    order = {c: i for i, c in enumerate(cells)}
    nodes = [0]
    lo, hi = ncat_range
    counts = {}

    def rec(covered, pieces):
        nodes[0] += 1
        if nodes[0] > budget:
            return None
        first = None
        for c in cells:
            if c not in covered:
                first = c
                break
        if first is None:
            return list(pieces) if lo <= len(pieces) <= hi else None
        remaining = len(cells) - len(covered)
        if len(pieces) + (remaining + 4) // 5 > hi:
            return None
        if len(pieces) + remaining < lo:
            return None
        shs = list(shapes)
        rng.shuffle(shs)
        for sh in shs:
            if counts.get(sh, 0) >= max_same:
                continue
            ks = [0, 1, 2, 3]
            rng.shuffle(ks)
            for k in ks:
                rc = [rot(s, k) for s in SHAPES[sh]]
                idxs = list(range(len(rc)))
                rng.shuffle(idxs)
                for si in idxs:
                    s = rc[si]
                    ax, az = first[0] - s[0], first[1] - s[1]
                    pc = tuple((ax + x, az + z) for (x, z) in rc)
                    if all(c in free and c not in covered for c in pc):
                        counts[sh] = counts.get(sh, 0) + 1
                        pieces.append((sh, (ax, az), k, pc))
                        r = rec(covered | set(pc), pieces)
                        if r:
                            return r
                        pieces.pop()
                        counts[sh] -= 1
        return None

    return rec(set(), [])


def grid_to_rows(grid, W, H):
    return [''.join(grid[(x, z)] for x in range(W)) for z in range(H - 1, -1, -1)]


def build_level(spec, rng):
    W, H = spec['w'], spec['h']
    grid = {(x, z): '.' for x in range(W) for z in range(H)}
    for (x, z) in spec.get('holes', []):
        grid[(x, z)] = '#'
    # flaps
    flap_specs = spec.get('flaps', [])  # list of (cells list, intended bool)
    flap_cells_all = set()
    intended_flaps = []
    for cells, intended in flap_specs:
        for c in cells:
            grid[c] = 'f'
            flap_cells_all.add(c)
        if intended:
            intended_flaps.append(set(cells))
    main = [c for c in grid if grid[c] == '.']
    # sun rectangles
    for (sw, sh) in spec.get('sun', []):
        for _ in range(50):
            x0 = rng.randrange(0, W - sw + 1)
            z0 = rng.randrange(0, H - sh + 1)
            rect = [(x, z) for x in range(x0, x0 + sw) for z in range(z0, z0 + sh)]
            if all(grid[c] != '#' for c in rect):
                for c in rect:
                    grid[c] = 's' if grid[c] == '.' else ('F' if grid[c] == 'f' else grid[c])
                break
    # pillows: segments in the top row of main area
    npil = spec.get('pillows', 0)
    if npil:
        topz = max(z for (x, z) in grid if grid[(x, z)] in '.s')
        row = [x for x in range(W) if grid[(x, topz)] in '.s']
        tries = 0
        placed = 0
        while placed < npil and tries < 50:
            tries += 1
            plen = spec.get('pillow_len', 2)
            x0 = rng.choice(row)
            seg = [(x, topz) for x in range(x0, x0 + plen)]
            if all(c in grid and grid[c] in '.s' for c in seg):
                # keep a gap between pillows
                if any((x0 - 1, topz) in grid and grid[(x0 - 1, topz)] in 'pq' for _ in [0]):
                    continue
                if (x0 + plen, topz) in grid and grid[(x0 + plen, topz)] in 'pq':
                    continue
                for c in seg:
                    grid[c] = 'q' if grid[c] == 's' else 'p'
                placed += 1
    # fixed props
    def free_plain():
        return [c for c in grid if grid[c] in '.s']
    for ch, cnt in (('b', spec.get('books', 0)), ('t', spec.get('teapots', 0)), ('y', spec.get('yarn', 0))):
        for _ in range(cnt):
            cand = free_plain()
            if ch == 'y':
                # yarn not on the edge so it has neighbours
                cand = [c for c in cand if 0 < c[0] < W - 1 or 0 < c[1] < H - 1] or cand
            c = rng.choice(cand)
            grid[c] = ch
    # clutter: used + decoy
    clutter_used, clutter_decoy = spec.get('clutter', (0, 0))
    used_cells = []
    for _ in range(clutter_used + clutter_decoy):
        cand = free_plain()
        c = rng.choice(cand)
        grid[c] = 'C' if grid[c] == 's' else 'c'
        used_cells.append(c)
    rng.shuffle(used_cells)
    intended_clear = set(used_cells[:clutter_used])
    rows = grid_to_rows(grid, W, H)
    B = Board(rows)
    free = set(B.base_free) | intended_clear
    for f in intended_flaps:
        free |= f
    spare = spec.get('spare', 0)
    if spare:
        cand = sorted(c for c in free if c not in intended_clear and grid[c] in '.s')
        rng.shuffle(cand)
        for c in cand[:spare]:
            free.discard(c)
    tiling = random_tiling(free, spec['shapes'], rng, spec['cats'], spec.get('max_same', 2))
    if not tiling:
        return None
    paws = clutter_used + len(intended_flaps)
    return rows, tiling, paws, intended_clear, intended_flaps


def candidate_wishes(rows, tiling, cats, spec, intended_folded):
    B = Board(rows)
    bnd = B.boundary(intended_folded)
    allowed = set(spec.get('wishtypes', []))
    maxw = spec.get('maxw', 1)
    out = []
    cellsets = [t[3] for t in tiling]
    for i, (sh, anc, k, cells) in enumerate(tiling):
        if len(cats[i]['wishes']) >= maxw:
            continue
        have = {w for (w, o) in cats[i]['wishes']}
        for wt in (SUN, SHADE, PILLOW, YARN, SNUG):
            if wt in allowed and wt not in have:
                if wt in (SUN, SHADE) and not B.sun:
                    continue
                if wt == PILLOW and not B.pillow:
                    continue
                if wt == YARN and not B.yarn:
                    continue
                if (wt == SUN and SHADE in have) or (wt == SHADE and SUN in have):
                    continue
                if unary_ok(wt, cells, B, bnd):
                    out.append((i, wt, -1))
        for j in range(len(tiling)):
            if j == i:
                continue
            # one pair wish per unordered pair
            if any(o == i and w in PAIR for (w, o) in cats[j]['wishes']):
                continue
            if any(o == j and w in PAIR for (w, o) in cats[i]['wishes']):
                continue
            adj = adjacent(cells, cellsets[j])
            if adj and FRIEND in allowed:
                out.append((i, FRIEND, j))
            if not adj and AVOID in allowed:
                out.append((i, AVOID, j))
    return out


def violates(sol_pl, B, i, wt, o, folded_cache):
    cells = sol_pl[0][i][2]
    if wt in PAIR:
        adj = adjacent(cells, sol_pl[0][o][2])
        return (wt == FRIEND and not adj) or (wt == AVOID and adj)
    combo = sol_pl[1]
    key = tuple(v for (kd, v) in combo if kd == 'f')
    if key not in folded_cache:
        folded = set(frozenset().union(*B.flaps)) if B.flaps else set()
        for v in key:
            folded -= B.flaps[v]
        folded_cache[key] = B.boundary(folded)
    return not unary_ok(wt, cells, B, folded_cache[key])


def generate(spec, seed, cap=1500, verbose=False):
    rng = random.Random(seed)
    built = None
    for attempt in range(80):
        built = build_level(spec, rng)
        if built:
            break
    if not built:
        return None
    rows, tiling, paws, intended_clear, intended_flaps = built
    B = Board(rows)
    folded = set(frozenset().union(*B.flaps)) if B.flaps else set()
    for f in intended_flaps:
        folded -= f
    cats = [{'shape': t[0], 'wishes': []} for t in tiling]
    target = spec.get('target', 3)
    require = list(spec.get('require', []))
    deadline = time.time() + spec.get('time', 60)
    try:
        while True:
            sols = solve(rows, cats, paws, cap=cap, rng=random.Random(rng.random()), deadline=deadline)
            n = len(sols)
            if verbose:
                print('   solutions', n, 'wishes', sum(len(c['wishes']) for c in cats))
            if n <= target and not require:
                break
            cands = candidate_wishes(rows, tiling, cats, spec, folded)
            if not cands:
                return None
            cache = {}
            scored = []
            for (i, wt, o) in cands:
                sc = sum(1 for s in sols.values() if violates(s, B, i, wt, o, cache))
                # prefer cats without wishes
                sc_adj = sc * (1.0 if not cats[i]['wishes'] else 0.7) + rng.random() * 0.5
                scored.append((sc_adj, sc, i, wt, o))
            pick = None
            if require:
                rt = require[0]
                pool = [s for s in scored if s[3] == rt]
                if pool:
                    pool.sort(reverse=True)
                    pick = pool[0]
                require.pop(0)
                if pick is None:
                    return None
            else:
                scored.sort(reverse=True)
                if scored[0][1] == 0:
                    return None
                pick = scored[0]
            _, sc, i, wt, o = pick
            cats[i]['wishes'].append((wt, o))
    except TimeoutError:
        return None
    # final exact count (up to target+1)
    try:
        final = solve(rows, cats, paws, cap=max(target, 1) + 1, deadline=time.time() + 120)
    except TimeoutError:
        return None
    if len(final) > target or len(final) == 0:
        return None
    # verify intended solution is valid
    return {
        'rows': rows, 'paws': paws, 'cats': cats, 'tiling': tiling,
        'solutions': len(final), 'seed': seed,
    }


# ---------------------------------------------------------------- specs

C1 = ['L3', 'I3', 'I2']
C2 = ['L3', 'I3', 'I2', 'I4', 'L4', 'J4', 'T4', 'O4']
C3 = ['L3', 'I3', 'I4', 'L4', 'J4', 'T4', 'S4', 'Z4', 'O4']
C4 = ['L3', 'I3', 'I4', 'L4', 'J4', 'T4', 'S4', 'Z4', 'O4', 'L5', 'J5', 'U5', 'P5', 'P5r', 'V5', 'N5', 'N5r']
C5 = C4 + ['W5', 'Z5', 'S5', 'I5']

ALLW1 = ['SUN', 'SHADE', 'PILLOW', 'FRIEND', 'AVOID']
ALLW2 = ALLW1 + ['YARN', 'SNUG']


def W(*names):
    return [WNAMES.index(n) for n in names]


def top_row_flap(W_, H_, x0=0, length=None):
    length = length or W_
    return [(x, H_ - 1) for x in range(x0, x0 + length)]


def side_flap(W_, H_, side, z0, length):
    x = 0 if side == 'L' else W_ - 1
    return [(x, z) for z in range(z0, z0 + length)]


SPECS = [
    # ---------------- Chapter 1: Morning Light
    dict(id='1-1', title='First Nap', w=3, h=2, shapes=['L3'], cats=(2, 2), target=99,
         tip='Drag each cat onto the quilt. Everyone needs a cozy spot!'),
    dict(id='1-2', title='Turn, Turn', w=3, h=3, shapes=['L3', 'I3'], cats=(3, 3), target=99,
         tip='Tap a cat to turn it around.'),
    dict(id='1-3', title='Bookworms', w=4, h=3, books=1, shapes=['L3', 'I3', 'I2', 'L4', 'J4'], cats=(3, 4), target=30,
         tip='Books are heavy. Nobody naps on a book stack.'),
    dict(id='1-4', title='Sunny Side', w=4, h=3, sun=[(2, 2)], shapes=C2, cats=(3, 4), wishtypes=W('SUN'),
         require=W('SUN'), target=6, tip='A sun icon means this cat wants to nap in a sunbeam.'),
    dict(id='1-5', title='Made in the Shade', w=4, h=4, sun=[(2, 2)], shapes=C2, cats=(4, 5),
         wishtypes=W('SUN', 'SHADE'), require=W('SHADE'), target=5,
         tip='A cloud means this cat hates the sun. Keep it in the shade.'),
    dict(id='1-6', title='Pillow Talk', w=4, h=4, pillows=1, shapes=C2, cats=(4, 5), wishtypes=W('PILLOW'),
         require=W('PILLOW'), target=5, tip='This cat wants to rest its head on the pillow.'),
    dict(id='1-7', title='Best Friends', w=5, h=4, books=1, shapes=C3, cats=(4, 6), wishtypes=W('FRIEND', 'SUN'),
         require=W('FRIEND'), target=4, sun=[(2, 2)], tip='A heart means two cats want to cuddle. Make them touch!'),
    dict(id='1-8', title='Grumpy Pants', w=5, h=4, sun=[(2, 2)], shapes=C3, cats=(4, 6),
         wishtypes=W('AVOID', 'FRIEND', 'SHADE'), require=W('AVOID'), target=3,
         tip='Grumpy! These two cats must not touch.'),
    dict(id='1-9', title='Morning Rush', w=5, h=5, sun=[(3, 2)], pillows=1, teapots=1, shapes=C3, cats=(5, 7),
         wishtypes=W(*ALLW1), target=3, maxw=1),
    dict(id='1-10', title='Full House', w=5, h=6, sun=[(2, 3)], pillows=2, books=1, shapes=C3, cats=(6, 8),
         wishtypes=W(*ALLW1), target=2, maxw=2),
    # ---------------- Chapter 2: Rainy Afternoon
    dict(id='2-1', title='Ball of Yarn', w=5, h=4, yarn=1, shapes=C3, cats=(4, 6), wishtypes=W('YARN', 'FRIEND'),
         require=W('YARN'), target=3, tip='This cat wants to play with the yarn ball. Put it right next to the yarn.'),
    dict(id='2-2', title='Sock Drawer', w=4, h=4, clutter=(1, 0), shapes=C3, cats=(3, 5), wishtypes=W('SUN', 'SHADE'),
         sun=[(2, 2)], target=4, tip='Somebody left a sock! Tap it to tidy up. It costs one Helping Paw.'),
    dict(id='2-3', title='Choose Wisely', w=5, h=4, clutter=(1, 1), shapes=C3, cats=(4, 6),
         wishtypes=W('FRIEND', 'AVOID', 'YARN'), yarn=1, target=3,
         tip='Only one Helping Paw, but two messes. Which one should go?'),
    dict(id='2-4', title='Snug as a Bug', w=5, h=5, shapes=C3, cats=(5, 7), wishtypes=W('SNUG', 'FRIEND'),
         require=W('SNUG'), target=3, books=1, tip='Snug cats don\'t want to touch the edge of the quilt.'),
    dict(id='2-5', title='Puddle Jumpers', w=5, h=5, sun=[(2, 2)], yarn=1, clutter=(1, 1), shapes=C4, cats=(5, 6),
         wishtypes=W(*ALLW2), target=3, maxw=1),
    dict(id='2-6', title='Laundry Day', w=5, h=5, clutter=(2, 1), pillows=1, shapes=C4, cats=(5, 7),
         wishtypes=W(*ALLW2), target=2, maxw=2),
    dict(id='2-7', title='Patchy Quilt', w=6, h=5, holes=[(0, 0), (5, 0), (0, 4)], sun=[(2, 2)], shapes=C4,
         cats=(5, 7), wishtypes=W(*ALLW2), target=2, maxw=2),
    dict(id='2-8', title='Rain on the Roof', w=6, h=5, teapots=1, yarn=1, clutter=(1, 1), shapes=C4, cats=(6, 7),
         wishtypes=W(*ALLW2), target=2, maxw=2),
    dict(id='2-9', title='Tea for Two', w=6, h=6, teapots=2, sun=[(2, 3)], pillows=1, clutter=(1, 2), shapes=C4,
         cats=(6, 8), wishtypes=W(*ALLW2), target=2, maxw=2),
    dict(id='2-10', title='Cat Pile', w=6, h=6, holes=[(0, 5), (5, 5)], sun=[(3, 2)], yarn=1, clutter=(2, 1),
         shapes=C4, cats=(7, 9), wishtypes=W(*ALLW2), target=1, maxw=2, time=120),
    # ---------------- Chapter 3: Cozy Evening
    dict(id='3-1', title='Unfold the Fun', w=4, h=5, flaps=[(top_row_flap(4, 5), True)], shapes=C3, cats=(4, 5),
         wishtypes=W('SUN', 'FRIEND'), sun=[(2, 2)], target=3,
         tip='The quilt is folded! Tap the folded edge to open it up. It costs one Helping Paw.'),
    dict(id='3-2', title='Fold or Tidy', w=5, h=5, flaps=[(top_row_flap(5, 5), False)], clutter=(1, 0), shapes=C3,
         cats=(4, 6), wishtypes=W('SHADE', 'AVOID', 'SNUG'), sun=[(2, 2)], target=3,
         tip='One Helping Paw: unfold the quilt, or tidy the mess? Only one way works.'),
    dict(id='3-3', title='Lamplight', w=5, h=6, flaps=[(side_flap(5, 6, 'R', 1, 3), True)], books=1, pillows=1,
         shapes=C4, cats=(5, 7), wishtypes=W(*ALLW2), target=2, maxw=2),
    dict(id='3-4', title='Blanket Fort', w=6, h=6, flaps=[(top_row_flap(6, 6, 1, 4), True)], clutter=(1, 1),
         holes=[(0, 5), (5, 5)], shapes=C4, cats=(6, 8), wishtypes=W(*ALLW2), target=2, maxw=2),
    dict(id='3-5', title='Fireside', w=6, h=6, sun=[(3, 2)], yarn=1, teapots=1, clutter=(1, 1), shapes=C4,
         cats=(6, 8), wishtypes=W(*ALLW2), target=2, maxw=2),
    dict(id='3-6', title='Midnight Snack', w=6, h=6, flaps=[(side_flap(6, 6, 'L', 0, 3), False)], clutter=(2, 1),
         pillows=2, shapes=C4, cats=(6, 8), wishtypes=W(*ALLW2), target=2, maxw=2),
    dict(id='3-7', title='Starry Window', w=6, h=7, flaps=[(top_row_flap(6, 7), True)], sun=[(2, 3)], yarn=1,
         clutter=(1, 1), shapes=C5, cats=(7, 9), wishtypes=W(*ALLW2), target=2, maxw=2, time=150),
    dict(id='3-8', title='Sleepy Heads', w=6, h=7, pillows=2, sun=[(3, 2)], books=1, clutter=(1, 2), shapes=C5,
         cats=(7, 9), wishtypes=W(*ALLW2), target=1, maxw=2, time=150),
    dict(id='3-9', title='Big Cuddle', w=7, h=7, holes=[(0, 0), (6, 0)], flaps=[(side_flap(7, 7, 'R', 2, 3), True)],
         sun=[(3, 3)], yarn=1, clutter=(1, 1), shapes=C5, cats=(8, 10), wishtypes=W(*ALLW2), target=1, maxw=2,
         time=200),
    dict(id='3-10', title='Purrfect Patchwork', w=7, h=8, flaps=[(top_row_flap(7, 8, 1, 5), True)], pillows=2,
         sun=[(3, 3)], teapots=1, yarn=1, clutter=(1, 2), shapes=C5, cats=(9, 11), wishtypes=W(*ALLW2), target=1,
         maxw=2, time=240),
]


def main():
    only = sys.argv[1:] if len(sys.argv) > 1 else None
    out = {}
    try:
        with open('levels.json') as f:
            out = json.load(f)
    except FileNotFoundError:
        pass
    for spec in SPECS:
        if only and spec['id'] not in only:
            continue
        t0 = time.time()
        res = None
        for seed in range(1, 400):
            res = generate(spec, seed * 7919 + sum(ord(ch) * (i + 1) for i, ch in enumerate(spec['id'])))
            if res:
                break
            if time.time() - t0 > spec.get('budget', 600):
                break
        if not res:
            print(spec['id'], 'FAILED', flush=True)
            continue
        res['id'] = spec['id']
        res['title'] = spec['title']
        res['tip'] = spec.get('tip', '')
        out[spec['id']] = res
        nw = sum(len(c['wishes']) for c in res['cats'])
        print(f"{spec['id']:5s} {spec['title']:22s} cats={len(res['cats'])} wishes={nw} paws={res['paws']} "
              f"sols={res['solutions']} seed={res['seed']} {time.time() - t0:.1f}s", flush=True)
        for r in res['rows']:
            print('      ', r)
        with open('levels.json', 'w') as f:
            json.dump(out, f, indent=1, default=list)


if __name__ == '__main__':
    main()

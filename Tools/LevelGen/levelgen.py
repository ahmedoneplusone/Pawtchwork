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
import os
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

SUN, SHADE, PILLOW, FRIEND, AVOID, YARN, SNUG, BOX, WARM, COOL = range(10)
WNAMES = ['SUN', 'SHADE', 'PILLOW', 'FRIEND', 'AVOID', 'YARN', 'SNUG', 'BOX', 'WARM', 'COOL']
WCS = ['Sun', 'Shade', 'Pillow', 'Friend', 'Avoid', 'Yarn', 'Snug', 'Box', 'Warm', 'Cool']
PAIR = (FRIEND, AVOID)


def rot(c, k):
    x, z = c
    for _ in range(k % 4):
        x, z = z, -x
    return (x, z)


NB4 = ((1, 0), (-1, 0), (0, 1), (0, -1))


class Board:
    def __init__(self, rows, marks=None):
        self.rows = rows
        self.marks = marks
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
        # house rules (chapter 12): 'A'..'H' boxes, '1'..'4' futons, 'w' wet, 'k' sparks, 'v' windy corner,
        # 'o' hot-water bottle squares (each connected group is one bottle), 'h' warm by the hearth
        self.region, self.wet, self.spark, self.windy, self.warm = {}, set(), set(), set(), set()
        bottle = set()
        for i, row in enumerate(marks or []):
            z = self.H - 1 - i
            for x, ch in enumerate(row):
                c = (x, z)
                if 'A' <= ch <= 'H':
                    self.region[c] = 1 + ord(ch) - ord('A')
                elif '1' <= ch <= '4':
                    self.region[c] = 11 + int(ch) - 1
                elif ch == 'w':
                    self.wet.add(c)
                elif ch == 'k':
                    self.spark.add(c)
                elif ch == 'v':
                    self.windy.add(c)
                elif ch == 'h':
                    self.warm.add(c)
                elif ch == 'o':
                    bottle.add(c)
        self.bottles, self.bottle_of = [], {}
        for c in sorted(bottle):
            if c in self.bottle_of:
                continue
            grp, st = set(), [c]
            while st:
                a = st.pop()
                if a in grp:
                    continue
                grp.add(a)
                for d in NB4:
                    n = (a[0] + d[0], a[1] + d[1])
                    if n in bottle and n not in grp:
                        st.append(n)
            for a in grp:
                self.bottle_of[a] = len(self.bottles)
            self.bottles.append(frozenset(grp))
        self.has_rules = bool(self.region or self.wet or self.spark or self.windy or self.bottles)
        self.boxes = {c for c, r in self.region.items() if 1 <= r <= 8}

    def boundary(self, folded):
        active = set(self.cells) - folded
        out = set()
        for c in active:
            for d in NB4:
                if (c[0] + d[0], c[1] + d[1]) not in active:
                    out.add(c)
                    break
        return out


def rule_ok(B, cells, nb):
    """The house rules (chapter 12) for a piece lying on these squares: cells = body head first .. tail end, then any
    toy squares; nb = body squares. A piece never mixes regions (a cat in a box fits inside it, nobody lies across the
    futon gap); a hot-water bottle is all one cat's; no head on a wet square; no tail on a sparky square; a windy
    corner is held by a big cat's body (five squares)."""
    if B is None or not B.has_rules:
        return True
    r0 = B.region.get(cells[0], 0)
    for i, c in enumerate(cells):
        if B.region.get(c, 0) != r0:
            return False
        b = B.bottle_of.get(c)
        if b is not None and not B.bottles[b] <= set(cells):
            return False
        if c in B.windy and (i >= nb or nb < 5):
            return False
    if cells[0] in B.wet or cells[nb - 1] in B.spark:
        return False
    return True


def piece_cells(cat):
    """Cells of a piece in shape space: the cat's body (head first), then its toy cell if it carries one."""
    sc = list(SHAPES[cat['shape']])
    if cat.get('toy') is not None:
        sc.append(tuple(cat['toy']))
    if cat.get('toy2') is not None:
        sc.append(tuple(cat['toy2']))
    return sc


class Ctx:
    """What the toys with powers change for one arrangement: a night-light lights its own square and the four
    around it (they count as sun), a carried yarn ball counts as yarn for every other cat."""

    def __init__(self, B, cats, cellsets):
        self.sun = B.sun
        self.yarn_adj = [B.yarn_adj] * len(cats)
        lit = set()
        carried = []
        for i, c in enumerate(cats):
            p = c.get('power')
            if not p or cellsets[i] is None:
                continue
            toy = cellsets[i][body_count(c)]
            if p == 'light':
                lit.add(toy)
                for d in NB4:
                    lit.add((toy[0] + d[0], toy[1] + d[1]))
            elif p == 'yarn':
                carried.append((i, toy))
        if lit:
            self.sun = set(B.sun) | lit
        if carried:
            self.yarn_adj = []
            for i in range(len(cats)):
                ya = set(B.yarn_adj)
                for (j, t) in carried:
                    if j != i:
                        for d in NB4:
                            ya.add((t[0] + d[0], t[1] + d[1]))
                self.yarn_adj.append(ya)


def has_power(cats, kind=None):
    return any(c.get('power') and (kind is None or c.get('power') == kind) for c in cats)


def body_count(cat):
    return len(SHAPES[cat['shape']])


def placements_for(cat, free, B=None):
    """All (anchor, rot, cells) placements of a piece fully inside free. A toy cell, if any, is the last cell.
    With a board that has house rules, only placements that keep them."""
    res = []
    seen = set()
    sc = piece_cells(cat)
    nb = body_count(cat)
    for k in range(4):
        rc = [rot(s, k) for s in sc]
        for t in free:
            for s in rc:
                ax, az = t[0] - s[0], t[1] - s[1]
                cells = tuple((ax + x, az + z) for (x, z) in rc)
                key = (frozenset(cells[:nb]), cells[0], cells[nb:nb + 1], frozenset(cells[nb + 1:]))
                if key in seen:
                    continue
                if all(c in free for c in cells):
                    seen.add(key)
                    if B is not None and not rule_ok(B, cells, nb):
                        continue
                    res.append(((ax, az), k, cells))
    return res


def unary_ok(wt, cells, B, boundary, ctx=None, i=0):
    sun = ctx.sun if ctx else B.sun
    if wt == SUN:
        return any(c in sun for c in cells)
    if wt == SHADE:
        return not any(c in sun for c in cells)
    if wt == PILLOW:
        return cells[0] in B.pillow
    if wt == YARN:
        ya = ctx.yarn_adj[i] if ctx else B.yarn_adj
        return any(c in ya for c in cells)
    if wt == SNUG:
        return not any(c in boundary for c in cells)
    if wt == BOX:
        return any(c in B.boxes for c in cells)
    if wt == WARM:
        return any(c in B.warm for c in cells)
    if wt == COOL:
        return not any(c in B.warm for c in cells)
    return True


def adjacent(ca, cb):
    sb = set(cb)
    for c in ca:
        for d in NB4:
            if (c[0] + d[0], c[1] + d[1]) in sb:
                return True
    return False


def solve(rows, cats, paws, cap=1000, rng=None, deadline=None, marks=None):
    """Return dict solution_key -> (placements, combo). Each placement = (anchor, rot, cells)."""
    B = Board(rows, marks)
    has_pillow = bool(B.pillow)
    options = [('c', c) for c in B.clutter] + [('f', i) for i in range(len(B.flaps))]
    sizes = [len(piece_cells(c)) for c in cats]
    nbs = [body_count(c) for c in cats]
    total = sum(sizes)
    S = B.W + 2
    pairs = []
    for i, c in enumerate(cats):
        for (wt, o) in c['wishes']:
            if wt in PAIR:
                pairs.append((i, o, wt))
    sols = {}
    all_flap_cells = frozenset().union(*B.flaps) if B.flaps else frozenset()
    late = set()
    if has_power(cats, 'light'):
        late |= {SUN, SHADE}
    if has_power(cats, 'yarn'):
        late.add(YARN)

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
                pl = placements_for(cat, free, B)
                if rng:
                    rng.shuffle(pl)
                for (anc, r, cells) in pl:
                    body = cells[:nbs[i]]
                    ok = True
                    for (wt, o) in cat['wishes']:
                        if wt in PAIR:
                            continue
                        if wt in late:
                            # a body lying in real sun can never be in the shade, whatever the lights do
                            if wt == SHADE and any(c in B.sun for c in body):
                                ok = False
                                break
                            continue
                        if not unary_ok(wt, body, B, bnd):
                            ok = False
                            break
                    if not ok:
                        continue
                    m = 0
                    for c in cells:
                        m |= bit(c)
                    mb = 0
                    for c in body:
                        mb |= bit(c)
                    # only the cat itself touches friends and rivals: neighbours of the body, tested against bodies
                    nb = ((mb << 1) | (mb >> 1) | (mb << S) | (mb >> S)) & ~mb
                    low = (m & -m).bit_length() - 1
                    bucket.setdefault(low, []).append((m, nb, (anc, r, cells), mb))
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
                    if late:
                        ctx = Ctx(B, cats, [p[2][2] for p in placed])
                        for j, cat in enumerate(cats):
                            for (wt, o) in cat['wishes']:
                                if wt in late and not unary_ok(wt, placed[j][2][2][:nbs[j]], B, bnd, ctx, j):
                                    return
                    key = tuple((frozenset(p[2][2][:nbs[j]]), p[2][2][nbs[j]:nbs[j] + 1], frozenset(p[2][2][nbs[j] + 1:]),
                                 p[2][2][0] if has_pillow else None)
                                for j, p in enumerate(placed))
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
                    for (m, nb, info, mb) in by_low[i].get(low, ()):
                        if m & covered:
                            continue
                        ok = True
                        for (a, b, wt) in pairs:
                            if a == i and placed[b] is not None:
                                adj = (mb & placed[b][1]) != 0
                            elif b == i and placed[a] is not None:
                                adj = (mb & placed[a][1]) != 0
                            else:
                                continue
                            if (wt == FRIEND and not adj) or (wt == AVOID and adj):
                                ok = False
                                break
                        if not ok:
                            continue
                        placed[i] = (m, nb, info, mb)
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

def random_tiling(free, shapes, rng, ncat_range, max_same=2, budget=20000, B=None):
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
                    if all(c in free and c not in covered for c in pc) and rule_ok(B, pc, len(pc)):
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
    marks = make_marks(spec, grid, W, H, rng)
    if marks is None:
        return None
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
        return [c for c in grid if grid[c] in '.s' and marks.get(c, '.') in '.12345678']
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
    mrows = grid_to_rows({(x, z): marks.get((x, z), '.') for x in range(W) for z in range(H)}, W, H) if marks else None
    B = Board(rows, mrows)
    free = set(B.base_free) | intended_clear
    for f in intended_flaps:
        free |= f
    spare = spec.get('spare', 0)
    if spare:
        cand = sorted(c for c in free if c not in intended_clear and grid[c] in '.s')
        rng.shuffle(cand)
        for c in cand[:spare]:
            free.discard(c)
    tiling = random_tiling(free, spec['shapes'], rng, spec['cats'], spec.get('max_same', 2), B=B)
    if not tiling:
        return None
    paws = clutter_used + len(intended_flaps)
    return rows, tiling, paws, intended_clear, intended_flaps, mrows


def make_marks(spec, grid, W, H, rng):
    """The house-rule marks of a level (chapter 12) as {cell: char}: an empty dict for a level without them, None when
    the spec cannot be laid out (try again)."""
    m = {}
    open_ = lambda c: c in grid and grid[c] != '#' and grid[c] not in 'fF'
    for (bw, bh) in spec.get('boxes', []):
        letter = chr(ord('A') + len({v for v in m.values() if 'A' <= v <= 'H'}))
        for _ in range(60):
            if rng.random() < 0.5:
                bw, bh = bh, bw
            x0, z0 = rng.randrange(0, W - bw + 1), rng.randrange(0, H - bh + 1)
            rect = [(x, z) for x in range(x0, x0 + bw) for z in range(z0, z0 + bh)]
            ring = [(x, z) for x in range(x0 - 1, x0 + bw + 1) for z in range(z0 - 1, z0 + bh + 1)]
            # boxes keep a square apart, on open quilt
            if all(open_(c) for c in rect) and not any(c in m for c in ring):
                for c in rect:
                    m[c] = letter
                break
        else:
            return None
    if spec.get('futon'):
        axis, at = spec['futon']
        for (x, z) in grid:
            if grid[(x, z)] != '#':
                m[(x, z)] = '1' if (x if axis == 'v' else z) < at else '2'
    if 'tide' in spec:
        top = H - 1
        for x in range(W):
            if open_((x, top)):
                m[(x, top)] = 'w'
        second = [(x, top - 1) for x in range(W) if open_((x, top - 1))]
        for c in rng.sample(second, min(spec['tide'], len(second))):
            m[c] = 'w'
    if 'sparks' in spec:
        r = spec['sparks']
        for (x, z) in grid:
            if open_((x, z)) and (W - 1 - x) + (H - 1 - z) <= r:
                m[(x, z)] = 'k'
    if 'windy' in spec:
        corners = {'bl': (0, 0), 'br': (W - 1, 0), 'tl': (0, H - 1), 'tr': (W - 1, H - 1)}
        for k in spec['windy']:
            c = corners[k]
            if not open_(c):
                return None
            m[c] = 'v'
    for (bw, bh) in spec.get('bottle', []):
        for _ in range(60):
            if rng.random() < 0.5:
                bw, bh = bh, bw
            x0, z0 = rng.randrange(0, W - bw + 1), rng.randrange(0, H - bh + 1)
            rect = [(x, z) for x in range(x0, x0 + bw) for z in range(z0, z0 + bh)]
            ring = [(x, z) for x in range(x0 - 1, x0 + bw + 1) for z in range(z0 - 1, z0 + bh + 1)]
            if all(open_(c) and grid[c] in '.s' for c in rect) and not any(m.get(c) == 'o' for c in ring):
                for c in rect:
                    m[c] = 'o'
                break
        else:
            return None
    if 'hearth' in spec:
        r = spec['hearth']
        cx = (W - 1) / 2.0
        for (x, z) in grid:
            if open_((x, z)) and ((x - cx) ** 2 + ((H - 1 - z) * 1.25) ** 2) ** 0.5 <= r:
                m[(x, z)] = 'h'
    return m


def candidate_wishes(rows, tiling, cats, spec, intended_folded, marks=None):
    B = Board(rows, marks)
    bnd = B.boundary(intended_folded)
    allowed = set(spec.get('wishtypes', []))
    maxw = spec.get('maxw', 1)
    out = []
    cellsets = [t[3][:body_count(cats[j])] for j, t in enumerate(tiling)]
    ctx = Ctx(B, cats, [t[3] for t in tiling]) if has_power(cats) else None
    any_sun = bool(B.sun) or has_power(cats, 'light')
    any_yarn = bool(B.yarn) or has_power(cats, 'yarn')
    for i, (sh, anc, k, allcells) in enumerate(tiling):
        cells = cellsets[i]
        if len(cats[i]['wishes']) >= maxw:
            continue
        have = {w for (w, o) in cats[i]['wishes']}
        for wt in (SUN, SHADE, PILLOW, YARN, SNUG, BOX, WARM, COOL):
            if wt in allowed and wt not in have:
                if wt in (SUN, SHADE) and not any_sun:
                    continue
                if wt == BOX and not B.boxes:
                    continue
                if wt in (WARM, COOL) and (not B.warm or ({WARM, COOL} & have)):
                    continue
                if wt == PILLOW and not B.pillow:
                    continue
                if wt == YARN and not any_yarn:
                    continue
                if (wt == SUN and SHADE in have) or (wt == SHADE and SUN in have):
                    continue
                if unary_ok(wt, cells, B, bnd, ctx, i):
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


def violates(sol_pl, B, i, wt, o, folded_cache, nbs, cats=None):
    cells = sol_pl[0][i][2][:nbs[i]]
    if wt in PAIR:
        adj = adjacent(cells, sol_pl[0][o][2][:nbs[o]])
        return (wt == FRIEND and not adj) or (wt == AVOID and adj)
    combo = sol_pl[1]
    key = tuple(v for (kd, v) in combo if kd == 'f')
    if key not in folded_cache:
        folded = set(frozenset().union(*B.flaps)) if B.flaps else set()
        for v in key:
            folded -= B.flaps[v]
        folded_cache[key] = B.boundary(folded)
    ctx = None
    if cats is not None and has_power(cats):
        ck = ('ctx', id(sol_pl))
        if ck not in folded_cache:
            folded_cache[ck] = Ctx(B, cats, [p[2] for p in sol_pl[0]])
        ctx = folded_cache[ck]
    return not unary_ok(wt, cells, B, folded_cache[key], ctx, i)


def toy_options(pcells):
    """Ways to read a tiled piece as 'cat body + toy'.
    Returns (score, body shape, anchor, rot, body cells, toy cell, toy cell in shape space)."""
    P = set(pcells)
    n = len(pcells)
    out, seen = [], set()
    if n < 3:
        return out

    def adj(a, b):
        return abs(a[0] - b[0]) + abs(a[1] - b[1]) == 1

    for sh, sc in SHAPES.items():
        if len(sc) != n - 1:
            continue
        for k in range(4):
            rc = [rot(c, k) for c in sc]
            for toy in pcells:
                body = P - {toy}
                for b0 in body:
                    ax, az = b0[0] - rc[0][0], b0[1] - rc[0][1]
                    cells = tuple((ax + x, az + z) for (x, z) in rc)
                    if set(cells) != body or (sh, k, ax, az, toy) in seen:
                        continue
                    seen.add((sh, k, ax, az, toy))
                    head, chest, tail = cells[0], cells[1], cells[-1]
                    fwd = (head[0] - chest[0], head[1] - chest[1])
                    if adj(toy, head) and (toy[0] - head[0], toy[1] - head[1]) != fwd:
                        score = 3.0          # cuddled against the cheek
                    elif adj(toy, chest):
                        score = 3.0          # hugged to the chest
                    elif adj(toy, tail):
                        score = 2.0          # under the back paws / in the tail
                    elif adj(toy, head):
                        score = 0.8          # above the head
                    else:
                        score = 1.2
                    out.append((score, sh, (ax, az), k, cells, toy, rot((toy[0] - ax, toy[1] - az), (4 - k) % 4)))
    return out


def scarf_options(pcells):
    """Ways to read a tiled piece as 'cat body + a two-square toy' (a scarf trailing from the cat).
    Returns (body shape, anchor, rot, body cells, toy cell 1, toy cell 2, both in shape space)."""
    P = set(pcells)
    n = len(pcells)
    out, seen = [], set()
    if n < 4:
        return out

    def adj(a, b):
        return abs(a[0] - b[0]) + abs(a[1] - b[1]) == 1

    for sh, sc in SHAPES.items():
        if len(sc) != n - 2 or len(sc) < 2:
            continue
        for k in range(4):
            rc = [rot(c, k) for c in sc]
            for b0 in pcells:
                ax, az = b0[0] - rc[0][0], b0[1] - rc[0][1]
                cells = tuple((ax + x, az + z) for (x, z) in rc)
                if not set(cells) <= P:
                    continue
                rest = sorted(P - set(cells))
                if len(rest) != 2 or not adj(rest[0], rest[1]):
                    continue
                for t1, t2 in ((rest[0], rest[1]), (rest[1], rest[0])):
                    # the scarf starts at the cat and trails away from it
                    if not any(adj(t1, b) for b in cells) or (sh, k, ax, az, t1) in seen:
                        continue
                    seen.add((sh, k, ax, az, t1))
                    loc = lambda t: rot((t[0] - ax, t[1] - az), (4 - k) % 4)
                    out.append((sh, (ax, az), k, cells, t1, t2, loc(t1), loc(t2)))
    return out


def generate(spec, seed, cap=1500, verbose=False):
    rng = random.Random(seed)
    built = None
    for attempt in range(80):
        built = build_level(spec, rng)
        if built:
            break
    if not built:
        return None
    rows, tiling, paws, intended_clear, intended_flaps, marks = built
    B = Board(rows, marks)
    folded = set(frozenset().union(*B.flaps)) if B.flaps else set()
    for f in intended_flaps:
        folded -= f
    cats = [{'shape': t[0], 'wishes': [], 'toy': None} for t in tiling]
    # kittens (chapter 11): a one-square cat is a kitten that wants to nap right next to its mum, a grown cat it
    # touches in the stored answer (a Friend wish that is there from the start). 'same_mum' keeps a litter together.
    kmin, kmax = spec.get('kittens', (0, 0))
    kits = [i for i, t in enumerate(tiling) if t[0] == 'M1']
    if kits or kmax:
        if not (kmin <= len(kits) <= kmax):
            return None
        mums_of = {i: [j for j, t in enumerate(tiling) if t[0] != 'M1' and adjacent(tiling[i][3], t[3])] for i in kits}
        if any(not m for m in mums_of.values()):
            return None
        if spec.get('same_mum') and len(kits) > 1:
            common = set(mums_of[kits[0]])
            for i in kits[1:]:
                common &= set(mums_of[i])
            if not common:
                return None
            mum = rng.choice(sorted(common))
            for i in kits:
                cats[i]['kitten'] = mum
        else:
            for i in kits:
                cats[i]['kitten'] = rng.choice(mums_of[i])
        for i in kits:
            cats[i]['wishes'].append((FRIEND, cats[i]['kitten']))
    # some cats bring a toy: one cell of their piece becomes the toy, the rest is a (smaller) cat
    tmin, tmax = spec.get('toys', (0, 0))
    if tmax > 0:
        tiling = list(tiling)
        idx = list(range(len(tiling)))
        rng.shuffle(idx)
        want, made = rng.randint(tmin, tmax), 0
        # a teaching level about a place wish (shade, snug): start from a toy that really makes the point
        forced = None
        demo = spec.get('toy_demo', [])
        if demo and demo[0] in (SHADE, SNUG) and spec.get('steer_demo'):
            bnd0 = B.boundary(folded)
            fpool = []
            for i, t in enumerate(tiling):
                for o in toy_options(t[3]):
                    if demo[0] == SNUG and o[5] in bnd0 and unary_ok(SNUG, o[4], B, bnd0):
                        fpool.append((i, o))
                    if demo[0] == SHADE and o[5] in B.sun and unary_ok(SHADE, o[4], B, bnd0):
                        fpool.append((i, o))
            if fpool:
                forced = rng.choice(fpool)
                idx.remove(forced[0])
                idx.insert(0, forced[0])
        for i in idx:
            if made >= want:
                break
            opts = toy_options(tiling[i][3])
            if not opts:
                continue
            r, acc, pick_o = rng.random() * sum(o[0] for o in opts), 0.0, opts[-1]
            for o in opts:
                acc += o[0]
                if acc >= r:
                    pick_o = o
                    break
            if forced and i == forced[0]:
                pick_o = forced[1]
            _, sh, anc, k, cells, toyabs, toyloc = pick_o
            tiling[i] = (sh, anc, k, tuple(cells) + (toyabs,))
            cats[i] = {'shape': sh, 'wishes': [], 'toy': toyloc}
            made += 1
        if made < tmin:
            return None
    # toys with powers: a two-square scarf, a night-light, a carried yarn ball
    powers = dict(spec.get('powers', {}))
    for _ in range(powers.get('scarf', 0)):
        tiling = list(tiling)
        pool = []
        for i, t in enumerate(tiling):
            if cats[i]['toy'] is None:
                for o in scarf_options(t[3]):
                    pool.append((i, o))
        if not pool:
            return None
        i, (sh, anc, k, cells, t1, t2, l1, l2) = rng.choice(pool)
        tiling[i] = (sh, anc, k, tuple(cells) + (t1, t2))
        cats[i] = {'shape': sh, 'wishes': [], 'toy': l1, 'toy2': l2}
    for kind in ('light', 'yarn'):
        for _ in range(powers.get(kind, 0)):
            pool = [i for i, c in enumerate(cats) if c['toy'] is not None and not c.get('toy2') and not c.get('power')]
            if kind == 'light':
                # a light is only worth having where it reaches squares that are not sunny already
                good = []
                for i in pool:
                    t = tiling[i][3][body_count(cats[i])]
                    if sum(1 for d in NB4 if (t[0] + d[0], t[1] + d[1]) in B.cells and (t[0] + d[0], t[1] + d[1]) not in B.sun) >= 2:
                        good.append(i)
                pool = good
            if not pool:
                return None
            cats[rng.choice(pool)]['power'] = kind
    nbs = [body_count(c) for c in cats]
    # a toy changes which squares are the head, the tail and the cat itself: the house rules must still hold
    if B.has_rules:
        for i, t in enumerate(tiling):
            if not rule_ok(B, t[3], nbs[i]):
                return None
    # teaching: a wish that only comes true because of the power
    for kind in spec.get('power_demo', []):
        ctx = Ctx(B, cats, [t[3] for t in tiling])
        pool = []
        for i, c in enumerate(cats):
            if c['wishes']:
                continue
            body = tiling[i][3][:nbs[i]]
            if kind == 'light' and not any(x in B.sun for x in body) and any(x in ctx.sun for x in body):
                pool.append((i, SUN, -1))
            if kind == 'yarn' and c.get('power') != 'yarn' and not any(x in B.yarn_adj for x in body) and any(x in ctx.yarn_adj[i] for x in body):
                pool.append((i, YARN, -1))
        if not pool:
            return None
        i, w_, o = rng.choice(pool)
        cats[i]['wishes'].append((w_, o))
    # teaching levels: a wish that only works because the toy does not count
    for wt in spec.get('toy_demo', []):
        bnd0 = B.boundary(folded)
        pool = []
        for i, c in enumerate(cats):
            if c['toy'] is None or c['wishes']:
                continue
            body, toy = tiling[i][3][:nbs[i]], tiling[i][3][nbs[i]]
            if wt == SHADE and toy in B.sun and unary_ok(SHADE, body, B, bnd0):
                pool.append((i, wt, -1))
            if wt == SNUG and toy in bnd0 and unary_ok(SNUG, body, B, bnd0):
                pool.append((i, wt, -1))
            if wt in PAIR:
                for j in range(len(cats)):
                    if j == i:
                        continue
                    bj = tiling[j][3][:nbs[j]]
                    if wt == AVOID and adjacent([toy], bj) and not adjacent(body, bj):
                        pool.append((i, wt, j))
                    if wt == FRIEND and adjacent(body, bj):
                        pool.append((i, wt, j))
        if not pool:
            return None
        i, w_, o = rng.choice(pool)
        cats[i]['wishes'].append((w_, o))
    target = spec.get('target', 3)
    require = list(spec.get('require', []))
    deadline = time.time() + spec.get('time', 60)
    try:
        while True:
            sols = solve(rows, cats, paws, cap=cap, rng=random.Random(rng.random()), deadline=deadline, marks=marks)
            n = len(sols)
            if verbose:
                print('   solutions', n, 'wishes', sum(len(c['wishes']) for c in cats))
            if n <= target and not require:
                break
            cands = candidate_wishes(rows, tiling, cats, spec, folded, marks)
            if not cands:
                return None
            cache = {}
            scored = []
            for (i, wt, o) in cands:
                sc = sum(1 for s in sols.values() if violates(s, B, i, wt, o, cache, nbs, cats))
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
        final = solve(rows, cats, paws, cap=max(target, 1) + 1, deadline=time.time() + 120, marks=marks)
    except TimeoutError:
        return None
    if len(final) > target or len(final) == 0:
        return None
    # the stored arrangement must itself be one of the answers
    inb = [t[3][:nbs[j]] for j, t in enumerate(tiling)]
    ctx0 = Ctx(B, cats, [t[3] for t in tiling])
    bnd0 = B.boundary(folded)
    for j, c in enumerate(cats):
        for (wt, o) in c['wishes']:
            if wt in PAIR:
                if adjacent(inb[j], inb[o]) != (wt == FRIEND):
                    return None
            elif not unary_ok(wt, inb[j], B, bnd0, ctx0, j):
                return None
    # bonus wish: one more wish the stored answer keeps but another answer breaks, so it takes thought to earn.
    # With a single answer there is nothing to choose between; the game then uses its "first try" bonus.
    bonus = None
    if len(final) >= 2 and spec.get('bonus', True):
        wide = dict(spec, wishtypes=list(range(len(WNAMES))), maxw=99)
        cache = {}
        best = []
        for (i, wt, o) in candidate_wishes(rows, tiling, cats, wide, folded, marks):
            sc = sum(1 for s_ in final.values() if violates(s_, B, i, wt, o, cache, nbs, cats))
            if sc > 0:
                best.append((sc + rng.random() * 0.5, i, wt, o))
        if best:
            best.sort(reverse=True)
            bonus = [best[0][1], best[0][2], best[0][3]]
    return {
        'rows': rows, 'paws': paws, 'cats': cats, 'tiling': tiling,
        'solutions': len(final), 'seed': seed, 'bonus': bonus, 'marks': marks,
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
    # ---------------- Chapter 4: Toy Box (a toy takes a square and moves with its cat, but only the cat counts)
    dict(id='4-1', title='Teddy Comes Too', w=4, h=3, sun=[(2, 2)], shapes=C2, cats=(3, 3), toys=(1, 1),
         toy_demo=W('SHADE'), wishtypes=W('SUN', 'SHADE'), target=4,
         tip='This cat brought a toy. The toy needs a square too, but only the cat minds the sun.'),
    dict(id='4-2', title='Edge of the Bed', w=5, h=4, sun=[(2, 2)], shapes=C3, cats=(5, 5), toys=(1, 2),
         toy_demo=W('SNUG'), steer_demo=True, wishtypes=W('SNUG', 'FRIEND', 'SUN'), target=3,
         tip='A snug cat stays off the edge. Its toy can sit there.'),
    dict(id='4-3', title='Keep the Peace', w=5, h=4, sun=[(2, 2)], shapes=C3, cats=(4, 5), toys=(1, 2),
         toy_demo=W('AVOID'), wishtypes=W('AVOID', 'FRIEND', 'SHADE'), target=3,
         tip='Grumpy cats must not touch. A toy in between is fine.'),
    dict(id='4-4', title='Three is a Crowd', w=5, h=5, books=1, shapes=C3, cats=(5, 6), toys=(2, 2),
         toy_demo=W('FRIEND'), wishtypes=W('FRIEND', 'AVOID', 'SNUG'), target=3,
         tip='Friends must touch each other. Hugging the toy does not count.'),
    dict(id='4-5', title='Toy Chest', w=5, h=5, sun=[(2, 2)], pillows=1, clutter=(1, 1), shapes=C4, cats=(5, 6),
         toys=(2, 3), wishtypes=W(*ALLW1, 'SNUG'), target=2, maxw=2),
    dict(id='4-6', title='Sandcastles', w=6, h=5, sun=[(2, 2)], yarn=1, clutter=(1, 1), shapes=C4, cats=(6, 7),
         toys=(2, 3), wishtypes=W(*ALLW2), target=2, maxw=2),
    dict(id='4-7', title='Playtime', w=6, h=6, holes=[(0, 0), (5, 5)], sun=[(3, 2)], teapots=1, clutter=(1, 1),
         shapes=C4, cats=(6, 8), toys=(2, 4), wishtypes=W(*ALLW2), target=2, maxw=2, time=120),
    dict(id='4-8', title='Bedtime Story', w=6, h=6, flaps=[(top_row_flap(6, 6), True)], pillows=2, books=1,
         shapes=C4, cats=(6, 8), toys=(3, 4), wishtypes=W(*ALLW2), target=2, maxw=2, time=120),
    dict(id='4-9', title='Sleepover', w=6, h=7, sun=[(2, 3)], yarn=1, clutter=(2, 1), shapes=C5, cats=(7, 9),
         toys=(3, 4), wishtypes=W(*ALLW2), target=1, maxw=2, time=180),
    dict(id='4-10', title='The Whole Toy Box', w=7, h=7, holes=[(0, 6), (6, 6)],
         flaps=[(side_flap(7, 7, 'L', 2, 3), True)], sun=[(3, 3)], pillows=1, yarn=1, clutter=(1, 1), shapes=C5,
         cats=(8, 10), toys=(4, 5), wishtypes=W(*ALLW2), target=1, maxw=2, time=240),
]


def main():
    only = sys.argv[1:] if len(sys.argv) > 1 else None
    OUT = os.environ.get('LEVELS_OUT', 'levels.json')
    out = {}
    try:
        with open(OUT) as f:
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
        with open(OUT, 'w') as f:
            json.dump(out, f, indent=1, default=list)


if __name__ == '__main__':
    main()

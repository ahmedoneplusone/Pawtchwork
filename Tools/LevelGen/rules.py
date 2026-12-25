"""Chapter 12, House Rules: every place gets a rule of its own (marks over the squares, see levelgen.make_marks).
Run:  python3 rules.py <level numbers...>   (writes ch12_<n>.json; finished ones are skipped)"""
import sys
import random
import levelgen as G
from levelgen import W, C3, C4, ALLW2
import specs2

# id -> (title, place, tip)
LEVELS = {
    1: ('If It Fits', 'Den', 'Cardboard boxes! A cat in a box must fit all the way inside it. If it fits, it sits.'),
    2: ('Hot-Water Bottle', 'Bedroom', "A hot-water bottle! One cat gets all of it: cats don't share."),
    3: ('High Tide', 'Beach', 'The tide wet the top of the towel. No cat lies with its head on a wet square.'),
    4: ('Breezy Day', 'Picnic', "The breeze lifts the blanket's corners. Only a big cat (five squares) can hold a corner down."),
    5: ('Two Futons', 'Tatami', 'Two futons side by side. No cat lies across the gap between them.'),
    6: ('Toasty Toes', 'Cabin', 'The squares by the fire are warm. Some cats love them, some find them too hot.'),
    7: ('Spark Watch', 'Campfire', 'Sparks fly from the campfire. No cat lets its tail lie on a sparky square.'),
    8: ('Box Fort', 'Den', ''),
    9: ('Futon Shuffle', 'Tatami', ''),
    10: ('Campfire Stories', 'Campfire', ''),
}


def rule_spec(n):
    title, place, tip = LEVELS[n]
    rnd = random.Random(12000 + n * 29)
    d = dict(id='12-%d' % n, title=title, place=place, wishtypes=W(*ALLW2), maxw=2, target=2, time=60, budget=1200)
    if tip:
        d['tip'] = tip
    blocked = 0
    if n == 1:
        d.update(w=5, h=4, shapes=C3, boxes=[(2, 2)], wishtypes=W('SUN', 'SHADE', 'FRIEND', 'AVOID', 'BOX'), require=W('BOX'), maxw=1, target=3)
        d['sun'] = [(2, 1)]
    elif n == 2:
        d.update(w=5, h=4, shapes=C3, bottle=[(1, 2)], wishtypes=W('SUN', 'SHADE', 'PILLOW', 'FRIEND', 'AVOID'), maxw=1, target=3, pillows=1)
    elif n == 3:
        d.update(w=5, h=5, shapes=C3, tide=2, wishtypes=W('SUN', 'SHADE', 'FRIEND', 'AVOID', 'SNUG'), maxw=1, target=3)
        d['sun'] = [(2, 2)]
    elif n == 4:
        d.update(w=5, h=5, shapes=['L3', 'I3', 'L4', 'J4', 'T4', 'O4', 'L5', 'J5', 'U5', 'P5', 'V5', 'N5', 'I5'],
                 windy=['bl', 'tr'], wishtypes=W('SUN', 'SHADE', 'FRIEND', 'AVOID'), maxw=1, target=3)
        d['sun'] = [(2, 2)]
    elif n == 5:
        d.update(w=5, h=5, shapes=C3, futon=('v', 2), wishtypes=W('SUN', 'SHADE', 'FRIEND', 'AVOID', 'SNUG'), maxw=1, target=3)
        d['sun'] = [(2, 2)]
    elif n == 6:
        d.update(w=5, h=5, shapes=C3, hearth=1.7, wishtypes=W('WARM', 'COOL', 'FRIEND', 'AVOID', 'SNUG'), require=W('WARM', 'COOL'), maxw=1, target=3)
    elif n == 7:
        d.update(w=5, h=5, shapes=C3, sparks=2, wishtypes=W('SUN', 'SHADE', 'FRIEND', 'AVOID', 'YARN'), maxw=1, target=3)
        d['yarn'] = 1; blocked += 1
    elif n == 8:
        d.update(w=6, h=5, shapes=C4, boxes=[(2, 2), (2, 3)], wishtypes=W(*(ALLW2 + ['BOX'])), require=W('BOX'), toys=(0, 1))
        d['sun'] = [(2, 2)]
        if rnd.random() < 0.5:
            d['pillows'] = 1
    elif n == 9:
        d.update(w=6, h=5, shapes=C4, futon=('v', 3), toys=(1, 2))
        d['sun'] = [(2, 2)]
        d['clutter'] = (1, 0)
    elif n == 10:
        d.update(w=6, h=6, shapes=C4, sparks=2, toys=(1, 2), time=90, budget=1800)
        d['yarn'] = 1; blocked += 1
        d['sun'] = [(2, 2)]
    # pieces of three or four squares (C3) can only fill an area between 3k and 4k squares
    small = d['shapes'] == C3
    d['cats'] = specs2.area_cats(d['w'], d['h'], blocked, 3.0 if small else 3.9, 4.0 if small else 4.9)
    return d


if __name__ == '__main__':
    for a in sys.argv[1:]:
        n = int(a)
        specs2.run([rule_spec(n)], 'ch12_%d.json' % n)

"""The weekly Cat Show: a pool of big puzzles, one a week, round and round. Each show is held in one place with that
place's house rule (chapter 12), and every fourth show is a cat pile (chapter 13).
Run:  python3 shows.py <show numbers...>   (writes show_<n>.json; finished ones are skipped)"""
import sys, random
import levelgen as G
from levelgen import W, C4, C5, ALLW2
import specs2
import piles

TITLES = ['Best in Show', 'Purrfect Posture', 'Grand Champion', 'Blue Ribbon', 'Top Cat', 'Whisker Awards',
          'The Golden Bowl', 'Paws of Fame', 'Crowd Favourite', 'Show Stoppers', 'Judges\' Pick', 'Fluff Parade',
          'Royal Nap', 'Gala Night', 'Silver Bell', 'Champion Purr', 'The Big Show', 'Sleek and Sleepy',
          'Lap of Honour', 'Prize Winners', 'Starring Role', 'Fancy Felines', 'Curtain Call', 'Ribbon Day',
          'Supreme Snooze', 'Grand Finale']
RULES = ['Den', 'Bedroom', 'Beach', 'Picnic', 'Tatami', 'Cabin', 'Campfire']


def show_spec(n):
    rnd = random.Random(20000 + n * 37)
    d = dict(id='S-%02d' % n, title=TITLES[n - 1], wishtypes=W(*ALLW2), maxw=2, target=2, time=90, budget=1500)
    w, h = rnd.choice([(6, 6), (6, 6), (7, 6), (6, 7)])
    d.update(w=w, h=h)
    blocked = 0
    d['sun'] = [rnd.choice([(2, 2), (2, 3), (3, 2), (3, 3)])]
    if rnd.random() < 0.4:
        d['pillows'] = 1
    if n % 4 == 0:
        # a cat pile show
        d.update(kind='pile', shapes=C4, tops=(2, 3), top_shapes=['M1', 'I2'])
        if rnd.random() < 0.5:
            d['yarn'] = 1; blocked += 1
    else:
        place = RULES[(n - 1 - (n - 1) // 4) % len(RULES)]
        d.update(kind='rule', place=place, shapes=C4)
        if place == 'Den':
            d['boxes'] = [(2, 2), (2, 3)]
            d['wishtypes'] = W(*(ALLW2 + ['BOX']))
        elif place == 'Bedroom':
            d['bottle'] = [(1, 3), (1, 2)]
        elif place == 'Beach':
            d['tide'] = 3
        elif place == 'Picnic':
            d['windy'] = rnd.choice([['bl', 'tr'], ['tl', 'br'], ['bl', 'br'], ['tl', 'tr']])
            d['shapes'] = C5
        elif place == 'Tatami':
            d['futon'] = ('v', w // 2) if rnd.random() < 0.6 else ('h', h // 2)
        elif place == 'Cabin':
            d['hearth'] = 2.0
            d['wishtypes'] = W(*(ALLW2 + ['WARM', 'COOL']))
            d['require'] = W('WARM', 'COOL')
        elif place == 'Campfire':
            d['sparks'] = 2
        if rnd.random() < 0.5:
            d['toys'] = (1, 2)
        if rnd.random() < 0.35:
            d['clutter'] = (1, 0)
    d['cats'] = specs2.area_cats(w, h, blocked, 3.9, 4.9)
    return d


if __name__ == '__main__':
    for a in sys.argv[1:]:
        n = int(a)
        spec = show_spec(n)
        if spec['kind'] == 'pile':
            piles.run([spec], 'show_%d.json' % n)
        else:
            specs2.run([spec], 'show_%d.json' % n)

import sys, specs2
ids = sys.argv[1:]
specs = []
for i in ids:
    c, n = map(int, i.split('-'))
    s = specs2.spec_for(c, n)
    s['w'], s['h'] = 7, 6
    s['target'] = 2
    s['cats'] = specs2.area_cats(7, 6, 1)
    s.pop('holes', None)
    specs.append(s)
import os; specs2.run(specs, os.environ.get('FB_OUT','chfb.json'))

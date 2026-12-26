import math
import svgkit, toys, comp, cute, piece
from svgkit import COMMON_DEFS, OUT, f, vol_filter, cutout
from toys import quilt, PATTERNS
from render import render, doc
from comp import paw_cut, GRAIN
from cute import cute_cat, poly_d, fluffy_tail
from piece import centerline, C0, C1
from fur import offset_outline
from parts import sparkle, zz
# smooth edges like the cats in the game: no fuzz, no hair strands
SM = COMMON_DEFS.replace('scale="6"','scale="0"').replace('scale="4"','scale="0"')
import cat as _cat
_o=_cat.Cat.defs
_cat.Cat.defs=lambda s:_o(s).replace('stop-opacity="0.9"/>','stop-opacity="1"/>').replace('stop-color="#ffe3ea" stop-opacity="0.55"','stop-color="#ffc2d2" stop-opacity="1"')

def smooth_cat(u, cx, cy, W, **kw):
    c = cute_cat(u, cx, cy, W, coat=kw.pop('coat','tux'), hair=0, **kw); c.hair = 0; c.whisk = kw.get('whisk', .9)
    return c

def bg_flat(c0, c1, rays=True):
    s = (f'<radialGradient id="bgf" cx="50%" cy="40%" r="80%"><stop offset="0" stop-color="{c0}"/><stop offset="1" stop-color="{c1}"/></radialGradient>')
    r = ''
    if rays:
        for a in range(0,360,30):
            p1=(512+1100*math.cos(math.radians(a)),440+1100*math.sin(math.radians(a))); p2=(512+1100*math.cos(math.radians(a+15)),440+1100*math.sin(math.radians(a+15)))
            r+=f'<path d="M512,440 L{f(p1[0])},{f(p1[1])} L{f(p2[0])},{f(p2[1])}Z" fill="#fff" opacity=".16"/>'
    return s, '<rect width="1024" height="1024" fill="url(#bgf)"/>'+r

def head(c): return c.silhouette()+c.ears_inner()+c.stripes()+c.muzzle()+c.patches()+c.face()

def bigface(u, c0, c1, front, dark=False, tint=False, eyes='teal'):
    c = smooth_cat(u, 512, 540, 760, eyes=eyes, mouth='o', pupil=1.22, look=(0,.1), eye_scale=1.32)
    d, b = bg_flat(c0, c1, not dark)
    cells = {(i,0):(front[i%len(front)],None,False) for i in range(4)}
    top = 806
    band = quilt(u+'f', cells, 340, -168, top, seam=OUT, gap=14, rad=34, area=(-40,top-6,1104,300))
    paws = paw_cut(c, 272, top+34, 112, 90)+paw_cut(c, 752, top+34, 112, 90)
    glow = '<ellipse cx="512" cy="520" rx="470" ry="430" fill="#fff" opacity=".22" filter="url(#b40)"/>' if not dark else '<ellipse cx="512" cy="480" rx="480" ry="440" fill="#5fd3c0" opacity=".30" filter="url(#b40)"/>'
    svg = doc(SM+PATTERNS+c.defs()+d, b+glow+head(c)+band+paws)
    return svg

def lpiece(u, coat, eyes, seam, pal, body_marks=True, expr='open', mouth='open'):
    hx, W, tw = C0, 480, 310
    c = smooth_cat(u, hx+8, 322, W, coat=coat, eyes=eyes, mouth=mouth, expr=expr, look=(.55,.35), eye_scale=1.3)
    cells = {(0,0):(pal[0],None,False),(1,0):(pal[1],None,True),(0,1):(pal[2],None,False),(1,1):(pal[3],None,False)}
    q = quilt(u, cells, 462, 50, 50, seam=seam, gap=22, rad=46)
    path, at, L = centerline('L')
    poly = offset_outline(at, lambda t: tw, n=160, cap=30); d = poly_d(poly)
    col = c.c
    belly=''
    if coat=='tux':
        x,y,_,_=at(.12); belly=f'<ellipse cx="{f(x)}" cy="{f(y+40)}" rx="82" ry="118" fill="#fbf7f2" filter="url(#b4)"/>'
    marks=''
    if col.get('tabby'):
        for t in [.42,.52,.62,.72,.82]:
            x,y,tx,ty=at(t); nx,ny=-ty,tx; h=tw/2+16
            marks+=f'<path d="M{f(x+nx*h)},{f(y+ny*h)} Q{f(x+tx*30)},{f(y+ty*30)} {f(x+nx*h*.05)},{f(y+ny*h*.05)}" stroke="{col["stripe"]}" stroke-width="34" stroke-linecap="round" fill="none"/>'
    body = cutout(f'volb{u}', f'<path d="{d}" fill="{OUT}" stroke="{OUT}" stroke-width="{f(c.ow*2.2)}" stroke-linejoin="round"/>',
                  f'<path d="{d}" fill="{col["base"]}"/><g clip-path="url(#bc{u})">{belly}{marks}</g>')
    ex,ey,_,_=at(1.0)
    feet = paw_cut(c,ex+120,ey-66,72,0,toes=False,beans=True)+paw_cut(c,ex+120,ey+66,72,0,toes=False,beans=True)
    fp = paw_cut(c,hx-58,545,60,90)+paw_cut(c,hx+66,545,60,90)
    tx0,ty0=ex+20,ey-120
    qz=[(tx0,ty0),(tx0+50,ty0-110),(tx0-10,ty0-220),(tx0-110,ty0-200),(tx0-170,ty0-185),(tx0-165,ty0-120),(tx0-120,ty0-112)]
    # tail without hair
    import cute as q2
    old=q2.fringe; q2.fringe=lambda *a,**k:''
    tclip, tail = fluffy_tail(c, qz, u, tip='#fbf7f2' if coat=='tux' else None); q2.fringe=old
    defs = SM+PATTERNS+c.defs()+f'<clipPath id="bc{u}"><path d="{d}"/></clipPath>'+tclip+vol_filter(f'volb{u}',40,30,col['shade'],.38,col['light'],.4)
    lg='<radialGradient id="lg2" cx="20%" cy="8%" r="90%"><stop offset="0" stop-color="#fff6d8" stop-opacity=".45"/><stop offset=".6" stop-color="#fff6d8" stop-opacity="0"/></radialGradient>'
    return doc(defs+lg, f'<rect width="1024" height="1024" fill="{seam}"/>'+q+'<rect width="1024" height="1024" fill="url(#lg2)"/>'+tail+body+feet+fp+head(c))

G=['#ffc93d','#ff7fae','#5fb4f5','#ff9a6a']
jobs=[(bigface('a','#ffe27a','#ffb52e',['#22C3B3','#ff7fae','#22C3B3','#ff7fae']),'A.png',1024),
      (bigface('a2','#7ff0d4','#17b7a6',['#ffc93d','#ff7fae','#ffc93d','#ff7fae']),'A2.png',1024),
      (bigface('ad','#1d3a4a','#0c1a26',['#1b8f86','#a8406a','#1b8f86','#a8406a'],dark=True),'Adark.png',1024),
      (lpiece('b','tux','teal','#1b8f86',['#ffe08a','#8fe6d4','#6fd8c6','#a7efe0']),'B.png',1024),
      (lpiece('c','ginger','green','#1f8a94',['#ffe08a','#8fe6d4','#6fd8c6','#a7efe0']),'C.png',1024)]
if __name__=="__main__":
    for j in jobs: render([j])

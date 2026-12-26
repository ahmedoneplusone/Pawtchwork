import asyncio, base64, math
from mk import SM, smooth_cat, head, paw_cut, PATTERNS, cutout, OUT, f, vol_filter, poly_d
from playwright.async_api import async_playwright
F='/home/claude/nyatto/Assets/Pawtchwork/Resources/Fonts/'
b=lambda p:base64.b64encode(open(F+p,'rb').read()).decode()
css=f"@font-face{{font-family:Fr;src:url(data:font/ttf;base64,{b('Fredoka-Bold.ttf')})}}@font-face{{font-family:Li;src:url(data:font/ttf;base64,{b('LilitaOne-Regular.ttf')})}}"
W,H=2000,860
def letters(txt, xs, y, size, font, fill, side, depth=26, ow=17, border=24, fat=12, rots=None, dys=None):
    n=len(txt); rots=rots or [0]*n; dys=dys or [0]*n
    st=f'font-family="{font}" font-size="{size}" stroke-linejoin="round" text-anchor="middle"'
    def g(i,extra,k=0): return f'<text x="{xs[i]}" y="{y+dys[i]+k}" transform="rotate({rots[i]} {xs[i]} {y+dys[i]})" {st} {extra}>{txt[i]}</text>'
    o='<g filter="url(#sh)">'+''.join(g(i,f'fill="#FFF8EA" stroke="#FFF8EA" stroke-width="{2*(fat+ow+border)}"',k) for i in range(n) for k in range(0,depth+1,6))+'</g>'
    for i in range(n):
        for k in range(depth,-1,-2): o+=g(i,f'fill="{OUT}" stroke="{OUT}" stroke-width="{2*(fat+ow)}"',k)
        for k in range(depth,0,-2): o+=g(i,f'fill="{side}" stroke="{side}" stroke-width="{2*fat}"',k)
        o+=g(i,f'fill="{fill}" stroke="{fill}" stroke-width="{2*fat}"')
    return o
DEF='<linearGradient id="teal" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#4fe0cf"/><stop offset="1" stop-color="#17b0a4"/></linearGradient><linearGradient id="cream" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ffffff"/><stop offset="1" stop-color="#ffe9c4"/></linearGradient><filter id="sh" x="-20%" y="-20%" width="140%" height="150%"><feDropShadow dx="0" dy="16" stdDeviation="14" flood-color="#2b1238" flood-opacity=".35"/></filter>'
def catlayer(u, cx, cy, W_, parts='all', **kw):
    c=smooth_cat(u,512,512,640,**kw); s=W_/640
    return c, c.defs(), lambda g:f'<g transform="translate({cx} {cy}) scale({s}) translate(-512 -512)">{g}</g>'
def long_cat(u, x0, x1, y, th, coat='ginger', eyes='green'):
    """a stretched cat lying across the two t's: head on the left, tail up on the right"""
    c=smooth_cat(u,512,512,640,coat=coat,eyes=eyes,expr='sleep',mouth='w'); col=c.c
    hw=th*2.1; s=hw/640
    body=f'<rect x="{x0}" y="{y-th/2}" width="{x1-x0}" height="{th}" rx="{th*.48}"/>'
    tail=f'<path d="M{x1-th*.5},{y-th*.1} C{x1+th*.7},{y-th*.1} {x1+th*.75},{y-th*1.25} {x1+th*.1},{y-th*1.3}" fill="none" stroke-linecap="round"'
    o=f'<g fill="{OUT}" stroke="{OUT}" stroke-width="20">{body}</g>'+tail+f' stroke="{OUT}" stroke-width="{th*.42+20}"/>'
    o+=tail+f' stroke="{col["base"]}" stroke-width="{th*.42}"/>'+f'<g fill="{col["base"]}">{body}</g>'
    o+=f'<rect x="{x0+th}" y="{y-th*.40}" width="{x1-x0-th*1.6}" height="{th*.2}" rx="{th*.1}" fill="{col["light"]}" opacity=".7"/>'
    for i in range(5):
        x=x0+th*1.75+i*(x1-x0-th*2.4)/4.6
        o+=f'<path d="M{x},{y-th/2+2} q{th*.1},{th*.3} 0,{th*.5}" stroke="{col["stripe"]}" stroke-width="{th*.17}" stroke-linecap="round" fill="none"/>'
    pw=''.join(f'<g><circle cx="{px}" cy="{y+th*.5}" r="{th*.23+9}" fill="{OUT}"/><circle cx="{px}" cy="{y+th*.5}" r="{th*.23}" fill="{col["muzzle"]}"/></g>' for px in (x0+th*1.35,x1-th*.75))
    o+=pw+f'<g transform="translate({x0+th*.35} {y-th*.12}) scale({s}) translate(-512 -512)">{head(c)}</g>'
    return c.defs(), o
def page(defs, body, bg=None):
    r=f'<rect width="{W}" height="{H}" fill="{bg}"/>' if bg else ''
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{W}" height="{H}"><defs>{SM}{PATTERNS}{DEF}{defs}</defs>{r}{body}</svg>'
xs=[260,555,820,1055,1265,1510]
c1,d1,t1=catlayer('l1',1530,285,430,eyes='teal',mouth='o',pupil=1.22,look=(-.25,.25),eye_scale=1.32)
c1.whisk=.62
R=[-5,3,-3,3,-2,4]
L1=page(d1, t1(head(c1))+letters('Nyatto',xs,630,480,'Fr','url(#teal)','#0b7a78',rots=R)+t1(paw_cut(c1,290,672,88,90)+paw_cut(c1,734,672,88,90)))
xs2=[250,540,795,1112,1350,1605]
d2,lc=long_cat('l2',962,1470,428,96)
L2=page(d2, letters('Nyatto',xs2,640,480,'Fr','url(#cream)','#f0a04a',rots=[-5,3,-3,0,0,4])+lc)
async def go():
    async with async_playwright() as p:
        br=await p.chromium.launch(); pg=await br.new_page(viewport={'width':W,'height':H},device_scale_factor=1.5)
        for n,s in (('L1',L1),('L2',L2)):
            await pg.set_content(f'<style>{css}html,body{{margin:0;background:transparent}}svg{{display:block}}</style>{s}'); await pg.wait_for_timeout(500)
            await pg.screenshot(path=f'{n}.png',omit_background=True)
        await br.close()
if __name__=='__main__': asyncio.run(go())

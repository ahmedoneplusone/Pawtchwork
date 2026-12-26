import asyncio, io, numpy as np, cv2
from PIL import Image
import logo as L
from logo import *
H2=930
def page2(defs, body): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H2}" width="{W}" height="{H2}"><defs>{SM}{PATTERNS}{DEF}{defs}</defs>{body}</svg>'
def make(expr='open',mouth='o',look=(-.25,.25)):
    c,d,t=catlayer('l1',1530,300,430,eyes='teal',mouth=mouth,pupil=1.22,look=look,eye_scale=1.32,expr=expr); c.whisk=.62
    _,_,t2=catlayer('l1',1530,355,430,eyes='teal')
    return page2(d, t(head(c))+letters('Nyatto',xs,700,480,'Fr','url(#teal)','#0b7a78',rots=R)+t2(paw_cut(c,290,672,88,90)+paw_cut(c,734,672,88,90)))
poses=dict(base={},sleep=dict(expr='sleep'),left=dict(look=(-1,.15)),right=dict(look=(1,.15)),down=dict(look=(0,1)),up=dict(look=(0,-.9)),yawn=dict(expr='happy',mouth='open'))
async def go():
    out={}
    async with async_playwright() as p:
        br=await p.chromium.launch(); pg=await br.new_page(viewport={'width':W,'height':H2},device_scale_factor=1)
        for n,k in poses.items():
            await pg.set_content(f'<style>{css}html,body{{margin:0;background:transparent}}svg{{display:block}}</style>{make(**k)}'); await pg.wait_for_timeout(400)
            out[n]=np.array(Image.open(io.BytesIO(await pg.screenshot(omit_background=True))).convert('RGBA')).astype(np.float32)
        await br.close()
    return out
o=asyncio.run(go())
def sticker(a):       # a cream edge all round, the cat included
    al=a[...,3]/255; k=cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(35,35)); solid=(al>.6).astype(np.uint8)
    d=cv2.GaussianBlur(cv2.dilate(solid,k).astype(np.float32),(0,0),1.2)
    sh=cv2.GaussianBlur(np.roll(d,14,0),(0,0),10)*.3
    cr=np.array([255,248,234.]); A=al+(1-al)*d; rgb=a[...,:3]*al[...,None]+cr*((1-al)*d)[...,None]
    sc=np.array([43,18,56.]); A2=A+(1-A)*sh; rgb=(rgb+sc*((1-A)*sh)[...,None])/np.maximum(A2,1e-4)[...,None]
    return np.dstack([rgb,A2*255]).clip(0,255).astype(np.uint8)
s={n:sticker(a) for n,a in o.items()}
ys,xs_=np.where(s['base'][...,3]>6); X0,X1,Y0,Y1=xs_.min(),xs_.max()+1,ys.min(),ys.max()+1
s={n:a[Y0:Y1,X0:X1] for n,a in s.items()}
diff=np.zeros(s['base'].shape[:2],bool)
for n,a in s.items(): diff|=np.abs(a.astype(int)-s['base']).max(2)>2
ys,xs_=np.where(diff); x0,x1,y0,y1=xs_.min()-2,xs_.max()+3,ys.min()-2,ys.max()+3
h,w=diff.shape; print('logo',w,h,'box',x0,y0,x1,y1,'min alpha',s['base'][y0:y1,x0:x1,3].min())
k=1600/w
Image.fromarray(s['base']).resize((1600,round(h*k)),Image.LANCZOS).save('/tmp/logo/Logo.png')
for n in poses:
    if n!='base': Image.fromarray(s[n][y0:y1,x0:x1]).resize((round((x1-x0)*k),round((y1-y0)*k)),Image.LANCZOS).save(f'/tmp/logo/Logo_{n}.png')
open('/tmp/logo/box.txt','w').write(f'{x0} {y0} {x1} {y1} {w} {h}\n')
S=Image.new('RGB',(1800,900),'#6b5a7a')
for i,n in enumerate(poses):
    im=Image.fromarray(s[n]); im.thumbnail((590,290)); S.paste(im,((i%3)*600,(i//3)*300),im)
S.save('/tmp/z.png')

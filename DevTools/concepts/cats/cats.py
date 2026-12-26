import sys; sys.path.insert(0,'/tmp/cats')
from kit import *
A=sys.argv[sys.argv.index('--')+1:]; WHO=A[0]; RES=float(A[1]) if len(A)>1 else 1.; SPP=int(A[2]) if len(A)>2 else 40
HZ=1.22
BASE=dict(w=.62,d=.50,h=.50,chk=.27,chz=-.19,chx=.36,muz=.17, ear=dict(x=.37,z=.33,tilt=20,len=.40,r=.20), earR=None,
  eye=dict(x=.27,z=-.03,r=.165,tall=1.12), base='#F5A23B',belly='#FFE7C6',mark='#DB7426',mark2='#DB7426',pat='tabby',nose='#F4848E',iris=('#1f5fc4','#63c8ff'),
  pupil=.62,slit=1.,look=((0,0),(0,0)),lid=0,lidt=0,low=0,lash=0,brow=None,mouth='w',blush='#ff7d8e',whisk=('#ffffff',.42),tail='curl',bw=1.,hi=1.)
CATS=dict(
 mochi=dict(w=.66,h=.50,ear=dict(x=.42,z=.30,tilt=28,len=.36,r=.20),eye=dict(x=.31,z=-.01,r=.185,tall=1.08),look=((-.34,.16),(.34,-.12)),pupil=.55,mouth='derp',iris=('#1657c8','#6fdcff')),
 biscuit=dict(base='#2b2536',belly='#40374f',mark='#2b2536',mark2='#ffd968',pat='stars',nose='#8d7196',iris=('#2f9e34','#d9ff72'),ear=dict(x=.40,z=.32,tilt=26,len=.56,r=.22),eye=dict(x=.27,z=-.03,r=.205,tall=1.1),pupil=.42,mouth='wobble',blush='#8a5d9a',lidt=-.3,brow=('#8d7bb0',-.5),hi=1.2),
 pepper=dict(base='#FFF8F0',belly='#FFFFFF',mark='#F08B35',mark2='#2F2A34',pat='calico',nose='#EE6C7C',iris=('#c26a10','#ffe066'),lid=.34,lidt=.22,lash=1.3,mouth='smirk',eye=dict(x=.265,z=-.02,r=.17,tall=1.0),chk=.25,ear=dict(x=.36,z=.33,tilt=16,len=.44,r=.19)),
 sesame=dict(base='#6a6474',belly='#8d8798',mark='#4d4757',mark2='#4d4757',pat='mackerel',nose='#a58496',iris=('#d44a10','#ffc04a'),w=.66,h=.46,ear=dict(x=.44,z=.24,tilt=58,len=.36,r=.19),eye=dict(x=.26,z=-.02,r=.155,tall=.95),lid=.36,lidt=.5,low=.12,brow=('#3a3442',.62),mouth='frown',blush=None,chk=.30),
 bean=dict(base='#DAD8DC',belly='#FAF7F2',mark='#8b8795',mark2='#6f6b7a',pat='tabby',nose='#F08C9C',iris=('#2f9a56','#b8f08a'),pupil=.27,eye=dict(x=.265,z=.0,r=.20,tall=1.16),mouth='scream',brow=('#6f6b7a',-.75),ear=dict(x=.41,z=.30,tilt=44,len=.40,r=.20),spiky=.8,h=.50),
 miso=dict(base='#2d2937',belly='#FFFFFF',mark='#2d2937',mark2='#2d2937',pat='tux',nose='#EE7F90',iris=('#0f8f86','#8af5df'),lid=.24,lidt=-.05,eye=dict(x=.255,z=-.01,r=.155,tall=1.),mouth='prim',w=.58,h=.52,chk=.24,ear=dict(x=.35,z=.35,tilt=16,len=.36,r=.18),brow=('#57506a',-.18)),
 juniper=dict(base='#F6EAD9',belly='#FFF9F0',mark='#5b3d38',mark2='#5b3d38',pat='points',nose='#4c302c',iris=('#1f78d8','#9deaff'),w=.56,h=.50,chk=.22,ear=dict(x=.38,z=.27,tilt=30,len=.62,r=.24),eye=dict(x=.245,z=-.0,r=.175,tall=1.05),look=((.42,-.05),(-.42,-.05)),pupil=.5,lid=.12,lidt=.12,lash=.8,mouth='sass',brow=('#5b3d38',.1,.16)),
 plum=dict(base='#8593ba',belly='#b9c4e2',mark='#6b78a3',mark2='#6b78a3',pat='cheek',nose='#c98aa6',iris=('#3d8f33','#c0f57a'),w=.80,d=.60,h=.56,chk=.36,chz=-.20,chx=.40,muz=.12,ear=dict(x=.40,z=.42,tilt=24,len=.24,r=.15),eye=dict(x=.17,z=-.04,r=.11,tall=1.),lid=.18,mouth='w',bw=1.35,blush='#e98fc0'),
 waffle=dict(base='#B27A4C',belly='#F3DBB5',mark='#5f3a28',mark2='#5f3a28',pat='waffle',nose='#E07F84',iris=('#b87a00','#ffe95a'),slit=.55,ear=dict(x=.38,z=.31,tilt=20,len=.42,r=.19),mouth='grin',eye=dict(x=.265,z=-.03,r=.165,tall=1.08),brow=('#5f3a28',-.2)),
 tofu=dict(base='#FFFDFA',belly='#FFFFFF',mark='#a9b6d0',mark2='#a9b6d0',pat='mask',nose='#FF93A6',iris=('#2f86e8','#b5f0ff'),w=.64,h=.52,chk=.29,ear=dict(x=.30,z=.10,tilt=20,len=.10,r=.10),eye=dict(x=.28,z=-.08,r=.205,tall=1.12),pupil=.72,mouth='tiny',blush='#ff8fa6',hi=1.35,tail='curl',bw=.92),
 toffee=dict(base='#40312f',belly='#5a4641',mark='#E48a3c',mark2='#F7BC72',pat='split',nose='#d98a80',iris=('#c98a08','#fff07a'),iris2=('#1a8f7c','#8cf5d8'),eye=dict(x=.27,z=-.02,r=.17,tall=1.05),eyeL=.76,look=((.12,.2),(-.2,-.12)),pupil=.42,mouth='snag',brow=('#1f1716',.35),spiky=.6,ear=dict(x=.38,z=.32,tilt=18,len=.42,r=.19),bent=1),
 nutmeg=dict(base='#FFFFFF',belly='#FFFFFF',mark='#F3A04a',mark2='#F3A04a',pat='bib',nose='#F58c98',iris=('#3f9a34','#c8f582'),w=.68,h=.50,chk=.32,ear=dict(x=.40,z=.32,tilt=24,len=.36,r=.19),mouth='lick',look=((0,.3),(0,.3)),pupil=.68,eye=dict(x=.27,z=-.01,r=.17,tall=1.08),bw=1.18,blush='#ff8a7d',hi=1.3),
 muffin=dict(base='#E9B677',belly='#FFF0DA',mark='#8f5631',mark2='#8f5631',pat='rosette',nose='#E27f86',iris=('#5b3fc4','#a6f5c8'),swirl=1,eye=dict(x=.29,z=.0,r=.195,tall=1.02),look=((-.3,.12),(.3,-.2)),pupil=.34,mouth='buck',ear=dict(x=.40,z=.32,tilt=24,len=.40,r=.19)),
 noodle=dict(base='#9a95a6',belly='#FFFFFF',mark='#7a7588',mark2='#7a7588',pat='socks',nose='#EE92A0',iris=('#c79400','#fff27a'),w=.50,h=.64,d=.46,chk=.21,chx=.27,chz=-.33,ear=dict(x=.30,z=.48,tilt=14,len=.40,r=.17),eye=dict(x=.215,z=-.08,r=.15,tall=.95),lid=.48,mouth='yawn',whisk=('#ffffff',.62),bw=.85,blush='#ff9aa8'),
 pudding=dict(base='#E9D3E4',belly='#FFF6FB',mark='#c5a3c4',mark2='#c5a3c4',pat='frost',nose='#ff7f9f',iris=('#1f9a78','#a8ffd9'),w=.64,h=.50,chk=.29,ear=dict(x=.35,z=.36,tilt=18,len=.32,r=.18),eye=dict(x=.265,z=-.03,r=.18,tall=1.12),lid=.08,lash=1.,mouth='shy',blush='#ff7aa0',hi=1.2,look=((0,-.12),(0,-.12))))
bpy.ops.wm.read_factory_settings(use_empty=True)
c={**BASE,**CATS[WHO]}; col={k:hx(c[k]) for k in('base','belly','mark','mark2')}
W,D,H=c['w'],c['d'],c['h']; HC=V(0,0,HZ+(.1 if WHO=='noodle' else 0)); z0=float(HC[2]); st=float(A[3]) if len(A)>3 else .0105
E=c['ear']; ER={**E}
# ---------------------------------------------------------------- head
def ear(P,s,e,inner=False):
    q=P-HC; q=q*V(s,1,1); q=q-V(e['x'],.04,e['z']); a=math.radians(e['tilt']); C,S=math.cos(a),math.sin(a); u=q[...,0]*C-q[...,2]*S; w=q[...,0]*S+q[...,2]*C; y=q[...,1]
    bent=c.get('bent') and s>0
    if bent: m=np.maximum(w-e['len']*.52,0); y=y+m*1.1; w=w+m*1.1
    r=e['r']; L=e['len']
    if inner: return cap(np.stack([u,(y+.115)/.62,w],-1),(0,0,.02),(0,0,L*.80),r*.62,.015)
    o=cap(np.stack([u,y/.52,w],-1),(0,0,-.08),(0,0,L),r*1.02,.05)*.62
    return smax(o,-cap(np.stack([u,(y+.135)/.6,w],-1),(0,0,.0),(0,0,L*.82),r*.64,.012)*.62,.03)
sp=c.get('spiky',0)
def skull(P):
    q=P-HC; f=ell(q,(0,0,.02),(W,D,H)); ax=np.abs(q[...,0]); m=np.stack([ax,q[...,1],q[...,2]],-1); R=c['chk']
    f=smin(f,ell(m,(c['chx'],-.10,c['chz']),(R*1.12,R*1.15,R*.92)),.16); M=c['muz']
    f=smin(f,ell(m,(.085,-D*.86,-.175),(M*.72,M*.62,M*.56)),.07); f=smin(f,ell(q,(0,-D*.78,-.27),(M*.7,M*.6,M*.42)),.07)
    for i in range(3):       # sculpted cheek locks
        a=.02-.13*i; f=smin(f,cap(m,(c['chx']+R*.5,-.05,c['chz']+a*.7+.03),(c['chx']+R*(1.17-.10*i)+.06*sp,-.04,c['chz']+a*1.0-.01),.095,.030-.016*min(sp,1)),.05)
    for i,(x,L) in enumerate(() if WHO in('mochi','plum','miso','bean','sesame','toffee','nutmeg','tofu') else ((-.07,.10),(0.,.15),(.075,.09))): f=smin(f,cap(q,(x,-D*.45,H*.86),(x*1.7+.03,-D*.62,H*.93+L*(1+sp)),.055,.010),.04)
    if sp:
        for k in range(9):
            a=math.radians(-78+k*19.5); f=smin(f,cap(q,(math.sin(a)*W*.86,.05,math.cos(a)*H*.86),(math.sin(a)*(W+.17*sp),.05,math.cos(a)*(H+.20*sp)),.09,.012),.05)
    return f
def head(P): return smin(smin(skull(P),ear(P,1,E),.05),ear(P,-1,E),.05)
def headcol(P):
    q=P-HC; x,y,z=q[...,0],q[...,1],q[...,2]; ax=np.abs(x); n=noise(P,26,3)*.016+noise(P,60,5)*.006; B=np.repeat(col['base'][None],len(P),0); bl,mk,m2=col['belly'],col['mark'],col['mark2']
    B=B*(1+.13*ss(-.1,.5,z)-.10*ss(.1,-.45,z))[:,None]; fr=ss(.12,-.12,y); p=c['pat']; muz=ln((q-V(0,-D*.95,-.19))/V(.26,.4,.17))-1; J=n*6
    def lay(col_,d,w=.012): nonlocal B; B=mix(B,col_,ss(w,-w,d))
    saw=.02*np.abs(((np.arctan2(z+.19,x)*9)%1)-.5)*2
    if p in('tabby','mackerel','waffle'):
        lay(bl,(muz+saw*2+J*.1)*.2)
        if p=='waffle':     # a real waffle grid on the forehead, syrup dark
            g=np.minimum(np.abs(((x+z*.0)/.115+.5)%1-.5),np.abs((z/.115+.25)%1-.5))*.115; lay(mk,np.maximum(np.maximum(g-.017,np.maximum(ax-.27,.17-z)),y-.1)+n*.3,.007)
        else:
            for k,(xx,L,wd) in enumerate(((0,.30,.034),(.115,.24,.030),(.225,.16,.026))):
                d=np.abs(ax-xx-(z-.2)*.10*(k>0))-wd*ss(.12,.40,z)*(1.1-.5*ss(.12+L,.5,z)); lay(mk,np.maximum(d+n*.6,.17+.035*k-z)+(y>.25)*.0,.008)
        for k in range(3):
            zz=-.03-.105*k; d=np.abs(z-zz+(ax-.45)*.30)-.027*ss(.36,.60,ax)*(1.3-.5*ss(.5,.75,ax)); lay(mk,np.maximum(d+n*.5,.40-ax),.008)
        if WHO=='mochi':    # a heart between the stripes
            hx_,hz=x/.085,(z-.205)/.085; hd=(np.sqrt(hx_**2+(hz-.55*np.sqrt(np.abs(hx_)))**2)-1)*.05; 
    if p=='stars':
        B=mix(B,hx('#54407a'),.55*ss(.0,.5,z)*1.); B=mix(B,hx('#3b57a0'),.5*ss(.25,.6,ax)*ss(.3,-.3,z)); rng=np.random.default_rng(4)
        for k in range(46):
            a=rng.uniform(-1.25,1.25); b=rng.uniform(-.6,1.25); s=V(math.sin(a)*math.cos(b)*W,-math.cos(a)*math.cos(b)*D,math.sin(b)*H); 
            if abs(s[0])<.46 and -.24<s[2]<.17: continue
            dx=q-s; r=rng.uniform(.010,.026); X=np.abs(dx[...,0]);Z=np.abs(dx[...,2]); d=np.where(ln(dx)<.09,(np.sqrt(X+1e-6)+np.sqrt(Z+1e-6))**2-r*2.1,1) if k%3==0 else ln(dx)-r*.55; lay(m2 if k%2 else hx('#fff6d8'),d,.004)
        lay(bl,(muz+J*.1)*.2)
    if p=='calico':
        d=ln((q-V(.36,-.2,.20))/V(.40,.7,.36))-1; lay(m2,(d+J*.16)*.3); d=ln((q-V(-.50,-.1,.24))/V(.40,.8,.40))-1; lay(mk,(d+J*.16)*.3)
    if p=='tux':
        d=np.maximum(ax-(.05+.34*ss(.14,-.22,z)**1.4),z-.24); lay(bl,d+n*.5+saw*.4)
    if p=='points':
        d=ln((q-V(0,-D,-.10))/V(.40,.7,.30))-1; B=mix(B,mk,.93*ss(.32,-.45,d+J*.05))
    if p=='cheek':
        lay(bl,(muz+J*.08)*.2); B=mix(B,bl,.55*ss(.3,.0,ln(np.stack([ax-.42,y+.45,z+.22],-1))-.1))
        for k in range(3): lay(mk,np.maximum(np.abs(ax-.10*k)-.022*(1-.25*k),.27+.03*k-z)+n*.4,.01)
    if p=='mask':
        d=.10+.30*ss(.0,.34,ax)-z*1.; B=mix(B,mk,.85*ss(.03,-.05,.27+.10*np.cos(x*6.)-z+n+saw*.5))
    if p=='split':
        d=x+n*2.2+.03*np.sin(z*14); lay(mk,d); d=ln((q-V(.34,-.3,.18))/V(.26,.6,.20))-1; lay(m2,(d+J*.2)*.25); 
        for (a,b,r,k) in((-.42,.26,.12,mk),(-.30,-.28,.09,m2),(-.10,.36,.07,m2),(.40,-.25,.13,col['base']),(.16,.40,.06,col['base'])): lay(k,ln((np.stack([x-a,z-b],-1)))-r+n*2.6)
    if p=='bib':
        d=-(ax-(.045+.12*ss(.4,-.05,z)+.30*ss(.02,-.2,z))); lay(mk,d+n*.6+saw*.5); lay(mk,np.maximum(ln(np.stack([x-.13,z+.33],-1))-.05+n,y))
    if p=='rosette':
        lay(bl,(muz+saw*2+J*.1)*.2); rng=np.random.default_rng(11)
        for k in range(26):
            a=rng.uniform(-1.4,1.4); b=rng.uniform(-.45,1.2); s=V(math.sin(a)*math.cos(b)*W,-math.cos(a)*math.cos(b)*D,math.sin(b)*H)
            if abs(s[0])<.50 and -.42<s[2]<.20: continue
            d=ln((q-s)*V(1,1,1.15)); r=.052; lay(hx('#d08f4e'),d-r+n*.6); lay(mk,np.abs(d-r)-.012*(1+1.2*np.sin(np.arctan2(z-s[2],x-s[0])*3+k))+n*.3,.006)
        for xx in(0,.10): lay(mk,np.maximum(np.abs(ax-xx)-.02,np.abs(z-.30)-.09)+n*.4,.008)
    if p=='socks': lay(bl,(ln(np.stack([x/.30,(z+.30)/.25],-1))-1)*.2+saw*.6+n*.5); lay(bl,np.maximum(ax-.035-.05*ss(.2,-.1,z),z-.14)+n*.4); lay(mk,np.maximum(np.abs(ax-.10)-.022,np.abs(z-.42)-.10)+n*.4)
    if p=='frost':
        lay(bl,(muz+saw*2)*.2); B=mix(B,mk,.6*ss(.25,.52,z+n)); B=mix(B,hx('#fff'+'fff'),.8*ss(.014,.004,np.abs(ln(np.stack([ax-.47,z+.05],-1))-.055*(1+.35*np.cos(6*np.arctan2(z+.05,ax-.47)))))*fr)
    # painted light ticks, like brush strokes
    t=np.sin(x*70+np.sin(z*23)*2)*np.sin(z*26+x*9); B=B*(1+.055*ss(.72,.95,t)*ss(.7,-.1,muz*-1))[:,None]
    if c['blush']:
        bz=c['eye']['z']-c['eye']['r']*1.12-.045; bx=c['eye']['x']+c['eye']['r']*.86; d=ln(np.stack([(ax-bx)/1.35,z-bz],-1)); B=mix(B,hx(c['blush']),.72*ss(.105,.012,d)*fr); 
        for k in(-1,0,1): B=mix(B,hx('#ffffff'),.55*ss(.006,.002,np.maximum(np.abs((ax-bx-.036*k)+(z-bz)*-.45)-.003,np.abs(z-bz)-.024))*fr)
    for s in(1,-1):
        i=ear(P,s,E,True); pk=mix(np.repeat(hx('#ff9db0')[None],len(P),0),hx('#ffd9d6'),ss(E['z']+.0,E['z']+E['len'],z)); 
        if p=='points': pk=mix(pk,hx('#c98a90'),.5)
        if p=='points': B=mix(B,mk,.95*ss(E['z']+.02,E['z']+.2,z*1.0)*ss(.1,.2,ax))
        if p=='split' and s<0: B=mix(B,mk,ss(E['z']+E['len']*.45,E['z']+E['len']*.5,z+n)*(x<-.1))
        if p=='tux': pass
        in_=(ss(.055,.02,i)*(y<.02)*(z>E['z']-.06*0+.02-E['tilt']*.002))[:,None]; B=B*(1-in_)+pk*in_
    return B
hd_lo=(-1.12,-.85,z0-.66); hd_hi=(1.12,.72,z0+H+.62)
build(head,hd_lo,hd_hi,st,headcol,'coat','head')
# white tufts in the ears
for s in(1,-1):
    if c.get('bent') and s>0: continue
    a=math.radians(E['tilt'])
    for k,(o,L) in enumerate(((-.075,.17),(-.03,.24),(.02,.19))):
        def w(u,h,y): return (s*(E['x']+u*math.cos(a)+h*math.sin(a)),y,z0+E['z']-u*math.sin(a)+h*math.cos(a))
        k_=E['len']/.4; tube([w(o*k_*1.1,.02,-.12),w(o*k_*.9-.0,L*.5*k_,-.125),w(o*k_*.4+.02,L*k_,-.085)],[.030,.024,.003],c['belly'] if c['pat'] not in('stars','split','points') else '#e9d9e6','coat',10,n=14)
# ---------------------------------------------------------------- eyes
def eye(s):
    e=c['eye']; R=e['r']*(c.get('eyeL',1) if s<0 else 1); n=230; g=np.linspace(-1,1,n); U,Vv=np.meshgrid(g,g,indexing='ij'); r=np.maximum(np.abs(U),np.abs(Vv)); th=np.arctan2(Vv,U); u=r*np.cos(th); v=r*np.sin(th)
    X=s*e['x']+u*R; Z=z0+e['z']+v*R*e['tall']; Y=front(skull,X,Z); Yc=np.minimum(Y,Y.mean()+.05); bulge=.075*np.sqrt(np.maximum(1-r**2,0)); Y=Yc*.55+(Yc.mean()+(X-s*e['x'])*0)*.45; 
    gx=np.polyfit(X.ravel(),front(skull,X,Z).ravel(),1)[0]; Y=np.minimum(Y.min()*0+Yc.mean()+gx*(X-X.mean())*.9+.012, front(skull,X,Z)+.004)-bulge-.006
    ir=c['iris2'] if (c.get('iris2') and s<0) else c['iris']; lx,lz=c['look'][0 if s<0 else 1]; lx*=1; q=np.stack([u,v],-1)
    C=np.repeat(hx('#fffdf8')[None],n*n,0).reshape(n,n,3); C=mix(C,hx('#c9d4ee'),.75*ss(.2,1.,v)); 
    ic=np.stack([(u-lx*.42),(v-lz*.42)],-1); big=.86 if abs(lx)+abs(lz)<.25 else (.80 if c['pupil']>.4 else .74); ri=ln(ic); an=np.arctan2(ic[...,1],ic[...,0])
    I=mix(np.repeat(hx(ir[0])[None],n*n,0).reshape(n,n,3),hx(ir[1]),ss(.65,-.75,ic[...,1]/big)); fib=(.5+.5*np.sin(an*34+np.sin(an*7)*2))*ss(.25,.6,ri/big)*ss(1.,.7,ri/big); I=mix(I,hx('#ffffff'),.20*fib); I=mix(I,hx(ir[1])*1.15,.8*ss(.13,.0,np.abs(ri/big-.70))*ss(.1,-.6,ic[...,1])); I=I*(1-.62*ss(.84,1.,ri/big))[...,None]
    if c.get('swirl'):
        sw=np.sin(an*2*(1 if s>0 else -1)+ri*21); I=mix(I,hx('#fff7d0'),.85*ss(-.1,.25,sw)*ss(1.,.9,ri/big))
    C=mix(C,I,ss(big+.012,big-.012,ri)); pr=c['pupil']*big; pd=np.sqrt((ic[...,0]/c['slit'])**2+ic[...,1]**2); C=mix(C,hx('#1a0f1c'),ss(pr+.02,pr-.02,pd)); C=mix(C,hx(ir[0])*.8,.8*ss(pr*.95,pr*.35,ln(ic-V(0,-pr*.75)))*ss(pr,pr-.05,pd))
    h=c['hi']; m=1.
    def spot(cx,cz,a,b,al=1.): nonlocal C; C=mix(C,hx('#ffffff'),al*ss(1.05,.93,np.sqrt(((u-cx)/a)**2+((v-cz)/b)**2)))
    k=.55 if c['pupil']<.45 else 1.; sx=lx*.25; sz=lz*.25
    spot(-.27+sx,.34+sz,.21*h*k**.5,.24*h*k**.5); spot(.27+sx,-.30+sz,.105*h,.115*h,.95); spot(.33+sx,.20+sz,.05*h,.055*h,.9)
    if h>1.25:
        X_=np.abs(u-.12-sx);Z_=np.abs(v+.48-sz); C=mix(C,hx('#ffffff'),ss(.02,-.02,(np.sqrt(X_)+np.sqrt(Z_))**2-.20))
    C=C*(1-.42*ss(.30,.95,v))[...,None]          # the lid's shadow
    lidc=(headcol(np.stack([X,Yc,Z],-1).reshape(-1,3)[:1])*0+(col['mark'] if c['pat']=='points' else col['base'] if WHO!='nutmeg' and WHO!='pepper' else (col['mark'] if (s<0 or WHO=='nutmeg') else col['mark2'])))*.86
    L=1-2*c['lid']*1.05; line=v-(L+c['lidt']*u*(-s)*-1*1.0 if c['lid']>0 else 9)
    if c['lid']>0:
        line=v-(L+c['lidt']*u*s); lid=ss(-.02,.02,line); C=mix(C,lidc,lid); C=mix(C,hx('#3a1f22'),ss(.05,.03,np.abs(line-.02))); Y=Y-.012*lid*(r<.97)
    if c['low']: l2=(-1+2*c['low'])-v; C=mix(C,lidc,ss(-.02,.02,l2)); C=mix(C,hx('#3a1f22'),ss(.04,.025,np.abs(l2)))
    C=mix(C,hx('#331a20'),ss(.885,.915,r))
    vv=np.stack([X,Y,Z],-1).reshape(-1,3); ii=np.arange(n*n).reshape(n,n); f=np.stack([ii[:-1,:-1],ii[1:,:-1],ii[1:,1:],ii[:-1,1:]],-1).reshape(-1,4); 
    v0,v1,v2=vv[f[len(f)//2,0]],vv[f[len(f)//2,1]],vv[f[len(f)//2,2]]
    if np.cross(v1-v0,v2-v0)[1]>0: f=f[:,::-1]
    obj(vv,f,C.reshape(-1,3),'eye','eye',0)
    if c['lash']:
        for k,(a,Ln) in enumerate(((18,.15),(38,.17),(60,.13))):
            a=math.radians(a); p0=(s*(e['x']+math.cos(a)*R*.97),0,z0+e['z']+math.sin(a)*R*e['tall']*.97); y=float(front(skull,np.array([p0[0]]),np.array([p0[2]]))[0])-.045; L_=Ln*c['lash']*.8
            if c['lid']>.2: p0=(p0[0],0,min(p0[2],z0+e['z']+(L+c['lidt'])*R*e['tall']+.03+.02*k))
            tube([(p0[0],y,p0[2]),(p0[0]+s*L_*.6*math.cos(a*.7),y-.03,p0[2]+L_*.35*math.sin(a)+.01),(p0[0]+s*L_*math.cos(a*.7),y-.02,p0[2]+L_*.9*math.sin(a)+.05)],[.017,.013,.002],'#331a20','cloth',8,n=12)
    if c['brow']:
        bc=c['brow'][0]; sl=c['brow'][1]; up=(c['brow'][2] if len(c['brow'])>2 and s>0 else 0); bz=z0+e['z']+e['r']*e['tall']+(.075 if c['lid']<.3 else .0)+up; P_=[]
        for k in np.linspace(-1,1,5):
            x=s*(e['x']+k*.115); z=bz+sl*k*.10+.028*(1-k*k); P_.append((x,float(front(skull,np.array([x]),np.array([z]))[0])-.012,z))
        tube(P_,[.012,.036,.042,.032,.008],bc,'coat',12,.009,n=24)
for s in(1,-1): eye(s)
# ---------------------------------------------------------------- nose, mouth, whiskers
def sy(x,z): return float(front(skull,np.array([x]),np.array([z]))[0])
nz=z0-.105; ny=sy(0,nz)
def nosef(P): q=P-V(0,ny-.005,nz); ax=np.abs(q[...,0]); m=np.stack([ax,q[...,1],q[...,2]],-1); return smin(ell(m,(.027,0,.008),(.036,.030,.025)),ell(q,(0,0,-.018),(.022,.026,.022)),.022)
build(nosef,(-.1,ny-.06,nz-.07),(.1,ny+.05,nz+.06),.005,lambda P:mix(np.repeat(hx(c['nose'])[None],len(P),0),hx('#ffffff'),.55*ss(.022,.008,ln(P-V(-.022,ny-.034,nz+.020)))),'gloss','nose',.007)
INK='#3a1f22'
def curve(pts,r=.0105,co=INK,off=.004): return tube([(x,sy(x,z0+z)-off,z0+z) for x,z in pts],[r*.6,r,r,r*.6],co,'cloth',8,n=26)
def ball(ce,r,co,mt='gloss',line=.008,fn=None,st_=.008,colf=None):
    m=max(r)+.03; f=(lambda P:ell(P,ce,r)) if fn is None else fn; return build(f,tuple(np.array(ce)-m),tuple(np.array(ce)+m),st_,colf or co,mt,'b',line)
def smile(w=.085,d=.045,z=-.165): curve([(0,-.13),(0,z+.012)],.009); [curve([(0,z+.012),(s*w*.45,z-d*.75),(s*w*.85,z-d*.55),(s*w,z+.012)]) for s in(1,-1)]
def openm(w,h,z,tongue=True,co='#7a1f33'):
    y=sy(0,z0+z); ball((0,y+.012,z0+z),(w,.035,h),co,'cloth',.010)
    if tongue: ball((0,y-.012,z0+z-h*.45),(w*.62,.026,h*.48),'#ff8096','jelly',0)
m=c['mouth']
if m in('w','prim','sass','shy'): smile(*(dict(w=(.085,.045),prim=(.06,.03),sass=(.07,-.028),shy=(.055,.03))[m]))
if m=='derp':
    smile(.10,.05); y=sy(.03,z0-.20)
    ball((.035,y-.015,z0-.275),(.062,.03,.098),0,'jelly',.009,colf=lambda P:mix(np.repeat(hx('#ff8ba2')[None],len(P),0),hx('#e0506f'),ss(.008,.003,np.abs(P[:,0]-.035))*ss(z0-.33,z0-.27,P[:,2])))
if m=='wobble': tube([(x,sy(x,z0-.195+.014*math.sin(x*75))-.004,z0-.195+.014*math.sin(x*75)) for x in np.linspace(-.095,.095,15)],.011,'#a992c0','cloth',8,n=60)
if m=='smirk': curve([(0,-.13),(0,-.16)],.009); curve([(-.055,-.165),(0,-.178),(.06,-.172),(.115,-.125)]); ball((-.15,sy(-.15,z0-.13)-.0,z0-.13),(.013,.01,.013),'#3a1f22','gloss',0)
if m=='frown': curve([(0,-.13),(0,-.17)],.009); curve([(-.11,-.235),(-.055,-.185),(.055,-.185),(.11,-.235)],.012); [curve([(s*.135,-.20),(s*.150,-.235),(s*.145,-.27)],.007) for s in(1,-1)]
if m=='scream': openm(.085,.105,-.235); [ball((s*.045,sy(s*.045,z0-.15)-.015,z0-.155),(.014,.014,.022),'#ffffff','gloss',.004) for s in(1,-1)]
if m=='grin': openm(.105,.068,-.205); curve([(-.13,-.150),(-.06,-.165),(.06,-.165),(.13,-.150)]); ball((0,sy(0,z0-.17)-.016,z0-.168),(.075,.016,.016),'#ffffff','gloss',.004)
if m=='tiny': openm(.032,.034,-.195)
if m=='snag':
    curve([(-.13,-.185),(-.05,-.200),(.05,-.190),(.14,-.120)],.012)
    for x,L,r in((-.075,.055,.020),(.03,.035,.016),(.085,.062,.022)): y=sy(x,z0-.21)-.014; build(lambda P:cap(P,(x,y,z0-.195),(x+.004,y-.004,z0-.195-L),r,.004),(x-.05,y-.05,z0-.30),(x+.05,y+.05,z0-.15),.005,'#fffdf0','gloss','t',.007)
if m=='lick':
    smile(.09,.045); y=sy(.075,z0-.15); ball((.082,y-.018,z0-.145),(.052,.028,.072),'#ff8096','jelly',.009,lambda P:ell(rot(P,(.082,y-.018,z0-.145),1,24),(.082,y-.018,z0-.145),(.050,.028,.075)))
    ball((-.105,sy(-.105,z0-.25)-.012,z0-.285),(.022,.022,.036),'#bfeaff','jelly',.005)
if m=='buck': smile(.085,.045); [ball((s*.027,sy(0,z0-.20)-.016,z0-.215),(.030,.016,.040),'#fffef6','gloss',.007) for s in(1,-1)]
if m=='yawn': openm(.062,.075,-.225); [ball((s*.034,sy(s*.03,z0-.17)-.012,z0-.168),(.010,.012,.017),'#ffffff','gloss',.004) for s in(1,-1)]
wc,wl=c['whisk']; 
for s in(1,-1):
    for k in(-1,0,1):
        x=.17; z=z0-.175-.032*k; y=sy(s*x,z)-.0; wob=.05 if WHO in('bean','biscuit') else 0
        tube([(s*x,y,z),(s*(x+wl*.5),y-.10,z-.045*k+.035+wob),(s*(x+wl+.12),y+.0,z-.10*k+(-.03 if WHO!='bean' else .10))],[.0085,.007,.0015],wc,'gloss',8,.0055,n=24)
    for k in range(3): x=.075+.035*(k%2)+.02*k; z=z0-.165-.028*k; ball((s*x,sy(s*x,z)-.001,z),(.0075,.005,.0075),'#7a5a58','cloth',0,st_=.003)
# ---------------------------------------------------------------- body
bw=c['bw']; NK=z0-HZ
def limb(P,s):   # arm resting on the tummy, and a foot with its sole to us
    a=cap(P,(s*.30*bw,-.10,.72+NK),(s*.21*bw,-.40,.46+NK*.5),.115,.105); return a
def bodyf(P):
    f=ell(P,(0,0,.42),(.43*bw,.36*bw**.5,.42+NK*.6)); f=smin(f,ell(P,(0,.02,.74+NK*.7),(.30*bw**.6,.25,.24)),.14)
    for s in(1,-1): f=smin(f,ell(P,(s*.31*bw,-.12,.17),(.20,.30,.175)),.06)
    return f
def armsf(P): return np.minimum(limb(P,1),limb(P,-1))
def paint(P):
    x,y,z=P[:,0],P[:,1],P[:,2]; n=noise(P,24,8)*.018; B=np.repeat(col['base'][None],len(P),0)*(.92+.14*ss(0,.8,z))[:,None]; p=c['pat']; bl,mk,m2=col['belly'],col['mark'],col['mark2']; ax=np.abs(x)
    t=ln(np.stack([x/(.245*bw),(z-.43)/.36],-1))-1; tum=ss(.05,-.05,t+n*3)*(y<-.05)
    if p not in('split','stars','points','frost'): B=mix(B,bl,tum)
    if p=='frost': B=mix(B,bl,tum)
    if p=='points': B=mix(B,mk,.0)
    if p in('tabby','mackerel','waffle'):
        d=np.abs(((z+ax*.25)/.155)%1-.5)*.155-.028; B=mix(B,mk,ss(.01,-.01,np.maximum(d+n*.5,.27*bw-ax+(y>.0)*-1)))
    if p=='waffle': g=np.minimum(np.abs((x/.105+.5)%1-.5),np.abs((z/.105+.2)%1-.5))*.105; B=mix(B,hx('#d99a55'),.9*ss(.018,.008,g)*ss(-.10,-.22,t)*(y<-.05))
    if p=='calico': B=mix(B,mk,ss(.02,-.02,ln(np.stack([x+.36,z-.30],-1))-.17+n)); B=mix(B,m2,ss(.02,-.02,ln(np.stack([x-.34,z-.55],-1))-.16+n))
    if p=='split': B=mix(B,mk,ss(.02,-.02,np.sin(x*9+1)*np.sin(z*8)+n*8-.25)); B=mix(B,m2,ss(.02,-.02,np.sin(x*11+3)*np.sin(z*10+2)+n*8-.6))
    if p=='rosette': d=np.abs(np.sqrt((((x/.17)%1-.5)*.17)**2+((((z+.08*np.floor(x/.17)%.17))/.17%1-.5)*.17)**2)-.045)-.012; B=mix(B,mk,ss(.008,-.008,d+n*.3)*(1-tum))
    if p=='bib': B=mix(B,mk,ss(.02,-.02,ln(np.stack([x-.36,z-.5],-1))-.2+n)); B=mix(B,mk,ss(.02,-.02,ln(np.stack([x+.42,z-.22],-1))-.16+n))
    if p=='mask': B=mix(B,mk,.6*ss(.0,.2,y))
    if p=='stars': 
        B=mix(B,hx('#54407a'),.4*ss(.5,.0,z)); rng=np.random.default_rng(9)
        for k in range(30): s_=V(rng.uniform(-.5,.5),0,rng.uniform(.05,.9)); B=mix(B,m2,ss(.004,-.004,ln(np.stack([x-s_[0],z-s_[2]],-1))-rng.uniform(.006,.014))*(y<0))
    return B
def limbpaint(P):
    B=paint(P); z=P[:,2]; ax=np.abs(P[:,0]); t=ss(.60+NK*.5,.54+NK*.5,z+noise(P,30,2)*.012)
    if c['pat'] in('tux','bib','socks','calico','tabby','mackerel','waffle','rosette','mask'): B=mix(np.repeat(col['base'][None],len(P),0) if c['pat']!='bib' else np.repeat(col['mark'][None],len(P),0),col['belly'],t)
    if c['pat'] in('points',): B=mix(np.repeat(col['base'][None],len(P),0),col['mark'],ss(.68,.48,z))
    if c['pat'] in('tabby','mackerel','waffle'): B=mix(B,col['mark'],ss(.01,-.01,np.abs(((z)/.09)%1-.5)*.09-.018)*(z>.62))
    return B
build(bodyf,(-.75,-.55,-.05),(.75,.55,1.1+NK),st*1.15,paint,'coat','body')
build(armsf,(-.65,-.62,.30),(.65,.10,.92+NK),st*1.0,limbpaint,'coat','arms')
for s in(1,-1):         # little lines between the toes
    hx0=s*.21*bw; hz=.46+NK*.5
    for k in(-1,1): tube([(hx0+k*.036,-.497,hz-.005),(hx0+k*.038,-.488,hz-.062)],[.008,.004],INK if c['pat'] not in('stars','split') else '#1b1420','cloth',8,n=8)
    fx=s*.34*bw; fy=-.40; fz=.17                # the feet, soles forward with beans
    ft=lambda P:smin(ell(P,(fx,fy,fz),(.155,.11,.165)),smin(smin(ell(P,(fx-.085,fy-.02,fz+.115),(.06,.075,.062)),ell(P,(fx,fy-.02,fz+.145),(.06,.075,.065)),.02),ell(P,(fx+.085,fy-.02,fz+.115),(.06,.075,.062)),.02),.035)
    sock=c['belly'] if c['pat'] not in('stars','split','points') else (c['mark'] if c['pat']!='stars' else c['belly'])
    build(ft,(fx-.22,fy-.18,-.02),(fx+.22,fy+.18,.42),.0115,lambda P:np.repeat(hx(sock)[None],len(P),0)*(.9+.14*ss(0,.35,P[:,2]))[:,None],'coat','foot')
    bc='#ff8fa6' if c['pat'] not in('stars','points','split') else '#f0a3b8'
    ball((fx,fy-.10,fz-.03),(.075,.032,.058),bc,'jelly',.006,lambda P:smin(ell(P,(fx-.03,fy-.10,fz-.045),(.045,.032,.040)),smin(ell(P,(fx+.03,fy-.10,fz-.045),(.045,.032,.040)),ell(P,(fx,fy-.10,fz-.012),(.045,.032,.040)),.03),.03))
    for dx,dz in((-.085,.115),(0,.15),(.085,.115)): ball((fx+dx,fy-.082,fz+dz),(.030,.024,.034),bc,'jelly',.005)
tc=c['mark'] if c['pat'] in('points','split','calico') else c['base']; T0=(.30*bw,.22,.18)
tb=[T0,(.62*bw**.9,.16,.13),(.86*bw**.8,.05,.34),(.80*bw**.7,.02,.62),(.92*bw**.7,.0,.78)]
def tailcol(t):
    B=np.repeat(hx(tc)[None],len(t),0)
    if c['pat'] in('tabby','mackerel','waffle','rosette'): B=mix(B,col['mark'],ss(.4,.6,.5+.5*np.sin(t*42)))
    if c['pat'] in('tux','bib','socks','calico'): B=mix(B,col['belly'],ss(.80,.83,t))
    if c['pat']=='stars': B=mix(B,hx('#7a63b8'),ss(.6,1,t))
    if c['pat']=='mask': B=mix(B,col['mark'],ss(.55,.6,t))
    return B
fat=1.45 if sp else 1.; tube(tb,[.09,.095*fat,.105*fat,.115*fat,.07],tc,'coat',26,.013,n=90,rnd=.10,colfn=tailcol)
exec(open('/tmp/cats/wear.py').read())
# ---------------------------------------------------------------- light, camera, picture
S=bpy.context.scene; S.render.engine='CYCLES'; S.cycles.device='CPU'; S.cycles.samples=SPP; S.cycles.use_denoising=True; S.cycles.max_bounces=6; S.cycles.transparent_max_bounces=12; S.render.threads_mode='AUTO'
S.view_settings.view_transform='Standard'; S.render.film_transparent=True; S.render.resolution_x=int(900*RES); S.render.resolution_y=int(1040*RES); S.render.image_settings.file_format='PNG'; S.render.image_settings.color_mode='RGBA'
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(1,.93,.90,1); w.node_tree.nodes['Background'].inputs[1].default_value=.42
from mathutils import Vector
def area(loc,to,size,power,co):
    l=bpy.data.lights.new('l','AREA'); l.size=size; l.energy=power; l.color=co; o=bpy.data.objects.new('l',l); bpy.context.collection.objects.link(o); o.location=loc; o.rotation_euler=(Vector(to)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
area((-2.4,-3.6,4.0),(0,0,.9),2.0,185,(1,.95,.86)); area((3.4,-2.6,1.6),(0,0,.8),2.6,48,(.82,.86,1)); area((2.4,2.6,2.6),(0,0,1.),1.4,75,(1,.66,.80)); area((-2.6,2.4,2.2),(0,0,1.),1.4,65,(.62,.84,1))
cam=bpy.data.cameras.new('c'); cam.type='PERSP'; cam.lens=85; co=bpy.data.objects.new('c',cam); bpy.context.collection.objects.link(co); co.location=(0,-7.6,1.75); co.rotation_euler=(Vector((.06,0,1.10))-Vector(co.location)).to_track_quat('-Z','Y').to_euler(); S.camera=co
cam.sensor_fit='VERTICAL'; cam.sensor_height=32.5
S.render.filepath=f'/tmp/cats/out/{WHO}.png'; bpy.ops.render.render(write_still=True)

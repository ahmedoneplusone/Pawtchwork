# the redesigned cats, exported for the game: Resources/Cats/cat_N.bytes (meshes) and coat_N.png (painted head)
import sys,struct; sys.path.insert(0,'/tmp/cats'); import kit; from kit import *
A=sys.argv[sys.argv.index('--')+1:]; OUT=A[0]; names='mochi biscuit pepper sesame bean miso juniper plum waffle tofu toffee nutmeg muffin noodle pudding'.split(); todo=A[1].split(',') if len(A)>1 else names
src=open('/tmp/cats/cats.py').read(); wear=open('/tmp/cats/wear.py').read()
i0=src.index("HZ=1.22"); iE=src.index("# ---------------------------------------------------------------- eyes"); iB=src.index("# ---------------------------------------------------------------- body"); iW=src.index("build(bodyf,")
HEADSRC=src[i0:iE].replace("bpy.ops.wm.read_factory_settings(use_empty=True)\n","").replace("ear=dict(x=.30,z=.10,tilt=20,len=.10,r=.10)","ear=dict(x=.33,z=.33,tilt=20,len=.19,r=.15)"); BODYDEF=src[iB:iW]
HEADSRC=HEADSRC.replace("for k in(-1,0,1): B=mix(B,hx('#ffffff'),.55*ss(.006,.002","for k in(-1,0,1): B=mix(B,hx('#ffffff'),.55*ss(.009,.003")
from PIL import Image
import json
TAB={}
def grab(o):
    n=len(o.data.vertices); v=np.empty(n*3,F); o.data.vertices.foreach_get('co',v); v=v.reshape(-1,3); a=o.data.color_attributes['Col']; c=np.empty(n*4,F); a.data.foreach_get('color',c); c=c.reshape(-1,4)[:,:3]
    o.data.calc_loop_triangles(); t=np.empty(len(o.data.loop_triangles)*3,np.int32); o.data.loop_triangles.foreach_get('vertices',t); nr=np.empty(n*3,F); o.data.vertices.foreach_get('normal',nr); nr=nr.reshape(-1,3)
    m=o.data.materials[0].name.split('_')[0]; L=np.array([-.42,-.62,.66],F); L/=np.linalg.norm(L); d=nr@L
    if m in('gloss','metal','jelly'):       # a painted shine: the game's light is soft and matt
        c=c*(.80+.30*ss(-.4,.9,d))[:,None]; c=mix(c,hx('#ffffff'),(.75 if m!='jelly' else .6)*ss(.93,.985,d))
        if m=='metal': c=mix(c,c*.55,ss(.1,-.5,d))
    else: c=c*(.90+.13*ss(-.6,.9,d))[:,None]
    return v,c,t.reshape(-1,3),o.name.split('.')[0],m
kit_obj=kit.obj
def noline(v,f,col,mt,name='o',line=.013): return kit_obj(v,f,col,mt,name,0)
kit.obj=noline
for who in todo:
    bpy.ops.wm.read_factory_settings(use_empty=True); kit.MATS.clear(); N=names.index(who)
    ns={k:v for k,v in vars(kit).items() if not k.startswith('__')}; ns.update(WHO=who,RES=1.,A=['',1,1,'.030'],bpy=bpy,math=math)
    ns['build']=lambda fn,lo,hi,st,col,mt='coat',name='o',line=0: kit.build(fn,lo,hi,st if name=='head' else st*2.2 if name in('hood','boa','hat','chef') else max(st*1.55,.0125) if name not in('b','nose') else st*1.3,col,mt,name,0)
    _t=kit.tube
    ns['tube']=lambda pts,r,col,mt='cloth',seg=12,line=0,n=40,name='t',colfn=None,rnd=0: _t(pts,r,col,mt,max(6,seg*2//3),0,max(6,n//2) if colfn is None else n,name,colfn,rnd)
    # eyes stand up from the face as real domes
    h=HEADSRC.replace("def head(P):","_sk=skull\n_ey=[float(front(_sk,np.array([s*c['eye']['x']]),np.array([z0+c['eye']['z']]))[0]) for s in(1,-1)]\ndef skull(P):\n    f=_sk(P)\n    for s,y in((1,_ey[0]),(-1,_ey[1])):\n        R_=c['eye']['r']*(c.get('eyeL',1) if s<0 else 1); f=smin(f,ell(P,(s*c['eye']['x'],y+.035,z0+c['eye']['z']),(R_*1.04,.095,R_*c['eye']['tall']*1.04)),.025)\n    return f\ndef head(P):",1)
    exec(h,ns); c=ns['c']; z0=float(ns['z0']); W,D,H=ns['W'],ns['D'],ns['H']; E=ns['E']; headobjs=list(bpy.data.objects)
    ns['sy']=lambda x,z: float(front(ns['skull'],np.array([x]),np.array([z]))[0])
    bl=[l for l in src.split('\n') if l.startswith('def ball(')][0]; bi=src.index(bl); exec(src[bi:src.index('def smile(')],ns); ns['INK']='#3a1f22'
    exec(BODYDEF+"\n"+wear,ns); CZ=float(ns['CZ']); wo=[o for o in bpy.data.objects if o not in headobjs and o.type=='MESH']
    k=.64 if who!='plum' else .575; ky=.255/(D*.86+c['muz']*.62); kn=.90/ns['bw']**.5
    def hs(v): return np.stack([v[:,0]*k,-v[:,1]*ky,(v[:,2]-z0)*k],-1)
    def ck(v): return np.stack([v[:,0]*kn,-(v[:,1]+.02)*kn-.27,(v[:,2]-CZ)*kn],-1)
    def earw(v):
        w=np.zeros(len(v),F); a=math.radians(E['tilt'])
        for s in(1,-1):
            x=v[:,0]*s-E['x']; z=v[:,2]-z0-E['z']; u=x*math.cos(a)-z*math.sin(a); t=(x*math.sin(a)+z*math.cos(a))/E['len']; q=ss(.2,.95,t)*ss(E['r']*1.5,E['r']*1.0,np.abs(u))*(z>-.03); w=np.where(q>np.abs(w),q*s,w)
        return w
    G=dict(head=[],face=[],hat=[],neck=[],whisk=[])
    for o in headobjs:
        v,col,t,nm,m=grab(o); G['head' if nm=='head' else 'face'].append((hs(v),col,t,earw(v)))
    tall=dict(sesame=.62,bean=.66,miso=.66,mochi=.70,nutmeg=.70,muffin=.66,plum=.9)
    nt=0
    for o in wo:
        v,col,t,nm,m=grab(o); mid=(v.min(0)+v.max(0))/2; zc=mid[2]; g='hat' if zc>CZ+.10 else 'neck'
        if nm in('cape','jumper','bib','mug','pillow','arms','arms2','scarf','mic','mr','pr','sweat'): continue
        if nm=='t': nt+=1
        if who=='bean' and nm=='t': continue
        if who=='bean' and nm=='b' : g='face'
        if who=='miso':
            if nm=='t': g={1:'hat',2:None}.get(nt,'face')
            elif nm=='monocle': g='face'
        if who=='juniper': g={'boa':'neck','hoop':'hat','star':'hat'}.get(nm) or ('face' if nm=='b' and zc>CZ+.1 else None)
        if who=='tofu' and g=='neck' and zc<CZ-.15: g=None
        if who=='toffee':
            if nm=='hoop' or (nm=='t' and nt>2): g='face'
        if who=='sesame' and g=='neck': g=None
        if who=='nutmeg' and nm!='chef': g=None
        if who=='muffin' and nm=='star' and zc>CZ: g=None
        if who=='noodle' and nm!='mask': g=None
        if who=='pudding' and not(nm=='muff' or (nm=='t' and zc>z0)): g=None
        if who=='plum' and g=='neck': g=None
        if g is None: continue
        if g=='hat' and who in tall and not(who=='mochi' and nm=='hat') and not(who=='muffin' and nm in('circlet','gem')):
            b=np.array([.03,-.12,z0+H*(.93 if who!='sesame' else .80)],F) if who!='muffin' else np.array([.42,-.12,z0+H*.75],F); v=b+(v-b)*tall[who]
        if g=='hat' and who=='sesame': v=v-np.array([0,.10,.10],F)
        G[g].append(((ck if g=='neck' else hs)(v),col,t,np.zeros(len(v),F)))
    if who=='nutmeg':      # a dinner napkin with a fish on it
        def bb(P): q=P-V(0,-.345,CZ-.17); return smax(ell(q,(0,0,0),(.215,.045,.215)),q[...,2]-.12,.03)
        def bc(P):
            x,z=P[:,0],P[:,2]-(CZ-.19); d=ln(np.stack([x/.215,(z+.02-.0)/.215],-1))-1; B=np.repeat(hx('#fffdf6')[None],len(P),0); chk=((np.floor((x+9)/.045)+np.floor((z+9)/.045))%2)<.5; B=mix(B,hx('#ff7f5c'),ss(-.27,-.24,d)*chk); body=ln(np.stack([x/.085,z/.045],-1))-1; tl=np.maximum(np.maximum(np.abs(z)-(x-.066)*.75,x-.135),.066-x); B=mix(B,hx('#2fa8de'),ss(.005,-.005,np.minimum(body*.05,tl))); return mix(B,hx('#2a1a20'),ss(.014,.009,ln(np.stack([x+.046,z-.010],-1))))
        o=kit.build(bb,(-.28,-.44,CZ-.42),(.28,-.26,CZ),.0125,bc,'cloth','nap',0); v,col,t,nm,m=grab(o); G['neck'].append((ck(v),col,t,np.zeros(len(v),F)))
        ns['ring'](ns['CR'],ns['CY'],-.02,CZ,.036,'#ff7f5c'); v,col,t,nm,m=grab(bpy.data.objects[-1]); G['neck'].append((ck(v),col,t,np.zeros(len(v),F)))
    dark=c['pat'] in('stars','tux','split') or who in('sesame','plum','noodle'); wcol='#fbf6ff' if dark else '#5a4650'; L=.24 if who!='noodle' else .34
    for s in(1,-1):
        for q in(-1,0,1):
            x=.19; z=z0-.185-.034*q; y=ns['sy'](s*x,z); o=_t([(s*x,y,z),(s*(x+L*.6),y-.06,z-.05*q+.03),(s*(x+L+.12),y+.02,z-.10*q-.02)],[.0125,.010,.004],wcol,'cloth',6,0,10); v,col,t,nm,m=grab(o); G['whisk'].append((hs(v),col,t,np.zeros(len(v),F)))
    with open(f'{OUT}/cat_{N}.bytes','wb') as f:
        f.write(struct.pack('<4sI',b'NCAT',len(G)))
        for g in('head','face','hat','neck','whisk'):
            P=G[g]; vs=np.concatenate([p[0] for p in P]) if P else np.zeros((0,3),F); cs=np.concatenate([p[1] for p in P]) if P else np.zeros((0,3),F); ew=np.concatenate([p[3] for p in P]) if P else np.zeros(0,F); of=0; ts=[]
            for p in P: ts.append(p[2]+of); of+=len(p[0])
            ts=np.concatenate(ts) if ts else np.zeros((0,3),np.int32)
            # kit x,-y,z is right handed; the game's head space (x right, y face, z up) is left handed: same winding check
            srgb=np.where(cs<=.0031308,cs*12.92,1.055*np.clip(cs,0,1)**(1/2.4)-.055)
            f.write(struct.pack('<II',len(vs),len(ts))); f.write(np.round(np.clip(vs,-1.6,1.6)*20000).astype('<i2').tobytes()); f.write(np.round(np.clip(srgb,0,1)*255).astype(np.uint8).tobytes()); f.write(np.round(ew*127).astype(np.int8).tobytes()); f.write(ts.astype('<u2').tobytes()); assert len(vs)<65000
    # the painted head, seen from the front: x -0.62..0.62, up -0.46..0.78 (head space)
    S1=256; g=(np.arange(S1)+.5)/S1; X,Z=np.meshgrid((-.62+1.24*g)/k,(-.46+1.24*g)/k+z0); Y=front(ns['head'],X,Z,-1.3,.5,46); S2=512; im=lambda a:np.asarray(Image.fromarray(a.astype(np.float32)).resize((S2,S2),Image.BICUBIC)); hit=(ns['head'](np.stack([X,Y,Z],-1).astype(F))<.01); hit2=np.asarray(Image.fromarray(hit.astype(np.uint8)*255).resize((S2,S2),Image.BILINEAR))>200
    Y2=im(np.where(hit,Y,0)); g=(np.arange(S2)+.5)/S2; X2,Z2=np.meshgrid((-.62+1.24*g)/k,(-.46+1.24*g)/k+z0); Pp=np.stack([X2,Y2,Z2],-1).reshape(-1,3).astype(F); C=ns['headcol'](Pp)
    for s in(1,-1):
        for q in range(3): x=.075+.035*(q%2)+.02*q; z=z0-.165-.028*q; C=mix(C,hx('#7a5a58') if not dark else hx('#cfc3d6'),.8*ss(.0095,.006,ln(np.stack([Pp[:,0]-s*x,Pp[:,2]-z],-1)))*(Pp[:,1]<0))
    C=C.reshape(S2,S2,3); srgb=np.where(C<=.0031308,C*12.92,1.055*np.clip(C,0,1)**(1/2.4)-.055); u8=np.round(np.clip(srgb,0,1)*255).astype(np.uint8)
    from scipy.ndimage import distance_transform_edt as edt
    ix=edt(~hit2,return_distances=False,return_indices=True); u8=u8[ix[0],ix[1]]; Image.fromarray(u8[::-1]).save(f'{OUT}/coat_{N}.png')
    TAB[N]=dict(k=k,eye=[c['eye']['x']*k,c['eye']['z']*k,c['eye']['r']*k,c['eye']['tall'],c.get('eyeL',1)],ear=[E['x']*k,E['z']*k,E['r']*k,E['len']*k],iris=c['iris'],iris2=c.get('iris2'),swirl=c.get('swirl',0),head=[W*k,H*k])
    print(who,{g:(sum(len(p[0]) for p in G[g]),sum(len(p[2]) for p in G[g])) for g in G},flush=True)
old=json.load(open('/tmp/cats/table.json')) if len(todo)<15 else {}; old.update({str(a):b for a,b in TAB.items()}); json.dump(old,open('/tmp/cats/table.json','w'))

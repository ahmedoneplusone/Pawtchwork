# the redesigned cats as puzzle pieces, seen by the game's own camera, to lay over a real screenshot
import sys,re; sys.path.insert(0,'/tmp/cats'); import kit; from kit import *
from mathutils import Matrix,Vector
A=sys.argv[sys.argv.index('--')+1:]; DUMP,OUTF,SCALE,SPP,ASLEEP=A[0],A[1],float(A[2]),int(A[3]),A[4]
src=open('/tmp/cats/cats.py').read(); wear=open('/tmp/cats/wear.py').read()
i0=src.index("HZ=1.22"); iB=src.index("# ---------------------------------------------------------------- body"); iW=src.index("build(bodyf,"); iT=src.index("exec(open('/tmp/cats/wear.py')")
HEADSRC=src[i0:iB].replace("'#ffffff',.42),tail","'#ffffff',.42),tail").replace(".42),tail='curl'",".25),tail='curl'").replace("whisk=('#ffffff',.62)","whisk=('#ffffff',.32)").replace("(s*(x+wl+.12)","(s*(x+wl+.07)").replace("bpy.ops.wm.read_factory_settings(use_empty=True)\n",""); BODYDEF=src[iB:iW]
SLEEP='''
def eye(s):
    e=c['eye']; R=e['r']*1.0; pts=[]
    for k in np.linspace(-1,1,9): x=s*e['x']+k*R*.80; z=z0+e['z']-.02-R*.42*(1-k*k); pts.append((x,sy_(x,z)-.012,z))
    dk='#3a1f22' if c['pat'] not in('stars','tux','split') else '#fff2dc'
    tube(pts,[.008,.021,.025,.021,.008],dk,'cloth',10,0,n=30)
    for k in(-.62,0,.62): x=s*e['x']+k*R*.80; z=z0+e['z']-.02-R*.42*(1-k*k); tube([(x,sy_(x,z)-.014,z),(x+s*.0+k*.05,sy_(x,z-.05)-.03,z-.062)],[.013,.004],dk,'cloth',8,0,n=6)
def sy_(x,z): return float(front(skull,np.array([x]),np.array([z]))[0])
for s in(1,-1): eye(s)
'''
bpy.ops.wm.read_factory_settings(use_empty=True)
HS=.69; BR=.330
_obj=kit.obj
def thick(v,f,col,mt,name='o',line=.013): return _obj(v,f,col,mt,name,line*(2.7 if line>=.009 else 1.5) if line>0 else 0)
kit.obj=thick; obj=thick
def boldbody(n): return n
def smoothpath(cells,extra):
    P=[np.array(p,float) for p in cells]; o=[P[0]]
    for i in range(1,len(P)-1):
        a,b,d=P[i-1],P[i],P[i+1]
        if abs((b-a)[0]*(d-b)[1]-(b-a)[1]*(d-b)[0])<.1: o.append(b); continue
        for t in np.linspace(0,1,9): q0=b+(a-b)*.5; q1=b+(d-b)*.5; o.append((1-t)**2*q0+2*t*(1-t)*b+t*t*q1)
    if len(P)>1: dirn=P[-1]-P[-2]; dirn/=np.linalg.norm(dirn); o.append(P[-1]+dirn*extra)
    return np.array(o)
def cat(who,cells,pos,yaw,sc,sleep):
    before=set(bpy.data.objects); ns={k:v for k,v in vars(kit).items() if not k.startswith('__')}; ns.update(WHO=who,RES=1.,A=['',1,1,'.0125'])
    h=HEADSRC
    if sleep:
        a=h.index("def eye(s):"); b=h.index("# ---------------------------------------------------------------- nose"); h=h[:a]+SLEEP+h[b:]
        h=h.replace("m=c['mouth']\n","m={'scream':'w','derp':'derp','yawn':'yawn','snag':'snag','smirk':'smirk'}.get(c['mouth'],c['mouth'])\n",1)
    if who=='bean' and sleep: h=h.replace("spiky=.8","spiky=.35")
    exec(h+"\n"+BODYDEF,ns); hd_=set(bpy.data.objects); exec(wear,ns); wr=[o for o in bpy.data.objects if o not in hd_]; z0=float(ns['z0']); CZ=ns['CZ']; c=ns['c']; col=ns['col']; tailcol=None
    new=[o for o in bpy.data.objects if o not in before]; keep=[]
    for o in new:
        if o.type!='MESH': bpy.data.objects.remove(o); continue
        v=np.empty(len(o.data.vertices)*3,F); o.data.vertices.foreach_get('co',v); v=v.reshape(-1,3); m=(v.min(0)+v.max(0))/2
        if (m[2]<CZ-.16 and not o.name.startswith('scarf')) or o.name.startswith(('cape','jumper','mug','pillow','arms','bib')): bpy.data.objects.remove(o); continue
        if (m[2]<CZ+.075 or o.name.startswith('scarf')) and v[:,2].max()<z0-.25:           # round the neck: wide enough for the long body
            k=1.32; v=v.copy(); v[:,0]*=k; v[:,1]=(v[:,1]+.02)*k-.02; v[:,2]+=.02
        if o in wr and who!='pepper' and v[:,2].max()>z0+ns['H']+.13 and v[:,2].min()>z0+ns['H']*.55:      # tall hats sit smaller and lower on a lying cat
            b_=np.array([.03,-.10,z0+ns['H']*.93],F); v=b_+(v-b_)*.62
        # face up, ears away from the body
        w=np.stack([v[:,0],v[:,2]-z0,-v[:,1]],-1)*HS; w[:,2]+=.44; o.data.vertices.foreach_set('co',w.ravel().astype(F)); o.data.update(); keep.append(o)
    # the body follows its cells; the head sits on the first
    C=np.array(cells,float); d0=C[1]-C[0]; ang=math.atan2(d0[0],-d0[1]) if len(C)>1 else 0   # the head's down is towards the body
    R0=np.array([[math.cos(ang),-math.sin(ang)],[math.sin(ang),math.cos(ang)]]); 
    for o in keep:
        n=len(o.data.vertices); v=np.empty(n*3,F); o.data.vertices.foreach_get('co',v); v=v.reshape(-1,3); v[:,:2]=v[:,:2]@R0.T.astype(F)+(C[0]+d0*.07).astype(F); o.data.vertices.foreach_set('co',v.ravel()); o.data.update()
    longtail=len(C)>=3 and who!='mochi'; bc=C[:-1] if longtail else C; path=smoothpath(np.vstack([C[0]+d0*.22,bc[1:]]),-.02 if longtail else -.06); seg=np.linalg.norm(np.diff(path,axis=0),axis=1); cum=np.concatenate([[0],np.cumsum(seg)]); L=cum[-1]; bw=1.08 if who=='nutmeg' else .92 if who=='noodle' else 1.
    def near(P):
        best=np.full(P.shape[:-1],9.,F); S_=np.zeros(P.shape[:-1],F); U=np.zeros(P.shape[:-1],F)
        for i in range(len(path)-1):
            a,b=path[i].astype(F),path[i+1].astype(F); e=b-a; l=max(float(e@e),1e-9); t=((P[...,:2]-a)@e)/l; t=np.clip(t,0,1); q=P[...,:2]-a-t[...,None]*e; d=np.sqrt((q*q).sum(-1)); m=d<best; best=np.where(m,d,best); S_=np.where(m,cum[i]+t*math.sqrt(l),S_); U=np.where(m,(e[0]*q[...,1]-e[1]*q[...,0])/math.sqrt(l),U)
        return best,S_,U
    def bf(P): d,_,_=near(P); return smax(np.sqrt(d*d+((P[...,2]-.31)*1.10)**2)-BR*bw,.02-P[...,2],.05)
    bl,mk,m2=col['belly'],col['mark'],col['mark2']; p=c['pat']
    def bp(P):
        d,s,u=near(P); n=noise(P,24,8)*.016; au=np.abs(u); z=P[:,2]; B=np.repeat(col['base'][None],len(P),0)*(.86+.18*ss(.1,.55,z))[:,None]; up=ss(.36,.44,z); saw=.016*np.abs(((s*7)%1)-.5)*2
        tum=ss(.02,-.02,au-.150*ss(-.02,.18,s)*ss(L+.12,L-.12,s)+n+saw)*up
        if p in('tabby','mackerel','waffle','rosette'):
            k=np.abs(((s/.235+.15)%1)-.5)*.235-.040; B=mix(B,mk,ss(.010,-.010,np.maximum(k+n*.5,.17-au))*ss(L,L-.15,s))
        if p=='calico': B=mix(B,mk,ss(.02,-.02,np.abs(s-L*.80)-.30+n*2)); B=mix(B,m2,ss(.02,-.02,np.sqrt((s-L*.38)**2+(u-.16)**2)-.24+n*2))
        if p=='split': B=mix(B,mk,ss(.03,-.03,np.sin(s*7+1)*np.sin(u*7+.6)+n*7-.12)); B=mix(B,m2,ss(.03,-.03,np.sin(s*9+3)*np.sin(u*10+2)+n*7-.55))
        if p=='points': B=mix(B,mk,ss(L-.35,L,s))
        if p not in('split','stars'): B=mix(B,bl,tum)
        if p=='waffle': g=np.minimum(np.abs((u/.10+.5)%1-.5),np.abs((s/.10)%1-.5))*.10; B=mix(B,hx('#d99a55'),.9*ss(.018,.008,g)*tum)
        if who=='noodle':   # pyjamas
            j=ss(.02,-.02,np.abs(s-.42)-.36+.012*np.sin(u*40)); st_=ss(.4,.6,.5+.5*np.sin(u*46)); pj=mix(np.repeat(hx('#8fd0ff')[None],len(P),0),hx('#ffffff'),st_); pj=mix(pj,hx('#ffffff'),ss(.012,.006,np.abs(np.abs(s-.42)-.345))); B=B*(1-j[:,None])+pj*j[:,None]
            for q in(.22,.50,.70): B=mix(B,hx('#FFC52E'),ss(.036,.030,np.sqrt((s-q)**2+u**2))*up)
        return B
    lo=path.min(0)-.5; hi=path.max(0)+.5; bo=[build(bf,(lo[0],lo[1],-.02),(hi[0],hi[1],.75),.0125,bp,'coat','body',.011)]
    def at(s): i=min(np.searchsorted(cum,s,'right')-1,len(path)-2); i=max(i,0); t=(s-cum[i])/max(seg[i],1e-6); q=path[i]+(path[i+1]-path[i])*t; e=(path[i+1]-path[i])/max(seg[i],1e-6); return q,e,np.array([-e[1],e[0]])
    before2=set(bpy.data.objects)
    sock=c['belly'] if p not in('stars','split','points') else c['mark']
    def pt(s,u,z): q,e,n=at(s); w=q+n*u; return np.array([w[0],w[1],z])
    for s_ in(1,-1):
        a=pt(.14,s_*.32,.38); b=pt(.50,s_*.175,.59); bx0=np.minimum(a,b)-.2; bx1=np.maximum(a,b)+.2
        build(lambda P:smin(cap(P,tuple(a),tuple(b),.095,.105),ell(P,tuple(b+np.array([0,0,.0])),(.128,.128,.095)),.03),bx0,bx1,.0115,lambda P:mix(np.repeat(col['base'][None] if p!='calico' else hx('#fff8f0')[None],len(P),0),hx(sock),ss(.12,.09,ln(P-b.astype(F)))) if who!='noodle' else mix(np.repeat(hx('#8fd0ff')[None],len(P),0),hx(sock),ss(.12,.09,ln(P-b.astype(F)))),'coat','paw',.010)
        for k in(-1,1): q,e,n=at(.50); w=b[:2]+n*k*.040; tube([(w[0]+e[0]*.060,w[1]+e[1]*.060,.678),(w[0]+e[0]*.118,w[1]+e[1]*.118,.635)],[.012,.008],'#3a1f22','cloth',8,0,n=6)
        q,e,n=at(L); fcen=np.array([*(q+e*.235+n*s_*.20),.36]); 
        def ff(P,f_=fcen,e=e,n=n):
            q_=P-V(*f_); a_=q_[...,0]*n[0]+q_[...,1]*n[1]; b_=q_[...,0]*e[0]+q_[...,1]*e[1]; Q=np.stack([a_,b_,q_[...,2]],-1).astype(F); o=ell(Q,(0,0,0),(.150,.160,.13))
            for x,y in((-.085,.110),(0,.142),(.085,.110)): o=smin(o,ell(Q,(x,y,.015),(.060,.062,.080)),.02)
            return o
        build(ff,fcen-.27,fcen+.27,.0105,lambda P:np.repeat(hx(sock)[None],len(P),0),'coat','foot',.010)
        bn='#ff8fa6' if p not in('stars','points','split') else '#f0a3b8'
        def bean(x,y,r1,r2,z): c_=fcen+np.array([*(n*x+e*y),z]); build(lambda P:ell(P,tuple(c_),(r1,r2 if abs(e[1])>.5 else r1,.022)) if abs(e[1])>.5 else ell(P,tuple(c_),(r2,r1,.022)),c_-.1,c_+.1,.006,bn,'jelly','bean',.004)
        bean(0,-.030,.070,.054,.122); [bean(x,y,.028,.032,.088) for x,y in((-.085,.118),(0,.152),(.085,.118))]
    tc=hx(c['mark'] if p in('points','split','calico') else c['base'])
    def tcol(t):
        B=np.repeat(tc[None],len(t),0)
        if p in('tabby','mackerel','waffle','rosette'): B=mix(B,mk,ss(.4,.6,.5+.5*np.sin(t*34)))
        if p in('tux','bib','socks','calico'): B=mix(B,bl,ss(.80,.83,t))
        return B
    q,e,n=at(L)
    if longtail:
        T=C[-1]; e2=T-C[-2]; e2/=np.linalg.norm(e2); n2=np.array([-e2[1],e2[0]]); 
        st0=C[-2]+e2*.18; P_=[(*st0,.24),(*(T-e2*.28),.22),(*(T+e2*.12-n2*.02),.22),(*(T+e2*.30+n2*.12),.24),(*(T+e2*.16+n2*.27),.28),(*(T-e2*.02+n2*.17),.33)]
    else: P_=[(*(q+n*.05),.30),(*(q+e*.16+n*.30),.22),(*(q-e*.12+n*.44),.22),(*(q-e*.36+n*.36),.36)]
    fat=1.3 if c.get('spiky',0) else 1.; tube(P_,[.135,.128*fat,.125*fat,.12*fat,.112*fat,.09],'#ffffff','coat',24,.011,n=90,colfn=tcol,rnd=.10)
    allo=keep+[o for o in bpy.data.objects if o not in before and o not in keep]
    M=Matrix.Translation((pos[0],pos[2],pos[1]))@Matrix.Rotation(-math.radians(yaw),4,'Z')@Matrix.Scale(sc,4)
    hc=M@Vector((C[0][0],C[0][1],.44)); T=Matrix.Translation(hc)@Matrix.Rotation(math.radians(24),4,'X')@Matrix.Translation(-hc)@M
    for o in allo: o.matrix_world=T if o in keep else M
names='mochi biscuit pepper sesame bean miso juniper plum waffle tofu toffee nutmeg muffin noodle pudding'.split()
camv=None
for l in open(DUMP):
    t=l.split()
    if 'cam' in t[:3]: i=t.index('cam'); camv=[float(x) for x in t[i+1:i+10]]; fov=float(t[-1])
    if 'cat' in t[:3]:
        i=t.index('cat'); who=names[int(t[i+2])]; pos=[float(x) for x in t[i+5:i+8]]; yaw=float(t[i+9]); sc=float(t[i+11]); placed=t[i+13]=='1'; cells=[tuple(int(a) for a in q.split(',')) for q in t[i+17].split(';')]
        print('piece',who,flush=True); cat(who,cells,pos,yaw,sc,placed if ASLEEP=='1' else False)
S=bpy.context.scene; S.render.engine='CYCLES'; S.cycles.device='CPU'; S.cycles.samples=SPP; S.cycles.use_denoising=True; S.cycles.max_bounces=5; S.cycles.transparent_max_bounces=12; S.view_settings.view_transform='Standard'; S.render.film_transparent=True
S.render.resolution_x=int(1080*SCALE); S.render.resolution_y=int(2340*SCALE); S.render.image_settings.file_format='PNG'; S.render.image_settings.color_mode='RGBA'
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; b=w.node_tree.nodes['Background']; b.inputs[0].default_value=(1,.95,.88,1); b.inputs[1].default_value=.42
def sun(d,e,co,an):
    l=bpy.data.lights.new('s','SUN'); l.energy=e; l.color=co; l.angle=math.radians(an); o=bpy.data.objects.new('s',l); bpy.context.collection.objects.link(o); o.rotation_euler=Vector(d).to_track_quat('-Z','Y').to_euler()
sun((.55,-.40,-1),1.85,(1,.93,.80),7); sun((-.8,.5,-.7),.30,(.80,.86,1),20)
bpy.ops.mesh.primitive_plane_add(size=60,location=(0,-3,-.004)); bpy.context.object.is_shadow_catcher=True
px,py,pz,fx,fy,fz,ux,uy,uz=camv; f=Vector((fx,fz,fy)); u=Vector((ux,uz,uy)); r=f.cross(u); M=Matrix(((r.x,u.x,-f.x,px),(r.y,u.y,-f.y,pz),(r.z,u.z,-f.z,py),(0,0,0,1)))
cam=bpy.data.cameras.new('c'); cam.sensor_fit='VERTICAL'; cam.angle=math.radians(fov); co=bpy.data.objects.new('c',cam); bpy.context.collection.objects.link(co); co.matrix_world=M; S.camera=co; cam.clip_end=200
S.render.filepath=OUTF; bpy.ops.render.render(write_still=True)

# shape and paint tools for the cat concepts: signed-distance shapes -> smooth meshes with painted vertices
import numpy as np, bpy, math
from skimage.measure import marching_cubes
F=np.float32
def hx(h):
    h=h.lstrip('#'); c=np.array([int(h[i:i+2],16)/255 for i in (0,2,4)]); return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4).astype(F)
def V(*a): return np.array(a,F)
def ln(v): return np.sqrt((v*v).sum(-1))
def ell(P,c,r):
    q=(P-V(*c))/V(*r); k0=ln(q); k1=ln(q/V(*r)); return k0*(k0-1)/np.maximum(k1,1e-6)
def sph(P,c,r): return ln(P-V(*c))-r
def cap(P,a,b,ra,rb=None):
    rb=ra if rb is None else rb; a=V(*a); b=V(*b); d=b-a; t=np.clip(((P-a)@d)/max(float(d@d),1e-9),0,1); return ln(P-a-t[...,None]*d)-(ra+(rb-ra)*t)
def torus(P,c,R,r,ax=2,sq=1.):
    q=P-V(*c); o=[i for i in range(3) if i!=ax]; return np.sqrt((np.sqrt((q[...,o]**2).sum(-1))-R)**2+(q[...,ax]/sq)**2)-r
def box(P,c,h,r=.02):
    q=np.abs(P-V(*c))-V(*h)+r; return ln(np.maximum(q,0))+np.minimum(q.max(-1),0)-r
def cyl(P,c,R,h,r=.02):
    q=P-V(*c); a=np.sqrt(q[...,0]**2+q[...,1]**2)-R+r; b=np.abs(q[...,2])-h+r; return np.minimum(np.maximum(a,b),0)+np.sqrt(np.maximum(a,0)**2+np.maximum(b,0)**2)-r
def smin(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1); return b+(a-b)*h-k*h*(1-h)
def smax(a,b,k): return -smin(-a,-b,k)
def ss(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def rot(P,c,ax,deg):       # turn the point cloud (so the shape turns by +deg) about c
    t=math.radians(-deg); C,S=math.cos(t),math.sin(t); q=P-V(*c); r=q.copy(); i,j=[(1,2),(2,0),(0,1)][ax]; r[...,i]=C*q[...,i]-S*q[...,j]; r[...,j]=S*q[...,i]+C*q[...,j]; return r+V(*c)
def mix(a,b,t): t=np.asarray(t,F)[...,None]; return a*(1-t)+b*t
def noise(P,s,seed=0):     # smooth value noise, about -1..1
    rng=np.random.default_rng(seed); o=0
    for k in range(4):
        d=rng.normal(size=3); d/=np.linalg.norm(d); o=o+np.sin((P@d.astype(F))*s*(1+.35*k)+rng.uniform(0,6.28))
    return o/2.4
MATS={}
def mat(name):
    if name in MATS: return MATS[name]
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); at=nt.nodes.new('ShaderNodeAttribute'); at.attribute_name='Col'
    nt.links.new(at.outputs['Color'],b.inputs['Base Color'])
    def s(k,v):
        if k in b.inputs: b.inputs[k].default_value=v
    kind=dict(coat=(.52,.12,.12),cloth=(.8,.05,0),gloss=(.12,.05,.8),eye=(.22,0,0),metal=(.2,0,.3),jelly=(.15,.35,.8),soft=(.7,.15,0))[name.split('_')[0]]
    s('Roughness',kind[0]); s('Subsurface Weight',kind[1]); s('Subsurface Scale',.08); s('Subsurface Radius',(1,.5,.35)); s('Coat Weight',kind[2]); s('Coat Roughness',.12)
    if name=='eye': s('Specular IOR Level',.25)
    if name=='metal': s('Metallic',.85)
    if name=='coat' or name=='cloth': s('Sheen Weight',.35); s('Sheen Roughness',.4)
    if '_glow' in name:
        nt.links.new(at.outputs['Color'],b.inputs['Emission Color']); s('Emission Strength',float(name.split('_glow')[1]))
    if '_a' in name and '_glow' not in name: s('Alpha',float(name.split('_a')[1]))
    MATS[name]=m; return m
def ink():
    if 'ink' in MATS: return MATS['ink']
    m=bpy.data.materials.new('ink'); m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); o=nt.nodes.new('ShaderNodeOutputMaterial'); e=nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value=(*hx('#3a1f22'),1); t=nt.nodes.new('ShaderNodeBsdfTransparent'); mx=nt.nodes.new('ShaderNodeMixShader')
    lp=nt.nodes.new('ShaderNodeLightPath'); g=nt.nodes.new('ShaderNodeNewGeometry'); mt=nt.nodes.new('ShaderNodeMath'); mt.operation='SUBTRACT'; nt.links.new(lp.outputs['Is Camera Ray'],mt.inputs[0]); nt.links.new(g.outputs['Backfacing'],mt.inputs[1]); mt.use_clamp=True
    nt.links.new(mt.outputs[0],mx.inputs[0]); nt.links.new(t.outputs[0],mx.inputs[1]); nt.links.new(e.outputs[0],mx.inputs[2]); nt.links.new(mx.outputs[0],o.inputs[0]); MATS['ink']=m; return m
def obj(v,f,col,mt,name='o',line=.013):
    me=bpy.data.meshes.new(name); me.from_pydata([],[],[]); me.clear_geometry(); f=np.asarray(f,np.int32); n=f.shape[1]
    me.vertices.add(len(v)); me.vertices.foreach_set('co',np.asarray(v,F).ravel()); me.loops.add(f.size); me.loops.foreach_set('vertex_index',f.ravel()); me.polygons.add(len(f)); me.polygons.foreach_set('loop_start',np.arange(0,f.size,n,dtype=np.int32)); me.update(calc_edges=True); me.validate()
    me.polygons.foreach_set('use_smooth',np.ones(len(me.polygons),bool))
    if col is not None:
        a=me.color_attributes.new('Col','FLOAT_COLOR','POINT'); c=np.ones((len(v),4),F); c[:,:3]=np.clip(col,0,4); a.data.foreach_set('color',c.ravel())
    ob=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(ob); me.materials.append(mat(mt) if isinstance(mt,str) else mt)
    if line>0:
        nr=np.zeros(len(v)*3,F); me.vertices.foreach_get('normal',nr); w=np.asarray(v,F)+nr.reshape(-1,3)*line; obj(w,f[:,::-1],None,ink(),name+'_ink',0)
    return ob
def build(fn,lo,hi,st,col,mt='coat',name='o',line=.013):
    lo=V(*lo); hi=V(*hi); n=np.ceil((hi-lo)/st).astype(int)+1; ax=[lo[i]+np.arange(n[i],dtype=F)*F(st) for i in range(3)]; D=np.empty(n,F)
    for i in range(0,n[0],16):
        X,Y,Z=np.meshgrid(ax[0][i:i+16],ax[1],ax[2],indexing='ij'); D[i:i+16]=fn(np.stack([X,Y,Z],-1))
    if D.min()>=0: print('empty',name); return None
    v,f,nm,_=marching_cubes(D,0,spacing=(st,)*3); v=(v+lo).astype(F)
    p=v[f[:200]]; g=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]); c=p.mean(1); e=1e-3
    gr=np.stack([fn(c+V(*(e*np.eye(3)[k])))-fn(c-V(*(e*np.eye(3)[k]))) for k in range(3)],-1)
    if (g*gr).sum()<0: f=f[:,::-1]
    c=col(v) if callable(col) else np.repeat(hx(col)[None],len(v),0)
    return obj(v,f,c,mt,name,line)
def tube(pts,r,col,mt='cloth',seg=12,line=.0,n=40,name='t',colfn=None,rnd=0):   # smooth tapered tube through points; r a number or a list
    pts=np.array(pts,float); t=np.linspace(0,1,len(pts)); T=np.linspace(0,1,n)
    if len(pts)>2:
        from numpy.polynomial import polynomial
        d=np.gradient(pts,t,axis=0); i=np.clip(np.searchsorted(t,T,'right')-1,0,len(t)-2); h=t[i+1]-t[i]; u=(T-t[i])/h; u=u[:,None]; h=h[:,None]
        C=(2*u**3-3*u**2+1)*pts[i]+(u**3-2*u**2+u)*h*d[i]+(-2*u**3+3*u**2)*pts[i+1]+(u**3-u**2)*h*d[i+1]
    else: C=pts[0]+(pts[1]-pts[0])*T[:,None]
    R=np.interp(T,np.linspace(0,1,len(r)),r) if np.ndim(r) else np.full(n,r)
    if rnd: R=R*np.sqrt(np.clip(1-np.clip((T-1+rnd)/rnd,0,1)**2,.0006,1))
    tg=np.gradient(C,axis=0); tg/=np.linalg.norm(tg,axis=1)[:,None]; up=np.array([.13,.97,.2]); v=[];
    for k in range(n):
        a=np.cross(tg[k],up); a/=np.linalg.norm(a); b=np.cross(tg[k],a); an=np.arange(seg)/seg*2*np.pi; v.append(C[k]+R[k]*(np.cos(an)[:,None]*a+np.sin(an)[:,None]*b))
    v=np.concatenate(v+[C[:1]-tg[0]*R[0]*.6,C[-1:]+tg[-1]*R[-1]*.6]); f=[]
    for k in range(n-1):
        for s in range(seg):
            q=(k*seg+s,k*seg+(s+1)%seg,(k+1)*seg+(s+1)%seg,(k+1)*seg+s); f+= [(q[0],q[2],q[1]),(q[0],q[3],q[2])]
    for s in range(seg): f+=[(n*seg,s,(s+1)%seg),(n*seg+1,(n-1)*seg+(s+1)%seg,(n-1)*seg+s)]
    f=np.array(f); a,b,c=v[f[0,0]],v[f[0,1]],v[f[0,2]]
    if np.dot(np.cross(b-a,c-a),(a+b+c)/3-C[0])<0: f=f[:,::-1]
    cc=np.repeat(hx(col)[None],len(v),0) if colfn is None else colfn(np.concatenate([np.repeat(T,seg),[0,1]]))
    return obj(v,f,cc,mt,name,line)
def front(fn,x,z,y0=-1.6,y1=.4,steps=60):   # the y of the surface seen from the front at (x,z)
    x=np.asarray(x,F); z=np.asarray(z,F); y=np.full(x.shape,y0,F)
    for _ in range(steps): y=np.minimum(y+np.maximum(fn(np.stack([x,y,z],-1)),0)*.9,y1)
    return y

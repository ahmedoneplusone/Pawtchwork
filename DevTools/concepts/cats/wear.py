# what each cat wears: its joke at a glance
N=NK; NZ=z0-H*.80   # the neck
def shell(off): return lambda P: ell(P-HC,(0,0,.02),(W+off,D+off,H+off))
def many(P,cs): B=np.repeat(hx(cs[0])[None],len(P),0); return B
def solid(h): return lambda P:np.repeat(hx(h)[None],len(P),0)
def shade(h,h2,z0_,z1_): return lambda P:mix(np.repeat(hx(h)[None],len(P),0),hx(h2),ss(z0_,z1_,P[:,2]))
def star2(u,v,R,k=.45,n=5):
    a=np.arctan2(u,v); r=np.sqrt(u*u+v*v); m=np.abs(((a/(2*np.pi/n)+.5)%1)-.5)*2; return r-R*(1-(1-k)*m**.85)
def star(ce,R,co,mt='gloss',th=.03,tilt=0,n=5,k=.5,line=.009):
    def f(P):
        q=rot(P,ce,1,tilt)-V(*ce); return smax(star2(q[...,0],q[...,2],R,k,n)*.7,np.abs(q[...,1])-th*(1.15-ln(q[...,[0,2]])/R*.8),.015)
    m=R+.04; return build(f,(ce[0]-m,ce[1]-th-.05,ce[2]-m),(ce[0]+m,ce[1]+th+.05,ce[2]+m),.007,co,mt,'star',line)
def heart(ce,R,co,mt='gloss',th=.04,line=.009):
    def f(P):
        q=(P-V(*ce))/R; x=np.abs(q[...,0]); z=q[...,2]*1.05; d=np.sqrt(x*x+(z-.62*np.sqrt(x+1e-5)+.05)**2)-.88; return smax(d*R*.6,np.abs(P[...,1]-ce[1])-th*(1.2-ln(q[...,[0,2]])*.7),.015)
    m=R*1.3+.04; return build(f,(ce[0]-m,ce[1]-th-.05,ce[2]-m),(ce[0]+m,ce[1]+th+.05,ce[2]+m),.007,co,mt,'heart',line)
def ring(R,Ry,y,z,r,co,mt='cloth',bump=0,cnt=0,line=.011,col2=None,tip=0,st_=.012):
    def f(P):
        q=P-V(0,y,z); q=rot(q,(0,0,0),0,tip); k=np.sqrt((q[...,0]/R)**2+(q[...,1]/Ry)**2); a=np.arctan2(q[...,1]/Ry,q[...,0]/R); rr=r+(bump*np.abs(np.sin(a*cnt/2)) if cnt else 0); return np.sqrt(((k-1)*min(R,Ry))**2+q[...,2]**2)-rr
    def cf(P):
        B=np.repeat(hx(co)[None],len(P),0)
        if col2: a=np.arctan2((P[:,1]-y)/Ry,P[:,0]/R); B=mix(B,hx(col2),ss(.45,.55,.5+.5*np.sin(a*(cnt or 16)*.5)))
        return B
    m=r+bump+.03; h=m+abs(math.sin(math.radians(tip)))*Ry+.03; return build(f,(-R-m,y-Ry-m,z-h),(R+m,y+Ry+m,z+h),st_,cf,mt,'ring',line)
def bell(z,y=None,co='#FFC933'):
    y=-.44 if y is None else y; ball((0,y,z),(.075,.075,.075),0,'metal',.009,colf=lambda P:mix(np.repeat(hx(co)[None],len(P),0),hx('#5a3412'),ss(.012,.006,np.minimum(np.abs(P[:,2]-z+.005)+(P[:,1]>y)*1.,np.maximum(np.abs(P[:,0])-.004,P[:,2]-z+.02)+.004))))
CR,CY=.33*bw**.5,.29*bw**.4; CZ=.78+N*.8          # collar ring
def collar(co,col2=None): ring(CR,CY,-.02,CZ,.043,co,'cloth',0,0,.010,None,10)
def cape(co,colf_,lo=.05,openw=.16,mt='cloth'):
    def f(P):
        b=bodyf(P); s=np.minimum(armsf(P),9); o=smin(b,s,.08)-.045; x,y,z=P[...,0],P[...,1],P[...,2]; hem=lo+.02*np.sin(np.arctan2(y,x)*9); cut=np.maximum(-(z-hem),z-(.86+N)); op=.02-(np.maximum(np.abs(x)-openw-.34*(.86+N-z)**1.2,y+.0)); return smax(smax(o,cut,.02),-smax(np.abs(x)-openw-.34*np.maximum(.86+N-z,0),y-.05,.05),.03)
    build(f,(-.8,-.62,-.03),(.8,.6,.98+N),.0135,colf_,mt,'cape',.012)
def dome(plane,off,cf,mt='cloth',tilt=0,y0=.0,brim=.03):
    def f(P):
        s=shell(off)(P); q=rot(P-HC,(0,0,0),1,tilt); q=rot(q,(0,0,0),0,8); d=smax(s,plane-q[...,2],.03); r=np.sqrt((np.sqrt((q[...,0]/(W+off))**2+(q[...,1]/(D+off))**2)-math.sqrt(max(1-((plane-.02)/(H+off))**2,.02)))**2*min(W,D)**2+(q[...,2]-plane)**2)-brim; return smin(d,r,.02)
    build(f,(-W-.15,-D-.15,z0+plane-.25),(W+.15,D+.15,z0+H+off+.06),.0115,cf,mt,'hat',.012)
def polar(P,tilt=0): q=rot(rot(P-HC,(0,0,0),1,tilt),(0,0,0),0,8); return q,np.arctan2(q[:,1],q[:,0])
top=lambda off=0:z0+H+off
GOLD='#FFC52E'
if WHO=='mochi':
    cs=['#22C3B3','#FFD23A','#FF7FAE','#fff3dc']
    def cf(P):
        q,a=polar(P,-5); k=np.floor((a/(2*np.pi)*8+.25)%8).astype(int)%4; B=np.stack([hx(cs[i]) for i in range(4)])[k]; e=np.abs(((a/(2*np.pi)*8+.25)%1)-.5); B=mix(B,hx('#ffffff'),ss(.44,.47,e)*.6); return mix(B,hx('#ff5d73'),ss(.280,.262,q[:,2])*1.)
    dome(.235,.045,cf,'cloth',-5); px,pz=.075,top(.03)
    tube([(px,-.02,pz-.05),(px+.01,-.02,pz+.13)],.018,'#ff5d73','gloss',12,.008,n=9); ball((px+.012,-.02,pz+.15),(.036,.036,.036),GOLD,'gloss')
    for s,h,cx in((1,-14,'#4bb4f5'),(-1,-14,'#ff7fae')):
        ce=(px+s*.155,-.03,pz+.155+s*.035); build(lambda P:ell(rot(rot(P,ce,1,-13),ce,0,34*s),ce,(.155,.062,.018)),(ce[0]-.2,ce[1]-.1,ce[2]-.1),(ce[0]+.2,ce[1]+.1,ce[2]+.1),.007,cx,'gloss','blade',.009)
    collar('#ff5d73'); bell(CZ-.09,-.40)
if WHO=='biscuit':
    def cf(P):
        B=np.repeat(hx('#5b4bd6')[None],len(P),0); rng=np.random.default_rng(3)
        for k in range(40): a,z=rng.uniform(-3.1,3.1),rng.uniform(.08,.85); d=star2((np.arctan2(P[:,1],P[:,0])-a)*.5,P[:,2]-z,.04,.45); B=mix(B,hx('#FFE27a'),ss(.004,-.004,d))
        return mix(B,hx('#FFE27a'),ss(.018,.010,np.abs(P[:,2]-.10-.02*np.sin(np.arctan2(P[:,1],P[:,0])*9))))
    cape('#5b4bd6',cf,.05,.11); star((0,-.42,CZ-.06),.075,GOLD,'metal')
    tube([(.02,-.05,top(-.03)),(.05,-.14,top(.22)),(.20,-.34,top(.30)),(.30,-.42,top(.13))],[.024,.018,.014,.012],'#5b4bd6','gloss',12,.008,n=40); star((.31,-.44,top(.02)),.125,'#ffdc5a','gloss_glow1.1',.05,12)
    l=bpy.data.lights.new('p','POINT'); l.energy=9; l.color=(1,.82,.35); l.shadow_soft_size=.1; o=bpy.data.objects.new('p',l); bpy.context.collection.objects.link(o); o.location=(.30,-.72,top(-.05))
if WHO=='pepper':
    R_=.30; zc=z0+H*.80; pts=[]
    for k,(a,h,co) in enumerate(((-64,.09,'#ff6fa5'),(-32,.15,'#5fd6e8'),(0,.24,'#ff4f86'),(32,.15,'#5fd6e8'),(64,.09,'#ff6fa5'))):
        a=math.radians(a); x=math.sin(a)*R_; y=-math.cos(a)*.24-.03; z=zc+.03; tube([(x-.075,y+.0,z),(x,y,z+h),(x+.075,y,z)],[.016,.013,.016],GOLD,'metal',12,.007,n=24); ball((x,y-.012,z+h*.45),(.030,.022,.036),co,'jelly',.006); ball((x,y,z+h+.012),(.020,.020,.020),'#ffffff','gloss',.006)
    ring(R_,.24,-.03,zc+.02,.020,GOLD,'metal',0,0,.008,None,0,.009)
    for k in range(19):
        a=math.radians(-100+k*200/18); r=.046 if k!=9 else .055; ball((math.sin(a)*(CR+.05),-.03-math.cos(a)*(CY+.09),CZ-.05-.09*math.cos(a)),(r,r,r),'#fff4ee','gloss',.007,st_=.009)
    heart((0,-.50,CZ-.215),.062,'#ff4f86','jelly',.035)
    for s in(1,-1): ball((s*(E['x']+.13),-.12,z0+E['z']-.0),(.026,.026,.026),'#fff4ee','gloss',.006); 
if WHO=='sesame':
    cz=top(.30); cl=lambda P:smin(smin(ell(P,(0,-.05,cz),(.30,.17,.13)),ell(P,(-.13,-.06,cz+.10),(.15,.14,.13)),.05),smin(ell(P,(.09,-.06,cz+.12),(.18,.15,.16)),ell(P,(.27,-.05,cz+.01),(.12,.12,.10)),.05),.05)
    build(cl,(-.4,-.3,cz-.2),(.5,.2,cz+.36),.011,shade('#6f7ba0','#c9d3ec',cz-.10,cz+.18),'soft','cloud',.012)
    zg=[(.03,cz-.08),(-.055,cz-.20),(.015,cz-.19),(-.03,cz-.32)]
    def bolt(P):
        x,z=P[...,0],P[...,2]-cz+.10; poly=np.array([(.03,.02),(-.075,-.13),(-.012,-.125),(-.055,-.26),(.085,-.085),(.018,-.09),(.075,.02)]); d=np.full(x.shape,9.,F); inside=np.zeros(x.shape,bool)
        for i in range(len(poly)):
            a,b=poly[i],poly[i-1]; e=b-a; t=np.clip(((x-a[0])*e[0]+(z-a[1])*e[1])/(e@e),0,1); d=np.minimum(d,np.sqrt((x-a[0]-t*e[0])**2+(z-a[1]-t*e[1])**2)); inside^=((a[1]>z)!=(b[1]>z))&(x<(b[0]-a[0])*(z-a[1])/(b[1]-a[1]+1e-9)+a[0])
        return np.maximum(np.where(inside,-d,d)-.008,np.abs(P[...,1]+.12)-.022)
    build(bolt,(-.12,-.2,cz-.42),(.14,-.05,cz-.04),.006,'#FFD93a','gloss_glow.5','bolt',.010)
    for x,z,y in((-.24,-.22,-.1),(-.14,-.30,-.16),(.17,-.20,-.16),(.27,-.27,-.1)): build(lambda P:cap(P,(x,y,cz+z),(x+.012,y,cz+z+.075),.024,.004),(x-.05,y-.05,cz+z-.05),(x+.06,y+.05,cz+z+.1),.006,'#5fc0ff','jelly','drop',.006)
    def cf(P): B=np.repeat(hx('#FFCF3a')[None],len(P),0)*(.88+.18*ss(.1,.8,P[:,2]))[:,None]; return mix(B,hx('#fff3c4'),ss(.02,.012,np.abs(P[:,2]-.12-.02*np.sin(np.arctan2(P[:,1],P[:,0])*9))))
    cape('#FFCF3a',cf,.06,.05,'gloss'); [ball((-.02 if k<0 else .02,-.47+.03*k,CZ-.10-.0*k),(.034,.022,.034),'#4a7bd0','gloss') for k in(1,)]
if WHO=='bean':
    ce=(.02,-.10,top(.27)); fb=lambda P:(lambda q:smax(smin(box(q,(0,0,-.03),(.19,9,.155),.05),smin(ell(q,(-.10,0,.12),(.125,9,.095)),ell(q,(.10,0,.12),(.125,9,.095)),.04),.03),np.abs(q[...,1])-.048,.03))(rot(rot(P,ce,1,-10),ce,0,-8)-V(*ce))
    def cf(P):
        d=fb(P+V(0,0,0)); q=rot(rot(P,ce,1,-10),ce,0,-8)-V(*ce); e=smin(box(q*V(1,0,1),(0,0,-.03),(.19,9,.155),.05),smin(ell(q*V(1,0,1),(-.10,0,.12),(.125,9,.095)),ell(q*V(1,0,1),(.10,0,.12),(.125,9,.095)),.04),.03); B=np.repeat(hx('#c9782f')[None],len(P),0); B=mix(B,hx('#ffdf9e'),ss(-.022,-.032,e)*(q[:,1]<0)); return B*(1+.06*noise(P,80,2))[:,None]
    build(fb,(-.36,-.32,top(.0)),(.40,.12,top(.60)),.008,cf,'soft','toast',.012)
    by=ce[1]-.075; build(lambda P:smin(box(rot(P,ce,1,-24),(ce[0]-.01,by,ce[2]+.03),(.062,.030,.052),.018),cap(P,(ce[0]+.05,by+.025,ce[2]-.02),(ce[0]+.06,by+.022,ce[2]-.13),.024,.020),.03),(-.15,by-.06,ce[2]-.2),(.2,by+.08,ce[2]+.15),.006,'#FFE04a','jelly','butter',.008)
    for s in(1,-1):
        for k in range(3): a=math.radians(38+k*24); r0,r1=W+.20,W+.31+.03*(k==1); tube([(s*r0*math.cos(a),-.05,z0+.10+r0*math.sin(a)*.95),(s*r1*math.cos(a),-.05,z0+.10+r1*math.sin(a)*.95)],[.012,.024],'#ff6b5e','gloss_glow.35',10,.008,n=24,rnd=.3)
    ring(CR+.03,CY+.05,-.03,CZ,.052,'#ff6b5e','cloth',0,18,.010,'#fff3e0',8)
    ball((-.60,sy(-.52,z0+.13)-.03,z0+.14),(.034,.03,.05),'#a8e4ff','jelly',.007); ball((.60,sy(.52,z0+.05)-.03,z0+.03),(.026,.024,.04),'#a8e4ff','jelly',.007)
if WHO=='miso':
    hc=(.05,-.04,top(-.01)); t=-9
    build(lambda P:(lambda q:np.minimum(cyl(q,(0,0,.0),.34,.018,.015),smax(cyl(q,(0,0,.20),.215+0*q[...,2]+.10*q[...,2],.20,.03),-9*np.ones(q.shape[:-1],F),.01)))(rot(P,hc,1,t)-V(*hc)),(-.40,-.45,hc[2]-.12),(.52,.38,hc[2]+.50),.0105,lambda P:(lambda q:mix(np.repeat(hx('#3b3560')[None],len(P),0),hx('#e8405f'),ss(.012,-.004,np.maximum(np.abs(q[:,2]-.07)-.045,.12-np.sqrt(q[:,0]**2+q[:,1]**2)))*(q[:,2]>.022)))(rot(P,hc,1,t)-V(*hc)),'cloth','tophat',.012)
    q=(hc[0]-.17,-.27,hc[2]+.13); tube([(q[0],q[1],q[2]-.05),(q[0]-.06,q[1]-.01,q[2]+.09),(q[0]-.02,q[1],q[2]+.24)],[.01,.045,.004],'#5fd6c4','cloth',10,.008,n=20)
    ex,ez,er=E and c['eye']['x'],z0+c['eye']['z'],c['eye']['r']; ey=sy(ex,ez)-.075
    build(lambda P:np.sqrt((ln((P-V(ex,ey,ez))[...,[0,2]])-er*1.20)**2+(P[...,1]-ey-(P[...,0]-ex)*.35)**2)-.017,(ex-.26,ey-.13,ez-.26),(ex+.26,ey+.13,ez+.26),.0075,GOLD,'metal','monocle',.007)
    tube([(ex+er*1.18,ey+.06,ez-.03),(ex+er*1.5,ey+.10,ez-.22),(ex+er*1.25,ey-.0,ez-.46),(.20,-.40,CZ-.10)],.0085,GOLD,'metal',8,.005,n=50)
    for s in(1,-1): y=sy(s*.10,z0-.17)-.02; tube([(s*.015,y-.005,z0-.150),(s*.10,y-.005,z0-.175),(s*.20,y+.02,z0-.165),(s*.262,y+.05,z0-.105),(s*.225,y+.03,z0-.070),(s*.196,y+.02,z0-.098)],[.024,.040,.030,.020,.013,.007],'#2d2937','gloss',14,.008,n=44)
    for s in(1,-1): build(lambda P:smax(ell(P,(s*.115,-.40,CZ-.045),(.125,.055,.085)),-ell(P,(s*.27,-.46,CZ-.045),(.05,.06,.022)),.02),(-.27,-.50,CZ-.17),(.27,-.31,CZ+.08),.0085,lambda P:mix(np.repeat(hx('#e8405f')[None],len(P),0),hx('#ffd9df'),ss(.016,.011,ln(np.stack([(P[:,0]*1/.062+.5)%1-.5,((P[:,2]+.0)/.062+.5)%1-.5],-1))*.062)),'cloth','bow',.010)
    ball((0,-.44,CZ-.045),(.038,.032,.044),'#c22d4c','cloth',.009)
if WHO=='juniper':
    def bf(P):
        q=P-V(0,-.05,CZ-.02); a=np.arctan2(q[...,1]/.36,q[...,0]/.42); k=np.sqrt((q[...,0]/.42)**2+(q[...,1]/.36)**2); return np.sqrt(((k-1)*.38)**2+(q[...,2]+.03*np.cos(a+1.57))**2)-.105-.030*np.sin(a*15+q[...,2]*30)-.016*np.sin(a*31-q[...,2]*48)
    build(bf,(-.62,-.60,CZ-.26),(.62,.5,CZ+.18),.0105,lambda P:mix(np.repeat(hx('#ff3f8e')[None],len(P),0),hx('#ffb0d2'),ss(.0,.7,noise(P,30,7))),'soft','boa',.011)
    for s in(1,-1): x=s*(E['x']+.24); ze=z0+E['z']-.12; build(lambda P:torus(P,(x,-.13,ze),.085,.015,1),(x-.13,-.18,ze-.13),(x+.13,-.08,ze+.13),.007,GOLD,'metal','hoop',.007); star((x,-.15,ze-.115),.045,'#8be8ff','jelly',.02)
    mx,my,mz=.24,-.56,.62; tube([(mx-.03,my+.02,mz-.24),(mx,my,mz-.02)],[.028,.040],'#4a3a6a','gloss',16,.009,n=14); ball((mx+.01,my-.005,mz+.045),(.074,.074,.078),0,'metal',.009,colf=lambda P:np.repeat(hx('#d9dbe8')[None],len(P),0)*(.75+.35*ss(-.2,.2,np.sin(P[:,0]*230)*np.sin(P[:,2]*230)))[:,None]); build(lambda P:torus(P,(mx,my,mz-.012),.055,.014,2),(mx-.09,my-.09,mz-.05),(mx+.09,my+.09,mz+.03),.006,GOLD,'metal','mr',.006)
    ball((.12,sy(.12,z0-.24)-.0,z0-.10+.0),(.0135,.009,.0135),'#2a1512','gloss',0)
if WHO=='plum':
    tube([(0,0,top(-.05)),(.02,-.03,top(.08)),(.09,-.05,top(.16))],[.034,.026,.032],'#7a4a2c','cloth',14,.010,n=22)
    for s,L,a in((1,.30,18),(-1,.20,38)):
        ce=(s*L*.55+.02,-.08,top(.07+.02*s)); build(lambda P:(lambda q:smax(ell(q,(0,.0,-.16*L),(L*.56,.055,L*.42)),-9*np.ones(q.shape[:-1],F),.01)+.0)(rot(P,ce,1,-a*s)-V(*ce)),(ce[0]-.24,ce[1]-.12,ce[2]-.22),(ce[0]+.24,ce[1]+.12,ce[2]+.2),.008,lambda P:(lambda q:mix(mix(np.repeat(hx('#57c26a')[None],len(P),0),hx('#a7ec8a'),ss(-.05,.08,q[:,2])),hx('#e4ffc9'),ss(.009,.004,np.abs(q[:,2]+.16*L-.0))))(rot(P,ce,1,-a*s)-V(*ce)),'gloss','leaf',.010)
    def cf(P): B=np.repeat(hx('#9b5cc9')[None],len(P),0); return mix(mix(B,hx('#ffe9f4'),ss(.40,.6,.5+.5*np.sin(P[:,2]*52))),hx('#7d3fb0'),ss(.02,.01,np.abs(P[:,2]-.42+.05*np.cos(P[:,0]*3))))
    def jf(P): b=smin(ell(P,(0,0,.42),(.43*bw,.36*bw**.5,.42)),ell(P,(0,.02,.74),(.30*bw**.6,.25,.24)),.14)-.035; return smax(b,-(P[...,2]-.42+.05*np.cos(P[...,0]*3)),.02)
    build(jf,(-.75,-.6,.3),(.75,.6,1.05),.012,cf,'cloth','jumper',.012)
if WHO=='waffle':
    pz=.115; 
    def cf(P): q,a=polar(P,0); k=(q[:,2]-.18)/.13; cs=['#ff5a6e','#ffb02e','#fff07a','#3fd0a0','#4aa8ff']; i=np.clip((k*5),0,4.99).astype(int); return np.stack([hx(x) for x in cs])[i]
    build(lambda P:smax(shell(.035)(P),np.abs((rot(P-HC,(0,0,0),0,8)[...,2])-.245)-.060,.02),(-.75,-.65,z0+.05),(.75,.6,z0+.45),.0105,cf,'cloth','band',.011)
    for s in(1,-1):
        x=s*.185; zz=z0+H*.80; y=-.40; 
        def sf(P,x=x): q=rot(P,(x,y,zz),0,-28)-V(x,y,zz); return smax(star2(q[...,0],q[...,2],.185,.56)*.7,np.abs(q[...,1])-.024,.015)
        def sc(P,x=x): q=rot(P,(x,y,zz),0,-28)-V(x,y,zz); d=star2(q[:,0],q[:,2],.185,.56)*.7; B=mix(np.repeat(hx('#ff4fa0')[None],len(P),0),hx('#ffb347'),ss(-.12,.12,q[:,2])); B=mix(B,hx('#ffffff'),.75*ss(.012,.0,np.abs(q[:,0]+q[:,2]*.6+.04)-.018)); return mix(B,hx('#FFD23a'),ss(-.030,-.022,d))
        build(sf,(x-.23,y-.18,zz-.23),(x+.23,y+.18,zz+.23),.007,sc,'gloss','shade',.010)
    ball((0,-.43,z0+H*.80),(.035,.02,.018),GOLD,'gloss')
    tube([(-.24,-.26,CZ+.02),(-.15,-.43,CZ-.13),(0,-.50,CZ-.21),(.15,-.43,CZ-.13),(.24,-.26,CZ+.02)],.020,GOLD,'metal',10,.008,n=60,colfn=lambda t:mix(np.repeat(hx(GOLD)[None],len(t),0),hx('#b8741a'),ss(.3,.7,.5+.5*np.sin(t*190)))); star((0,-.53,CZ-.27),.095,GOLD,'metal',.03)
if WHO=='tofu':
    def hf(P):
        q=P-HC; s=skull(P)-.055; op=ell(q,(0,-D*1.05,-.10),(W*.90,D*1.05,H*.92)); a=smax(s,-op,.05)
        for s_ in(1,-1):
            p=np.stack([q[...,0]*s_,q[...,1],q[...,2]],-1); k=(.80 if s_>0 else .72); e_=cap(p*V(1,1/.6,1),(.22,.02,H*.80),(.30,.02,H*.80+.40*k),.115,.13); 
            if s_>0: e_=smin(e_,cap(p*V(1,1/.6,1),(.30,.02,H*.80+.40*k),(.46,-.10,H*.80+.26),.13,.11),.05)
            else: e_=smin(e_,cap(p*V(1,1/.6,1),(.30,.02,H*.80+.40*k),(.33,.02,H*.80+.55*k),.13,.10),.05)
            a=smin(a,e_*.75,.05)
        return a
    def hc_(P):
        q=P-HC; B=np.repeat(hx('#ffc4d8')[None],len(P),0)*(1+.05*ss(.6,.9,np.sin(P[:,0]*90)*np.sin(P[:,2]*90)))[:,None]; op=ell(q,(0,-D*1.05,-.10),(W*.90,D*1.05,H*.92)); B=mix(B,hx('#fffaf4'),ss(.075,.06,op)*(q[:,1]<.1)); u=np.abs(q[:,0])
        for sg,x0,x1,z1 in((1,.22,.30,.32),(-1,-.22,-.30,.36)): d=cap(q*V(1,0,1),(x0,0,H*.80+.08),(x1,0,H*.80+z1),.045,.06); B=mix(B,hx('#ff8fb4'),ss(.01,-.01,d)*(q[:,1]<-.0))
        return B
    build(hf,(-1.0,-.75,z0-.62),(1.0,.72,z0+H+.62),.0125,hc_,'soft','hood',.012)
    for s in(1,-1): build(lambda P:ell(rot(P,(s*.105,-.44,CZ-.06),1,-14*s),(s*.105,-.44,CZ-.06),(.115,.05,.070)),(-.25,-.52,CZ-.16),(.25,-.36,CZ+.04),.008,'#ff8fb4','cloth','bow',.010)
    ball((0,-.475,CZ-.06),(.04,.035,.045),'#ff6f9d','cloth',.009)
    zz=.50; py=-.60; build(lambda P:torus(P,(0,py-.01,zz-.09),.052,.013,1),(-.08,py-.05,zz-.17),(.08,py+.03,zz-.01),.006,'#5cc8f0','gloss','pr',.007); ball((0,py+.01,zz),(.085,.030,.060),'#8fe0ff','gloss',.009); ball((0,py-.02,zz),(.034,.024,.034),'#fff3a8','gloss',.007)
if WHO=='toffee':
    def cf(P):
        q,a=polar(P,4); B=np.repeat(hx('#e23b4e')[None],len(P),0); g=.105; u=a*.42; v=q[:,2]; row=np.floor(v/g); d=np.sqrt((((u/g+row*.5)%1-.5)*g)**2+((v/g%1-.5)*g)**2); B=mix(B,hx('#fff3e0'),ss(.026,.020,d)); return B
    dome(.27,.035,cf,'cloth',4,brim=.022)
    kx,kz=.55,z0+.30; ball((kx,-.16,kz),(.055,.05,.055),'#c22d40','cloth',.010); tube([(kx+.03,-.16,kz),(kx+.18,-.18,kz+.05),(kx+.30,-.15,kz-.06)],[.02,.055,.012],'#e23b4e','cloth',14,.010,n=24); tube([(kx+.02,-.16,kz-.02),(kx+.12,-.2,kz-.12),(kx+.16,-.17,kz-.27)],[.02,.050,.012],'#e23b4e','cloth',14,.010,n=24)
    bx,bz=-.42,z0-.23
    for a in(38,-52): 
        by=sy(bx,bz)-.004; pts=[]; 
        for t_ in np.linspace(-1,1,7): x=bx+math.cos(math.radians(a))*.085*t_; z=bz+math.sin(math.radians(a))*.085*t_; pts.append((x,sy(x,z)+.012,z))
        tube(pts,[.024,.03,.03,.03,.03,.03,.024],'#ffd9b0','cloth',12,.007,n=24)
    x=-(E['x']+.16); build(lambda P:torus(P,(x,-.12,z0+E['z']+.02),.062,.014,1),(x-.1,-.17,z0+E['z']-.08),(x+.1,-.07,z0+E['z']+.12),.006,GOLD,'metal','hoop',.007)
    ring(CR+.01,CY+.01,-.02,CZ,.040,'#2a2230','gloss',0,0,.010,None,10)
    for k in range(9): a=math.radians(-80+k*20); p0=(math.sin(a)*(CR+.045),-.03-math.cos(a)*(CY+.045),CZ-.04*math.cos(a)); d=(math.sin(a)*.07,-math.cos(a)*.07,-.01); build(lambda P:cap(P,p0,(p0[0]+d[0],p0[1]+d[1],p0[2]+d[2]),.026,.003),tuple(np.array(p0)-.11),tuple(np.array(p0)+.11),.008,'#e6e8f2','metal','spike',.006)
if WHO=='nutmeg':
    hz=top(-.06); t=8; ce=(-.04,-.03,hz)
    def f(P):
        q=rot(P,ce,1,t)-V(*ce); b=cyl(q,(0,0,.09),.235,.11,.02); p=ell(q,(0,0,.33),(.26,.25,.15))
        for k in range(7): a=k/7*6.283+.3; p=smin(p,sph(q,(math.cos(a)*.20,math.sin(a)*.19,.32),.145),.035)
        return np.minimum(b,p)
    build(f,(-.50,-.48,hz-.1),(.44,.42,hz+.58),.0115,lambda P:(lambda q:mix(mix(np.repeat(hx('#ffffff')[None],len(P),0),hx('#dfe6fa'),.7*ss(.40,.16,q[:,2])*(q[:,2]>.2)),hx('#ff8a5c'),ss(.026,.020,np.abs(q[:,2]-.075))))(rot(P,ce,1,t)-V(*ce)),'cloth','chef',.012)
    def bb(P): b=smin(bodyf(P),armsf(P)+.05,.05)-.030; d=ln(np.stack([P[...,0]/.255,(P[...,2]-.62)/.26],-1))-1; return smax(smax(b,d*.24,.02),P[...,1]+.05,.02)
    def bc_(P):
        x,z=P[:,0],P[:,2]-.545; d=ln(np.stack([x/.255,(P[:,2]-.62)/.26],-1))-1; B=np.repeat(hx('#fffdf6')[None],len(P),0); B=mix(B,hx('#ff8a5c'),ss(-.16,-.13,d)); body=ln(np.stack([x/.095,z/.050],-1))-1; tail=np.maximum(np.abs(z)-(x-.075)*.75,x-.155); tail=np.maximum(tail,.075-x); fish=np.minimum(body*.05,tail); B=mix(B,hx('#46b8e6'),ss(.004,-.004,fish)); B=mix(B,hx('#2a1a20'),ss(.012,.009,ln(np.stack([x+.052,z-.010],-1)))); return B
    build(bb,(-.32,-.60,.32),(.32,.0,.92),.0085,bc_,'cloth','bib',.010)
    for s,kind in((1,'fork'),(-1,'spoon')):
        x=s*.33; y=-.50; z=.50; x2=x+s*.13; z2=z+.36; tube([(x-s*.05,y,z-.12),(x+s*.05,y-.02,z+.12),(x2-s*.02,y-.02,z2-.08)],[.020,.016,.018],'#e4e8f4','metal',12,.008,n=20)
        if kind=='spoon': ball((x2,y-.02,z2),(.062,.026,.085),0,'metal',.008,lambda P:ell(rot(P,(x2,y-.02,z2),1,s*18),(x2,y-.02,z2),(.060,.024,.085)),colf='#e4e8f4')
        else:
            for k in(-1,0,1): tube([(x2-s*.02,y-.02,z2-.08),(x2+k*.036-s*.0,y-.02,z2-.03),(x2+k*.036+s*.022,y-.02,z2+.085)],[.016,.013,.008],'#e4e8f4','metal',10,.007,n=16)
if WHO=='muffin':
    gx,gy,gz=.60,-.10,top(.10)
    def gf(P): q=rot(P,(gx,gy,gz),1,14)-V(gx,gy,gz); b=cap(q,(0,0,.06),(0,0,-.10),.145,.165); b=smax(b,-(q[...,2]+.20+.035*np.sin(np.arctan2(q[...,1],q[...,0])*6)),.02); a=np.minimum(ell(q,(-.165,-.07,-.03),(.055,.045,.04)),ell(q,(.165,-.07,.0),(.055,.045,.04))); return smin(b,a,.04)
    def gc(P): q=rot(P,(gx,gy,gz),1,14)-V(gx,gy,gz); B=mix(np.repeat(hx('#ffffff')[None],len(P),0),hx('#a9d8ff'),ss(.02,-.2,q[:,2])); f_=q[:,1]<0; 
    def gc(P):
        q=rot(P,(gx,gy,gz),1,14)-V(gx,gy,gz); B=mix(np.repeat(hx('#ffffff')[None],len(P),0),hx('#9fd4ff'),ss(.02,-.22,q[:,2])); f_=q[:,1]<0
        for s in(1,-1): B=mix(B,hx('#2a2038'),ss(.004,-.004,(ln(np.stack([(q[:,0]-s*.052)/.020,(q[:,2]-.055)/.030],-1))-1)*.02)*f_); B=mix(B,hx('#ff9dc0'),.8*ss(.030,.012,ln(np.stack([q[:,0]-s*.098,(q[:,2]-.015)*1.5],-1)))*f_)
        return mix(B,hx('#c2456e'),ss(.004,-.004,(ln(np.stack([q[:,0]/.018,(q[:,2]-.012)/.016],-1))-1)*.016)*f_)
    build(gf,(gx-.3,gy-.25,gz-.32),(gx+.3,gy+.25,gz+.3),.0085,gc,'soft_glow.12','ghost',.011)
    R_=.0; build(lambda P:smax(np.abs(shell(.012)(P))-.014,np.abs(rot(P-HC,(0,0,0),0,8)[...,2]-.27)-.018,.01),(-.72,-.62,z0+.12),(.72,.55,z0+.42),.0095,GOLD,'metal','circlet',.008)
    y=-D-.0; yy=float(front(shell(.03),np.array([0.]),np.array([z0+.24]))[0]); build(lambda P:ell(P,(0,yy-.01,z0+.235),(.060,.034,.078)),(-.1,yy-.07,z0+.13),(.1,yy+.05,z0+.34),.006,lambda P:mix(np.repeat(hx('#7b4be0')[None],len(P),0),hx('#c9f0ff'),ss(-.07,.06,-(P[:,2]-z0-.235)+P[:,0]*.5)),'jelly','gem',.008)
    def cf(P):
        a=np.arctan2(P[:,1],P[:,0]); B=mix(np.repeat(hx('#7b4be0')[None],len(P),0),hx('#3a2a9a'),ss(.8,.05,P[:,2])); rng=np.random.default_rng(5)
        for k in range(34): a0,z=rng.uniform(-3.1,3.1),rng.uniform(.08,.85); u,v=(a-a0)*.5,P[:,2]-z; d=np.maximum(ln(np.stack([u,v],-1))-.034,.030-ln(np.stack([u-.016,v-.006],-1))) if k%3==0 else star2(u,v,.030,.4,4 if k%2 else 5); B=mix(B,hx('#ffe48a'),ss(.004,-.004,d))
        return B
    cape('#7b4be0',cf,.05,.10); star((0,-.42,CZ-.06),.075,'#8be8ff','jelly')
    star((-.72,-.1,z0+.42),.045,'#ffe48a','gloss_glow.6',.02,0,4,.35); star((.86,-.1,z0+.10),.035,'#c9f0ff','gloss_glow.6',.02,0,4,.35); star((-.60,-.1,z0+.62),.028,'#c9b0ff','gloss_glow.6',.02,0,4,.35)
if WHO=='noodle':
    zz=.30; 
    def mf(P): q=P-HC; s=shell(.028)(P); x=np.abs(q[...,0]); w_=np.minimum(ln(np.stack([(x-.17)/.185,(q[...,2]-zz)/.125],-1))-1,9); br=np.maximum(x-.2,np.abs(q[...,2]-zz-.02)-.05)/.13; d=smin(w_*.13,br*.13,.03); st_=np.abs(q[...,2]-zz-.0)-.028; return smax(s,np.where(q[...,1]<-.02,np.minimum(d,st_),st_),.015)
    def mc(P):
        q=P-HC; x=np.abs(q[:,0]); z=q[:,2]-zz; d=ln(np.stack([(x-.17)/.185,z/.125],-1))-1; B=mix(np.repeat(hx('#5a62d8')[None],len(P),0),hx('#8fa0ff'),ss(-.1,.12,z)); B=mix(B,hx('#ffd9f0'),ss(-.20,-.15,d)*ss(.05,.0,d)); a=np.abs(x-.17); 
        lid=np.abs(z+.022*0-(.030-(a/.085)**2*.045)*-1-.015)-.008; B=mix(B,hx('#fff6d8'),ss(.004,-.004,np.maximum(lid,a-.085))); 
        for k in(-.06,0,.06): B=mix(B,hx('#fff6d8'),ss(.004,-.004,np.maximum(np.abs((x-.17-k)-k*(-(z+.03))*6)-.006,np.abs(z+.045)-.022)))
        return B
    build(mf,(-.62,-.60,z0+.12),(.62,.55,z0+.50),.0085,mc,'cloth','mask',.010)
    def cf(P): B=np.repeat(hx('#8fd0ff')[None],len(P),0); B=mix(B,hx('#ffffff'),ss(.4,.6,.5+.5*np.sin(P[:,0]*62))); return B
    cape('#8fd0ff',cf,.10,.02); [ball((0,-.42-.035*k-.0,CZ-.12-.14*k),(.030,.02,.030),'#fff6d8','gloss') for k in range(2)]
    build(lambda P:smin(box(rot(P,(0,-.60,.38),1,8),(0,-.60,.38),(.25,.06,.13),.07),np.minimum.reduce([sph(rot(P,(0,-.60,.38),1,8),(a*.25,-.60,.38+b*.13),.045) for a in(1,-1) for b in(1,-1)]),.05),(-.36,-.74,.16),(.36,-.46,.60),.0095,lambda P:mix(np.repeat(hx('#fffaf0')[None],len(P),0),hx('#ffc9dc'),ss(.02,.014,ln(np.stack([(P[:,0]/.11+np.floor(P[:,2]/.09)*.5)%1*.11-.055,P[:,2]%.09-.045],-1)))),'soft','pillow',.011)
    build(lambda P:np.minimum(limb(P-V(0,-.13,-.06),1),limb(P-V(0,-.13,-.06),-1)),(-.5,-.80,.25),(.5,-.1,.95),.012,lambda P:limbpaint(P-V(0,-.13,-.06)),'coat','arms2',.013)
if WHO=='pudding':
    for s in(1,-1):
        x=s*(W+.01); ce=(x,-.06,z0+.0+.02); build(lambda P:ell(P,ce,(.105,.19,.19))-.014*np.sin(P[...,2]*75+P[...,1]*20)*np.sin(P[...,1]*70)-.012*np.sin(P[...,2]*48+2)*np.sin(P[...,0]*70),(x-.17,-.32,ce[2]-.25),(x+.17,.2,ce[2]+.25),.0095,lambda P:mix(np.repeat(hx('#6fdcc4')[None],len(P),0),hx('#d3fff2'),ss(-.1,.8,noise(P,34,3))),'soft','muff',.011)
    tube([(math.cos(a)*(W+.05),-.03,z0+.06+math.sin(a)*(H+.05)) for a in np.linspace(.12,math.pi-.12,13)],.030,'#ff8fb4','gloss',14,.010,n=70)
    def knit(P,B): return B*(1+.10*np.sin(P[:,2]*150+np.abs(((np.arctan2(P[:,1],P[:,0])*9)%1)-.5)*7))[:,None]
    def sf(P): 
        o=None
        for k,(R_,z,r,tp) in enumerate(((.37,CZ+.015,.092,10),(.40,CZ-.095,.100,16))):
            q=rot(P-V(0,-.05,z),(0,0,0),0,tp); kk=np.sqrt((q[...,0]/R_)**2+(q[...,1]/(R_*.86))**2); d=np.sqrt(((kk-1)*R_*.9)**2+(q[...,2])**2)-r; o=d if o is None else np.minimum(o,d)
        t_=cap(P*V(1,1/.6,1),(.19,-.76,CZ-.12),(.25,-.83,.34),.085,.105)*.75; return smin(o,t_,.03)
    def sc(P):
        a=np.arctan2(P[:,1]+.05,P[:,0]); s=.5+.5*np.sin(np.where(P[:,2]<CZ-.21,P[:,2]*46,a*7)); B=mix(np.repeat(hx('#ff7a90')[None],len(P),0),hx('#fff1e2'),ss(.62,.72,s)); return knit(P,B)
    build(sf,(-.56,-.66,.22),(.56,.42,CZ+.16),.0095,sc,'cloth','scarf',.011)
    for k in range(4): x=.175+k*.048; tube([(x,-.51,.28),(x+.004,-.52,.17)],[.022,.028],'#ff7a90' if k%2 else '#fff1e2','cloth',10,.008,n=8)
    mx,mz,my=-.03,.40,-.62; build(lambda P:np.minimum(smax(cyl(P,(mx,my,mz),.105,.10,.025),-cyl(P,(mx,my,mz+.06),.085,.08,.01),.01),torus(P,(mx-.125,my,mz),.050,.019,1)),(mx-.24,my-.15,mz-.14),(mx+.14,my+.15,mz+.14),.0075,lambda P:mix(np.repeat(hx('#8fc9ff')[None],len(P),0),hx('#ffffff'),ss(.004,-.004,star2(P[:,0]-mx,P[:,2]-mz,.055,.3,6))*(P[:,1]<my)),'gloss','mug',.010)
    ball((mx,my,mz+.072),(.088,.088,.018),'#6b3a26','gloss',0); [ball((mx+a,my+b,mz+.10),(.034,.034,.026),'#ffffff','soft',.007) for a,b in((-.03,-.03),(.038,-.01))]
    for k in(-1,1): tube([(mx+k*.03,my,mz+.15),(mx+k*.03+.025,my,mz+.21),(mx+k*.03-.02,my,mz+.27),(mx+k*.03+.01,my,mz+.33)],[.004,.012,.012,.002],'#ffffff','soft_a0.55',10,0,n=24)

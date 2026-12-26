import math,glob,os
from PIL import Image,ImageDraw,ImageFont,ImageFilter
F=[f for f in glob.glob('/home/claude/nyatto/Assets/Pawtchwork/Resources/Fonts/*.ttf')+['/tmp/concepts/ui/Fredoka-Bold.ttf','/tmp/concepts/ui/Fredoka-SemiBold.ttf']]
B='/tmp/concepts/ui/Fredoka-Bold.ttf'; M='/tmp/concepts/ui/Fredoka-SemiBold.ttf'
C=[('mochi','Mochi','One brain cell, on loan','Propeller cap, wall-eyes','#8fe3d6','#4cc3b4',0),('biscuit','Biscuit','Scared of the dark','His own night-light, starry coat','#6d6bc9','#3b3a86',1),('pepper','Pepper','The prettiest, and knows it','Tiara, pearls, big lashes','#ffb3cf','#ff7fae',2),('sesame','Sesame','Has never once been pleased','Private raincloud, flat ears','#b9c3dc','#7f8db3',3),
('bean','Bean','Startled by toast','The toast has landed on him','#ffd97a','#ffb02e',4),('miso','Miso','A gentleman, naps on schedule','Top hat, monocle, moustache','#ffc2a1','#ff8f6b',5),('juniper','Juniper','Says it all with her face','Boa, hoops and a microphone','#b7a6ff','#8f78ee',6),('plum','Plum','Round, and committed to it','A whole plum. Jumper too small','#c9f0a0','#86cf6a',7),
('waffle','Waffle','Dances all day and night','Disco shades, waffle tummy','#ff9ac2','#f0569a',8),('tofu','Tofu','The baby. Kneads everything','Bunny hood, dummy, huge eyes','#bfe8ff','#7cc6f5',9),('toffee','Toffee','Chaos in a cat suit','Odd eyes, snaggle teeth, spikes','#ffdf80','#f7b52e',10),('nutmeg','Nutmeg','Thinks only about dinner','Chef hat, bib, already drooling','#a5ecc9','#55cf9c',11),
('muffin','Muffin','Sees things. Maybe ghosts','Hypno eyes and a real ghost','#a58cf2','#6a4fcf',12),('noodle','Noodle','Longer than expected','Extra tall, never fully awake','#ffd6a8','#ffae66',13),('pudding','Pudding','Always a little bit chilly','Earmuffs, huge scarf, cocoa','#bdf0f2','#74cfd9',14)]
hx=lambda h:tuple(int(h[i:i+2],16) for i in (1,3,5))
def fit(d,t,p,s,w):
    f=ImageFont.truetype(p,s)
    while d.textlength(t,font=f)>w: s-=1; f=ImageFont.truetype(p,s)
    return f
def tile(c,w=640,h=880):
    k,n,l1,l2,a,b,i=c; S=2; im=Image.new('RGB',(w*S,h*S),hx(a)); d=ImageDraw.Draw(im); cx,cy=w*S/2,h*S*.42; mid=tuple((x+y)//2 for x,y in zip(hx(a),hx(b)))
    for j in range(0,360,24): p=[(cx,cy)]+[(cx+2000*math.cos(math.radians(j+q)),cy+2000*math.sin(math.radians(j+q))) for q in (0,12)]; d.polygon(p,fill=tuple((3*x+y)//4 for x,y in zip(hx(a),mid)))
    gl=Image.new('L',im.size,0); ImageDraw.Draw(gl).ellipse((cx-440,cy-440,cx+440,cy+440),fill=120); im.paste((255,255,255),(0,0),gl.filter(ImageFilter.GaussianBlur(120)))
    im=im.resize((w,h),Image.LANCZOS); f=Image.open(f'/tmp/cats/fin_{k}.png').convert('RGBA'); H=790; f=f.resize((int(f.width*H/f.height),H),Image.LANCZOS)
    sh=Image.new('L',(w,h),0); ImageDraw.Draw(sh).ellipse((w/2-225,640,w/2+245,694),fill=110); im.paste(tuple(int(x*.55) for x in hx(b)),(0,0),sh.filter(ImageFilter.GaussianBlur(16)))
    im.paste(f,((w-f.width)//2+4,-52),f); d=ImageDraw.Draw(im); d.rounded_rectangle((18,704,w-18,h-16),34,fill='#fffaf0',outline='#4a2b2c',width=5)
    f1=ImageFont.truetype(B,58); d.text((44,704),n,font=f1,fill='#4a2b2c'); d.text((44,774),l1,font=fit(d,l1,M,33,w-215),fill='#d2487a'); d.text((44,813),l2,font=fit(d,l2,M,30,w-88),fill='#7a5a52')
    o=Image.open(f'/home/claude/nyatto/Assets/Pawtchwork/Resources/Cut/face_{i}.png').convert('RGBA').resize((112,112),Image.LANCZOS); x,y=w-150,722-0
    d.text((w-262,742),'now',font=ImageFont.truetype(M,30),fill='#a98a80'); im.paste(o,(x-28,y-4),o)
    m=Image.new('L',(w*2,h*2),0); ImageDraw.Draw(m).rounded_rectangle((0,0,w*2-1,h*2-1),90,fill=255); out=Image.new('RGB',(w,h),'#fff3e2'); out.paste(im,(0,0),m.resize((w,h),Image.LANCZOS)); return out
def sheet(cs,fn):
    W=Image.new('RGB',(1340,20+900*((len(cs)+1)//2)),'#fff3e2')
    for i,c in enumerate(cs): 
        x=20+(i%2)*660
        if i==len(cs)-1 and len(cs)%2: x=350
        W.paste(tile(c),(x,20+(i//2)*900))
    W.save(fn,quality=92)
if __name__=='__main__':
    os.makedirs('/tmp/cats/sheets',exist_ok=True)
    for i in range(4): sheet(C[i*4:i*4+4],f'/tmp/cats/sheets/Nyatto cat redesigns {i+1}.jpg')

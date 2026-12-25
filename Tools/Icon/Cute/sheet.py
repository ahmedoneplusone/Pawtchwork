from PIL import Image, ImageDraw, ImageFont, ImageFilter
names = [("A_fish_hug","1  Fish Hug"),("B_straw_peek","2  Straw Hat Peek"),("C_l_piece","3  L-Piece Nap"),
         ("D_heart_party","4  Heart Eyes"),("E_night_nap","5  Night Nap"),("F_patchwork","6  Patchwork")]
font = ImageFont.truetype("/home/claude/logo/LilitaOne-Regular.ttf", 44)
fsmall = ImageFont.truetype("/home/claude/logo/LilitaOne-Regular.ttf", 30)
def mask(size, r=0.2237):
    m = Image.new("L", (size*4, size*4), 0)
    ImageDraw.Draw(m).rounded_rectangle((0,0,size*4-1,size*4-1), radius=int(size*4*r), fill=255)
    return m.resize((size,size), Image.LANCZOS)
S = 440; G = 60
W = 3*S + 4*G
sheet = Image.new("RGB", (W, 2000), (30,28,40))
d = ImageDraw.Draw(sheet)
m = mask(S)
for i,(n,label) in enumerate(names):
    im = Image.open(f"out/{n}.png").convert("RGBA").resize((S,S), Image.LANCZOS)
    x = G + (i%3)*(S+G); y = G//2 + (i//3)*(S+100)
    sh = Image.new("RGBA", (S+60, S+60), (0,0,0,0))
    sh.paste((0,0,0,150), (30,40), m)
    sh = sh.filter(ImageFilter.GaussianBlur(14))
    sheet.paste(sh, (x-30, y-30), sh)
    sheet.paste(im, (x, y), m)
    tw = d.textlength(label, font=font)
    d.text((x + (S-tw)/2, y+S+18), label, font=font, fill=(255,244,226))
y0 = G//2 + 2*(S+100) + 50
strip = Image.new("RGB", (W-2*G, 290), (0,0,0))
grad = Image.linear_gradient("L").rotate(90).resize(strip.size)
strip = Image.composite(Image.new("RGB", strip.size, (64,110,170)), Image.new("RGB", strip.size, (150,96,160)), grad)
sd = ImageDraw.Draw(strip)
cur = Image.open("/home/claude/icons18/cut/AppIcon.png").convert("RGBA")
items = [("now", cur)] + [(str(i+1), Image.open(f"out/{n}.png").convert("RGBA")) for i,(n,_) in enumerate(names)]
cw = strip.width // 7
for j,(lab, im) in enumerate(items):
    cx = j*cw + cw//2
    for s, yy in [(120, 22), (60, 180)]:
        ic = im.resize((s,s), Image.LANCZOS)
        strip.paste(ic, (cx - s//2, yy), mask(s))
    tw = sd.textlength(lab, font=fsmall)
    sd.text((cx - tw/2, 248), lab, font=fsmall, fill=(255,255,255) if lab != "now" else (255,200,200))
sm = Image.new("L", strip.size, 0); ImageDraw.Draw(sm).rounded_rectangle((0,0,strip.width-1,strip.height-1), radius=28, fill=255)
sheet.paste(strip, (G, y0), sm)
d.text((G, y0 - 44), "Phone size, next to the current icon", font=fsmall, fill=(200,190,215))
sheet = sheet.crop((0,0,W, y0+strip.height+G//2))
sheet.convert("RGB").save("/home/claude/icons202/Meowsaic-icon-options.jpg", quality=90)
print(sheet.size)

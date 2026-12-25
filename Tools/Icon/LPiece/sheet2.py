from PIL import Image, ImageDraw, ImageFont, ImageFilter
names = [("P1_grey_yarn","1  Grey + yarn"),("P2_ginger_fish","2  Ginger + fish"),("P3_biscuit_heart","3  Biscuit + heart"),
         ("P4_calico_kitten","4  Calico + kitten"),("P5_tux_night","5  Tuxedo, night"),("P6_white_party","6  Party, heart eyes"),
         ("P7_cream_yarn_awake","7  Cream + pink yarn"),("P8_grey_kitten","8  Grey + kitten"),("P9_biscuit_nap","9  Biscuit asleep"),
         ("P10_grey_fish_awake","10  Grey + fish"),("P11_ginger_kitten","11  Ginger + kitten"),("P12_calico_star","12  Calico + star")]
font = ImageFont.truetype("/home/claude/logo/LilitaOne-Regular.ttf", 36)
fsmall = ImageFont.truetype("/home/claude/logo/LilitaOne-Regular.ttf", 26)
def mask(size, r=0.2237):
    m = Image.new("L", (size*4, size*4), 0)
    ImageDraw.Draw(m).rounded_rectangle((0,0,size*4-1,size*4-1), radius=int(size*4*r), fill=255)
    return m.resize((size,size), Image.LANCZOS)
S = 360; G = 48; LH = 70
cols = 4
W = cols*S + (cols+1)*G
rows = 3
sheet = Image.new("RGB", (W, 3000), (30,28,40))
d = ImageDraw.Draw(sheet)
m = mask(S)
for i,(n,label) in enumerate(names):
    im = Image.open(f"pv/{n}.png").convert("RGBA").resize((S,S), Image.LANCZOS)
    x = G + (i%cols)*(S+G); y = G//2 + (i//cols)*(S+LH)
    sh = Image.new("RGBA", (S+60, S+60), (0,0,0,0)); sh.paste((0,0,0,150), (30,40), m)
    sh = sh.filter(ImageFilter.GaussianBlur(12)); sheet.paste(sh, (x-30, y-30), sh)
    sheet.paste(im, (x, y), m)
    tw = d.textlength(label, font=font)
    d.text((x + (S-tw)/2, y+S+12), label, font=font, fill=(255,244,226))
y0 = G//2 + rows*(S+LH) + 40
d.text((G, y0 - 40), "Phone size", font=fsmall, fill=(200,190,215))
strip_h = 150
strip = Image.new("RGB", (W-2*G, strip_h))
grad = Image.linear_gradient("L").rotate(90).resize(strip.size)
strip = Image.composite(Image.new("RGB", strip.size, (64,110,170)), Image.new("RGB", strip.size, (150,96,160)), grad)
sd = ImageDraw.Draw(strip)
cw = strip.width / 12
for j,(n,_) in enumerate(names):
    im = Image.open(f"pv/{n}.png").convert("RGBA").resize((76,76), Image.LANCZOS)
    cx = int(j*cw + cw/2)
    strip.paste(im, (cx-38, 18), mask(76))
    lab = str(j+1); tw = sd.textlength(lab, font=fsmall)
    sd.text((cx - tw/2, 104), lab, font=fsmall, fill=(255,255,255))
sm = Image.new("L", strip.size, 0); ImageDraw.Draw(sm).rounded_rectangle((0,0,strip.width-1,strip.height-1), radius=24, fill=255)
sheet.paste(strip, (G, y0), sm)
sheet = sheet.crop((0,0,W, y0+strip_h+G//2))
sheet.convert("RGB").save("/home/claude/icons202/Meowsaic L-piece icon variants.jpg", quality=90)
print(sheet.size)

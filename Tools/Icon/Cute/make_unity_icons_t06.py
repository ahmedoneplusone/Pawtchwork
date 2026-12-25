"""The Nyatto app icon (chosen 14 Nov 2026): T06, the tuxedo kitten with teal eyes peeking over the quilt with a pink yarn ball.
Writes the three files PawRelease.MakeIcons() imports, plus preview_masks.png:
  AppIcon.png            1024, opaque: iOS, App Store and the default icon (the T06 picture as sent)
  AppIconBackground.png  1024, opaque: Android adaptive background (the blurred quilt, full bleed, light and vignette)
  AppIconForeground.png  1024, transparent: Android adaptive foreground (cat, front quilt, yarn, sparkles) at SCALE
Usage: python3 make_unity_icons_t06.py [outdir]
"""
import os, sys
from PIL import Image, ImageDraw
from peek5 import peek_v, T
from render import render

NAME = "T06_mint_teal_wow"
SCALE = 0.62          # the picture inside the 108dp layer; launchers show the middle 72dp, circles the middle 66dp


def mask(size, kind):
    m = Image.new("L", (size * 4, size * 4), 0)
    d = ImageDraw.Draw(m)
    if kind == "circle":
        d.ellipse((0, 0, size * 4 - 1, size * 4 - 1), fill=255)
    elif kind == "squircle":
        d.rounded_rectangle((0, 0, size * 4 - 1, size * 4 - 1), radius=int(size * 4 * 0.2237), fill=255)
    else:
        d.rounded_rectangle((0, 0, size * 4 - 1, size * 4 - 1), radius=int(size * 4 * 0.32), fill=255)
    return m.resize((size, size), Image.LANCZOS)


def main(out):
    os.makedirs(out, exist_ok=True)
    cfg = T[NAME]
    for layer, fn in (("full", "AppIcon.png"), ("bg", "AppIconBackground.png"), ("fg", "AppIconForeground.png")):
        render([(peek_v(cfg, layer, SCALE), os.path.join(out, fn), 1024)])     # one page each (blur bands)
    full = Image.open(os.path.join(out, "AppIcon.png")).convert("RGB"); full.save(os.path.join(out, "AppIcon.png"))
    bg = Image.open(os.path.join(out, "AppIconBackground.png")).convert("RGB"); bg.save(os.path.join(out, "AppIconBackground.png"))
    fg = Image.open(os.path.join(out, "AppIconForeground.png")).convert("RGBA")
    comp = bg.convert("RGBA"); comp.alpha_composite(fg)
    v0 = int(1024 * (1 - 72 / 108) / 2); v1 = 1024 - v0
    vis = comp.crop((v0, v0, v1, v1))
    P = 300
    sheet = Image.new("RGB", (4 * P + 5 * 40, P + 80), (30, 28, 40))
    for i, (im, kind) in enumerate([(full, "squircle"), (vis, "circle"), (vis, "squircle"), (vis, "round")]):
        sheet.paste(im.resize((P, P), Image.LANCZOS), (40 + i * (P + 40), 40), mask(P, kind))
    sheet.save(os.path.join(out, "preview_masks.png"))
    comp.convert("RGB").save(os.path.join(out, "adaptive_full_layer.png"))


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "unity_t06"))
    print("ok")

"""Render the chosen icon variant into the three files Unity's PawRelease.MakeIcons() imports, plus a preview.

  AppIcon.png            1024x1024, opaque: iOS, App Store and the default icon
  AppIconBackground.png  1024x1024, opaque: Android adaptive background (quilt, light, vignette)
  AppIconForeground.png  1024x1024, transparent: Android adaptive foreground (cat, toy, sparkles)

The adaptive layers hold the picture at SCALE so the round launcher mask (72/108 of the layer) keeps the ears.
Usage: python make_unity_icons.py P2_ginger_fish [outdir]
"""
import sys, os
from PIL import Image, ImageDraw
from piece import VARIANTS, piece_icon
from render import render

SCALE = 0.54


def mask(size, kind):
    m = Image.new("L", (size * 4, size * 4), 0)
    d = ImageDraw.Draw(m)
    if kind == "circle":
        d.ellipse((0, 0, size * 4 - 1, size * 4 - 1), fill=255)
    elif kind == "squircle":
        d.rounded_rectangle((0, 0, size * 4 - 1, size * 4 - 1), radius=int(size * 4 * 0.2237), fill=255)
    else:  # rounded square (Pixel "squircle" style launchers are close to this)
        d.rounded_rectangle((0, 0, size * 4 - 1, size * 4 - 1), radius=int(size * 4 * 0.32), fill=255)
    return m.resize((size, size), Image.LANCZOS)


def main(name, out):
    os.makedirs(out, exist_ok=True)
    cfg = VARIANTS[name]
    jobs = [(piece_icon(cfg, "full"), f"{out}/AppIcon.png", 1024),
            (piece_icon(cfg, "bg", SCALE), f"{out}/AppIconBackground.png", 1024),
            (piece_icon(cfg, "fg", SCALE), f"{out}/AppIconForeground.png", 1024)]
    render(jobs)
    full = Image.open(f"{out}/AppIcon.png").convert("RGB")
    full.save(f"{out}/AppIcon.png")                      # no alpha channel for iOS
    bg = Image.open(f"{out}/AppIconBackground.png").convert("RGB")
    bg.save(f"{out}/AppIconBackground.png")
    fg = Image.open(f"{out}/AppIconForeground.png").convert("RGBA")
    comp = bg.convert("RGBA"); comp.alpha_composite(fg)
    # what launchers show: the centre 72/108 of the layers, masked
    v0 = int(1024 * (1 - 72 / 108) / 2); v1 = 1024 - v0
    vis = comp.crop((v0, v0, v1, v1))
    P = 300
    sheet = Image.new("RGB", (4 * P + 5 * 40, P + 80), (30, 28, 40))
    items = [(full, "squircle"), (vis, "circle"), (vis, "squircle"), (vis, "round")]
    for i, (im, kind) in enumerate(items):
        ic = im.resize((P, P), Image.LANCZOS)
        sheet.paste(ic, (40 + i * (P + 40), 40), mask(P, kind))
    sheet.save(f"{out}/preview_masks.png")
    return full, vis


if __name__ == "__main__":
    name = sys.argv[1] if len(sys.argv) > 1 else "P2_ginger_fish"
    out = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "unity")
    main(name, out)
    print("ok", name, out)

App icon source for build 2.0.3 only (the ginger J-piece cat). From 2.0.4 the Nyatto icon is T06 in ../Cute.
============================================================================================================
The icon is variant P2_ginger_fish of the "L-piece" set: a long ginger tabby lying as a J piece
on a 2x2 teal quilt, looking at a fish plush. Everything is drawn as SVG in Python and rendered
with Chromium (Playwright), at 2x and scaled down.

Needs: Python 3, Pillow, Playwright with Chromium (pip install pillow playwright; playwright install chromium).

  python make_unity_icons.py P2_ginger_fish unity
      -> unity/AppIcon.png (1024, opaque, iOS + default), unity/AppIconBackground.png and
         unity/AppIconForeground.png (Android adaptive layers, picture at 54% so round masks keep the ears)
         and unity/preview_masks.png (iOS, circle, squircle, rounded square).
  python piece.py              -> all 12 L-piece variants in pv/  (VARIANTS in piece.py)
  python comp.py               -> the first 6 icon ideas in out/
  sheet.py / sheet2.py         -> contact sheets (need LilitaOne-Regular.ttf; fix the font path inside)

To install: copy the three PNGs over Assets/Pawtchwork/Icon/AppIcon*.png. Same file names keep the
GUIDs that Player Settings use, so the next import picks them up; PawRelease.MakeIcons() re-applies
them if needed (_pawtools/icon202.cs runs it and prints what is set).

Files: svgkit.py (smooth paths, shading/fur/shadow filters), cat.py (heads, eyes, faces, paws, coats),
toys.py (fish and heart plush, quilt, light), parts.py (hats, star plush, yarn, sparkles, Zz),
piece.py (L-piece variants + adaptive layers), comp.py (first 6 ideas), render.py (Chromium renderer).

Nyatto app icon (chosen 14 Nov 2026, from 2.0.4): T06_mint_teal_wow in peek5.py.
A tuxedo kitten with teal eyes and an "o" mouth peeks over the quilt, with a pink yarn ball.

  python3 make_unity_icons_t06.py unity_t06
    -> AppIcon.png (1024, opaque, iOS and default), AppIconBackground.png and AppIconForeground.png (Android adaptive
       layers: the picture at 62% so circle masks keep the ears and the yarn; the back quilt runs full bleed), preview_masks.png.
    Copy the three PNGs into Assets/Pawtchwork/Icon (same names, so the GUIDs stay) and run PawRelease.MakeIcons().

  python3 logo_cat.py <dir>  -> head.png, blink.png, paws.png: the same cat for the title logo (Tools/Logo/cat, nyatto_logo.py).

Earlier rounds kept here: cute.py N1-N8, peek5.py V0-V9, G01-G10, T01-T10 (python3 peek5.py T / G).
The 2.0.3 icon (the ginger J piece) is in ../LPiece. Needs Pillow and Playwright Chromium; it was run in the cloud workspace.

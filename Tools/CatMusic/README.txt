Meowsaic 1.7.0: files waiting to go into the project (prepared 11 Nov 2026, PC was not linked)

Already in the project on the PC (done in the Unity editor, not yet built):
  - Unlock screen and gate: Shop.cs, GameUI3.cs, edits in GameController.StartLevel, SaveData.FullGame, Settings button
  - In-level signs restyled (UiKit.Sticker, coloured chips and bubbles)
  - Smooth tails (MeshBuilder.SmoothPath, more sides in CatFactory)

Still to copy in:
  Music/menu.ogg, morning.ogg, afternoon.ogg, night.ogg, clear.ogg -> Assets/Pawtchwork/Resources/Audio/Music/   (same names, replace)
  Music/clear_01.ogg                                               -> Assets/Pawtchwork/Resources/Audio/Jingle/clear_01.ogg
  Scripts/LocData.cs                                               -> Assets/Pawtchwork/Scripts/LocData.cs   (adds the 14 unlock-screen lines in 20 languages)
  Tools/CatMusic, Tools/Loc                                        -> Tools/ in the project

Then: add the credits below to CREDITS.txt, set version 1.7.0 (code 8, build 8) in PawRelease.SetVersion, PawSetup.ConfigurePlayer and
_pawtools/version.cs, reset progress, build Android and iOS, deliver, close Unity, update the project notes.

Music settings used:  ONE_CAT=k DEEP=5.5 PURR=1.7 TEMPO=1.1 python3 catraw.py
  (one kitten recording for every meow, each one wobbled; about 5.5 semitones below its own pitch; purr bed, swells and answers;
   10% faster than first written).  Needs numpy, scipy, librosa, ffmpeg; set CATS in the scripts to the recordings folder.

Credits to add (all public domain, CC0; no attribution required, listed for the record):
  Music: made for the game from cat recordings only.
  - "Kitten mew", OpenGameArt.org, CC0  https://opengameart.org/content/kitten-mew
  - "Cat purr / meow" (purr loops, purr-meows), OpenGameArt.org, CC0  https://opengameart.org/content/cat-purr-meow
  - "Cat hissing - Zabuhailo", Wikimedia Commons, CC0  https://commons.wikimedia.org/wiki/File:Cat_hissing_-_Zabuhailo.wav
  The earlier voice soundtrack (Tools/VocalMusic) is no longer used.

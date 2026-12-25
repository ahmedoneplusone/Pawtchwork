# Pawtchwork voice-only soundtrack: source

These scripts generate every piece of music and every voiced UI sound in the game. Nothing is sampled:
the voices are synthesized (additive harmonics shaped by a vocal-tract formant model), so the whole
soundtrack can be re-rendered or changed from this folder.

| File | What it is |
|---|---|
| `vox.py` | The voice synthesizer: vowels, humming, simple consonants, vibrato, breath, choir ensembles, hall reverb, loudness mastering. |
| `song.py` | Score helpers: melodies as text, chords, harmony lines, vocal bass, mouth percussion, seamless loop seams. |
| `songs.py` | The six compositions: `menu` (Home), `morning` (Sunlit Paws), `afternoon` (Golden Hour), `night` (Moon Over the Quilt), `clear` (Purrfect!), `jingle` (the win fanfare). |
| `vsfx.py` | The voiced/bubble UI sounds (stars, wishes, hint, level start, sparkle, rotate, tidy). |

## Rendering
Needs Python 3 with `numpy` and `scipy`, plus `ffmpeg` on the PATH.

```
python songs.py menu morning afternoon night clear jingle   # writes out/<name>.wav and .ogg
python vsfx.py sfx_out                                       # writes sfx_out/*.wav
```

Copy the results over the game's files (same names):
- `out/{menu,morning,afternoon,night,clear}.ogg` -> `Assets/Pawtchwork/Resources/Audio/Music/`
- `out/jingle.ogg` -> `Assets/Pawtchwork/Resources/Audio/Jingle/clear_01.ogg`
- `sfx_out/*.wav` -> `Assets/Pawtchwork/Resources/Audio/Sfx/`

## Notes
- All voices are male (tenor and bass formants); upper choir parts are soft falsetto. No instruments.
- Melodies are written as text in `songs.py`, e.g. `F#4:1.5:ah:l` = F#4 for 1.5 beats on "ah" with an "l" onset.
- Loops are seamless: each song is rendered with a pre-roll and post-roll and cross-faded at the seam.
- Loudness targets (LUFS): menu -16.5, morning -16.5, afternoon -16.8, night -18, clear -17, jingle -15.5.

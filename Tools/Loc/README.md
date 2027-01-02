# Languages
English text is the key. `keys.json` lists the English lines in order; each `tr_<code>.txt` has the same
lines in that language (`\n` written as two characters means a line break; keep `{0}`, `{1}` and `<b>` as they are).
`python3 gen_locdata.py` writes `out/LocData.cs`; copy it to `Assets/Pawtchwork/Scripts`.

The translations are machine drafts and have not been read by native speakers. Level titles and the cats'
one-line descriptions are not translated.

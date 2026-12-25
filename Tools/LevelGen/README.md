# Pawtchwork level tools

Every level in `Assets/Pawtchwork/Scripts/LevelData.cs` (chapters 1 to 3) and `LevelData4.cs` (chapter 4, the
Toy Box) was produced by these scripts and checked by an exhaustive solver, so each one is guaranteed to have a
solution (and most have only one or two).

## Make or tweak levels

1. Edit the `SPECS` list at the bottom of `levelgen.py` (board size, sunbeams, pillows, books, teapots,
   yarn, clutter `(used, decoys)`, folded flaps, allowed cat shapes, allowed wishes, target solution count).
2. Generate (all levels, or only some ids):

       python levelgen.py            # everything
       python levelgen.py 2-3 3-7    # just these

   Results are written to `levels.json` with the intended solution for each cat (used by the in-game hint button).
3. Turn them into C#:

       python emit_cs.py             # chapters 1 to 3 -> LevelData.cs
       python emit_cs4.py            # chapter 4 (Toy Box) -> LevelData4.cs

   Copy the result over the file of the same name in `Assets/Pawtchwork/Scripts`.

   **Careful with `emit_cs.py`:** the names and tips of the first thirty levels were edited by hand in
   `LevelData.cs` after they were generated, and that file also holds the `All` property that joins the
   chapters. Regenerating it throws those edits away. For new levels, add a new chapter file the way
   `emit_cs4.py` does.

Run one `levelgen.py` process at a time: two at once overwrite each other's `levels.json`.

## Board legend (rows listed top first)

| char | meaning |
|---|---|
| `.` | plain patch |
| `s` | sunbeam patch |
| `p` / `q` | pillow / pillow in sun |
| `b` `t` `y` | book stack, teapot, yarn ball (blocked) |
| `c` / `C` | clutter / clutter in sun (tidy with a Helping Paw) |
| `f` / `F` | folded flap / folded flap in sun (unfold with a Helping Paw) |
| `#` | no quilt |

Wishes: SUN, SHADE, PILLOW (head on a pillow), FRIEND (touch a cat), AVOID (don't touch a cat),
YARN (next to the yarn ball), SNUG (no edge cells).

## Toys (chapter 4)

A cat can bring a toy. The toy fills one more square of the piece and moves and turns with the cat, but
**wishes only look at the cat's own squares**: a toy in the sun does not make a sun wish come true, a toy may
sit on the edge for a snug cat, and two cats that touch only through a toy are not touching.

- In a spec, `toys=(min, max)` says how many cats of the level bring a toy. The generator tiles the quilt as
  usual, then reads some of the pieces as "a smaller cat plus a toy square" (`toy_options`).
- `toy_demo=W('SHADE')` (or SNUG, AVOID, FRIEND) asks for one wish that only works because the toy does not
  count; it is what the four teaching levels 4-1 to 4-4 use. `steer_demo=True` starts from a toy placed to make
  that point (used for 4-2).
- In `levels.json` a cat has `'toy': [x, z]`, the toy's square in the shape's own space, or `null`. In the
  tiling, the toy's board square is the last cell of the piece.
- `emit_cs4.py` checks every stored solution again (the quilt is filled exactly, every wish holds on the cats'
  own squares), casts the cats and writes `.Toy(x, z)` for each toy. The toy is the cat's own favourite
  (`Cast.cs`). Biscuit, Sesame and Noodle never bring one: Sesame does not do toys, and Biscuit's night-light
  and Noodle's scarf are kept for toys with powers.
- A quilt must be fillable: the free squares have to add up to whole pieces (4-2 first failed because a
  5 x 5 quilt with no blocked square cannot be filled with five or six pieces of 3 or 4 squares).

## 1.6.0 additions: chapters 5 to 10 and the Daily Quilt
- `levelgen.py` now knows toys with powers (`powers={'light':1,'yarn':1,'scarf':1}`, `power_demo=[...]`), late wish checks
  that depend on where the powers end up, and picks a **bonus wish** when a level has two or more answers.
- `specs2.py` holds the specs: `python3 specs2.py 7` writes `ch7.json` (finished ids are skipped, so it can be
  restarted); `python3 specs2.py daily 0 1` writes `daily_0.json` (120 daily quilts, each with a bonus wish).
- `fb.py 9-9 9-10` regenerates stubborn levels on a 7x6 board with two answers allowed (7x7 boards with a single
  answer can take longer than 15 minutes each in Python). 9-9, 9-10 and 10-7 were made this way.
- `emit_more.py` re-checks every stored answer (powers, Helping Paws, bonus) and writes `LevelDataMore.cs` and
  `LevelDataDaily.cs`. It prints `missing []` when all sixty chapter levels are there.
- In the Editor, `_pawtools\solveall.cs` checks all 220 levels on the game's own rules.

## Kittens (chapter 11, Kitten Days)
- A **kitten** is a one-square cat (`M1`) with a Friend wish to its mum: a grown cat it touches in the stored answer.
  In a spec, `kittens=(min, max)` says how many one-square pieces the tiling must have; `same_mum=True` keeps a litter
  beside one mum (11-5, 11-9). `levelgen.py` returns no level if a kitten has no grown neighbour.
- `kittens.py 3 4 5` writes `ch11_<n>.json` (specs: 4x4 and 5x4 teaching levels, then 5x5 to 6x6 boards; bigger boards
  with 3 kittens took too long in Python).
- `emit_kittens.py` checks every stored answer again, casts the grown cats, gives each kitten its mum's coat and a
  little name (`.Kit(n)` -> `LevelData.KittenNames`) and writes `LevelDataKittens.cs` (10 levels, 83 cats, 24 kittens).
- In the game a kitten is drawn at 0.84 scale, is not in the Cat Album (its naps and pets do not count for its mum)
  and introduces itself as "<mum>'s kitten".

## House Rules (chapter 12), Cat Piles (chapter 13) and the weekly Cat Show
- `levelgen.py` now knows **house rules**: a level can carry a marks layer (`Board(rows, marks)`, rows top first, the same
  letters as `LevelDef.marks` in the game): `A`..`H` cardboard boxes (Den), `o` hot-water bottle (Bedroom, one cat per
  bottle), `w` wet towel (Beach: no head on it), `v` windy corner (Picnic: only a five-square body holds it down),
  `1`..`4` futon regions (Tatami), `h` warm by the hearth (Cabin, with the Warm / Cool wishes) and `k` sparks
  (Campfire: no tail on them). `rule_ok(B, cells, nb)` is the check, `make_marks(spec, ...)` lays the marks out from a
  spec (`boxes`, `bottle`, `tide`, `windy`, `futon`, `hearth`, `sparks`), and `placements_for` / `solve` /
  `random_tiling` keep the rules, so every level is still proven to have one or two answers.
- `rules.py 1 2 3` writes `ch12_<n>.json` (`LEVELS` = title, place, tip of each level). `emit_rules.py` re-checks every
  stored answer with the house rules and writes `LevelDataRules.cs` (`.Marks(...).At(Place.X)`).
- `piles.py 1 2 3` writes `ch13_<n>.json`: kittens (one or two squares) that nap on a grown cat's back, one per back.
  For a kitten, Friend means lying on that cat (Avoid: not on it); its other wishes look at the squares under it. Pile
  specs always have a sunbeam (13-5 was too slow without one). `emit_piles.py` re-checks the answers and writes
  `LevelDataPiles.cs` (a kitten wears its mum's coat, `.Kit(n).Top()`).
- `shows.py 1 2 ... 26` writes `show_<n>.json`, the Cat Show pool (`show_spec(n)`): 6x6 to 7x6 quilts, each in one place
  with its house rule, every fourth show a cat pile. `emit_shows.py` writes `LevelDataShow.cs` (`MakeShow()`, the
  `S-01`..`S-26` puzzles; the game shows puzzle `week % 26`, a new one every Monday).
- The solved levels are kept here as `ch12.json`, `ch13.json` and `shows.json` (the emitters read these as well as the
  per-level files), so `python3 emit_rules.py` and friends rebuild the C# files without solving anything again.
- Run at most two generators at a time on a two-core machine; a C3 board (pieces of three) needs the cat count from
  `specs2.area_cats(..., 3.0, 4.0)` or it cannot be filled.
- In the Editor, `_pawtools\solveall.cs` checks all 276 levels (130 chapter levels, 120 daily, 26 shows) on the game's
  own rules, house rules and piles included.

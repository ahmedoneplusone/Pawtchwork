# Pawtchwork level tools

Every level in `Assets/Pawtchwork/Scripts/LevelData.cs` was produced by these two scripts and
checked by an exhaustive solver, so each one is guaranteed to have a solution (and most have only one or two).

## Make or tweak levels

1. Edit the `SPECS` list at the bottom of `levelgen.py` (board size, sunbeams, pillows, books, teapots,
   yarn, clutter `(used, decoys)`, folded flaps, allowed cat shapes, allowed wishes, target solution count).
2. Generate (all levels, or only some ids):

       python levelgen.py            # everything
       python levelgen.py 2-3 3-7    # just these

   Results are written to `levels.json` with the intended solution for each cat (used by the in-game hint button).
3. Turn them into C#:

       python emit_cs.py

   Copy the resulting `LevelData.cs` over `Assets/Pawtchwork/Scripts/LevelData.cs`.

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

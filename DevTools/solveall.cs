using UnityEngine;
using Pawtchwork;
// rules check without the pictures: for every level (chapters and the daily pool), put each cat on its stored
// solution and ask the game's own rules whether everyone is happy, toy powers and bonus wish included.
var sb = new System.Text.StringBuilder();
int bad = 0, levels = 0, bonus = 0, powers = 0;
var all = new System.Collections.Generic.List<LevelDef>(LevelData.All);
all.AddRange(LevelData.Daily);
all.AddRange(LevelData.Show);
var ids = new System.Collections.Generic.HashSet<string>();
foreach (var def in all)
{
    levels++;
    string err = "";
    if (!ids.Add(def.id)) err += " duplicate-id";
    var b = new Board(def);
    int nc = def.cats.Length;
    var body = new Vector2Int[nc][];
    var used = new System.Collections.Generic.HashSet<Vector2Int>();
    b.ClearPowers();
    for (int i = 0; i < nc; i++)
    {
        var c = def.cats[i];
        var piece = c.PieceCells();
        int nb = Shapes.Cells[c.shape].Length;
        body[i] = new Vector2Int[nb];
        var placed = new Vector2Int[piece.Length];
        for (int k = 0; k < piece.Length; k++) placed[k] = c.solAnchor + Shapes.Rot(piece[k], c.solRot);
        if (c.top) { for (int k = 0; k < nb; k++) body[i][k] = placed[k]; continue; }   // a kitten on a back: checked below
        var rb = b.RuleBreak(placed, nb);
        if (rb != Board.Rule.None) err += " rule:" + c.name + "/" + rb;
        for (int k = 0; k < piece.Length; k++)
        {
            var p = c.solAnchor + Shapes.Rot(piece[k], c.solRot);
            if (k < nb) body[i][k] = p;
            if (!b.In(p)) err += " off:" + c.name;
            else if (b.kind[p.x, p.y] == CellKind.None || b.kind[p.x, p.y] == CellKind.Book || b.kind[p.x, p.y] == CellKind.Teapot || b.kind[p.x, p.y] == CellKind.Yarn) err += " blocked:" + c.name;
            if (!used.Add(p)) err += " overlap:" + c.name;
        }
        if (c.power != ToyPower.None)
        {
            powers++;
            var toy = c.solAnchor + Shapes.Rot(piece[nb], c.solRot);
            if (c.power == ToyPower.Light) b.AddLight(toy); else b.AddCarriedYarn(i, toy);
        }
    }
    // cat piles: every kitten lies on the body of exactly one grown cat, one kitten per back
    var tops = new bool[nc]; var baseOf = new int[nc]; bool anyTop = false;
    var taken = new System.Collections.Generic.HashSet<int>();
    for (int i = 0; i < nc; i++)
    {
        baseOf[i] = -1; tops[i] = def.cats[i].top; anyTop |= tops[i];
        if (!tops[i]) continue;
        for (int j = 0; j < nc; j++)
        {
            if (tops[j] || def.cats[j].top) continue;
            bool all = true;
            foreach (var p in body[i]) { bool found = false; foreach (var q in body[j]) if (q == p) { found = true; break; } if (!found) { all = false; break; } }
            if (all) { baseOf[i] = j; break; }
        }
        if (baseOf[i] < 0) err += " kitten-off-back:" + def.cats[i].name;
        else if (!taken.Add(baseOf[i])) err += " two-on-a-back:" + def.cats[i].name;
    }
    if (anyTop) { b.TopCat = tops; b.BaseOf = baseOf; }
    int paws = def.paws, spent = 0;
    for (int x = 0; x < b.W; x++)
        for (int z = 0; z < b.H; z++)
        {
            var p = new Vector2Int(x, z);
            if (!used.Contains(p)) continue;
            if (b.kind[x, z] == CellKind.Clutter && !b.tidied[x, z]) { b.tidied[x, z] = true; spent++; }
            if (b.kind[x, z] == CellKind.Flap && !b.flapOpen[b.flapId[x, z]]) { b.flapOpen[b.flapId[x, z]] = true; spent++; }
        }
    if (spent > paws) err += " paws:" + spent + ">" + paws;
    for (int x = 0; x < b.W; x++)
        for (int z = 0; z < b.H; z++)
        {
            var k = b.kind[x, z];
            bool free = k == CellKind.Plain || (k == CellKind.Clutter && b.tidied[x, z]) || (k == CellKind.Flap && b.flapOpen[b.flapId[x, z]]);
            if (free && !used.Contains(new Vector2Int(x, z))) err += " gap:" + x + "," + z;
        }
    for (int i = 0; i < nc; i++)
    {
        var ws = def.cats[i].wishes ?? new Wish[0];
        foreach (var w in ws) if (!b.WishMet(w, i, body)) err += " wish:" + def.cats[i].name + "/" + w.type;
    }
    if (def.HasBonusWish)
    {
        bonus++;
        if (!b.WishMet(def.bonusWish, def.bonusCat, body)) err += " bonus:" + def.bonusWish.type;
    }
    if (err != "") { bad++; sb.Append("\n" + def.id + err); }
}
"levels=" + levels + " (daily " + LevelData.Daily.Length + ", shows " + LevelData.Show.Length + ") bonus=" + bonus + " powers=" + powers + " bad=" + bad + sb.ToString()


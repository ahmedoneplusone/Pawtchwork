using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    public enum WishType { Sun, Shade, Pillow, Friend, Avoid, Yarn, Snug }

    public struct Wish
    {
        public WishType type;
        public int other; // cat index for Friend / Avoid, -1 otherwise
        public Wish(WishType t, int o = -1) { type = t; other = o; }
    }

    public sealed class CatDef
    {
        public string name;
        public string shape;
        public int coat;
        public Wish[] wishes;
        public Vector2Int solAnchor;
        public int solRot;
    }

    public sealed class LevelDef
    {
        public string id;
        public string title;
        public string tip;
        public int chapter;
        public int paws;
        public string[] rows; // top row first
        public CatDef[] cats;
    }

    // Polyomino cat bodies. The first cell is the head, the last is the tail end.
    // Cells use (x, z) with z pointing up the board. Rotation step: (x, z) -> (z, -x), i.e. +90 degrees about Y.
    public static class Shapes
    {
        static Vector2Int V(int x, int z) => new Vector2Int(x, z);

        public static readonly Dictionary<string, Vector2Int[]> Cells = new Dictionary<string, Vector2Int[]>
        {
            { "M1", new[] { V(0, 0) } },
            { "I2", new[] { V(0, 1), V(0, 0) } },
            { "I3", new[] { V(0, 1), V(0, 0), V(0, -1) } },
            { "L3", new[] { V(0, 1), V(0, 0), V(1, 0) } },
            { "I4", new[] { V(0, 2), V(0, 1), V(0, 0), V(0, -1) } },
            { "L4", new[] { V(0, 1), V(0, 0), V(0, -1), V(1, -1) } },
            { "J4", new[] { V(0, 1), V(0, 0), V(0, -1), V(-1, -1) } },
            { "T4", new[] { V(0, 1), V(0, 0), V(1, 0), V(-1, 0) } },
            { "S4", new[] { V(0, 1), V(0, 0), V(1, 0), V(1, -1) } },
            { "Z4", new[] { V(0, 1), V(0, 0), V(-1, 0), V(-1, -1) } },
            { "O4", new[] { V(0, 1), V(0, 0), V(1, 0), V(1, 1) } },
            { "I5", new[] { V(0, 2), V(0, 1), V(0, 0), V(0, -1), V(0, -2) } },
            { "L5", new[] { V(0, 2), V(0, 1), V(0, 0), V(0, -1), V(1, -1) } },
            { "J5", new[] { V(0, 2), V(0, 1), V(0, 0), V(0, -1), V(-1, -1) } },
            { "U5", new[] { V(-1, 1), V(-1, 0), V(0, 0), V(1, 0), V(1, 1) } },
            { "V5", new[] { V(-1, 2), V(-1, 1), V(-1, 0), V(0, 0), V(1, 0) } },
            { "N5", new[] { V(1, 2), V(1, 1), V(0, 1), V(0, 0), V(0, -1) } },
            { "N5r", new[] { V(-1, 2), V(-1, 1), V(0, 1), V(0, 0), V(0, -1) } },
            { "W5", new[] { V(-1, 1), V(-1, 0), V(0, 0), V(0, -1), V(1, -1) } },
            { "P5", new[] { V(0, 1), V(0, 0), V(0, -1), V(1, -1), V(1, 0) } },
            { "P5r", new[] { V(0, 1), V(0, 0), V(0, -1), V(-1, -1), V(-1, 0) } },
            { "Z5", new[] { V(-1, 1), V(0, 1), V(0, 0), V(0, -1), V(1, -1) } },
            { "S5", new[] { V(1, 1), V(0, 1), V(0, 0), V(0, -1), V(-1, -1) } },
        };

        public static Vector2Int Rot(Vector2Int c, int k)
        {
            int x = c.x, z = c.y;
            for (int i = 0; i < (k & 3); i++) { int t = x; x = z; z = -t; }
            return new Vector2Int(x, z);
        }

        public static Vector2Int[] Placed(string shape, Vector2Int anchor, int rot)
        {
            var src = Cells[shape];
            var res = new Vector2Int[src.Length];
            for (int i = 0; i < src.Length; i++) res[i] = anchor + Rot(src[i], rot);
            return res;
        }

        public static readonly Vector2Int[] N4 = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
    }

    public enum CellKind { None, Plain, Book, Teapot, Yarn, Clutter, Flap }

    // Pure board logic shared by the game and the hint system.
    public sealed class Board
    {
        public readonly int W, H;
        public readonly CellKind[,] kind;
        public readonly bool[,] sun, pillow;
        public readonly int[,] flapId;
        public readonly List<List<Vector2Int>> flaps = new List<List<Vector2Int>>();
        public readonly bool[] flapOpen;
        public readonly bool[,] tidied;
        public readonly int[,] occ;
        public int pawsLeft;
        public readonly int pawsTotal;

        public Board(LevelDef def)
        {
            H = def.rows.Length;
            W = def.rows[0].Length;
            kind = new CellKind[W, H];
            sun = new bool[W, H];
            pillow = new bool[W, H];
            flapId = new int[W, H];
            tidied = new bool[W, H];
            occ = new int[W, H];
            for (int i = 0; i < H; i++)
            {
                int z = H - 1 - i;
                string row = def.rows[i];
                for (int x = 0; x < W; x++)
                {
                    char ch = x < row.Length ? row[x] : '#';
                    flapId[x, z] = -1;
                    occ[x, z] = -1;
                    switch (ch)
                    {
                        case '.': kind[x, z] = CellKind.Plain; break;
                        case 's': kind[x, z] = CellKind.Plain; sun[x, z] = true; break;
                        case 'p': kind[x, z] = CellKind.Plain; pillow[x, z] = true; break;
                        case 'q': kind[x, z] = CellKind.Plain; pillow[x, z] = true; sun[x, z] = true; break;
                        case 'b': kind[x, z] = CellKind.Book; break;
                        case 't': kind[x, z] = CellKind.Teapot; break;
                        case 'y': kind[x, z] = CellKind.Yarn; break;
                        case 'c': kind[x, z] = CellKind.Clutter; break;
                        case 'C': kind[x, z] = CellKind.Clutter; sun[x, z] = true; break;
                        case 'f': kind[x, z] = CellKind.Flap; break;
                        case 'F': kind[x, z] = CellKind.Flap; sun[x, z] = true; break;
                        default: kind[x, z] = CellKind.None; break;
                    }
                }
            }
            // group flap cells into flaps
            for (int x = 0; x < W; x++)
                for (int z = 0; z < H; z++)
                {
                    if (kind[x, z] != CellKind.Flap || flapId[x, z] >= 0) continue;
                    var grp = new List<Vector2Int>();
                    var st = new Stack<Vector2Int>();
                    st.Push(new Vector2Int(x, z));
                    flapId[x, z] = flaps.Count;
                    while (st.Count > 0)
                    {
                        var c = st.Pop();
                        grp.Add(c);
                        foreach (var d in Shapes.N4)
                        {
                            var n = c + d;
                            if (In(n) && kind[n.x, n.y] == CellKind.Flap && flapId[n.x, n.y] < 0)
                            {
                                flapId[n.x, n.y] = flaps.Count;
                                st.Push(n);
                            }
                        }
                    }
                    flaps.Add(grp);
                }
            flapOpen = new bool[flaps.Count];
            pawsLeft = pawsTotal = def.paws;
        }

        public bool In(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < W && c.y < H;
        public bool Exists(Vector2Int c) => In(c) && kind[c.x, c.y] != CellKind.None;

        // part of the visible quilt surface (folded flaps are not)
        public bool Active(Vector2Int c)
        {
            if (!Exists(c)) return false;
            if (kind[c.x, c.y] == CellKind.Flap) return flapOpen[flapId[c.x, c.y]];
            return true;
        }

        // a cat may lie here
        public bool Free(Vector2Int c)
        {
            if (!Active(c)) return false;
            switch (kind[c.x, c.y])
            {
                case CellKind.Plain:
                case CellKind.Flap: return true;
                case CellKind.Clutter: return tidied[c.x, c.y];
                default: return false;
            }
        }

        public bool Boundary(Vector2Int c)
        {
            if (!Active(c)) return false;
            foreach (var d in Shapes.N4) if (!Active(c + d)) return true;
            return false;
        }

        public bool CanPlace(Vector2Int[] cells, int self)
        {
            foreach (var c in cells)
            {
                if (!Free(c)) return false;
                int o = occ[c.x, c.y];
                if (o >= 0 && o != self) return false;
            }
            return true;
        }

        public void SetOcc(Vector2Int[] cells, int value)
        {
            foreach (var c in cells) if (In(c)) occ[c.x, c.y] = value;
        }

        public void ClearOcc(int cat)
        {
            for (int x = 0; x < W; x++)
                for (int z = 0; z < H; z++)
                    if (occ[x, z] == cat) occ[x, z] = -1;
        }

        public bool FlapEmpty(int f)
        {
            foreach (var c in flaps[f]) if (occ[c.x, c.y] >= 0) return false;
            return true;
        }

        public bool Touches(Vector2Int[] a, Vector2Int[] b)
        {
            foreach (var c in a)
                foreach (var d in Shapes.N4)
                {
                    var n = c + d;
                    foreach (var e in b) if (e == n) return true;
                }
            return false;
        }

        public bool NextToYarn(Vector2Int[] cells)
        {
            foreach (var c in cells)
                foreach (var d in Shapes.N4)
                {
                    var n = c + d;
                    if (In(n) && kind[n.x, n.y] == CellKind.Yarn) return true;
                }
            return false;
        }

        // cellsOf[i] == null when cat i is not on the board
        public bool WishMet(Wish w, int self, Vector2Int[][] cellsOf)
        {
            var cells = cellsOf[self];
            if (cells == null) return false;
            switch (w.type)
            {
                case WishType.Sun:
                    foreach (var c in cells) if (sun[c.x, c.y]) return true;
                    return false;
                case WishType.Shade:
                    foreach (var c in cells) if (sun[c.x, c.y]) return false;
                    return true;
                case WishType.Pillow:
                    return pillow[cells[0].x, cells[0].y];
                case WishType.Yarn:
                    return NextToYarn(cells);
                case WishType.Snug:
                    foreach (var c in cells) if (Boundary(c)) return false;
                    return true;
                case WishType.Friend:
                    return w.other >= 0 && cellsOf[w.other] != null && Touches(cells, cellsOf[w.other]);
                case WishType.Avoid:
                    // an absent rival cannot be touching, but the cat must itself be placed
                    return w.other < 0 || cellsOf[w.other] == null || !Touches(cells, cellsOf[w.other]);
            }
            return false;
        }
    }
}

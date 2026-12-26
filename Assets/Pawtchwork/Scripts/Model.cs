using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // Box, Warm and Cool came with the house rules (chapter 12): a cat that wants a cardboard box, one that loves the
    // squares by the cabin fire and one that finds them too hot
    public enum WishType { Sun, Shade, Pillow, Friend, Avoid, Yarn, Snug, Box, Warm, Cool }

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
        // A toy the cat brings to bed. It fills one more cell of the piece (toyCell, in the shape's own space) and
        // moves and turns with the cat, but it is not the cat: wishes only look at the body cells.
        public ToyKind toy;
        public Vector2Int toyCell;
        public bool HasToy => toy != ToyKind.None;
        // toys with powers: a night-light lights its square and the four around it; a carried yarn ball counts
        // as yarn for every other cat. A scarf is a toy two squares long (toy2Cell is its far end).
        public ToyPower power;
        public Vector2Int toy2Cell;
        public bool hasToy2;
        // a kitten (chapter 11): a one-square cat in its mum's coat, with its own little name; its Friend wish is its mum
        public bool kitten;
        public CatDef Kit(int nameIndex) { kitten = true; name = LevelData.KittenName(nameIndex); return this; }
        // the player's own cat (GameUI13.cs) taking a cat's place on the title quilt: its coat and name, the same piece
        public bool own;
        public OwnLook look;                    // only for your own cat: its eyes, hat and collar (OwnLook.cs)
        public CatDef AsOwn(int ownCoat, string ownName)
        {
            var c = (CatDef)MemberwiseClone();
            c.own = true; c.name = ownName;
            c.look = OwnLook.Saved.Full(); c.coat = c.look.coat;
            return c;
        }
        // a cat pile (chapter 13): a small cat that naps on another cat's back, never on the quilt itself
        public bool top;
        public CatDef Top() { top = true; return this; }

        public CatDef Light() { power = ToyPower.Light; toy = ToyKind.NightLight; return this; }
        public CatDef Carry() { power = ToyPower.Yarn; toy = ToyKind.YarnBall; return this; }
        public CatDef Scarf(int x, int z) { hasToy2 = true; toy2Cell = new Vector2Int(x, z); toy = ToyKind.Scarf; return this; }
        // a wide plush fish, two squares long like the scarf
        public CatDef LongFish(int x, int z) { hasToy2 = true; toy2Cell = new Vector2Int(x, z); toy = ToyKind.BigFish; return this; }

        public CatDef Toy(int x, int z, ToyKind kind = ToyKind.None)
        {
            toy = kind != ToyKind.None ? kind : Cast.Of(coat).toy;
            if (toy == ToyKind.None) toy = ToyKind.Teddy;
            toyCell = new Vector2Int(x, z);
            return this;
        }

        // every cell the piece covers: the body (head first, tail last), then the toy cell
        public Vector2Int[] PieceCells()
        {
            var body = Shapes.Cells[shape];
            if (!HasToy) return body;
            var all = new Vector2Int[body.Length + (hasToy2 ? 2 : 1)];
            body.CopyTo(all, 0);
            all[body.Length] = toyCell;
            if (hasToy2) all[body.Length + 1] = toy2Cell;
            return all;
        }
    }

    public sealed class LevelDef
    {
        public string id;
        public string title;
        public string tip;
        public int chapter;
        public int paws;
        // the bonus goal for the third star: one more wish for one cat (bonusCat >= 0), or, when there is none,
        // "first try": every cat is put down only once
        public int bonusCat = -1;
        public Wish bonusWish;
        public bool HasBonusWish => bonusCat >= 0;
        public LevelDef Bonus(int cat, Wish w) { bonusCat = cat; bonusWish = w; return this; }
        public string[] rows; // top row first
        public CatDef[] cats;
        // house rules (chapter 12): marks over the squares, top row first (see Board), and the place they belong to
        public string[] marks;
        public int place = -1;
        public LevelDef Marks(params string[] m) { marks = m; return this; }
        public LevelDef At(Place p) { place = (int)p; return this; }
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
        // what the toys with powers add right now (set by the game before wishes are checked)
        public readonly bool[,] lit;
        readonly List<Vector2Int> _carried = new List<Vector2Int>();
        readonly List<int> _carrier = new List<int>();

        // ---- house rules (chapter 12): marks over the squares, one character each (LevelDef.marks, top row first)
        // 'A'..'H' a cardboard box (living room): a cat in a box must fit inside it
        // '1'..'4' a futon (tatami room): no cat lies across the gap between two futons
        // 'o' a hot-water bottle under the blanket (bedroom), each group of 'o' one bottle: one cat gets all of it
        // 'w' wet towel (beach): no cat puts its head on it      'k' sparks (campfire): no tail on it
        // 'v' a windy corner (picnic): only a big cat (five squares) holds it down
        // 'h' warm by the hearth (cabin): what the Warm and Cool wishes look at
        public enum Rule { None, Box, Futon, Bottle, Wet, Spark, Wind }
        public readonly int[,] region;          // 0 none, 1..8 boxes, 11..14 futons
        public readonly bool[,] wet, spark, windy, warm;
        public readonly int[,] bottleId;        // -1 none
        public readonly List<List<Vector2Int>> bottles = new List<List<Vector2Int>>();
        public readonly bool HasRules, HasBoxes, HasFutons, HasWarm;
        public static bool IsBoxRegion(int r) => r >= 1 && r <= 8;
        public bool InBox(Vector2Int c) => In(c) && IsBoxRegion(region[c.x, c.y]);

        // ---- cat piles (chapter 13), set by the game: kittens that nap on a grown cat's back (TopCat) and the cat each
        // one lies on (BaseOf, -1 when it lies nowhere). In a pile, touching means lying on each other: a kitten on top
        // touches only the cat under it.
        public bool[] TopCat;
        public int[] BaseOf;
        bool InPile(int a, int b) => TopCat != null && ((a >= 0 && a < TopCat.Length && TopCat[a]) || (b >= 0 && b < TopCat.Length && TopCat[b]));
        bool Stacked(int a, int b) => BaseOf != null && ((a >= 0 && a < BaseOf.Length && BaseOf[a] == b) || (b >= 0 && b < BaseOf.Length && BaseOf[b] == a));
        bool Together(int self, int other, Vector2Int[] a, Vector2Int[] b) => InPile(self, other) ? Stacked(self, other) : Touches(a, b);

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
            lit = new bool[W, H];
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

            region = new int[W, H];
            wet = new bool[W, H]; spark = new bool[W, H]; windy = new bool[W, H]; warm = new bool[W, H];
            bottleId = new int[W, H];
            for (int x = 0; x < W; x++)
                for (int z = 0; z < H; z++) bottleId[x, z] = -1;
            if (def.marks != null)
            {
                for (int i = 0; i < H && i < def.marks.Length; i++)
                {
                    int z = H - 1 - i;
                    string row = def.marks[i];
                    for (int x = 0; x < W && x < row.Length; x++)
                    {
                        char ch = row[x];
                        if (ch >= 'A' && ch <= 'H') { region[x, z] = 1 + (ch - 'A'); HasBoxes = true; }
                        else if (ch >= '1' && ch <= '4') { region[x, z] = 11 + (ch - '1'); HasFutons = true; }
                        else if (ch == 'w') wet[x, z] = true;
                        else if (ch == 'k') spark[x, z] = true;
                        else if (ch == 'v') windy[x, z] = true;
                        else if (ch == 'h') { warm[x, z] = true; HasWarm = true; }
                        else if (ch == 'o') bottleId[x, z] = -2;
                        else continue;
                        HasRules = true;
                    }
                }
                // each connected group of bottle squares is one bottle
                for (int x = 0; x < W; x++)
                    for (int z = 0; z < H; z++)
                    {
                        if (bottleId[x, z] != -2) continue;
                        var grp = new List<Vector2Int>();
                        var st = new Stack<Vector2Int>();
                        st.Push(new Vector2Int(x, z));
                        bottleId[x, z] = bottles.Count;
                        while (st.Count > 0)
                        {
                            var c = st.Pop();
                            grp.Add(c);
                            foreach (var d in Shapes.N4)
                            {
                                var n = c + d;
                                if (In(n) && bottleId[n.x, n.y] == -2) { bottleId[n.x, n.y] = bottles.Count; st.Push(n); }
                            }
                        }
                        bottles.Add(grp);
                    }
            }
        }

        // the house rule a cat would break lying on these squares (its body head first .. tail end, then any toy squares)
        public Rule RuleBreak(Vector2Int[] cells, int nb)
        {
            if (!HasRules || cells == null || cells.Length == 0) return Rule.None;
            if (nb <= 0 || nb > cells.Length) nb = cells.Length;
            foreach (var c in cells) if (!In(c)) return Rule.None;      // off the quilt: not a house-rule matter
            int r0 = region[cells[0].x, cells[0].y];
            for (int i = 1; i < cells.Length; i++)
            {
                int r = region[cells[i].x, cells[i].y];
                if (r != r0) return IsBoxRegion(r) || IsBoxRegion(r0) ? Rule.Box : Rule.Futon;
            }
            for (int i = 0; i < cells.Length; i++)
            {
                var c = cells[i];
                int b = bottleId[c.x, c.y];
                if (b >= 0)
                    foreach (var q in bottles[b])
                        if (System.Array.IndexOf(cells, q) < 0) return Rule.Bottle;
            }
            if (wet[cells[0].x, cells[0].y]) return Rule.Wet;
            var tail = cells[nb - 1];
            if (spark[tail.x, tail.y]) return Rule.Spark;
            for (int i = 0; i < cells.Length; i++)
                if (windy[cells[i].x, cells[i].y] && (i >= nb || nb < 5)) return Rule.Wind;
            return Rule.None;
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

        // nb = how many of the cells are the cat itself (head first); the house rules need it
        public bool CanPlace(Vector2Int[] cells, int self, int nb)
        {
            foreach (var c in cells)
            {
                if (!Free(c)) return false;
                int o = occ[c.x, c.y];
                if (o >= 0 && o != self) return false;
            }
            return RuleBreak(cells, nb) == Rule.None;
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

        public void ClearPowers()
        {
            System.Array.Clear(lit, 0, lit.Length);
            _carried.Clear(); _carrier.Clear();
        }

        public void AddLight(Vector2Int toy)
        {
            if (In(toy)) lit[toy.x, toy.y] = true;
            foreach (var d in Shapes.N4) { var n = toy + d; if (In(n)) lit[n.x, n.y] = true; }
        }

        public void AddCarriedYarn(int cat, Vector2Int toy) { _carried.Add(toy); _carrier.Add(cat); }

        public bool Bright(Vector2Int c) => sun[c.x, c.y] || lit[c.x, c.y];

        bool NextToCarried(Vector2Int[] cells, int self)
        {
            for (int k = 0; k < _carried.Count; k++)
            {
                if (_carrier[k] == self) continue;
                foreach (var c in cells)
                    foreach (var d in Shapes.N4)
                        if (c + d == _carried[k]) return true;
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
                    foreach (var c in cells) if (Bright(c)) return true;
                    return false;
                case WishType.Shade:
                    foreach (var c in cells) if (Bright(c)) return false;
                    return true;
                case WishType.Pillow:
                    return pillow[cells[0].x, cells[0].y];
                case WishType.Yarn:
                    return NextToYarn(cells) || NextToCarried(cells, self);
                case WishType.Snug:
                    foreach (var c in cells) if (Boundary(c)) return false;
                    return true;
                case WishType.Friend:
                    return w.other >= 0 && cellsOf[w.other] != null && Together(self, w.other, cells, cellsOf[w.other]);
                case WishType.Avoid:
                    // an absent rival cannot be touching, but the cat must itself be placed
                    return w.other < 0 || cellsOf[w.other] == null || !Together(self, w.other, cells, cellsOf[w.other]);
                case WishType.Box:
                    foreach (var c in cells) if (InBox(c)) return true;
                    return false;
                case WishType.Warm:
                    foreach (var c in cells) if (warm[c.x, c.y]) return true;
                    return false;
                case WishType.Cool:
                    foreach (var c in cells) if (warm[c.x, c.y]) return false;
                    return true;
            }
            return false;
        }
    }
}

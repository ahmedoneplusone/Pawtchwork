using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // The cat home's rug (GameController7.cs): the cats visiting today nap on it in their Nap Studio shapes, snuggled up
    // to each other and the rug's edges (each takes the spot where it touches the most, give or take a little), the same
    // way all day long (the date seeds it).
    public static partial class LevelData
    {
        public static LevelDef Home;

        // picks: coats, GameController.StudioOwn for your own cat
        public static LevelDef MakeHome(IList<int> picks, bool hasOwn, int ownCoat, string ownName, int seed, int w = 6, int h = 6)
        {
            var rng = new System.Random(seed);
            var occ = new bool[w, h];
            var cats = new List<CatDef>();
            foreach (int p in picks)
            {
                if (p < 0 && !hasOwn) continue;
                int coat = p < 0 ? ownCoat : p;
                if (coat < 0 || coat >= CastNames.Length) continue;
                string shape = StudioShapes[coat % StudioShapes.Length];
                var cells = Shapes.Cells[shape];
                double best = -1;
                int bx = 0, bz = 0, br = 0;
                for (int rot = 0; rot < 4; rot++)
                    for (int az = 0; az < h; az++)
                        for (int ax = 0; ax < w; ax++)
                        {
                            if (!HomeFits(cells, ax, az, rot, occ)) continue;
                            double s = HomeContact(cells, ax, az, rot, occ) + rng.NextDouble() * 1.5;
                            if (s > best) { best = s; bx = ax; bz = az; br = rot; }
                        }
                if (best < 0) continue;        // no room left for this one today
                foreach (var c in cells) { var q = new Vector2Int(bx, bz) + Shapes.Rot(c, br); occ[q.x, q.y] = true; }
                var cd = C(coat, shape, bx, bz, br);
                if (p < 0) cd = cd.AsOwn(ownCoat, ownName);
                cats.Add(cd);
            }
            var rows = new string[h];
            for (int z = 0; z < h; z++) rows[z] = new string('.', w);
            return new LevelDef { id = "H-1", title = "Cat Home", chapter = 1, paws = 0, tip = "", rows = rows, cats = cats.ToArray() };
        }

        // how snug a spot is: the sides of the cat that touch another cat or the rug's edge
        static int HomeContact(Vector2Int[] cells, int ax, int az, int rot, bool[,] occ)
        {
            int w = occ.GetLength(0), h = occ.GetLength(1), n = 0;
            var mine = new HashSet<Vector2Int>();
            foreach (var c in cells) mine.Add(new Vector2Int(ax, az) + Shapes.Rot(c, rot));
            foreach (var q in mine)
                foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                {
                    var o = q + d;
                    if (mine.Contains(o)) continue;
                    if (o.x < 0 || o.y < 0 || o.x >= w || o.y >= h || occ[o.x, o.y]) n++;
                }
            return n;
        }

        static bool HomeFits(Vector2Int[] cells, int ax, int az, int rot, bool[,] occ)
        {
            int w = occ.GetLength(0), h = occ.GetLength(1);
            foreach (var c in cells)
            {
                var q = new Vector2Int(ax, az) + Shapes.Rot(c, rot);
                if (q.x < 0 || q.y < 0 || q.x >= w || q.y >= h || occ[q.x, q.y]) return false;
            }
            return true;
        }
    }
}

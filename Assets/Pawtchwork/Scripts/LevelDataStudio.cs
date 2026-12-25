using System.Collections.Generic;

namespace Pawtchwork
{
    // The Nap Studio's blanket (GameController6.cs): made up each time the studio opens from the cats picked, a size
    // that leaves a little room to spare, a patch of sun and no wishes at all. Every cat naps in a shape of its own.
    public static partial class LevelData
    {
        public static LevelDef Studio;

        public const string StudioTip = "No wishes here: lay the cats down any way you like.";

        // each coat's nap shape in the studio
        static readonly string[] StudioShapes = { "L4", "T4", "S4", "J4", "L3", "O4", "I3", "Z4", "P5", "L4", "J5", "V5", "U5", "I4", "L5" };
        static readonly int[] StudioW = { 5, 6, 6, 7, 7 }, StudioH = { 5, 5, 6, 6, 7 };

        // picks: coats, GameController.StudioOwn for your own cat
        public static LevelDef MakeStudio(IList<int> picks, bool hasOwn, int ownCoat, string ownName)
        {
            var cats = new List<CatDef>();
            int area = 0;
            foreach (int p in picks)
            {
                if (p < 0 && !hasOwn) continue;
                int coat = p < 0 ? ownCoat : p;
                if (coat < 0 || coat >= CastNames.Length) continue;
                var cd = C(coat, StudioShapes[coat % StudioShapes.Length], 0, 0, 0);
                if (p < 0) cd = cd.AsOwn(ownCoat, ownName);
                cats.Add(cd);
                area += Shapes.Cells[cd.shape].Length;
            }
            int w = StudioW[StudioW.Length - 1], h = StudioH[StudioH.Length - 1];
            for (int i = 0; i < StudioW.Length; i++)
                if (StudioW[i] * StudioH[i] >= area + 4) { w = StudioW[i]; h = StudioH[i]; break; }
            // a patch of sun near the top right to nap in
            var rows = new string[h];
            for (int z = 0; z < h; z++)
            {
                var r = new char[w];
                for (int x = 0; x < w; x++) r[x] = (z == 1 || z == 2) && (x == w - 3 || x == w - 2) ? 's' : '.';
                rows[z] = new string(r);
            }
            return new LevelDef
            {
                id = "N-1", title = "Nap Studio", chapter = 1, paws = 0, rows = rows, cats = cats.ToArray(),
                tip = SaveData.TipSeen("studio") ? "" : StudioTip,
            };
        }
    }
}

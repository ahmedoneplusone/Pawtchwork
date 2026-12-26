namespace Pawtchwork
{
    // Evens out the difficulty: four levels had many more cats than the ones before them (1-9 went from five cats to
    // seven, 3-10 had the most of the whole game). Their last cats stay home; the others keep their verified places.
    // Also: how tricky a level is, for the tag on the map.
    public static partial class LevelData
    {
        static void Smooth(LevelDef[] all)
        {
            foreach (var l in all)
            {
                switch (l.id)
                {
                    case "1-9": Keep(l, 6); l.cats[5].wishes = new Wish[0]; break;
                    case "1-10": Keep(l, 7); break;
                    case "3-9": Keep(l, 9); break;
                    case "3-10": Keep(l, 9); break;
                }
            }
        }

        // the first n cats; a wish about a cat that is gone goes too
        static void Keep(LevelDef l, int n)
        {
            if (l.cats.Length <= n) return;
            System.Array.Resize(ref l.cats, n);
            foreach (var c in l.cats)
                if (c.wishes != null) c.wishes = System.Array.FindAll(c.wishes, w => w.other < n);
        }

        // 0 easy, 1 normal, 2 tricky: more cats, more wishes and a tighter mat are harder
        public static int Tricky(LevelDef l)
        {
            int wishes = 0, body = 0, open = 0;
            foreach (var c in l.cats) { wishes += c.wishes != null ? c.wishes.Length : 0; body += Shapes.Cells[c.shape].Length; }
            foreach (var r in l.rows) foreach (char ch in r) if (ch != '#' && ch != 'b') open++;
            float tight = open > 0 ? (float)body / open : 1f;
            float score = l.cats.Length + wishes * 0.8f + (tight > 0.92f ? 1.5f : 0f) + (l.paws > 0 ? 1f : 0f);
            return score < 7f ? 0 : score < 13f ? 1 : 2;
        }
    }
}

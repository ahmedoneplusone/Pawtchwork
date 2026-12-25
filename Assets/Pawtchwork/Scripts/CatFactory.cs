using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    public enum Accessory { None, Collar, Bow, Fish }
    public enum Hat { None, Beanie, Straw, Beret, Party, Nightcap }

    // The silhouette of one cat's head: cheek width, ear length and spread, one bent ear, a tuft between the ears.
    public struct HeadShape
    {
        public float cheeks, earLen, earSpread;
        public bool bentL, tuft;
        public string Key => $"{Mathf.RoundToInt(cheeks * 100)}_{Mathf.RoundToInt(earLen * 100)}_{Mathf.RoundToInt(earSpread * 100)}_{(bentL ? 1 : 0)}{(tuft ? 1 : 0)}";
        public static HeadShape Plain => new HeadShape { cheeks = 1f, earLen = 1f, earSpread = 1f };
    }

    // Placement of the shared parts for one polyomino shape (cat-local space, cells at integer x/z).
    public sealed class CatParts
    {
        public Mesh body;
        public Vector3 headPos; public Quaternion headRot; public float headScale = 1f;
        public Vector3 tailPos; public Quaternion tailRot; public float tailScale = 1f;
        public bool longTail; public int tailSide = 1;   // long tail lying in its own cell, curling to one side
        public Vector3[] pawPos; public Quaternion[] pawRot; public bool[] pawHind;
        public Vector3 chestPos; public Quaternion chestRot;
        public Vector3 center;
        public float radius;
        public bool single;
        // the 2D cut-out cat (CutRig): where each limb leaves the body, and the T-shaped cat with its arms spread
        public Vector3[] limbRoot;
        public bool tPose;
        // the T-shaped cat: a short cat (head and body) hugging a long plush that fills the two side squares
        public bool widePlush;
        // the natural (slim) cat: smaller paws and limbs, a tail that wraps along its side, smaller neckwear
        public float pawScale = 1f, limbWidth = 1f, accScale = 1f;
        public bool wrapTail;
    }

    // Builds the chunky belly-up plush cats: an SDF body that fills the polyomino (with per-vertex spine, belly
    // and lateral attributes for the coat shader) plus a head, paws, curled tail, whiskers and accessories.
    // All colour lives in the Pawtchwork/Cat material, so meshes are shared by every coat; the head, belly and
    // tail come in a few variants so each member of the cast has its own silhouette.
    public static class CatFactory
    {
        static readonly Dictionary<string, CatParts> _cache = new Dictionary<string, CatParts>();
        static readonly Dictionary<string, Mesh> _heads = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Mesh> _whisk = new Dictionary<string, Mesh>();
        static readonly Dictionary<int, Mesh> _tails = new Dictionary<int, Mesh>();
        static readonly Dictionary<int, Mesh> _longBase = new Dictionary<int, Mesh>();
        static readonly Dictionary<int, Mesh> _longTip = new Dictionary<int, Mesh>();
        static Mesh _pawFront, _pawHind;
        static readonly Dictionary<int, Mesh> _acc = new Dictionary<int, Mesh>();

        const float HW = 0.44f, BY = 0.165f, BH = 0.155f, RR = 0.15f;
        public const float PartBody = 0f, PartHead = 1f, PartTail = 2f, PartPawFront = 3f, PartPawHind = 4f, PartPlain = 5f, PartPad = 6f;

        static Vector3 V3(Vector2Int c) => new Vector3(c.x, 0f, c.y);
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        static Vector3 HalfAlong(Vector3 dir, float along, float across, float h)
        {
            return Mathf.Abs(dir.x) > 0.5f ? new Vector3(along, h, across) : new Vector3(across, h, along);
        }

        public static CatParts Build(string shape, float chonk = 1f)
        {
            int bucket = Mathf.RoundToInt(chonk * 50f);
            string key = shape + "|" + bucket;
            if (_cache.TryGetValue(key, out var cached)) return cached;
            float ky = bucket / 50f, kx = Mathf.Lerp(1f, ky, 0.25f);
            var cells = Shapes.Cells[shape];
            int n = cells.Length;
            var allCells = cells;
            // the T is a short cat hugging a long plush across its chest: the cat's body is just the stem
            bool widePlush = shape == "T4" && n == 4;
            if (widePlush) { cells = new[] { cells[0], cells[1] }; n = 2; }
            // some cats fill their last cell with a long fluffy tail instead of a stretched body
            bool longTail = LongTailShapes.Contains(shape) && n >= 3;
            Vector2Int tailCell = cells[n - 1], tailAttach = n > 1 ? cells[n - 2] : cells[0];
            if (longTail)
            {
                int deg = 0;
                foreach (var d in Shapes.N4)
                    if (System.Array.IndexOf(cells, tailCell + d) >= 0) { deg++; tailAttach = tailCell + d; }
                if (deg != 1) longTail = false;
            }
            if (longTail)
            {
                var trimmed = new Vector2Int[n - 1];
                System.Array.Copy(cells, trimmed, n - 1);
                cells = trimmed;
                n = cells.Length;
            }
            bool single = n == 1;
            // the T is the one shape that forks: that cat lies with its arms spread out to both sides
            bool tPose = shape == "T4" && n == 4;
            var parts = new CatParts { single = single, tPose = tPose, widePlush = widePlush };

            // BFS tree from the head
            var dist = new Dictionary<Vector2Int, int> { [cells[0]] = 0 };
            var parent = new Dictionary<Vector2Int, Vector2Int>();
            var set = new HashSet<Vector2Int>(cells);
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(cells[0]);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var d in Shapes.N4)
                {
                    var nb = c + d;
                    if (!set.Contains(nb) || dist.ContainsKey(nb)) continue;
                    dist[nb] = dist[c] + 1;
                    parent[nb] = c;
                    queue.Enqueue(nb);
                }
            }
            int maxDist = 1;
            foreach (var kv in dist) maxDist = Mathf.Max(maxDist, kv.Value);

            Vector2Int head = cells[0], tail = cells[n - 1];
            Vector3 F = single ? Vector3.forward : V3(head - cells[1]);
            Vector3 R = Vector3.Cross(Vector3.up, F);
            Vector3 T = single ? -F : V3(tail - parent[tail]);
            Vector3 RT = Vector3.Cross(Vector3.up, T);
            Vector3 headC = V3(head), tailC = V3(tail);
            // the way the body runs into its last square along its path (not the BFS tree: a curled-up cat's last
            // square can sit right next to its head)
            Vector3 TP = single || tPose ? -F : V3(cells[n - 1] - cells[n - 2]);
            Vector3 RTP = Vector3.Cross(Vector3.up, TP);

            var pairs = new List<(Vector2Int, Vector2Int)>();
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                {
                    var d = cells[i] - cells[j];
                    if (Mathf.Abs(d.x) + Mathf.Abs(d.y) == 1) pairs.Add((cells[i], cells[j]));
                }

            // leaves other than head and tail get an outstretched leg (never on the T: those are its arms)
            var legs = new List<(Vector3 pos, Vector3 dir)>();
            if (!single && !tPose)
                foreach (var c in cells)
                {
                    if (c == head || c == tail) continue;
                    int nbs = 0;
                    foreach (var d in Shapes.N4) if (set.Contains(c + d)) nbs++;
                    if (nbs == 1) legs.Add((V3(c), V3(c - parent[c])));
                }

            // ------------------------------------------------------------ body field
            // A natural cat body, not a block: a soft round body along the cat's path through its squares. Its spine
            // curves smoothly round every corner, the way a cat lies (an L-shaped cat is just a cat lying in an L),
            // with a fuller chest, tummy and hips and two round thighs. It stays inside its own squares, so the quilt
            // shows between neighbouring cats.
            const float BodyY = 0.2f;
            // a cat that lies across three or more squares is one smooth, even body: no bulging tummy, hips or
            // thighs, and no pale belly stripe running down it
            bool stretched = !single && !tPose && n >= 3;
            float rb = 0.28f * kx, sy = (0.255f * ky) / (0.28f * kx);
            // key points of the spine: (where, how far along the cat in squares)
            var keyPts = new List<Vector3>(); var keyPar = new List<float>();
            if (!single)
            {
                keyPts.Add(headC - F * 0.3f); keyPar.Add(0.3f);
                int lastKey = tPose ? 1 : n - 1;
                for (int i = 1; i <= lastKey; i++) { keyPts.Add(V3(cells[i])); keyPar.Add(i); }
                if (!tPose) { keyPts[keyPts.Count - 1] += TP * 0.1f; keyPar[keyPar.Count - 1] += 0.1f; }
            }
            // the spine itself: corners rounded off with a curve from the middle of one side of the square to the next
            var spPts = new List<Vector3>(); var spPar = new List<float>();
            void AddSp(Vector3 q, float par)
            {
                q.y = BodyY;
                if (spPts.Count > 0 && (spPts[spPts.Count - 1] - q).sqrMagnitude < 1e-6f) return;
                spPts.Add(q); spPar.Add(par);
            }
            for (int i = 0; i < keyPts.Count; i++)
            {
                bool corner = i > 0 && i < keyPts.Count - 1 &&
                              Vector3.Dot((keyPts[i] - keyPts[i - 1]).normalized, (keyPts[i + 1] - keyPts[i]).normalized) < 0.5f;
                if (!corner) { AddSp(keyPts[i], keyPar[i]); continue; }
                Vector3 m1 = Vector3.Lerp(keyPts[i], keyPts[i - 1], 0.5f), m2 = Vector3.Lerp(keyPts[i], keyPts[i + 1], 0.5f);
                float p1 = Mathf.Lerp(keyPar[i], keyPar[i - 1], 0.5f), p2 = Mathf.Lerp(keyPar[i], keyPar[i + 1], 0.5f);
                for (int k = 0; k <= 8; k++)
                {
                    float t = k / 8f;
                    AddSp((1f - t) * (1f - t) * m1 + 2f * t * (1f - t) * keyPts[i] + t * t * m2, Mathf.Lerp(p1, p2, t));
                }
            }
            float spMax = Mathf.Max(1f, n - 1);
            Vector3 SpineAt(float par)
            {
                if (spPts.Count == 0) return Vector3.up * BodyY;
                if (par <= spPar[0]) return spPts[0];
                for (int i = 0; i + 1 < spPts.Count; i++)
                    if (par <= spPar[i + 1]) return Vector3.Lerp(spPts[i], spPts[i + 1], Mathf.InverseLerp(spPar[i], spPar[i + 1], par));
                return spPts[spPts.Count - 1];
            }
            Vector3 chestC = single ? Vector3.zero : SpineAt(0.6f);
            Vector3 hipsC = single ? Vector3.zero : (tPose ? Flat(V3(cells[1]) - F * 0.12f) + Vector3.up * BodyY : Flat(tailC + TP * 0.04f) + Vector3.up * BodyY);
            var tummy = new List<Vector3>();
            for (int i = 1; i < n - 1 && !tPose && !single; i++) tummy.Add(SpineAt(i) + Vector3.up * (0.03f * ky));
            float Tube(Vector3 p, Vector3 a, Vector3 b, float r)
            {
                Vector3 q = p; q.y = (p.y - BodyY) / sy + BodyY;
                return Sdf.Capsule(q, a, b, r) * Mathf.Min(1f, sy);
            }
            float Field(Vector3 p)
            {
                if (single) return Sdf.Ellipsoid(p - new Vector3(0f, 0.2f, -0.12f), new Vector3(0.3f * kx, 0.235f * ky, 0.27f));
                float d = 1e3f;
                for (int i = 0; i + 1 < spPts.Count; i++) d = Sdf.SMin(d, Tube(p, spPts[i], spPts[i + 1], rb), 0.02f);
                if (stretched) return d;
                d = Sdf.SMin(d, Sdf.Ellipsoid(p - chestC, new Vector3(0.32f * kx, 0.27f * ky, 0.31f * kx)), 0.12f);
                foreach (var c in tummy) d = Sdf.SMin(d, Sdf.Ellipsoid(p - c, new Vector3(0.32f * kx, 0.28f * ky, 0.32f * kx)), 0.16f);
                d = Sdf.SMin(d, Sdf.Ellipsoid(p - hipsC, new Vector3(0.32f * kx, 0.27f * ky, 0.31f * kx)), 0.12f);
                if (tPose)
                {
                    // hind legs spread wide from the hips, out into each side square (the front paws stay small, up on
                    // the chest)
                    Vector3 ch = Flat(V3(cells[1])) + Vector3.up * BodyY;
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        d = Sdf.SMin(d, Sdf.Ellipsoid(p - (ch - F * 0.08f + R * (sd * 0.22f) + Vector3.up * 0.03f), new Vector3(0.17f, 0.18f, 0.17f)), 0.08f);
                        d = Sdf.SMin(d, Sdf.Taper(p, ch - F * 0.1f + R * (sd * 0.24f), ch - F * 0.17f + R * (sd * 0.9f), 0.15f, 0.11f), 0.08f);
                    }
                }
                else
                {
                    // round hind thighs
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Vector3 th = hipsC + RTP * (sd * 0.18f) + TP * 0.06f;
                        d = Sdf.SMin(d, Sdf.Ellipsoid(p - new Vector3(th.x, BodyY + 0.04f, th.z), new Vector3(0.16f, 0.18f, 0.17f)), 0.08f);
                    }
                }
                return d;
            }

            // where a point of the body is along the spine (in squares) and how far it is to the side of it
            var attrA = new List<Vector3>(); var attrB = new List<Vector3>(); var attrPa = new List<float>(); var attrPb = new List<float>();
            for (int i = 0; i + 1 < spPts.Count; i++) { attrA.Add(spPts[i]); attrB.Add(spPts[i + 1]); attrPa.Add(spPar[i]); attrPb.Add(spPar[i + 1]); }
            if (!single && spPts.Count > 0)
            {
                // the neck runs on up into the head's square, and the T's arms out to the sides
                attrA.Add(Flat(headC) + Vector3.up * BodyY); attrB.Add(spPts[0]); attrPa.Add(0f); attrPb.Add(spPar[0]);
                if (tPose)
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Vector3 ch = Flat(V3(cells[1])) + Vector3.up * BodyY;
                        attrA.Add(ch - F * 0.1f); attrB.Add(ch - F * 0.16f + R * sd); attrPa.Add(1f); attrPb.Add(2f);
                    }
            }
            void Spine(Vector3 p, out float along, out float lateral)
            {
                if (attrA.Count == 0) { along = 0f; lateral = p.x; return; }
                float best = 1e9f; along = 0f; lateral = 0f;
                for (int i = 0; i < attrA.Count; i++)
                {
                    Vector3 a0 = attrA[i], ab = attrB[i] - a0; ab.y = 0f;
                    Vector3 ap = p - a0; ap.y = 0f;
                    float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                    Vector3 off = ap - ab * t;
                    float dd = off.magnitude;
                    if (dd < best)
                    {
                        best = dd;
                        along = Mathf.Lerp(attrPa[i], attrPb[i], t);
                        lateral = Vector3.Cross(ab, off).y > 0f ? -dd : dd;
                    }
                }
            }

            void Attributes(Vector3 p, Vector3 nrm, out Vector2 uv0, out Vector4 uv1)
            {
                float top = Mathf.Clamp01((nrm.y - 0.45f) / 0.35f);
                if (single)
                {
                    float rad = new Vector2(p.x, p.z + 0.06f).magnitude;
                    float bellyS = top * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((rad - 0.14f) / 0.14f)));
                    uv0 = new Vector2(rad, 0.5f);
                    uv1 = new Vector4(bellyS, PartBody, p.x, 0f);
                    return;
                }
                Spine(p, out float sp, out float lat);
                if (tPose)
                {
                    Vector3 rel = p - V3(cells[1]); rel.y = 0f;
                    if (Mathf.Abs(Vector3.Dot(rel, R)) > 0.26f) { uv0 = new Vector2(sp, sp / spMax); uv1 = new Vector4(0f, PartBody, lat, 0f); return; }
                }
                float lateralF = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Abs(lat) - 0.09f) / 0.13f));
                float headFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((sp - 0.45f) / 0.35f));
                float endFade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((sp - (spMax + 0.05f)) / 0.25f));
                float belly = stretched ? 0f : top * lateralF * headFade * endFade;
                uv0 = new Vector2(sp, sp / spMax);
                uv1 = new Vector4(belly, PartBody, lat, 0f);
            }

            var bmin = new Vector3(1e3f, -0.05f, 1e3f);
            var bmax = new Vector3(-1e3f, 0.5f, -1e3f);
            foreach (var c in cells) { bmin = Vector3.Min(bmin, V3(c) - new Vector3(0.55f, 0f, 0.55f)); bmax = Vector3.Max(bmax, V3(c) + new Vector3(0.55f, 0f, 0.55f)); }
            bmin.y = -0.05f; bmax.y = 0.56f + 0.14f * Mathf.Max(0f, ky - 1f);
            var bounds = new Bounds(); bounds.SetMinMax(bmin, bmax);
            parts.body = SdfMesher.Build(Field, bounds, 0.045f, null, "CatBody_" + key, Attributes);

            // ------------------------------------------------------------ placements
            float lift = 0.1f * (ky - 1f);     // a bigger belly lifts the paws that rest on it
            var pawPos = new List<Vector3>(); var pawRot = new List<Quaternion>(); var pawHind = new List<bool>();
            parts.pawScale = 0.86f; parts.limbWidth = 0.76f; parts.accScale = 1f;
            if (single)
            {
                // a curled-up kitten: big head, two little feet, tail wrapped round its side
                parts.headPos = new Vector3(0f, 0.3f, 0.04f);
                parts.headRot = Quaternion.LookRotation(F, Vector3.up);
                parts.headScale = 0.95f;
                for (int s = -1; s <= 1; s += 2)
                {
                    pawPos.Add(new Vector3(s * 0.14f, 0.24f, -0.3f));
                    pawRot.Add(Quaternion.LookRotation(-F + Vector3.up * 0.5f, Vector3.up));
                    pawHind.Add(false);
                }
                parts.wrapTail = true; parts.tailSide = 1;
                parts.tailPos = new Vector3(0f, 0.08f, -0.26f);
                parts.tailRot = Quaternion.LookRotation(-F, Vector3.up);
                parts.tailScale = 0.8f;
                parts.chestPos = new Vector3(0f, 0.4f + lift, -0.24f);
                parts.chestRot = Quaternion.LookRotation(F, Vector3.up);
                parts.accScale = 0.82f;
            }
            else
            {
                // a cat lying on its back in the quilt: face up, front paws folded on its chest under its chin, feet up
                // on its round thighs, tail wrapped along its side. Nothing reaches out of its own squares.
                parts.headPos = headC + F * 0.02f + Vector3.up * 0.3f;
                parts.headRot = Quaternion.LookRotation(F, Vector3.up);
                parts.headScale = 0.9f;
                Vector3 chest = headC - F * 0.53f;
                for (int s = -1; s <= 1; s += 2)
                {
                    pawPos.Add(chest + R * (s * 0.2f) + Vector3.up * (0.47f + lift * 0.5f));
                    pawRot.Add(Quaternion.LookRotation(F * 0.9f + Vector3.up * 0.35f - R * (s * 0.12f), Vector3.up));
                    pawHind.Add(false);
                }
                if (tPose)
                {
                    // front paws stay small and up on the chest (above); the hind legs are spread wide into the side
                    // squares, with the feet at their ends
                    Vector3 ch = V3(cells[1]);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        pawPos.Add(ch + R * (s * 0.98f) - F * 0.19f + Vector3.up * (0.25f + lift * 0.3f));
                        pawRot.Add(Quaternion.LookRotation(R * s - F * 0.35f + Vector3.up * 0.5f, Vector3.up));
                        pawHind.Add(true);
                    }
                }
                else
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        // feet peeking out at the bottom, under the curled tail (below the plush on the T)
                        pawPos.Add(tailC + TP * (widePlush ? 0.41f : 0.3f) + RTP * (s * (widePlush ? 0.17f : 0.2f)) + Vector3.up * ((widePlush ? 0.24f : 0.31f) + lift * 0.3f));
                        pawRot.Add(Quaternion.LookRotation(TP * 0.8f + Vector3.up * 0.5f + RTP * (s * 0.35f), Vector3.up));
                        pawHind.Add(true);
                    }
                }
                foreach (var (lp, ld) in legs)
                {
                    pawPos.Add(lp + ld * 0.2f + Vector3.up * (0.38f + lift * 0.5f));
                    pawRot.Add(Quaternion.LookRotation(ld + Vector3.up * 0.4f, Vector3.up));
                    pawHind.Add(true);
                }
                if (longTail)
                {
                    Vector3 TT = V3(tailCell - tailAttach);
                    parts.longTail = true;
                    parts.tailSide = (shape[shape.Length - 1] + shape.Length) % 2 == 0 ? 1 : -1;
                    parts.tailPos = V3(tailAttach) + TT * 0.5f + Vector3.up * 0.19f;
                    parts.tailRot = Quaternion.LookRotation(TT, Vector3.up);
                    parts.tailScale = 1f;
                }
                else
                {
                    // the tail curls up on the tummy, between the feet
                    Vector3 end = tPose ? V3(cells[1]) : tailC;
                    Vector3 tdir = tPose ? -F : TP;
                    parts.tailPos = end + tdir * (tPose ? 0.3f : widePlush ? 0.43f : 0.2f) + Vector3.up * ((widePlush ? 0.16f : 0.26f) + lift);
                    parts.tailRot = Quaternion.LookRotation(tdir, Vector3.up);
                    parts.tailScale = tPose || widePlush ? 0.8f : 0.95f;
                }
                parts.chestPos = headC - F * 0.36f + Vector3.up * (0.47f + lift);
                parts.chestRot = Quaternion.LookRotation(F, Vector3.up);
            }
            parts.pawPos = pawPos.ToArray();
            parts.pawRot = pawRot.ToArray();
            parts.pawHind = pawHind.ToArray();

            Vector3 ctr = Vector3.zero;
            foreach (var c in allCells) ctr += V3(c);
            ctr /= allCells.Length;
            parts.center = ctr;
            float rmax = 0.5f;
            foreach (var c in allCells) rmax = Mathf.Max(rmax, (V3(c) - ctr).magnitude + 0.5f);
            parts.radius = rmax;

            _cache[key] = parts;
            return parts;
        }

        // ------------------------------------------------------------------ shared meshes
        // marks a mesh for the cat shader: part id in uv1.y, an optional "along" parameter in uv0.x
        public static void SetPart(Mesh m, float part, System.Func<Vector3, float> along = null)
        {
            var v = m.vertices;
            var uv1 = new List<Vector4>(v.Length);
            var uv0 = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                uv1.Add(new Vector4(0f, part, 0f, 0f));
                uv0[i] = new Vector2(along != null ? along(v[i]) : 0f, 0f);
            }
            m.uv = uv0;
            m.SetUVs(1, uv1);
        }

        // ------------------------------------------------------------------ heads
        // each ear is a tapered cone from a root inside the skull to its tip (head space: +z up the face)
        static void EarAxis(HeadShape h, int s, out Vector3 a, out Vector3 b, out float r0)
        {
            a = new Vector3(s * 0.25f * h.earSpread, 0.04f, 0.2f);
            Vector3 dir = new Vector3(s * 0.095f * h.earSpread, 0.03f, 0.27f);
            float len = h.earLen;
            if (h.bentL && s < 0) { len *= 0.62f; dir = Quaternion.AngleAxis(-36f, Vector3.up) * dir; }
            b = a + dir * len;
            r0 = 0.13f * Mathf.Lerp(1f, h.earLen, 0.45f);
        }

        public static float HeadField(Vector3 q) => HeadField(q, HeadShape.Plain);

        public static float HeadField(Vector3 q, HeadShape h)
        {
            float ck = h.cheeks, cx = 0.2f * (1f + (ck - 1f) * 0.6f);
            float d = Sdf.Ellipsoid(q, new Vector3(0.42f * Mathf.Lerp(1f, ck, 0.5f), 0.24f, 0.36f));
            for (int s = -1; s <= 1; s += 2)
                d = Sdf.SMin(d, Sdf.Ellipsoid(q - new Vector3(s * cx, -0.02f, -0.11f), new Vector3(0.25f * ck, 0.19f, 0.22f)), 0.1f);
            d = Sdf.SMax(d, q.y - 0.205f, 0.06f);
            // a real muzzle: two soft pads under the nose stand up from the flat of the face
            for (int s = -1; s <= 1; s += 2)
                d = Sdf.SMin(d, Sdf.Ellipsoid(q - new Vector3(s * 0.052f, 0.2f, -0.108f), new Vector3(0.078f, 0.052f, 0.06f)), 0.035f);
            // a real mouth: a little round chin under the pads, and the groove that runs down from the nose between
            // them, so the cat's "w" is a shape and the drawn mouth line sits in the crease between pads and chin
            d = Sdf.SMin(d, Sdf.Ellipsoid(q - new Vector3(0f, 0.178f, -0.168f), new Vector3(0.05f, 0.034f, 0.036f)), 0.03f);
            d = Sdf.SMax(d, -Sdf.Capsule(q, new Vector3(0f, 0.248f, -0.086f), new Vector3(0f, 0.236f, -0.132f), 0.009f), 0.012f);
            Vector3 qq = q; qq.y = (q.y - 0.05f) * 2.3f + 0.05f;
            for (int s = -1; s <= 1; s += 2)
            {
                EarAxis(h, s, out var a, out var b, out float r0);
                d = Sdf.SMin(d, Sdf.Taper(qq, a, b, r0, 0.028f) / 1.6f, 0.04f);
            }
            if (h.tuft)
            {
                // a little quiff between the ears
                d = Sdf.SMin(d, Sdf.Taper(qq, new Vector3(-0.02f, 0.05f, 0.27f), new Vector3(0.05f, 0.07f, 0.47f), 0.085f, 0.022f) / 1.6f, 0.035f);
                d = Sdf.SMin(d, Sdf.Taper(qq, new Vector3(-0.03f, 0.05f, 0.27f), new Vector3(-0.07f, 0.07f, 0.41f), 0.07f, 0.02f) / 1.6f, 0.035f);
            }
            return d;
        }

        public static Mesh Head(HeadShape h)
        {
            string key = h.Key;
            if (_heads.TryGetValue(key, out var m) && m != null) return m;
            m = SdfMesher.Build(q => HeadField(q, h), new Bounds(new Vector3(0f, 0f, 0.08f), new Vector3(1.14f, 0.6f, 1.18f)), 0.021f, null, "CatHead_" + key,
                (Vector3 p, Vector3 nrm, out Vector2 uv0, out Vector4 uv1) =>
                {
                    // signed ear weight for the shader: 0 on the skull, rising to 1 at the ear tips (- left, + right)
                    float w = 0f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        EarAxis(h, s, out var a, out var b, out _);
                        Vector2 pa = new Vector2(p.x - a.x, p.z - a.z), ba = new Vector2(b.x - a.x, b.z - a.z);
                        float t = Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude);
                        float dd = (pa - ba * t).magnitude;
                        if (dd > 0.19f || p.z < a.z + 0.05f || p.x * s < 0.02f) continue;
                        float ws = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.95f, t)) * (1f - Mathf.SmoothStep(0.13f, 0.19f, dd));
                        if (ws > Mathf.Abs(w)) w = ws * s;
                    }
                    uv0 = Vector2.zero;
                    uv1 = new Vector4(0f, PartHead, 0f, w);
                });
            _heads[key] = m;
            return m;
        }

        // numbers the face shader needs to follow a head's ears: the pink inner ears, where ears start, the pivot
        public static void EarInfo(HeadShape h, out Vector4 inL, out Vector4 inR, out float innerRadius, out float rootZ, out Vector2 pivot)
        {
            EarAxis(h, -1, out var aL, out var bL, out _);
            EarAxis(h, 1, out var aR, out var bR, out _);
            Vector3 l0 = Vector3.Lerp(aL, bL, 0.26f), l1 = Vector3.Lerp(aL, bL, 0.89f);
            Vector3 r0 = Vector3.Lerp(aR, bR, 0.26f), r1 = Vector3.Lerp(aR, bR, 0.89f);
            inL = new Vector4(l0.x + 0.02f, l0.z, l1.x, l1.z);
            inR = new Vector4(r0.x - 0.02f, r0.z, r1.x, r1.z);
            innerRadius = 0.07f * Mathf.Lerp(1f, h.earLen, 0.5f);
            rootZ = 0.25f + 0.02f * Mathf.Min(1f, h.earLen);
            Vector3 root = Vector3.Lerp(aR, bR, 0.24f);
            pivot = new Vector2(root.x, root.z);
        }

        static Mesh PawMesh(float part)
        {
            // a real paw: a soft rounded mitt with four toes at the front (the middle two a little ahead) and creases
            // between them. Front paws show their furry tops; hind feet show their soles: raised pink beans on the
            // toes and the big three-lobed pad behind them (the pads are part PartPad, coloured _PadColor).
            var mb = new MeshBuilder();
            bool hind = part == PartPawHind;
            Color fur = Color.white, pad = PadMarker;
            mb.Ellipsoid(new Vector3(0f, 0f, -0.01f), new Vector3(0.135f, hind ? 0.075f : 0.085f, 0.15f), fur, 20, 12);
            var toes = new[] { new Vector3(-0.084f, 0f, 0.088f), new Vector3(-0.03f, 0f, 0.12f), new Vector3(0.03f, 0f, 0.12f), new Vector3(0.084f, 0f, 0.088f) };
            foreach (var t in toes)
                mb.Ellipsoid(t + new Vector3(0f, hind ? 0.004f : 0.014f, 0f), new Vector3(0.045f, 0.056f, 0.05f), fur, 14, 9);
            if (hind)
            {
                mb.Ellipsoid(new Vector3(0f, 0.062f, -0.03f), new Vector3(0.056f, 0.024f, 0.04f), pad, 16, 8);
                mb.Ellipsoid(new Vector3(-0.034f, 0.058f, -0.055f), new Vector3(0.034f, 0.021f, 0.03f), pad, 12, 6);
                mb.Ellipsoid(new Vector3(0.034f, 0.058f, -0.055f), new Vector3(0.034f, 0.021f, 0.03f), pad, 12, 6);
                foreach (var t in toes)
                    mb.Ellipsoid(t + new Vector3(0f, 0.057f, 0.004f), new Vector3(0.025f, 0.013f, 0.023f), pad, 12, 6);
            }
            var m = mb.ToMesh(hind ? "PawHind" : "PawFront");
            SetPart(m, part);
            // the beans and pads: their own part, so they take the cat's pad colour and stay smooth
            var cols = m.colors;
            if (cols != null && cols.Length == m.vertexCount)
            {
                var uv1 = new List<Vector4>(); m.GetUVs(1, uv1);
                for (int i = 0; i < cols.Length; i++)
                    if (Mathf.Abs(cols[i].g - PadMarker.g) < 0.02f && Mathf.Abs(cols[i].b - PadMarker.b) < 0.02f) uv1[i] = new Vector4(0f, PartPad, 0f, 0f);
                m.SetUVs(1, uv1);
            }
            return m;
        }

        static readonly Color PadMarker = new Color(1f, 0.5f, 0.75f, 1f);

        // a sleepy nose bubble (radius 0.5 at scale 1, round the origin): pale blue with a white glint
        static Mesh _noseBubble;
        public static Mesh NoseBubble
        {
            get
            {
                if (_noseBubble != null) return _noseBubble;
                var mb = new MeshBuilder();
                mb.Ellipsoid(Vector3.zero, Vector3.one * 0.5f, Palette.Hex("#D9F2FF"), 16, 10);
                mb.Ellipsoid(new Vector3(-0.17f, 0.3f, 0.12f), new Vector3(0.12f, 0.06f, 0.09f), Color.white, 8, 5);
                _noseBubble = mb.ToMesh("NoseBubble");
                SetPart(_noseBubble, PartPlain);
                return _noseBubble;
            }
        }

        // the nose is a little shape of its own on top of the muzzle (head space)
        static Mesh _nose;
        public static Mesh Nose
        {
            get
            {
                if (_nose != null) return _nose;
                var mb = new MeshBuilder();
                Color pink = Palette.Hex("#F2849A");
                mb.Ellipsoid(new Vector3(0f, 0.252f, -0.066f), new Vector3(0.034f, 0.022f, 0.024f), pink, 12, 8);
                mb.Ellipsoid(new Vector3(-0.008f, 0.27f, -0.06f), new Vector3(0.01f, 0.005f, 0.007f), Color.white, 6, 4);
                _nose = mb.ToMesh("Nose");
                SetPart(_nose, PartPlain);
                return _nose;
            }
        }

        // a big goofy tongue hanging out of the mouth and over the chin (head space; the cat with a blep wears it)
        static Mesh _tongue;
        public static Mesh Tongue
        {
            get
            {
                if (_tongue != null) return _tongue;
                var mb = new MeshBuilder();
                var tilt = Quaternion.Euler(-16f, 0f, 0f);
                mb.Ellipsoid(new Vector3(0f, 0.236f, -0.2f), new Vector3(0.058f, 0.02f, 0.1f), Palette.Hex("#FF7FA0"), 18, 10, tilt);
                // the groove down its middle
                mb.Ellipsoid(new Vector3(0f, 0.255f, -0.19f), new Vector3(0.008f, 0.004f, 0.062f), Palette.Hex("#E2557C"), 8, 4, tilt);
                _tongue = mb.ToMesh("Tongue");
                SetPart(_tongue, PartPlain);
                return _tongue;
            }
        }

        // an arm or a leg: a furry limb one unit long (along +z), stretched by the cat from its shoulder or hip to
        // the paw. It wears the body's colour; the paw at its end keeps its own (so socks stay socks).
        static Mesh _limb;
        public static Mesh Limb
        {
            get
            {
                if (_limb != null) return _limb;
                var mb = new MeshBuilder();
                var pts = new List<Vector3>();
                // thick at the shoulder, a little slimmer at the wrist, and bent upwards like an elbow
                for (int i = 0; i <= 8; i++) pts.Add(new Vector3(0f, Mathf.Sin(i / 8f * Mathf.PI) * 0.1f, i / 8f));
                mb.Tube(pts, 0.13f, 0.105f, Color.white, 12, true);
                _limb = mb.ToMesh("Limb");
                SetPart(_limb, PartTail);
                return _limb;
            }
        }

        // a ball of fur where a hugging forearm bends over the plush's edge, so the bend is round and has no notch
        // (the cat scales it by its limb width)
        static Mesh _knuckle;
        public static Mesh Knuckle
        {
            get
            {
                if (_knuckle != null) return _knuckle;
                var mb = new MeshBuilder();
                mb.Ellipsoid(Vector3.zero, Vector3.one * 0.118f, Color.white, 14, 10);
                _knuckle = mb.ToMesh("Knuckle");
                SetPart(_knuckle, PartTail);
                return _knuckle;
            }
        }

        public static Mesh PawFront => _pawFront != null ? _pawFront : (_pawFront = PawMesh(PartPawFront));
        public static Mesh PawHind => _pawHind != null ? _pawHind : (_pawHind = PawMesh(PartPawHind));

        static readonly HashSet<string> LongTailShapes = new HashSet<string> { "I3", "L3", "L4", "J4", "S4", "Z4", "I5", "L5", "J5", "N5", "N5r", "Z5", "S5", "V5" };

        static int FatKey(float fat) => Mathf.RoundToInt(fat * 50f);

        static float AlongPolyline(List<Vector3> pts, Vector3 v, float t0, float t1)
        {
            var cum = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++) cum[i] = cum[i - 1] + (pts[i] - pts[i - 1]).magnitude;
            float total = Mathf.Max(1e-4f, cum[pts.Count - 1]);
            float best = 1e9f, bt = 0f;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 ab = pts[i + 1] - pts[i];
                float t = Mathf.Clamp01(Vector3.Dot(v - pts[i], ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                float dd = (v - (pts[i] + ab * t)).sqrMagnitude;
                if (dd < best) { best = dd; bt = (cum[i] + t * ab.magnitude) / total; }
            }
            return Mathf.Lerp(t0, t1, bt);
        }

        // the base of a long tail: from inside the rump to the middle of the tail's cell (tail-local +z)
        public static Mesh LongTailBase(float fat = 1f)
        {
            int k = FatKey(fat);
            if (_longBase.TryGetValue(k, out var cached) && cached != null) return cached;
            float f = k / 50f;
            var pts = new List<Vector3> { new Vector3(0f, 0.03f, -0.2f), new Vector3(0f, 0.01f, 0.05f), new Vector3(0f, 0f, 0.3f), new Vector3(0f, 0f, 0.44f) };
            var mb = new MeshBuilder();
            mb.Tube(pts, 0.135f * f, 0.12f * f, Color.white, Perf.Lite ? 12 : 18, true);
            var m = mb.ToMesh("CatLongTailBase");
            SetPart(m, PartTail, v => AlongPolyline(pts, v, 0f, 0.45f));
            _longBase[k] = m;
            return m;
        }

        // the wiggly end: sweeps on and curls back into a hook that fills the rest of the cell
        public static Mesh LongTailTip(int side, float fat = 1f)
        {
            int k = FatKey(fat) * 4 + (side > 0 ? 1 : 0);
            if (_longTip.TryGetValue(k, out var cached) && cached != null) return cached;
            float f = FatKey(fat) / 50f;
            float s = side;
            var pts = new List<Vector3>
            {
                new Vector3(0f, 0f, -0.06f), new Vector3(0f, 0f, 0.1f), new Vector3(s * 0.05f, 0.008f, 0.22f),
                new Vector3(s * 0.16f, 0.016f, 0.28f), new Vector3(s * 0.26f, 0.024f, 0.21f), new Vector3(s * 0.27f, 0.034f, 0.1f),
                new Vector3(s * 0.2f, 0.045f, 0.04f)
            };
            var mb = new MeshBuilder();
            mb.Tube(pts, 0.12f * f, 0.085f * f, Color.white, Perf.Lite ? 12 : 18, true);
            mb.Ellipsoid(pts[pts.Count - 1] + new Vector3(0f, 0.01f, 0f), new Vector3(0.1f, 0.09f, 0.1f) * f, Color.white, Perf.Lite ? 12 : 18, Perf.Lite ? 8 : 12);
            var m = mb.ToMesh("CatLongTailTip");
            SetPart(m, PartTail, v => AlongPolyline(pts, v, 0.45f, 1f));
            _longTip[k] = m;
            return m;
        }

        // a tail that comes out under the rump and wraps round along the cat's side, lying on the quilt
        // (tail-local: +z away from the body, +x the side it wraps to). It stays inside the cat's own square.
        static readonly Dictionary<int, Mesh> _wrapTails = new Dictionary<int, Mesh>();
        public static Mesh WrapTail(int side, float fat = 1f)
        {
            int k = FatKey(fat) * 4 + (side > 0 ? 1 : 0);
            if (_wrapTails.TryGetValue(k, out var cached) && cached != null) return cached;
            float f = FatKey(fat) / 50f, s = side;
            var pts = new List<Vector3>
            {
                new Vector3(0f, 0.08f, -0.16f), new Vector3(0f, 0.04f, 0.04f), new Vector3(s * 0.08f, 0.025f, 0.13f),
                new Vector3(s * 0.2f, 0.02f, 0.14f), new Vector3(s * 0.3f, 0.02f, 0.05f), new Vector3(s * 0.34f, 0.025f, -0.1f),
                new Vector3(s * 0.34f, 0.03f, -0.26f), new Vector3(s * 0.3f, 0.04f, -0.4f)
            };
            var mb = new MeshBuilder();
            mb.Tube(pts, 0.085f * f, 0.06f * f, Color.white, Perf.Lite ? 12 : 18, true);
            var m = mb.ToMesh("CatWrapTail");
            SetPart(m, PartTail, v => AlongPolyline(pts, v, 0f, 1f));
            _wrapTails[k] = m;
            return m;
        }

        // curled tail lying on top of the body's end (tail-local: +z points away from the body)
        public static Mesh Tail(float fat = 1f)
        {
            int k = FatKey(fat);
            if (_tails.TryGetValue(k, out var cached) && cached != null) return cached;
            float f = k / 50f;
            var pts = new List<Vector3>
            {
                new Vector3(0f, 0f, -0.04f), new Vector3(0.04f, 0.11f, 0.05f), new Vector3(0.13f, 0.2f, 0.01f)
            };
            Vector3 c = new Vector3(0.04f, 0.245f, -0.17f);
            for (int i = 0; i <= 30; i++)
            {
                float t = i / 30f;
                float ang = Mathf.Lerp(40f, -440f, t) * Mathf.Deg2Rad;
                float r = Mathf.Lerp(0.18f, 0.045f, Mathf.Pow(t, 0.85f));
                pts.Add(c + new Vector3(Mathf.Sin(ang) * r, t * 0.025f, Mathf.Cos(ang) * r));
            }
            var mb = new MeshBuilder();
            mb.Tube(pts, 0.078f * f, 0.05f * f, Color.white, Perf.Lite ? 12 : 18, true);
            var m = mb.ToMesh("CatTail");
            SetPart(m, PartTail, v => AlongPolyline(pts, v, 0f, 1f));
            _tails[k] = m;
            return m;
        }

        static Vector3 OnHead(HeadShape h, float x, float z)
        {
            Vector3 q = new Vector3(x, 0.5f, z);
            for (int i = 0; i < 60; i++)
            {
                float d = HeadField(q, h);
                if (d < 0.0008f) break;
                q.y -= Mathf.Max(d * 0.8f, 0.002f);
            }
            return q;
        }

        // three whiskers a side, rooted on this head's cheeks; len stretches them for the long-whiskered cats
        public static Mesh Whiskers(HeadShape h, float len, bool light)
        {
            string key = h.Key + "_" + Mathf.RoundToInt(len * 20f) + (light ? "L" : "D");
            if (_whisk.TryGetValue(key, out var cached) && cached != null) return cached;
            Color col = light ? Palette.Hex("#F4EEF4") : Palette.Hex("#4A3E4A");
            float cheek = 0.2f * (1f + (h.cheeks - 1f) * 0.6f);
            var mb = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    Vector3 a = OnHead(h, s * cheek, -0.085f - k * 0.024f) + Vector3.up * 0.012f;
                    Vector3 b = new Vector3(s * (cheek + 0.32f * len), a.y - 0.02f - k * 0.02f, -0.03f - k * 0.06f * Mathf.Lerp(1f, len, 0.5f));
                    Vector3 m = Vector3.Lerp(a, b, 0.5f) + Vector3.up * 0.02f;
                    mb.Tube(new List<Vector3> { a, m, b }, 0.0085f, 0.005f, col, 5, false);
                }
            var mesh = mb.ToMesh("Whiskers");
            SetPart(mesh, PartPlain);
            _whisk[key] = mesh;
            return mesh;
        }

        // accessories sit at the chest anchor (local: +z towards the head, +y up)
        // Hats sit on the crown of the head, between the ears (head space: +z is the top of the head, +y the face).
        static readonly Dictionary<Hat, Mesh> _hats = new Dictionary<Hat, Mesh>();
        public static Mesh HatMesh(Hat hat)
        {
            if (_hats.TryGetValue(hat, out var m) && m != null) return m;
            var mb = new MeshBuilder();
            System.Func<float, float, float, float, List<Vector3>> band = (halfW, top, z, sag) =>
            {
                var pts = new List<Vector3>();
                for (int i = 0; i <= 14; i++)
                {
                    float a = Mathf.Lerp(-88f, 88f, i / 14f) * Mathf.Deg2Rad;
                    pts.Add(new Vector3(Mathf.Sin(a) * halfW, 0.03f + Mathf.Cos(a) * top, z - Mathf.Cos(a) * sag));
                }
                return pts;
            };
            switch (hat)
            {
                case Hat.Beanie:
                {
                    // a knitted bobble hat: teal with a cream stripe, a rolled brim and a pom-pom
                    Color c = Palette.Hex("#2FB8A6"), cream = Palette.Hex("#FFF4DC");
                    mb.Ellipsoid(new Vector3(0f, 0.08f, 0.4f), new Vector3(0.275f, 0.19f, 0.2f), c, 20, 12, null, (p, n) => Mathf.Abs(p.z - 0.46f) < 0.03f ? cream : c);
                    mb.Tube(band(0.285f, 0.16f, 0.27f, 0.02f), 0.05f, 0.05f, cream, 10, true);
                    mb.Ellipsoid(new Vector3(0f, 0.13f, 0.62f), Vector3.one * 0.09f, cream, 14, 10);
                    break;
                }
                case Hat.Straw:
                {
                    // a straw sun hat with a red ribbon
                    Color straw = Palette.Hex("#F2D27A"), rib = Palette.Hex("#E8473F");
                    // worn on the head: the brim lies across the forehead just above the eyes and out over the ears,
                    // the crown sits on top of the head with a red ribbon round it
                    Color strawD = Palette.Hex("#D9B354");
                    mb.Ellipsoid(new Vector3(0f, 0.235f, 0.4f), new Vector3(0.5f, 0.03f, 0.25f), straw, 28, 8, Quaternion.Euler(-8f, 0f, 0f), (p, n) =>
                        Mathf.Repeat(new Vector2(p.x, (p.z - 0.4f) * 2f).magnitude * 16f, 1f) < 0.22f ? strawD : straw);
                    mb.Ellipsoid(new Vector3(0f, 0.27f, 0.43f), new Vector3(0.25f, 0.13f, 0.17f), straw, 20, 12, null, (p, n) =>
                        Mathf.Repeat(p.y * 30f, 1f) < 0.22f ? strawD : straw);
                    var ring = new List<Vector3>();
                    for (int i = 0; i <= 20; i++) { float a = i / 20f * Mathf.PI * 2f; ring.Add(new Vector3(Mathf.Sin(a) * 0.255f, 0.275f, 0.43f + Mathf.Cos(a) * 0.175f)); }
                    mb.Tube(ring, 0.032f, 0.032f, rib, 8, true);
                    mb.Ellipsoid(new Vector3(0.2f, 0.29f, 0.3f), new Vector3(0.06f, 0.025f, 0.035f), rib, 10, 6, Quaternion.Euler(0f, 30f, 0f));
                    break;
                }
                case Hat.Beret:
                {
                    Color c = Palette.Hex("#D8433B");
                    mb.Ellipsoid(new Vector3(0.05f, 0.2f, 0.36f), new Vector3(0.32f, 0.09f, 0.2f), c, 20, 10, Quaternion.Euler(-10f, 0f, -10f));
                    mb.Ellipsoid(new Vector3(0.07f, 0.3f, 0.39f), new Vector3(0.022f, 0.045f, 0.022f), c * 0.8f, 8, 6);
                    break;
                }
                case Hat.Party:
                {
                    // a paper party hat, a little crooked
                    Color c = Palette.Hex("#FF6FA3"), dot = Palette.Hex("#FFD34D");
                    var cone = new List<Vector3> { new Vector3(0.02f, 0.12f, 0.31f), new Vector3(0.08f, 0.2f, 0.76f) };
                    mb.Tube(cone, 0.17f, 0.02f, c, 16, true);
                    mb.Tube(band(0.18f, 0.17f, 0.3f, 0.0f), 0.03f, 0.03f, dot, 8, true);
                    mb.Ellipsoid(new Vector3(0.085f, 0.17f, 0.81f), Vector3.one * 0.06f, dot, 12, 8);
                    for (int i = 0; i < 3; i++) mb.Ellipsoid(new Vector3(-0.05f + i * 0.07f, 0.21f - i * 0.02f, 0.45f + i * 0.09f), Vector3.one * 0.03f, dot, 8, 6);
                    break;
                }
                case Hat.Nightcap:
                {
                    Color c = Palette.Hex("#7C6BE0"), w = Palette.Hex("#FFFFFF");
                    var cap = new List<Vector3> { new Vector3(0f, 0.1f, 0.34f), new Vector3(0.08f, 0.18f, 0.52f), new Vector3(0.27f, 0.14f, 0.66f), new Vector3(0.42f, 0.06f, 0.58f) };
                    mb.Tube(cap, 0.2f, 0.045f, c, 14, true);
                    mb.Tube(band(0.27f, 0.19f, 0.22f, 0.01f), 0.05f, 0.05f, w, 10, true);
                    mb.Ellipsoid(new Vector3(0.45f, 0.06f, 0.56f), Vector3.one * 0.075f, w, 12, 8);
                    break;
                }
            }
            m = mb.ToMesh("Hat_" + hat);
            SetPart(m, PartPlain);
            _hats[hat] = m;
            return m;
        }

        public static Mesh AccessoryMesh(Accessory a, int variant)
        {
            int key = (int)a * 16 + variant;
            if (_acc.TryGetValue(key, out var m) && m != null) return m;
            var mb = new MeshBuilder();
            Color[] ribbons = { Palette.Hex("#E8473F"), Palette.Hex("#3D8BEA"), Palette.Hex("#8C5BE0"), Palette.Hex("#2FB27A") };
            Color rib = ribbons[variant % ribbons.Length];
            switch (a)
            {
                case Accessory.Collar:
                {
                    var pts = new List<Vector3>();
                    for (int i = 0; i <= 14; i++)
                    {
                        float t = i / 14f;
                        float ang = Mathf.Lerp(-80f, 80f, t) * Mathf.Deg2Rad;
                        pts.Add(new Vector3(Mathf.Sin(ang) * 0.335f, Mathf.Cos(ang) * 0.29f - 0.27f, 0.02f - Mathf.Cos(ang) * 0.03f));
                    }
                    mb.Tube(pts, 0.04f, 0.04f, rib, 10, true);
                    mb.Ellipsoid(new Vector3(0f, 0.055f, -0.075f), Vector3.one * 0.058f, Palette.Hex("#F6C343"), 14, 10, null, (p, nn) =>
                        Mathf.Abs(p.x) < 0.009f && p.z < -0.035f ? Palette.Hex("#8A5A12") : Palette.Hex("#F6C343"));
                    break;
                }
                case Accessory.Bow:
                {
                    mb.Ellipsoid(new Vector3(-0.1f, 0.06f, -0.02f), new Vector3(0.1f, 0.035f, 0.07f), rib, 14, 8, Quaternion.Euler(0f, 0f, 12f));
                    mb.Ellipsoid(new Vector3(0.1f, 0.06f, -0.02f), new Vector3(0.1f, 0.035f, 0.07f), rib, 14, 8, Quaternion.Euler(0f, 0f, -12f));
                    mb.Ellipsoid(new Vector3(0f, 0.075f, -0.02f), new Vector3(0.045f, 0.04f, 0.045f), rib * 0.8f, 12, 8);
                    break;
                }
                case Accessory.Fish:
                {
                    Color body = Palette.Hex("#3FA9F5"), fin = Palette.Hex("#FFD23F");
                    mb.Ellipsoid(new Vector3(0f, 0.07f, -0.24f), new Vector3(0.23f, 0.065f, 0.1f), body, 18, 10, null, (p, nn) =>
                        p.x > 0.12f ? Palette.Hex("#2A86D1") : (Mathf.Abs(p.x + 0.02f) < 0.02f ? fin : body));
                    var tail = new List<Vector3> { new Vector3(-0.2f, 0.07f, -0.24f), new Vector3(-0.32f, 0.07f, -0.24f) };
                    mb.Tube(tail, 0.03f, 0.075f, fin, 8, true);
                    mb.Ellipsoid(new Vector3(0.14f, 0.12f, -0.21f), Vector3.one * 0.024f, Color.white, 8, 6);
                    mb.Ellipsoid(new Vector3(0.147f, 0.135f, -0.205f), Vector3.one * 0.012f, Palette.Ink, 6, 4);
                    break;
                }
            }
            m = mb.ToMesh("Acc_" + a);
            SetPart(m, PartPlain);
            _acc[key] = m;
            return m;
        }
    }
}

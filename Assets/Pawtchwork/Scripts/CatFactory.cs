using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // Builds the squishy belly-up "mochi" cats: SDF body following the polyomino, round head with ears,
    // curled tail, paws-up pose, coat patterns painted into vertex colours.
    public sealed class CatParts
    {
        public Mesh body, head, tail, eye, eyesHappy, eyesSleepy, face, mouthW, mouthO;
        public Vector3 headPos; public Quaternion headRot;
        public Vector3 tailRoot; public Quaternion tailRot;
        public Vector3 eyeL, eyeR; public Quaternion eyeRotL, eyeRotR;
        public float headScale = 1f;
        public Vector3[] pawTops; // cat-local
    }

    public static class CatFactory
    {
        static readonly Dictionary<string, CatParts> _cache = new Dictionary<string, CatParts>();

        const float HW = 0.41f, BY = 0.19f, BH = 0.16f, RR = 0.15f;
        const float RIDGE_Y = 0.2f, RIDGE_R = 0.215f;

        public static CatParts Build(string shape, int coatIndex)
        {
            string key = shape + "#" + coatIndex;
            if (_cache.TryGetValue(key, out var cached)) return cached;
            var coat = Palette.Coats[coatIndex % Palette.Coats.Length];
            var cells = Shapes.Cells[shape];
            int seed = coatIndex * 31 + shape.GetHashCode() % 97;

            // spine: longest adjacent run following the list order
            var spine = new List<Vector2Int> { cells[0] };
            for (int i = 1; i < cells.Length; i++)
            {
                var d = cells[i] - spine[spine.Count - 1];
                if (Mathf.Abs(d.x) + Mathf.Abs(d.y) == 1) spine.Add(cells[i]); else break;
            }
            var pairs = new List<(Vector2Int, Vector2Int)>();
            for (int i = 0; i < cells.Length; i++)
                for (int j = i + 1; j < cells.Length; j++)
                {
                    var d = cells[i] - cells[j];
                    if (Mathf.Abs(d.x) + Mathf.Abs(d.y) == 1) pairs.Add((cells[i], cells[j]));
                }

            bool single = cells.Length == 1;
            Vector3 F = single ? Vector3.forward : V3(spine[0] - spine[1]);
            Vector3 R = Vector3.Cross(Vector3.up, F);
            Vector3 T = single ? -F : V3(spine[spine.Count - 1] - spine[spine.Count - 2]);
            Vector3 RT = Vector3.Cross(Vector3.up, T);
            Vector3 headCell = V3(cells[0]);
            Vector3 tailCell = V3(spine[spine.Count - 1]);

            var parts = new CatParts();
            parts.headScale = single ? 0.82f : 1f;
            parts.headPos = headCell + F * (single ? 0.12f : 0.05f) + Vector3.up * (single ? 0.36f : 0.4f);
            parts.headRot = Quaternion.LookRotation(F, Vector3.up);

            // paws (paws-up pose): front near the chest, back near the tail end
            var paws = new List<Vector3>();
            Vector3 chest = single ? headCell - F * 0.24f : headCell - F * 0.44f;
            paws.Add(chest + R * 0.17f + Vector3.up * 0.39f);
            paws.Add(chest - R * 0.17f + Vector3.up * 0.39f);
            if (!single)
            {
                Vector3 hips = tailCell - T * 0.12f;
                paws.Add(hips + RT * 0.19f + Vector3.up * 0.37f);
                paws.Add(hips - RT * 0.19f + Vector3.up * 0.37f);
            }
            parts.pawTops = paws.ToArray();

            // ---------------- body field
            float BodyField(Vector3 p)
            {
                float d = 1e3f;
                foreach (var c in cells)
                    d = Sdf.SMin(d, Sdf.RoundBox(p - new Vector3(c.x, BY, c.y), new Vector3(HW, BH, HW), RR), 0.08f);
                foreach (var (a, b) in pairs)
                {
                    Vector3 mid = (V3(a) + V3(b)) * 0.5f;
                    bool alongX = a.x != b.x;
                    Vector3 half = alongX ? new Vector3(0.5f, BH, HW) : new Vector3(HW, BH, 0.5f);
                    d = Sdf.SMin(d, Sdf.RoundBox(p - new Vector3(mid.x, BY, mid.z), half, RR), 0.08f);
                }
                float ridge = 1e3f;
                if (single) ridge = Sdf.Ellipsoid(p - new Vector3(0, RIDGE_Y, 0), new Vector3(0.36f, 0.22f, 0.36f));
                foreach (var (a, b) in pairs)
                    ridge = Mathf.Min(ridge, Sdf.Capsule(p, V3(a) + Vector3.up * RIDGE_Y, V3(b) + Vector3.up * RIDGE_Y, RIDGE_R));
                d = Sdf.SMin(d, ridge, 0.14f);
                foreach (var pw in paws)
                    d = Sdf.SMin(d, Sdf.Ellipsoid(p - pw, new Vector3(0.085f, 0.07f, 0.095f)), 0.07f);
                return d;
            }

            // spine helpers for painting
            var spinePts = new List<Vector3>();
            foreach (var s in spine) spinePts.Add(V3(s));
            float spineLen = 0f;
            for (int i = 0; i < spinePts.Count - 1; i++) spineLen += (spinePts[i + 1] - spinePts[i]).magnitude;
            float SpineCoord(Vector3 p, out float dist)
            {
                if (spinePts.Count == 1) { dist = new Vector2(p.x, p.z).magnitude; return Mathf.Atan2(p.z, p.x) * 0.3f; }
                float best = 1e9f, bestT = 0f, acc = 0f;
                for (int i = 0; i < spinePts.Count - 1; i++)
                {
                    Vector3 a = spinePts[i], b = spinePts[i + 1];
                    Vector3 ab = b - a; ab.y = 0;
                    Vector3 ap = p - a; ap.y = 0;
                    float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / ab.sqrMagnitude);
                    float dd = (ap - ab * t).magnitude;
                    if (dd < best) { best = dd; bestT = acc + t * ab.magnitude; }
                    acc += ab.magnitude;
                }
                dist = best;
                return bestT;
            }

            Color BodyPaint(Vector3 p, Vector3 n)
            {
                float sd;
                float st = SpineCoord(p, out sd);
                Color c = coat.baseC;
                float top = Mathf.Clamp01((n.y - 0.35f) / 0.4f);
                float fade = 1f - 0.75f * Mathf.Clamp01(st / Mathf.Max(1f, spineLen));
                float bellyMask = top * Mathf.Clamp01((0.17f - sd) / 0.08f) * fade;
                c = ApplyPattern(coat, c, p, n, st, sd, bellyMask, seed, false);
                // paws
                foreach (var pw in paws)
                {
                    float pd = (p - pw).magnitude;
                    if (pd < 0.12f)
                    {
                        Color pawC = PawColor(coat);
                        c = Color.Lerp(c, pawC, Mathf.Clamp01((0.12f - pd) / 0.03f));
                        // toe beans on top
                        Vector3 lp = p - pw;
                        if (lp.y > 0.035f && n.y > 0.6f)
                        {
                            float bean = new Vector2(lp.x, lp.z).magnitude;
                            if (bean < 0.035f) c = Color.Lerp(c, Palette.Nose, 0.9f);
                        }
                    }
                }
                return c;
            }

            var bmin = new Vector3(1e3f, 0f, 1e3f); var bmax = new Vector3(-1e3f, 0.62f, -1e3f);
            foreach (var c in cells) { bmin = Vector3.Min(bmin, V3(c) - Vector3.one * 0.5f); bmax = Vector3.Max(bmax, V3(c) + Vector3.one * 0.5f); }
            bmin.y = -0.02f; bmax.y = 0.62f;
            var bounds = new Bounds(); bounds.SetMinMax(bmin, bmax);
            parts.body = SdfMesher.Build(BodyField, bounds, 0.05f, BodyPaint, "CatBody_" + key);

            // ---------------- head (head-local: x = right, y = up, z = forward/ears)
            float HeadField(Vector3 q)
            {
                float d = Sdf.Ellipsoid(q, new Vector3(0.40f, 0.27f, 0.355f));
                d = Sdf.SMin(d, Sdf.Ellipsoid(q - new Vector3(0.17f, -0.03f, -0.12f), new Vector3(0.2f, 0.18f, 0.18f)), 0.1f);
                d = Sdf.SMin(d, Sdf.Ellipsoid(q - new Vector3(-0.17f, -0.03f, -0.12f), new Vector3(0.2f, 0.18f, 0.18f)), 0.1f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = new Vector3(s * 0.2f, 0.07f, 0.16f), b = new Vector3(s * 0.33f, 0.17f, 0.4f);
                    Vector3 qq = q; qq.y = (q.y - 0.12f) * 1.9f + 0.12f;
                    float ear = Sdf.Taper(qq, a, b, 0.125f, 0.03f) / 1.4f;
                    d = Sdf.SMin(d, ear, 0.05f);
                }
                return d;
            }

            Color HeadPaint(Vector3 q, Vector3 n)
            {
                Color c = coat.baseC;
                // ears
                bool earZone = q.z > 0.2f && Mathf.Abs(q.x) > 0.12f;
                float muzzle = Mathf.Clamp01((0.17f - new Vector2(q.x * 0.9f, q.z + 0.13f).magnitude) / 0.05f) * Mathf.Clamp01(n.y * 2f);
                c = ApplyPattern(coat, c, q + new Vector3(0, 3f, 0), n, q.z * 2f, Mathf.Abs(q.x), 0f, seed + 3, true);
                if (coat.pattern != Palette.Pattern.Points)
                    c = Color.Lerp(c, coat.belly, muzzle * (coat.pattern == Palette.Pattern.Tuxedo || coat.pattern == Palette.Pattern.Socks ? 1f : 0.75f));
                if (coat.pattern == Palette.Pattern.Tabby && q.z > 0.06f && q.z < 0.26f && n.y > 0.6f)
                {
                    float m = Mathf.Min(Mathf.Abs(q.x), Mathf.Min(Mathf.Abs(q.x - 0.07f), Mathf.Abs(q.x + 0.07f)));
                    if (m < 0.016f) c = coat.mark;
                }
                if (earZone)
                {
                    if (coat.pattern == Palette.Pattern.Points || coat.pattern == Palette.Pattern.Mask) c = coat.mark;
                    float sx = Mathf.Sign(q.x);
                    Vector3 lq = q - new Vector3(sx * 0.27f, 0.16f, 0.3f);
                    if (n.y > 0.35f && Mathf.Abs(lq.x) < 0.07f && lq.z > -0.09f && lq.z < 0.09f) c = Color.Lerp(c, Palette.InnerEar, 0.85f);
                }
                // blush
                for (int s = -1; s <= 1; s += 2)
                {
                    float bd = new Vector2(q.x - s * 0.245f, q.z + 0.07f).magnitude;
                    if (n.y > 0.4f && bd < 0.075f) c = Color.Lerp(c, Palette.Blush, 0.55f * Mathf.Clamp01((0.075f - bd) / 0.03f));
                }
                return c;
            }

            parts.head = SdfMesher.Build(HeadField, new Bounds(new Vector3(0, 0, 0.03f), new Vector3(1.0f, 0.75f, 0.95f)), 0.034f, HeadPaint, "CatHead_" + key);

            // surface helper
            Vector3 OnHead(float x, float z, out Vector3 nrm)
            {
                Vector3 q = new Vector3(x, 0.6f, z);
                for (int i = 0; i < 48; i++)
                {
                    float d = HeadField(q);
                    if (d < 0.0008f) break;
                    q.y -= Mathf.Max(d * 0.8f, 0.002f);
                }
                const float h = 0.004f;
                nrm = new Vector3(
                    HeadField(q + new Vector3(h, 0, 0)) - HeadField(q - new Vector3(h, 0, 0)),
                    HeadField(q + new Vector3(0, h, 0)) - HeadField(q - new Vector3(0, h, 0)),
                    HeadField(q + new Vector3(0, 0, h)) - HeadField(q - new Vector3(0, 0, h))).normalized;
                return q;
            }

            // eyes
            Vector3 nL, nR;
            parts.eyeL = OnHead(-0.15f, 0.035f, out nL);
            parts.eyeR = OnHead(0.15f, 0.035f, out nR);
            parts.eyeRotL = Quaternion.FromToRotation(Vector3.up, nL);
            parts.eyeRotR = Quaternion.FromToRotation(Vector3.up, nR);
            var mb = new MeshBuilder();
            Vector3 shineDir = new Vector3(0.25f, 0.75f, 0.6f).normalized;
            mb.Ellipsoid(Vector3.zero, new Vector3(0.066f, 0.035f, 0.083f), Palette.Eye, 16, 10, null, (p, nn) =>
            {
                float s = Vector3.Dot(nn, shineDir);
                Vector3 lp = p - new Vector3(0.02f, 0.03f, 0.03f);
                return lp.magnitude < 0.028f && nn.y > 0.3f ? Palette.EyeShine : (s > 0.97f ? Palette.EyeShine : Palette.Eye);
            });
            parts.eye = mb.ToMesh("Eye");

            // closed eyes: happy (arch toward ears) and sleepy (droop)
            parts.eyesHappy = ArcEyes(OnHead, 1f);
            parts.eyesSleepy = ArcEyes(OnHead, -1f);

            // face: nose + whiskers
            mb.Clear();
            Vector3 nn0;
            Vector3 nose = OnHead(0f, -0.105f, out nn0);
            mb.Ellipsoid(nose + nn0 * 0.004f, new Vector3(0.045f, 0.026f, 0.032f), coat.nose, 12, 8, Quaternion.FromToRotation(Vector3.up, nn0));
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    Vector3 nw;
                    Vector3 a = OnHead(s * 0.2f, -0.1f - k * 0.02f, out nw) + nw * 0.012f;
                    Vector3 b = new Vector3(s * 0.43f, a.y - 0.03f - k * 0.025f, -0.06f - k * 0.055f);
                    var pts = new List<Vector3> { a, Vector3.Lerp(a, b, 0.5f) + Vector3.up * 0.015f, b };
                    mb.Tube(pts, 0.0065f, 0.004f, Palette.Hex("#F6EFF5"), 5, false);
                }
            parts.face = mb.ToMesh("Face");

            // mouths
            mb.Clear();
            var wpts = new List<Vector3>();
            float[] wx = { -0.072f, -0.036f, 0f, 0.036f, 0.072f };
            float[] wz = { -0.135f, -0.168f, -0.142f, -0.168f, -0.135f };
            for (int i = 0; i < 5; i++) { Vector3 nm; wpts.Add(OnHead(wx[i], wz[i], out nm) + nm * 0.006f); }
            mb.Tube(wpts, 0.011f, 0.011f, Palette.Mouth, 6, true);
            parts.mouthW = mb.ToMesh("MouthW");
            mb.Clear();
            Vector3 nmo;
            Vector3 mo = OnHead(0f, -0.165f, out nmo);
            mb.Ellipsoid(mo, new Vector3(0.042f, 0.022f, 0.038f), Palette.Mouth, 12, 8, Quaternion.FromToRotation(Vector3.up, nmo));
            parts.mouthO = mb.ToMesh("MouthO");

            // ---------------- tail (tail-local: z = outward T, x = side)
            mb.Clear();
            // short curled tail resting on the rump, between the back paws (stays visible from above)
            var tpts = new List<Vector3>();
            Vector3[] ctrl =
            {
                new Vector3(0f, 0f, 0f), new Vector3(0.04f, 0.1f, -0.04f), new Vector3(0.09f, 0.17f, -0.14f),
                new Vector3(0.08f, 0.2f, -0.26f), new Vector3(-0.02f, 0.2f, -0.32f), new Vector3(-0.08f, 0.19f, -0.26f)
            };
            for (int i = 0; i < ctrl.Length - 1; i++)
                for (int k = 0; k < 4; k++)
                {
                    float tt = k / 4f;
                    Vector3 p0 = ctrl[Mathf.Max(0, i - 1)], p1 = ctrl[i], p2 = ctrl[i + 1], p3 = ctrl[Mathf.Min(ctrl.Length - 1, i + 2)];
                    tpts.Add(0.5f * (2f * p1 + (-p0 + p2) * tt + (2f * p0 - 5f * p1 + 4f * p2 - p3) * tt * tt + (-p0 + 3f * p1 - 3f * p2 + p3) * tt * tt * tt));
                }
            tpts.Add(ctrl[ctrl.Length - 1]);
            mb.Tube(tpts, 0.072f, 0.056f, coat.baseC, 10, true, s =>
            {
                Color c = coat.baseC;
                if (coat.pattern == Palette.Pattern.Tabby && Mathf.Repeat(s * 6f, 1f) < 0.42f) c = coat.mark;
                if (coat.pattern == Palette.Pattern.Points || coat.pattern == Palette.Pattern.Mask) c = Color.Lerp(coat.baseC, coat.mark, Mathf.Clamp01(s * 1.6f));
                if (coat.pattern == Palette.Pattern.Calico) c = s > 0.5f ? coat.mark2 : coat.mark;
                if (coat.pattern == Palette.Pattern.Socks && s > 0.82f) c = coat.belly;
                if (coat.pattern == Palette.Pattern.Patches && s > 0.55f) c = coat.mark;
                return c;
            });
            parts.tail = mb.ToMesh("Tail_" + key);
            parts.tailRoot = tailCell + T * 0.3f + Vector3.up * 0.24f;
            parts.tailRot = Quaternion.LookRotation(T, Vector3.up);

            _cache[key] = parts;
            return parts;
        }

        delegate Vector3 SurfaceFn(float x, float z, out Vector3 n);

        static Mesh ArcEyes(SurfaceFn onHead, float dir)
        {
            var mb = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
            {
                var pts = new List<Vector3>();
                for (int i = 0; i <= 8; i++)
                {
                    float t = i / 8f * 2f - 1f;
                    float x = s * 0.15f + t * 0.07f;
                    float z = 0.03f + dir * 0.035f * (1f - t * t) - (dir > 0 ? 0.012f : -0.01f);
                    Vector3 n;
                    pts.Add(onHead(x, z, out n) + n * 0.008f);
                }
                mb.Tube(pts, 0.015f, 0.015f, Palette.Eye, 6, true);
            }
            return mb.ToMesh(dir > 0 ? "EyesHappy" : "EyesSleepy");
        }

        static Vector3 V3(Vector2Int c) => new Vector3(c.x, 0f, c.y);

        static Color PawColor(Palette.Coat coat)
        {
            switch (coat.pattern)
            {
                case Palette.Pattern.Socks:
                case Palette.Pattern.Tuxedo: return Color.white;
                case Palette.Pattern.Points: return coat.mark;
                default: return Color.Lerp(coat.baseC, coat.belly, 0.6f);
            }
        }

        static Color ApplyPattern(Palette.Coat coat, Color c, Vector3 p, Vector3 n, float spineT, float spineDist, float belly, int seed, bool head)
        {
            switch (coat.pattern)
            {
                case Palette.Pattern.Solid:
                    c = Color.Lerp(c, coat.belly, belly);
                    break;
                case Palette.Pattern.Tabby:
                {
                    float wobble = Sdf.Noise(p * 3.1f, seed) * 0.5f;
                    float stripe = Mathf.Repeat(spineT * coat.stripes + wobble, 1f);
                    float side = Mathf.Clamp01((spineDist - 0.12f) / 0.1f) + (head ? 0f : 0f);
                    if (!head && stripe < 0.34f && side > 0.2f) c = Color.Lerp(c, coat.mark, Mathf.Clamp01(side));
                    c = Color.Lerp(c, coat.belly, belly);
                    break;
                }
                case Palette.Pattern.Patches:
                {
                    float nz = Sdf.Fbm(p * 1.6f, seed);
                    if (nz > 0.56f) c = coat.mark;
                    if (coat.mark2 != coat.mark && Sdf.Fbm(p * 2.2f + new Vector3(3, 1, 2), seed + 5) > 0.62f) c = coat.mark2;
                    c = Color.Lerp(c, coat.belly, belly * 0.8f);
                    break;
                }
                case Palette.Pattern.Calico:
                {
                    float a = Sdf.Fbm(p * 1.5f, seed), b = Sdf.Fbm(p * 1.7f + new Vector3(7, 2, 5), seed + 9);
                    if (a > 0.58f) c = coat.mark; else if (b > 0.6f) c = coat.mark2;
                    c = Color.Lerp(c, coat.belly, belly);
                    break;
                }
                case Palette.Pattern.Tuxedo:
                case Palette.Pattern.Socks:
                    c = Color.Lerp(c, coat.belly, Mathf.Clamp01(belly * 1.3f));
                    break;
                case Palette.Pattern.Points:
                {
                    // darker towards the extremities (face mask is painted in HeadPaint, ears via earZone)
                    if (head)
                    {
                        float mask = Mathf.Clamp01((0.2f - new Vector2(p.x, (p.z) + 0.11f).magnitude) / 0.08f);
                        c = Color.Lerp(c, coat.mark, mask * 0.8f);
                    }
                    else c = Color.Lerp(c, coat.belly, belly);
                    break;
                }
                case Palette.Pattern.Spots:
                {
                    Vector3 q = p * 4.2f;
                    Vector3 cell = new Vector3(Mathf.Floor(q.x), Mathf.Floor(q.y), Mathf.Floor(q.z));
                    float best = 9f;
                    for (int x = -1; x <= 1; x++)
                        for (int y = -1; y <= 1; y++)
                            for (int z = -1; z <= 1; z++)
                            {
                                Vector3 cc = cell + new Vector3(x, y, z);
                                Vector3 jit = new Vector3(Sdf.Noise(cc * 7.3f, seed), Sdf.Noise(cc * 5.1f, seed + 1), Sdf.Noise(cc * 3.7f, seed + 2));
                                best = Mathf.Min(best, (q - (cc + jit)).magnitude);
                            }
                    if (best < 0.28f && belly < 0.5f) c = coat.mark;
                    c = Color.Lerp(c, coat.belly, belly);
                    break;
                }
                case Palette.Pattern.Mask:
                    c = Color.Lerp(c, coat.belly, belly);
                    break;
            }
            return c;
        }
    }
}

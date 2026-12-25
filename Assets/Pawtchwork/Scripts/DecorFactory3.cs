using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // v1.3 night campsite dressing, all procedural and seen from above (y = 0 at floor level): folding camp chairs,
    // a tree-stump table with cocoa, a backpack, a rolled sleeping bag, an enamel kettle, mossy rocks, pine cones,
    // ferns, grass tufts, layered pines, a worn dirt clearing, string lights and storybook flames.
    public static partial class DecorFactory
    {
        static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        static List<Vector3> Line(Vector3 a, Vector3 b, int n)
        {
            var l = new List<Vector3>(n + 1);
            for (int i = 0; i <= n; i++) l.Add(Vector3.Lerp(a, b, i / (float)n));
            return l;
        }

        // ------------------------------------------------------------------ furniture & gear
        public static Mesh CampChair(int variant)
        {
            return Cached("campchair" + variant, () =>
            {
                var mb = new MeshBuilder();
                Color cloth = variant == 0 ? H("#2F8F83") : H("#E0703F");
                Color stripe = variant == 0 ? H("#F4E3C1") : H("#FFD27A");
                Color frame = H("#3B3F4A");
                // legs: two crossed pairs
                for (int s = -1; s <= 1; s += 2)
                {
                    mb.Tube(new List<Vector3> { new Vector3(s * 0.34f, 0f, -0.3f), new Vector3(s * 0.34f, 0.42f, 0.28f) }, 0.02f, 0.02f, frame, 5, true);
                    mb.Tube(new List<Vector3> { new Vector3(s * 0.34f, 0f, 0.3f), new Vector3(s * 0.34f, 0.42f, -0.28f) }, 0.02f, 0.02f, frame, 5, true);
                    mb.Tube(new List<Vector3> { new Vector3(s * 0.36f, 0.42f, -0.3f), new Vector3(s * 0.36f, 0.5f, 0.3f), new Vector3(s * 0.36f, 0.95f, 0.42f) }, 0.022f, 0.022f, frame, 5, true);
                }
                // seat and tilted back in striped canvas (built from strips so the stripes really show)
                const int strips = 5;
                float sw = 0.72f / strips;
                for (int i = 0; i < strips; i++)
                {
                    Color sc = i % 2 == 1 ? stripe : cloth;
                    float x = -0.36f + sw * (i + 0.5f);
                    mb.RoundBox(new Vector3(x, 0.43f - (i == 2 ? 0.012f : 0f), 0f), new Vector3(sw + 0.004f, 0.05f, 0.6f), 0.02f, sc, 2);
                    mb.Xf = Matrix4x4.TRS(new Vector3(0f, 0.72f, 0.36f), Quaternion.Euler(-72f, 0f, 0f), Vector3.one);
                    mb.RoundBox(new Vector3(x, 0f, 0f), new Vector3(sw + 0.004f, 0.05f, 0.58f), 0.02f, sc, 2);
                    mb.Xf = Matrix4x4.identity;
                }
                // arm rests with a cup holder
                for (int s = -1; s <= 1; s += 2)
                    mb.RoundBox(new Vector3(s * 0.41f, 0.6f, 0.02f), new Vector3(0.1f, 0.03f, 0.56f), 0.015f, frame, 2);
                mb.Lathe(new Vector3(0.41f, 0.6f, -0.2f), new[] { new Vector2(0f, 0f), new Vector2(0.06f, 0f), new Vector2(0.065f, 0.07f), new Vector2(0.055f, 0.07f), new Vector2(0.05f, 0.01f), new Vector2(0f, 0.01f) },
                    new[] { frame, frame, frame, frame, frame, frame }, 12);
                // a cosy knitted throw draped over the back of the orange chair
                if (variant == 1)
                {
                    Color knit = H("#F3E7D3"), knitD = H("#D9C8AE");
                    mb.Xf = Matrix4x4.TRS(new Vector3(0.05f, 0.82f, 0.36f), Quaternion.Euler(-60f, 8f, 0f), Vector3.one);
                    for (int i = 0; i < 7; i++)
                        mb.RoundBox(new Vector3(-0.27f + i * 0.09f, 0f, 0f), new Vector3(0.094f, 0.06f, 0.42f), 0.03f, i % 2 == 0 ? knit : knitD, 2);
                    mb.Xf = Matrix4x4.identity;
                }
                return mb.ToMesh("CampChair");
            });
        }

        public static Mesh StumpTable()
        {
            return Cached("stumptable", () =>
            {
                var mb = new MeshBuilder();
                Color bark = H("#6E4429"), barkD = H("#55331F"), wood = H("#E3B67C"), ring = H("#C89358");
                var prof = new[] { new Vector2(0f, 0f), new Vector2(0.44f, 0f), new Vector2(0.4f, 0.06f), new Vector2(0.36f, 0.34f), new Vector2(0.37f, 0.38f), new Vector2(0f, 0.38f) };
                mb.Lathe(Vector3.zero, prof, new[] { barkD, barkD, bark, bark, wood, wood }, 22);
                // growth rings on the cut top
                for (int r = 1; r <= 3; r++)
                    mb.Lathe(new Vector3(0f, 0.381f, 0f), new[] { new Vector2(r * 0.09f - 0.008f, 0f), new Vector2(r * 0.09f + 0.008f, 0f) }, new[] { ring, ring }, 22);
                // roots
                for (int i = 0; i < 4; i++)
                {
                    float a = (i * 90f + 25f) * Mathf.Deg2Rad;
                    mb.Tube(new List<Vector3> { new Vector3(Mathf.Cos(a) * 0.3f, 0.08f, Mathf.Sin(a) * 0.3f), new Vector3(Mathf.Cos(a) * 0.55f, 0.01f, Mathf.Sin(a) * 0.55f) }, 0.07f, 0.03f, bark, 6, true);
                }
                return mb.ToMesh("StumpTable");
            });
        }

        public static Mesh CocoaMug(int variant)
        {
            return Cached("cocoa" + variant, () =>
            {
                var mb = new MeshBuilder();
                Color body = variant == 0 ? H("#E9574B") : H("#3D7FC2"), cocoa = H("#6B3A24");
                var prof = new[] { new Vector2(0f, 0f), new Vector2(0.09f, 0f), new Vector2(0.1f, 0.02f), new Vector2(0.1f, 0.17f), new Vector2(0.088f, 0.17f), new Vector2(0.088f, 0.15f), new Vector2(0f, 0.15f) };
                mb.Lathe(Vector3.zero, prof, new[] { body, body, body, Color.Lerp(body, Color.white, 0.25f), body, cocoa, cocoa }, 18);
                var h = new List<Vector3>();
                for (int i = 0; i <= 8; i++) { float a = -Mathf.PI * 0.5f + Mathf.PI * i / 8f; h.Add(new Vector3(0.1f + Mathf.Cos(a) * 0.055f, 0.09f + Mathf.Sin(a) * 0.05f, 0f)); }
                mb.Tube(h, 0.016f, 0.016f, body, 6, true);
                // marshmallows floating in the cocoa
                mb.RoundBox(new Vector3(-0.03f, 0.158f, 0.02f), new Vector3(0.055f, 0.03f, 0.055f), 0.012f, Color.white, 2);
                mb.RoundBox(new Vector3(0.035f, 0.158f, -0.025f), new Vector3(0.05f, 0.03f, 0.05f), 0.012f, H("#FFE2EA"), 2);
                return mb.ToMesh("CocoaMug");
            });
        }

        public static Mesh Backpack()
        {
            return Cached("backpack", () =>
            {
                var mb = new MeshBuilder();
                Color main = H("#D9534A"), dark = H("#A63A33"), strap = H("#3B3F4A"), roll = H("#4F8A5B"), rollD = H("#3E6E48");
                mb.RoundBox(new Vector3(0f, 0.3f, 0f), new Vector3(0.62f, 0.6f, 0.36f), 0.16f, main, 3);
                mb.RoundBox(new Vector3(0f, 0.2f, -0.2f), new Vector3(0.44f, 0.3f, 0.12f), 0.08f, dark, 3);
                mb.RoundBox(new Vector3(0f, 0.55f, -0.08f), new Vector3(0.56f, 0.12f, 0.3f), 0.06f, dark, 2);
                for (int s = -1; s <= 1; s += 2)
                    mb.RoundBox(new Vector3(s * 0.16f, 0.35f, 0.19f), new Vector3(0.07f, 0.5f, 0.04f), 0.02f, strap, 2);
                mb.Ellipsoid(new Vector3(0f, 0.27f, -0.27f), new Vector3(0.03f, 0.03f, 0.015f), H("#FFD23F"), 8, 6);
                // rolled sleeping pad strapped on top
                mb.Tube(Line(new Vector3(-0.42f, 0.7f, 0f), new Vector3(0.42f, 0.7f, 0f), 24), 0.12f, 0.12f, roll, 14, false, t =>
                    Mathf.Abs(t - 0.25f) < 0.03f || Mathf.Abs(t - 0.75f) < 0.03f ? strap : roll);
                for (int s = -1; s <= 1; s += 2)
                {
                    mb.Xf = Matrix4x4.TRS(new Vector3(s * 0.42f, 0.7f, 0f), Quaternion.Euler(0f, 0f, s * -90f), Vector3.one);
                    mb.Disc(Vector3.zero, 0.12f, rollD, roll, 14);
                    mb.Xf = Matrix4x4.identity;
                }
                return mb.ToMesh("Backpack");
            });
        }

        public static Mesh SleepingBagRoll()
        {
            return Cached("sleepingbag", () =>
            {
                var mb = new MeshBuilder();
                Color shell = H("#3E78B5"), lining = H("#F2C14E"), strap = H("#2E3440");
                mb.Tube(Line(new Vector3(-0.38f, 0.17f, 0f), new Vector3(0.38f, 0.17f, 0f), 24), 0.17f, 0.17f, shell, 16, false, t =>
                    Mathf.Abs(t - 0.22f) < 0.025f || Mathf.Abs(t - 0.78f) < 0.025f ? strap : shell);
                for (int s = -1; s <= 1; s += 2)
                {
                    mb.Xf = Matrix4x4.TRS(new Vector3(s * 0.38f, 0.17f, 0f), Quaternion.Euler(0f, 0f, s * -90f), Vector3.one);
                    mb.Disc(Vector3.zero, 0.17f, lining, shell, 18);
                    mb.Xf = Matrix4x4.identity;
                }
                return mb.ToMesh("SleepingBag");
            });
        }

        public static Mesh Kettle()
        {
            return Cached("kettle", () =>
            {
                var mb = new MeshBuilder();
                Color enamel = H("#3FA7A0"), rim = H("#F4EBDD"), knob = H("#2E3440");
                var prof = new[] { new Vector2(0f, 0f), new Vector2(0.18f, 0f), new Vector2(0.22f, 0.06f), new Vector2(0.21f, 0.16f), new Vector2(0.13f, 0.25f), new Vector2(0.1f, 0.26f), new Vector2(0.1f, 0.27f), new Vector2(0f, 0.28f) };
                mb.Lathe(Vector3.zero, prof, new[] { enamel, enamel, enamel, Color.Lerp(enamel, Color.white, 0.2f), enamel, rim, rim, rim }, 20);
                mb.Ellipsoid(new Vector3(0f, 0.3f, 0f), new Vector3(0.035f, 0.03f, 0.035f), knob, 8, 6);
                mb.Tube(new List<Vector3> { new Vector3(0.17f, 0.1f, 0f), new Vector3(0.27f, 0.18f, 0f), new Vector3(0.33f, 0.24f, 0f) }, 0.035f, 0.02f, enamel, 7, true);
                var h = new List<Vector3>();
                for (int i = 0; i <= 10; i++) { float a = Mathf.PI * i / 10f; h.Add(new Vector3(Mathf.Cos(a) * 0.14f, 0.28f + Mathf.Sin(a) * 0.13f, 0f)); }
                mb.Tube(h, 0.012f, 0.012f, knob, 5, true);
                return mb.ToMesh("Kettle");
            });
        }

        // ------------------------------------------------------------------ nature
        public static Mesh MossyRock(int variant)
        {
            return Cached("rock" + variant, () =>
            {
                var mb = new MeshBuilder();
                var rnd = new System.Random(variant * 13 + 5);
                Color stone = variant % 2 == 0 ? H("#8F8B88") : H("#7C7A80"), moss = H("#5E9A47");
                int lumps = 2 + variant % 2;
                for (int i = 0; i < lumps; i++)
                {
                    float sx = 0.22f + (float)rnd.NextDouble() * 0.16f, sz = 0.18f + (float)rnd.NextDouble() * 0.14f, sy = 0.12f + (float)rnd.NextDouble() * 0.08f;
                    Vector3 c = new Vector3(((float)rnd.NextDouble() - 0.5f) * 0.3f, sy * 0.7f, ((float)rnd.NextDouble() - 0.5f) * 0.25f);
                    float yaw = (float)rnd.NextDouble() * 180f;
                    mb.Ellipsoid(c, new Vector3(sx, sy, sz), stone, 14, 9, Quaternion.Euler(0f, yaw, (float)rnd.NextDouble() * 10f), (p, n) =>
                    {
                        float k = 0.9f + 0.1f * Mathf.Sin(p.x * 31f + p.z * 17f);
                        Color s = Shade(stone, k);
                        return n.y > 0.55f && Mathf.Sin(p.x * 13f + p.z * 9f) > -0.2f ? Color.Lerp(s, moss, 0.85f) : s;
                    });
                }
                return mb.ToMesh("Rock");
            });
        }

        public static Mesh PineCone()
        {
            return Cached("pinecone", () =>
            {
                var mb = new MeshBuilder();
                Color a = H("#8A5A33"), b = H("#B67A45");
                mb.Ellipsoid(new Vector3(0f, 0.05f, 0f), new Vector3(0.05f, 0.05f, 0.09f), a, 12, 8, null, (p, n) =>
                    Mathf.Sin(p.z * 90f + Mathf.Atan2(p.y, p.x) * 3f) > 0.2f ? b : a);
                return mb.ToMesh("PineCone");
            });
        }

        // a fern: arching fronds of little leaflets, seen from above like a green starburst
        public static Mesh Fern(int seed)
        {
            return Cached("fern" + seed, () =>
            {
                var mb = new MeshBuilder();
                var rnd = new System.Random(seed * 7 + 3);
                Color dark = H("#2F6E3A"), mid = H("#3F8C45"), light = H("#64AE5A");
                int fronds = 7 + seed % 3;
                for (int f = 0; f < fronds; f++)
                {
                    float yaw = f * 360f / fronds + (float)rnd.NextDouble() * 20f;
                    float len = 0.55f + (float)rnd.NextDouble() * 0.3f;
                    Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                    var pts = new List<Vector3>();
                    const int segs = 9;
                    for (int i = 0; i <= segs; i++)
                    {
                        float t = i / (float)segs;
                        pts.Add(q * new Vector3(0f, 0.04f + Mathf.Sin(t * Mathf.PI * 0.85f) * 0.26f * len, t * len));
                    }
                    mb.Tube(pts, 0.012f, 0.006f, dark, 4, false);
                    for (int i = 1; i < segs; i++)
                    {
                        float t = i / (float)segs;
                        float lw = 0.14f * len * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.15f));
                        Vector3 p = pts[i];
                        Vector3 dir = (pts[i + 1] - pts[i - 1]).normalized;
                        Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Vector3 tip = p + side * s * lw + dir * lw * 0.35f + Vector3.down * 0.02f;
                            Color lc = Color.Lerp(mid, light, t);
                            int a = mb.Vert(p, Vector3.up, Shade(lc, 0.85f), Vector2.zero);
                            int b = mb.Vert(p + dir * 0.045f * len + side * s * lw * 0.3f, Vector3.up, lc, Vector2.zero);
                            int c = mb.Vert(tip, Vector3.up, Color.Lerp(lc, light, 0.4f), Vector2.zero);
                            int d = mb.Vert(p - dir * 0.03f * len + side * s * lw * 0.45f, Vector3.up, lc, Vector2.zero);
                            mb.Quad(a, b, c, d, Vector3.up);
                            mb.Quad(a, d, c, b, Vector3.down);
                        }
                    }
                }
                return mb.ToMesh("Fern");
            });
        }

        // a field of grass tufts at the given floor points (local to the spawn point)
        public static Mesh GrassTufts(IList<Vector3> pts, int seed, float scale = 1f)
        {
            var mb = new MeshBuilder();
            var rnd = new System.Random(seed);
            Color baseC = H("#2F6A35"), tipC = H("#7DBE5E"), tipD = H("#5A9E4A");
            foreach (var p0 in pts)
            {
                int blades = 6 + rnd.Next(4);
                float s = scale * (0.75f + (float)rnd.NextDouble() * 0.5f);
                for (int i = 0; i < blades; i++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                    float h = (0.12f + (float)rnd.NextDouble() * 0.12f) * s, lean = (0.06f + (float)rnd.NextDouble() * 0.1f) * s, w = 0.022f * s;
                    Vector3 root = p0 + dir * 0.02f * s;
                    Vector3 tip = root + dir * lean + Vector3.up * h;
                    Color tc = rnd.NextDouble() < 0.5 ? tipC : tipD;
                    Vector3 nrm = (Vector3.up * 0.6f + dir * 0.4f).normalized;
                    int i0 = mb.Vert(root - side * w, nrm, baseC, Vector2.zero);
                    int i1 = mb.Vert(root + side * w, nrm, baseC, Vector2.zero);
                    int i2 = mb.Vert(tip, nrm, tc, Vector2.zero);
                    mb.Tri(i0, i1, i2);
                    mb.Tri(i0, i2, i1);
                }
            }
            return mb.ToMesh("GrassTufts");
        }

        // star-shaped cone tier for pines (jagged branch tips read better from above than a smooth cone)
        static void SpikyTier(MeshBuilder mb, float y0, float y1, float r, int spikes, Color under, Color top, Color tip, float twist)
        {
            int n = spikes * 2;
            var ring = new int[n];
            var ringU = new int[n];
            Vector3 apex = new Vector3(0f, y1, 0f);
            for (int i = 0; i < n; i++)
            {
                float a = (i / (float)n) * Mathf.PI * 2f + twist;
                float rr = i % 2 == 0 ? r : r * 0.68f;
                Vector3 p = new Vector3(Mathf.Cos(a) * rr, y0 + (i % 2 == 0 ? -0.04f : 0.03f), Mathf.Sin(a) * rr);
                Vector3 nrm = new Vector3(p.x, r * 0.9f, p.z).normalized;
                ring[i] = mb.Vert(p, nrm, i % 2 == 0 ? tip : top, Vector2.zero);
                ringU[i] = mb.Vert(p, Vector3.down, under, Vector2.zero);
            }
            int ap = mb.Vert(apex, Vector3.up, top, Vector2.zero);
            int bc = mb.Vert(new Vector3(0f, y0 + 0.02f, 0f), Vector3.down, under, Vector2.zero);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                mb.Tri(ring[i], ap, ring[j]);
                mb.Tri(ringU[i], ringU[j], bc);
            }
        }

        // a big layered storybook pine, darker at the base, lighter frosted tips
        public static Mesh PineTree2(int seed)
        {
            return Cached("pine2_" + seed, () =>
            {
                var mb = new MeshBuilder();
                var rnd = new System.Random(seed * 3 + 1);
                Color trunk = H("#5A3A26"), under = H("#173D2A"), d = H("#1F5236"), m = H("#2C6B45"), l = H("#4F9466");
                mb.Lathe(Vector3.zero, new[] { new Vector2(0f, 0f), new Vector2(0.13f, 0f), new Vector2(0.1f, 0.6f), new Vector2(0f, 0.6f) }, new[] { trunk, trunk, trunk, trunk }, 10);
                int tiers = 5;
                for (int k = 0; k < tiers; k++)
                {
                    float t = k / (float)(tiers - 1);
                    float y0 = 0.35f + k * 0.36f, r = Mathf.Lerp(1.0f, 0.32f, t);
                    Color top = Color.Lerp(d, m, t), tip = Color.Lerp(m, l, 0.4f + 0.6f * t);
                    SpikyTier(mb, y0, y0 + 0.62f, r, 9 + (int)(rnd.NextDouble() * 3), under, top, tip, (float)rnd.NextDouble() * 1.5f);
                }
                return mb.ToMesh("Pine2");
            });
        }

        // worn dirt clearing around the fire: irregular edge, ash, pebbles (vertex coloured, sits just above the floor)
        public static Mesh Clearing(float radius, int seed)
        {
            return Cached("clearing" + radius.ToString("F2") + "_" + seed, () =>
            {
                var mb = new MeshBuilder();
                var rnd = new System.Random(seed);
                Color dirt = H("#6E5038"), dirtL = H("#86643F"), ash = H("#4A3D36"), edge = H("#4E6B36");
                const int seg = 48, rings = 5;
                var ph = new float[4];
                for (int i = 0; i < 4; i++) ph[i] = (float)rnd.NextDouble() * 6.28f;
                int center = mb.Vert(new Vector3(0f, 0.004f, 0f), Vector3.up, ash, Vector2.zero);
                var prev = new int[seg];
                for (int r = 1; r <= rings; r++)
                {
                    float rt = r / (float)rings;
                    var cur = new int[seg];
                    for (int i = 0; i < seg; i++)
                    {
                        float a = i / (float)seg * Mathf.PI * 2f;
                        float wob = 1f + 0.1f * Mathf.Sin(a * 3f + ph[0]) + 0.07f * Mathf.Sin(a * 7f + ph[1]) + 0.04f * Mathf.Sin(a * 13f + ph[2]);
                        float rr = radius * rt * (r == rings ? wob : Mathf.Lerp(1f, wob, rt));
                        Color c = rt < 0.35f ? Color.Lerp(ash, dirt, rt / 0.35f) : (r == rings ? edge : Color.Lerp(dirt, dirtL, Mathf.Sin(a * 5f + ph[3]) * 0.5f + 0.5f));
                        cur[i] = mb.Vert(new Vector3(Mathf.Cos(a) * rr, 0.004f - (r == rings ? 0.003f : 0f), Mathf.Sin(a) * rr), Vector3.up, c, Vector2.zero);
                    }
                    for (int i = 0; i < seg; i++)
                    {
                        int j = (i + 1) % seg;
                        if (r == 1) mb.Tri(center, cur[j], cur[i]);
                        else mb.Quad(prev[i], prev[j], cur[j], cur[i], Vector3.up);
                    }
                    prev = cur;
                }
                // pebbles
                Color[] peb = { H("#9C958F"), H("#B1A9A2"), H("#857D78") };
                for (int i = 0; i < 18; i++)
                {
                    float a = (float)rnd.NextDouble() * 6.28f, rr = radius * (0.45f + (float)rnd.NextDouble() * 0.5f);
                    float s = 0.025f + (float)rnd.NextDouble() * 0.03f;
                    mb.Ellipsoid(new Vector3(Mathf.Cos(a) * rr, 0.01f, Mathf.Sin(a) * rr), new Vector3(s, s * 0.55f, s * 0.8f), peb[i % 3], 8, 5);
                }
                return mb.ToMesh("Clearing");
            });
        }

        // storybook flames: layered teardrops (deep orange outside, gold inside) plus little side tongues
        public static Mesh Flames2()
        {
            return Cached("flames2", () =>
            {
                var mb = new MeshBuilder();
                void Drop(Vector3 c, float r, float h, Color col, float lean)
                {
                    var prof = new Vector2[9];
                    var cols = new Color[9];
                    for (int i = 0; i < 9; i++)
                    {
                        float t = i / 8f;
                        float rr = r * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f)) * (1f - t * 0.25f);
                        prof[i] = new Vector2(i == 8 ? 0f : Mathf.Max(rr, 0.004f), t * h);
                        cols[i] = col;
                    }
                    prof[0] = new Vector2(0f, 0f);
                    mb.Xf = Matrix4x4.TRS(c, Quaternion.Euler(0f, 0f, lean), Vector3.one);
                    mb.Lathe(Vector3.zero, prof, cols, 12);
                    mb.Xf = Matrix4x4.identity;
                }
                Drop(Vector3.zero, 0.2f, 0.62f, H("#FF6A2A"), 0f);
                Drop(new Vector3(-0.12f, 0f, 0.04f), 0.11f, 0.38f, H("#FF7B30"), 16f);
                Drop(new Vector3(0.13f, 0f, -0.03f), 0.12f, 0.42f, H("#FF7B30"), -14f);
                Drop(new Vector3(0f, 0.02f, 0f), 0.14f, 0.46f, H("#FFA640"), 0f);
                Drop(new Vector3(0f, 0.04f, 0f), 0.08f, 0.3f, H("#FFE07A"), 0f);
                return mb.ToMesh("Flames2");
            });
        }

        // the tent's door lit from inside (spawned with an emissive material over the Tent mesh's doorway)
        public static Mesh TentDoorGlow()
        {
            return Cached("tentdoor", () =>
            {
                var mb = new MeshBuilder();
                Color warm = H("#FFD08A"), deep = H("#FF9E4A");
                int a = mb.Vert(new Vector3(0f, 0.7f, -0.858f), Vector3.back, warm, Vector2.zero);
                int b = mb.Vert(new Vector3(-0.43f, 0.005f, -0.858f), Vector3.back, deep, Vector2.zero);
                int c = mb.Vert(new Vector3(0.43f, 0.005f, -0.858f), Vector3.back, deep, Vector2.zero);
                mb.Tri(a, b, c);
                mb.Tri(a, c, b);
                return mb.ToMesh("TentDoor");
            });
        }

        // fairy lights: a thin wire through the given points and round bulbs every `step` along it
        public static void StringLights(IList<Vector3> path, float step, out Mesh wire, out Mesh bulbs, out List<Vector3> bulbPos)
        {
            var w = new MeshBuilder();
            w.Tube(path, 0.008f, 0.008f, H("#2A2A30"), 4, false);
            wire = w.ToMesh("LightWire");
            var b = new MeshBuilder();
            bulbPos = new List<Vector3>();
            float acc = step * 0.5f;
            for (int i = 0; i + 1 < path.Count; i++)
            {
                Vector3 a = path[i], c = path[i + 1];
                float seg = Vector3.Distance(a, c);
                while (acc <= seg)
                {
                    Vector3 p = Vector3.Lerp(a, c, acc / seg) + Vector3.down * 0.035f;
                    bulbPos.Add(p);
                    b.Ellipsoid(p, new Vector3(0.032f, 0.042f, 0.032f), Color.white, 8, 6);
                    acc += step;
                }
                acc -= seg;
            }
            bulbs = b.ToMesh("LightBulbs");
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // Procedural set dressing seen from above: houseplants, guitar, armchair, side table, cat bed, pouf,
    // toy mouse, beach ball, starfish, shells, crab, sandcastle, deck chair, surfboard, bucket, palm fronds, lamp.
    public static partial class DecorFactory
    {
        static readonly Dictionary<string, Mesh> _cache = new Dictionary<string, Mesh>();

        static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (_cache.TryGetValue(key, out var m) && m != null) return m;
            m = make();
            _cache[key] = m;
            return m;
        }

        static Color H(string s) => Palette.Hex(s);

        // ------------------------------------------------------------------ living room
        public static Mesh Monstera()
        {
            return Cached("monstera", () =>
            {
                var mb = new MeshBuilder();
                var pot = new[] { new Vector2(0f, 0f), new Vector2(0.34f, 0f), new Vector2(0.42f, 0.5f), new Vector2(0.48f, 0.56f), new Vector2(0.48f, 0.66f), new Vector2(0.42f, 0.66f), new Vector2(0.4f, 0.6f), new Vector2(0f, 0.6f) };
                mb.Lathe(Vector3.zero, pot, new[] { Palette.Pot, Palette.Pot, Palette.Pot, Palette.PotDark, Palette.Pot, Palette.Pot, H("#5B3A25"), H("#5B3A25") }, 28);
                var rnd = new System.Random(5);
                int leaves = 8;
                for (int i = 0; i < leaves; i++)
                {
                    float a = i * 360f / leaves + (float)rnd.NextDouble() * 25f;
                    float reach = 0.55f + (float)rnd.NextDouble() * 0.45f;
                    float size = 0.38f + (float)rnd.NextDouble() * 0.14f;
                    Quaternion yaw = Quaternion.Euler(0f, a, 0f);
                    Vector3 basePt = new Vector3(0f, 0.62f, 0f);
                    Vector3 tip = basePt + yaw * new Vector3(0f, 0.55f + (float)rnd.NextDouble() * 0.3f, reach);
                    mb.Tube(new List<Vector3> { basePt, Vector3.Lerp(basePt, tip, 0.5f) + Vector3.up * 0.15f, tip }, 0.025f, 0.02f, Palette.LeafDark, 6, false);
                    Quaternion q = yaw * Quaternion.Euler(-12f - (float)rnd.NextDouble() * 18f, 0f, ((float)rnd.NextDouble() - 0.5f) * 20f);
                    Vector3 c = tip + yaw * new Vector3(0f, -0.04f, size * 0.85f);
                    Color lc = i % 3 == 0 ? Palette.LeafLight : Palette.Leaf;
                    float sz = size;
                    mb.Ellipsoid(c, new Vector3(sz * 0.95f, 0.035f, sz), lc, 20, 8, q, (p, n) =>
                    {
                        // midrib + monstera slits
                        float lx = p.x / (sz * 0.95f), lz = p.z / sz;
                        if (Mathf.Abs(lx) < 0.05f) return Color.Lerp(lc, Palette.LeafLight, 0.6f);
                        float slit = Mathf.Abs(Mathf.Repeat(lz * 3.2f + Mathf.Abs(lx) * 1.3f, 1f) - 0.5f);
                        if (Mathf.Abs(lx) > 0.45f && slit < 0.07f) return Palette.LeafDark;
                        return n.y > 0 ? lc : Palette.LeafDark;
                    });
                }
                return mb.ToMesh("Monstera");
            });
        }

        public static Mesh Succulent(int variant)
        {
            return Cached("succulent" + variant, () =>
            {
                var mb = new MeshBuilder();
                Color potC = variant % 2 == 0 ? H("#F4F0E8") : H("#46B8B0");
                var pot = new[] { new Vector2(0f, 0f), new Vector2(0.2f, 0f), new Vector2(0.24f, 0.3f), new Vector2(0.27f, 0.33f), new Vector2(0.27f, 0.36f), new Vector2(0.23f, 0.36f), new Vector2(0f, 0.34f) };
                mb.Lathe(Vector3.zero, pot, new[] { potC, potC, potC, potC, potC, H("#5B3A25"), H("#5B3A25") }, 22);
                Color leaf = variant % 2 == 0 ? H("#7CC9A0") : H("#9BD06A");
                Color tipC = variant % 2 == 0 ? H("#E38BA0") : H("#5FA84A");
                for (int layer = 0; layer < 2; layer++)
                {
                    int n = 7 - layer;
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * 360f / n + layer * 25f;
                        Quaternion q = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(-35f - layer * 25f, 0f, 0f);
                        Vector3 c = new Vector3(0f, 0.38f + layer * 0.04f, 0f) + q * new Vector3(0f, 0f, 0.13f - layer * 0.04f);
                        mb.Ellipsoid(c, new Vector3(0.07f, 0.035f, 0.14f - layer * 0.03f), leaf, 12, 8, q, (p, nn) => p.z > 0.08f ? tipC : leaf);
                    }
                }
                return mb.ToMesh("Succulent");
            });
        }

        public static Mesh Guitar()
        {
            return Cached("guitar", () =>
            {
                float Body(Vector3 p)
                {
                    float upper = Sdf.Ellipsoid(p - new Vector3(0f, 0.09f, 0.32f), new Vector3(0.36f, 0.09f, 0.34f));
                    float lower = Sdf.Ellipsoid(p - new Vector3(0f, 0.09f, -0.18f), new Vector3(0.46f, 0.09f, 0.44f));
                    float d = Sdf.SMin(upper, lower, 0.12f);
                    return Sdf.SMax(d, Mathf.Abs(p.y - 0.09f) - 0.075f, 0.03f);
                }
                Color top = H("#F2A44A"), side = H("#8E4A22"), dark = H("#3A2416");
                var m = SdfMesher.Build(Body, new Bounds(new Vector3(0f, 0.09f, 0.05f), new Vector3(1.0f, 0.24f, 1.4f)), 0.03f, (p, n) =>
                {
                    if (n.y < 0.6f) return side;
                    float hole = new Vector2(p.x, p.z - 0.14f).magnitude;
                    if (hole < 0.12f) return dark;
                    if (hole < 0.15f) return H("#C9752E");
                    if (Mathf.Abs(p.z + 0.32f) < 0.035f && Mathf.Abs(p.x) < 0.17f) return dark;
                    return top;
                }, "GuitarBody");
                var mb = new MeshBuilder();
                mb.RoundBox(new Vector3(0f, 0.12f, 0.98f), new Vector3(0.13f, 0.06f, 0.9f), 0.02f, H("#5A321C"), 2, (p, n) =>
                    n.y > 0.5f && Mathf.Repeat(p.z * 8f, 1f) < 0.08f ? H("#D9C28F") : H("#5A321C"));
                mb.RoundBox(new Vector3(0f, 0.12f, 1.52f), new Vector3(0.2f, 0.06f, 0.26f), 0.04f, dark, 2);
                for (int i = 0; i < 6; i++)
                {
                    float x = -0.05f + i * 0.02f;
                    mb.Tube(new List<Vector3> { new Vector3(x * 1.4f, 0.175f, -0.31f), new Vector3(x, 0.16f, 1.42f) }, 0.004f, 0.004f, H("#E8E4DA"), 4, false);
                }
                for (int s = -1; s <= 1; s += 2)
                    for (int k = 0; k < 3; k++)
                        mb.Ellipsoid(new Vector3(s * 0.13f, 0.13f, 1.44f + k * 0.07f), new Vector3(0.03f, 0.025f, 0.02f), H("#E8C468"), 8, 6);
                var neck = mb.ToMesh("GuitarNeck");
                return Combine("Guitar", m, neck);
            });
        }

        public static Mesh Armchair()
        {
            return Cached("armchair", () =>
            {
                var mb = new MeshBuilder();
                Color c = Palette.Armchair, d = Palette.ArmchairDark;
                mb.RoundBox(new Vector3(0f, 0.22f, 0f), new Vector3(1.9f, 0.44f, 1.7f), 0.12f, d, 3);
                mb.RoundBox(new Vector3(0f, 0.52f, -0.08f), new Vector3(1.24f, 0.22f, 1.3f), 0.1f, c, 3);
                mb.RoundBox(new Vector3(0f, 0.95f, 0.72f), new Vector3(1.9f, 1.1f, 0.38f), 0.16f, c, 3);
                for (int s = -1; s <= 1; s += 2)
                    mb.RoundBox(new Vector3(s * 0.8f, 0.72f, -0.05f), new Vector3(0.36f, 0.62f, 1.62f), 0.15f, c, 3);
                mb.RoundBox(new Vector3(0.25f, 0.7f, 0.05f), new Vector3(0.62f, 0.16f, 0.5f), 0.08f, Palette.Accent, 3, (p, n) =>
                    Mathf.Abs(p.x) < 0.03f || Mathf.Abs(p.z) < 0.03f ? H("#E3A21F") : Palette.Accent);
                return mb.ToMesh("Armchair");
            });
        }

        public static Mesh SideTable()
        {
            return Cached("sidetable", () =>
            {
                var mb = new MeshBuilder();
                var top = new[] { new Vector2(0f, 0.58f), new Vector2(0.56f, 0.58f), new Vector2(0.58f, 0.6f), new Vector2(0.58f, 0.64f), new Vector2(0.56f, 0.66f), new Vector2(0f, 0.66f) };
                mb.Lathe(Vector3.zero, top, new[] { Palette.WoodDark, Palette.WoodDark, Palette.Wood, Palette.WoodLight, Palette.WoodLight, Palette.WoodLight }, 32);
                var leg = new[] { new Vector2(0f, 0f), new Vector2(0.3f, 0f), new Vector2(0.3f, 0.04f), new Vector2(0.06f, 0.08f), new Vector2(0.05f, 0.58f), new Vector2(0f, 0.58f) };
                mb.Lathe(Vector3.zero, leg, new[] { Palette.WoodDark, Palette.WoodDark, Palette.Wood, Palette.Wood, Palette.Wood, Palette.Wood }, 20);
                var books = PropFactory.Books(2);
                var mug = PropFactory.Mug();
                var plant = Succulent(1);
                var a = mb.ToMesh("TableBase");
                return Combine("SideTable", a, Xf(books, new Vector3(-0.18f, 0.66f, -0.1f), 25f, 0.8f), Xf(mug, new Vector3(0.22f, 0.66f, 0.2f), 40f, 1f), Xf(plant, new Vector3(0.12f, 0.66f, -0.28f), 0f, 0.8f));
            });
        }

        public static Mesh CatBed()
        {
            return Cached("catbed", () =>
            {
                var mb = new MeshBuilder();
                Color rim = H("#FF8FB1"), rimD = H("#E66D95"), inner = H("#FFE3EC");
                var prof = new[] { new Vector2(0.0f, 0.03f), new Vector2(0.48f, 0.03f), new Vector2(0.56f, 0.06f), new Vector2(0.66f, 0.04f), new Vector2(0.78f, 0.12f), new Vector2(0.8f, 0.24f), new Vector2(0.72f, 0.32f), new Vector2(0.6f, 0.26f), new Vector2(0.56f, 0.12f), new Vector2(0.0f, 0.12f) };
                mb.Lathe(Vector3.zero, prof, new[] { rimD, rimD, rimD, rimD, rim, rim, rim, rim, inner, inner }, 32);
                mb.Ellipsoid(new Vector3(0f, 0.14f, 0f), new Vector3(0.54f, 0.06f, 0.54f), inner, 24, 8, null, (p, n) =>
                    new Vector2(p.x, p.z).magnitude < 0.06f ? H("#F5B8CA") : inner);
                return mb.ToMesh("CatBed");
            });
        }

        public static Mesh Pouf()
        {
            return Cached("pouf", () =>
            {
                var mb = new MeshBuilder();
                Color c = H("#FFB938"), d = H("#E39418");
                mb.Ellipsoid(new Vector3(0f, 0.2f, 0f), new Vector3(0.48f, 0.22f, 0.48f), c, 28, 14, null, (p, n) =>
                {
                    float a = Mathf.Atan2(p.z, p.x);
                    return Mathf.Abs(Mathf.Sin(a * 4f)) < 0.08f && n.y > 0.2f ? d : c;
                });
                mb.Ellipsoid(new Vector3(0f, 0.415f, 0f), new Vector3(0.05f, 0.025f, 0.05f), d, 10, 6);
                return mb.ToMesh("Pouf");
            });
        }

        public static Mesh ToyMouse()
        {
            return Cached("mouse", () =>
            {
                var mb = new MeshBuilder();
                Color g = H("#A9A3B4"), pink = H("#F59AB0");
                mb.Ellipsoid(new Vector3(0f, 0.07f, 0f), new Vector3(0.1f, 0.075f, 0.16f), g, 14, 10);
                for (int s = -1; s <= 1; s += 2)
                    mb.Ellipsoid(new Vector3(s * 0.065f, 0.13f, 0.1f), new Vector3(0.045f, 0.045f, 0.015f), pink, 10, 6);
                mb.Ellipsoid(new Vector3(0f, 0.08f, 0.16f), Vector3.one * 0.018f, pink, 8, 6);
                var tail = new List<Vector3>();
                for (int i = 0; i <= 10; i++) { float t = i / 10f; tail.Add(new Vector3(Mathf.Sin(t * 5f) * 0.07f, 0.03f, -0.15f - t * 0.3f)); }
                mb.Tube(tail, 0.012f, 0.008f, pink, 5, true);
                return mb.ToMesh("ToyMouse");
            });
        }

        public static Mesh FloorLamp(bool on)
        {
            return Cached("floorlamp" + on, () =>
            {
                var mb = new MeshBuilder();
                var b = new[] { new Vector2(0f, 0f), new Vector2(0.32f, 0f), new Vector2(0.32f, 0.04f), new Vector2(0.05f, 0.07f), new Vector2(0.04f, 1.6f), new Vector2(0f, 1.6f) };
                mb.Lathe(Vector3.zero, b, new[] { Palette.Ink, Palette.Ink, Palette.InkSoft, Palette.Brass, Palette.Brass, Palette.Brass }, 20);
                Color sc = on ? H("#FFF2CF") : H("#F7E0B5");
                var shade = new[] { new Vector2(0.5f, 1.45f), new Vector2(0.52f, 1.47f), new Vector2(0.3f, 1.85f), new Vector2(0.28f, 1.87f), new Vector2(0f, 1.87f) };
                mb.Lathe(Vector3.zero, shade, new[] { sc, sc, sc, sc, sc }, 28);
                return mb.ToMesh("FloorLamp");
            });
        }

        // ------------------------------------------------------------------ beach
        public static Mesh BeachBall()
        {
            return Cached("ball", () =>
            {
                var mb = new MeshBuilder();
                Color[] seg = { H("#FFFFFF"), H("#FFC83D"), H("#FFFFFF"), H("#3D8BEA"), H("#FFFFFF"), H("#E8473F") };
                mb.Ellipsoid(new Vector3(0f, 0.36f, 0f), Vector3.one * 0.36f, Color.white, 32, 20, Quaternion.Euler(20f, 30f, 10f), (p, n) =>
                {
                    if (Mathf.Abs(n.y) > 0.93f) return H("#FFFFFF");
                    float a = Mathf.Atan2(p.z, p.x) / (Mathf.PI * 2f) + 0.5f;
                    return seg[Mathf.Clamp(Mathf.FloorToInt(a * 6f), 0, 5)];
                });
                return mb.ToMesh("BeachBall");
            });
        }

        public static Mesh Starfish(int variant)
        {
            return Cached("starfish" + variant, () =>
            {
                Color[] cols = { H("#E8473F"), H("#FF8A3D"), H("#3D9BEA") };
                Color c = cols[variant % cols.Length];
                Color dot = Color.Lerp(c, Color.white, 0.45f);
                float F(Vector3 p)
                {
                    float d = 1e3f;
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f * Mathf.Deg2Rad;
                        Vector3 tip = new Vector3(Mathf.Sin(a) * 0.36f, 0.03f, Mathf.Cos(a) * 0.36f);
                        d = Sdf.SMin(d, Sdf.Taper(p, new Vector3(0f, 0.05f, 0f), tip, 0.1f, 0.035f), 0.06f);
                    }
                    return Sdf.SMax(d, -p.y, 0.02f);
                }
                return SdfMesher.Build(F, new Bounds(new Vector3(0f, 0.05f, 0f), new Vector3(0.9f, 0.2f, 0.9f)), 0.025f, (p, n) =>
                {
                    float spots = Mathf.Sin(p.x * 60f) * Mathf.Sin(p.z * 60f);
                    return spots > 0.8f && n.y > 0.5f ? dot : c;
                }, "Starfish");
            });
        }

        public static Mesh Shell(int variant)
        {
            return Cached("shell" + variant, () =>
            {
                Color c = variant % 2 == 0 ? H("#FFC9B8") : H("#FFE2A8");
                Color d = variant % 2 == 0 ? H("#F59A8A") : H("#F2B860");
                var mb = new MeshBuilder();
                const int R = 8, A = 24;
                int b0 = mb.Count;
                for (int i = 0; i <= R; i++)
                    for (int j = 0; j <= A; j++)
                    {
                        float r = 0.04f + 0.24f * i / R;
                        float a = Mathf.Lerp(-75f, 75f, (float)j / A) * Mathf.Deg2Rad;
                        float ridge = Mathf.Abs(Mathf.Sin(j * Mathf.PI / 3f));
                        float y = 0.08f * (1f - (float)i / R * 0.7f) + ridge * 0.015f * i / R;
                        var p = new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r - 0.1f);
                        mb.Vert(p, Vector3.up, ridge > 0.85f ? d : c, Vector2.zero);
                    }
                for (int i = 0; i < R; i++)
                    for (int j = 0; j < A; j++)
                    {
                        int a = b0 + i * (A + 1) + j;
                        mb.Quad(a, a + 1, a + A + 2, a + A + 1, Vector3.up);
                    }
                mb.Ellipsoid(new Vector3(0f, 0.04f, -0.1f), new Vector3(0.07f, 0.04f, 0.05f), d, 10, 6);
                var m = mb.ToMesh("Shell");
                m.RecalculateNormals();
                return m;
            });
        }

        public static Mesh Crab()
        {
            return Cached("crab", () =>
            {
                var mb = new MeshBuilder();
                Color red = H("#E8402E"), dark = H("#B52B1E");
                mb.Ellipsoid(new Vector3(0f, 0.12f, 0f), new Vector3(0.26f, 0.11f, 0.19f), red, 20, 12, null, (p, n) => n.y < 0.2f ? dark : red);
                for (int s = -1; s <= 1; s += 2)
                {
                    mb.Tube(new List<Vector3> { new Vector3(s * 0.06f, 0.18f, 0.12f), new Vector3(s * 0.08f, 0.28f, 0.16f) }, 0.018f, 0.015f, red, 6, false);
                    mb.Ellipsoid(new Vector3(s * 0.08f, 0.3f, 0.165f), Vector3.one * 0.045f, Color.white, 10, 8);
                    mb.Ellipsoid(new Vector3(s * 0.08f, 0.33f, 0.185f), Vector3.one * 0.024f, Palette.Ink, 8, 6);
                    // claws
                    mb.Tube(new List<Vector3> { new Vector3(s * 0.2f, 0.12f, 0.1f), new Vector3(s * 0.3f, 0.12f, 0.2f), new Vector3(s * 0.32f, 0.12f, 0.3f) }, 0.035f, 0.03f, red, 8, true);
                    mb.Ellipsoid(new Vector3(s * 0.33f, 0.13f, 0.36f), new Vector3(0.09f, 0.06f, 0.11f), red, 14, 10, Quaternion.Euler(0f, s * 20f, 0f));
                    for (int k = 0; k < 3; k++)
                    {
                        float z = -0.06f - k * 0.07f;
                        mb.Tube(new List<Vector3> { new Vector3(s * 0.22f, 0.1f, z), new Vector3(s * 0.38f, 0.14f, z - 0.02f), new Vector3(s * 0.46f, 0.02f, z - 0.05f) }, 0.022f, 0.014f, dark, 6, true);
                    }
                }
                return mb.ToMesh("Crab");
            });
        }

        public static Mesh SandCastle()
        {
            return Cached("castle", () =>
            {
                var mb = new MeshBuilder();
                Color s = H("#E8B46A"), sd = H("#D49A4E");
                Vector3[] towers = { new Vector3(-0.55f, 0f, -0.45f), new Vector3(0.55f, 0f, -0.45f), new Vector3(-0.55f, 0f, 0.45f), new Vector3(0.55f, 0f, 0.45f) };
                foreach (var t in towers)
                {
                    var prof = new[] { new Vector2(0f, 0f), new Vector2(0.26f, 0f), new Vector2(0.23f, 0.55f), new Vector2(0.26f, 0.58f), new Vector2(0.26f, 0.66f), new Vector2(0f, 0.66f) };
                    mb.Lathe(t, prof, new[] { sd, sd, s, s, s, s }, 18);
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * 60f * Mathf.Deg2Rad;
                        mb.RoundBox(t + new Vector3(Mathf.Cos(a) * 0.2f, 0.72f, Mathf.Sin(a) * 0.2f), new Vector3(0.09f, 0.12f, 0.09f), 0.02f, s, 1);
                    }
                }
                mb.RoundBox(new Vector3(0f, 0.22f, -0.45f), new Vector3(1.1f, 0.44f, 0.22f), 0.05f, s, 2);
                mb.RoundBox(new Vector3(0f, 0.22f, 0.45f), new Vector3(1.1f, 0.44f, 0.22f), 0.05f, s, 2);
                mb.RoundBox(new Vector3(-0.55f, 0.22f, 0f), new Vector3(0.22f, 0.44f, 0.9f), 0.05f, s, 2);
                mb.RoundBox(new Vector3(0.55f, 0.22f, 0f), new Vector3(0.22f, 0.44f, 0.9f), 0.05f, s, 2);
                var keep = new[] { new Vector2(0f, 0f), new Vector2(0.34f, 0f), new Vector2(0.3f, 0.8f), new Vector2(0.34f, 0.84f), new Vector2(0.34f, 0.9f), new Vector2(0f, 0.9f) };
                mb.Lathe(Vector3.zero, keep, new[] { sd, sd, s, s, s, s }, 20);
                mb.Tube(new List<Vector3> { new Vector3(0f, 0.9f, 0f), new Vector3(0f, 1.25f, 0f) }, 0.012f, 0.012f, H("#F4EEE4"), 5, false);
                int a0 = mb.Vert(new Vector3(0f, 1.24f, 0f), Vector3.right, Palette.Coral, Vector2.zero);
                int a1 = mb.Vert(new Vector3(0f, 1.1f, 0f), Vector3.right, Palette.Coral, Vector2.zero);
                int a2 = mb.Vert(new Vector3(0.2f, 1.17f, 0.03f), Vector3.right, Palette.Coral, Vector2.zero);
                mb.Tri(a0, a1, a2); mb.Tri(a0, a2, a1);
                return mb.ToMesh("SandCastle");
            });
        }

        public static Mesh DeckChair()
        {
            return Cached("deckchair", () =>
            {
                var mb = new MeshBuilder();
                Color w = H("#B8693A"), wl = H("#D88A4F");
                for (int s = -1; s <= 1; s += 2)
                {
                    mb.Xf = Matrix4x4.TRS(new Vector3(s * 0.5f, 0.35f, 0f), Quaternion.Euler(-14f, 0f, 0f), Vector3.one);
                    mb.RoundBox(Vector3.zero, new Vector3(0.1f, 0.1f, 1.7f), 0.03f, w, 2);
                }
                for (int i = 0; i < 7; i++)
                {
                    float z = -0.75f + i * 0.25f;
                    mb.Xf = Matrix4x4.TRS(new Vector3(0f, 0.43f + z * 0.25f, z), Quaternion.Euler(-14f, 0f, 0f), Vector3.one);
                    mb.RoundBox(Vector3.zero, new Vector3(1.05f, 0.06f, 0.18f), 0.03f, wl, 2);
                }
                mb.Xf = Matrix4x4.identity;
                for (int s = -1; s <= 1; s += 2)
                {
                    mb.RoundBox(new Vector3(s * 0.5f, 0.18f, -0.7f), new Vector3(0.08f, 0.36f, 0.08f), 0.02f, w, 1);
                    mb.RoundBox(new Vector3(s * 0.5f, 0.3f, 0.65f), new Vector3(0.08f, 0.6f, 0.08f), 0.02f, w, 1);
                }
                return mb.ToMesh("DeckChair");
            });
        }

        public static Mesh Surfboard()
        {
            return Cached("surf", () =>
            {
                float F(Vector3 p)
                {
                    float z = p.z / 1.35f;
                    float w = 0.36f * Mathf.Sqrt(Mathf.Max(0f, 1f - z * z)) * (z > 0 ? 1f - z * 0.25f : 1f);
                    float d2 = Mathf.Abs(p.x) - w;
                    float dz = Mathf.Abs(p.z) - 1.35f;
                    float d = Mathf.Max(d2, dz);
                    return Sdf.SMax(d, Mathf.Abs(p.y - 0.05f) - 0.035f, 0.03f);
                }
                Color baseC = H("#FF8A3D"), stripe = H("#3FC1B0"), light = H("#FFF1D6");
                return SdfMesher.Build(F, new Bounds(new Vector3(0f, 0.05f, 0f), new Vector3(0.9f, 0.16f, 2.9f)), 0.03f, (p, n) =>
                {
                    if (n.y < 0.4f) return light;
                    if (Mathf.Abs(p.x) < 0.04f) return light;
                    float band = Mathf.Abs(p.z + 0.3f);
                    if (band < 0.12f) return stripe;
                    if (band < 0.17f) return light;
                    return p.z > 0.55f ? H("#FFC83D") : baseC;
                }, "Surfboard");
            });
        }

        public static Mesh Bucket()
        {
            return Cached("bucket", () =>
            {
                var mb = new MeshBuilder();
                Color c = H("#3D8BEA"), d = H("#2A6FC9");
                var prof = new[] { new Vector2(0f, 0f), new Vector2(0.22f, 0f), new Vector2(0.3f, 0.4f), new Vector2(0.32f, 0.42f), new Vector2(0.28f, 0.42f), new Vector2(0.22f, 0.08f), new Vector2(0f, 0.08f) };
                mb.Lathe(Vector3.zero, prof, new[] { d, d, c, c, d, H("#F1BE74"), H("#F1BE74") }, 24);
                var handle = new List<Vector3>();
                for (int i = 0; i <= 12; i++) { float a = Mathf.Lerp(0f, Mathf.PI, i / 12f); handle.Add(new Vector3(Mathf.Cos(a) * 0.3f, 0.42f + Mathf.Sin(a) * 0.05f, Mathf.Sin(a) * 0.22f)); }
                mb.Tube(handle, 0.014f, 0.014f, H("#FFC83D"), 6, true);
                mb.RoundBox(new Vector3(0.55f, 0.04f, 0.1f), new Vector3(0.06f, 0.05f, 0.5f), 0.02f, H("#FFC83D"), 1);
                mb.RoundBox(new Vector3(0.55f, 0.03f, -0.25f), new Vector3(0.22f, 0.03f, 0.24f), 0.03f, H("#E8473F"), 2);
                return mb.ToMesh("Bucket");
            });
        }

        // a drooping palm frond: stalk with leaflets (local +z along the frond)
        public static Mesh PalmFrond()
        {
            return Cached("frond", () =>
            {
                var mb = new MeshBuilder();
                var stalk = new List<Vector3>();
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f;
                    stalk.Add(new Vector3(0f, -t * t * 0.9f, t * 2.6f));
                }
                mb.Tube(stalk, 0.05f, 0.02f, H("#3E8F2E"), 6, false);
                for (int i = 2; i <= 12; i++)
                {
                    float t = i / 12f;
                    Vector3 c = stalk[i];
                    float len = Mathf.Lerp(0.75f, 0.35f, t);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Quaternion q = Quaternion.Euler(18f, s * 62f, s * 8f);
                        Vector3 mid = c + q * new Vector3(0f, 0f, len * 0.5f);
                        Color lc = (i % 2 == 0) ? Palette.Leaf : Palette.LeafLight;
                        mb.Ellipsoid(mid, new Vector3(0.085f, 0.012f, len * 0.5f), lc, 10, 6, q, (p, n) => Mathf.Abs(p.x) < 0.012f ? Palette.LeafDark : lc);
                    }
                }
                return mb.ToMesh("PalmFrond");
            });
        }

        // ------------------------------------------------------------------ helpers
        static Mesh Xf(Mesh src, Vector3 pos, float yaw, float scale)
        {
            var m = Object.Instantiate(src);
            var v = m.vertices; var n = m.normals;
            var mtx = Matrix4x4.TRS(pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale);
            for (int i = 0; i < v.Length; i++) { v[i] = mtx.MultiplyPoint3x4(v[i]); if (n.Length == v.Length) n[i] = mtx.MultiplyVector(n[i]).normalized; }
            m.vertices = v;
            if (n.Length == v.Length) m.normals = n;
            m.RecalculateBounds();
            return m;
        }

        static Mesh Combine(string name, params Mesh[] meshes)
        {
            var ci = new CombineInstance[meshes.Length];
            for (int i = 0; i < meshes.Length; i++) ci[i] = new CombineInstance { mesh = meshes[i], transform = Matrix4x4.identity };
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.CombineMeshes(ci, true, false);
            m.RecalculateBounds();
            return m;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // Procedural props: book stacks, teapots, yarn balls, socks, slippers, pillows, plants, lamps.
    public static class PropFactory
    {
        static readonly Dictionary<string, Mesh> _cache = new Dictionary<string, Mesh>();

        static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (_cache.TryGetValue(key, out var m) && m != null) return m;
            m = make();
            _cache[key] = m;
            return m;
        }

        public static GameObject Spawn(string name, Mesh mesh, Material mat, Transform parent, Vector3 pos, float yaw = 0f, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static Mesh Books(int variant)
        {
            return Cached("books" + variant, () =>
            {
                var mb = new MeshBuilder();
                var rnd = new System.Random(variant * 7 + 3);
                float y = 0f;
                int n = 2 + variant % 2;
                for (int i = 0; i < n; i++)
                {
                    float w = 0.66f - i * 0.05f + (float)rnd.NextDouble() * 0.06f, d = 0.5f - i * 0.03f, h = 0.12f + (float)rnd.NextDouble() * 0.04f;
                    Color cover = Palette.Books[(variant + i * 2) % Palette.Books.Length];
                    mb.Xf = Matrix4x4.TRS(new Vector3(0f, y + h * 0.5f, 0f), Quaternion.Euler(0f, (float)(rnd.NextDouble() * 24 - 12), 0f), Vector3.one);
                    mb.RoundBox(Vector3.zero, new Vector3(w, h, d), 0.025f, cover, 2, (p, nrm) =>
                    {
                        // pages visible on three sides, cover on top/bottom and spine side
                        if (Mathf.Abs(nrm.y) < 0.6f && nrm.x < 0.6f && Mathf.Abs(p.y) < h * 0.36f)
                            return Mathf.Repeat(p.y * 90f, 1f) < 0.5f ? Palette.Paper : Palette.LinenShade;
                        return cover;
                    });
                    y += h;
                    if (i < n - 1) continue;
                    // the top cover carries a cream label with a paw on it
                    mb.Ellipsoid(new Vector3(0f, h * 0.5f, 0f), new Vector3(0.15f, 0.012f, 0.15f), Palette.Paper, 20, 6);
                    Color pawC = Palette.Hex("#8A5A3C");
                    mb.Ellipsoid(new Vector3(0f, h * 0.5f + 0.01f, -0.03f), new Vector3(0.056f, 0.012f, 0.045f), pawC, 14, 6);
                    for (int k = 0; k < 4; k++)
                        mb.Ellipsoid(new Vector3(-0.069f + k * 0.046f, h * 0.5f + 0.01f, 0.03f + (k == 1 || k == 2 ? 0.028f : 0f)), new Vector3(0.02f, 0.012f, 0.026f), pawC, 10, 5);
                }
                mb.Xf = Matrix4x4.identity;
                return mb.ToMesh("Books");
            });
        }

        public static Mesh Teapot()
        {
            return Cached("teapot", () =>
            {
                var mb = new MeshBuilder();
                var prof = new[]
                {
                    new Vector2(0.0f, 0.0f), new Vector2(0.17f, 0.0f), new Vector2(0.24f, 0.05f), new Vector2(0.29f, 0.15f),
                    new Vector2(0.28f, 0.26f), new Vector2(0.21f, 0.34f), new Vector2(0.12f, 0.37f), new Vector2(0.12f, 0.39f),
                    new Vector2(0.08f, 0.42f), new Vector2(0.0f, 0.43f)
                };
                var cols = new Color[prof.Length];
                for (int i = 0; i < cols.Length; i++) cols[i] = i >= 6 ? Palette.TeapotDark : Palette.Teapot;
                mb.Lathe(Vector3.zero, prof, cols, 28);
                mb.Ellipsoid(new Vector3(0f, 0.45f, 0f), new Vector3(0.05f, 0.04f, 0.05f), Palette.Brass, 10, 6);
                var spout = new List<Vector3> { new Vector3(0.24f, 0.14f, 0f), new Vector3(0.34f, 0.2f, 0f), new Vector3(0.4f, 0.3f, 0f), new Vector3(0.44f, 0.34f, 0f) };
                mb.Tube(spout, 0.06f, 0.03f, Palette.Teapot, 10, true);
                var handle = new List<Vector3>();
                for (int i = 0; i <= 10; i++)
                {
                    float a = Mathf.Lerp(-1.3f, 1.3f, i / 10f);
                    handle.Add(new Vector3(-0.26f - Mathf.Cos(a) * 0.13f, 0.19f + Mathf.Sin(a) * 0.11f, 0f));
                }
                mb.Tube(handle, 0.03f, 0.03f, Palette.TeapotDark, 8, true);
                // white dots
                return mb.ToMesh("Teapot");
            });
        }

        public static Mesh Yarn(Color main, Color dark)
        {
            return Cached("yarn" + main, () =>
            {
                var mb = new MeshBuilder();
                mb.Ellipsoid(new Vector3(0f, 0.3f, 0f), new Vector3(0.31f, 0.29f, 0.31f), main, 24, 16, null, (p, n) =>
                {
                    float a = Mathf.Abs(Mathf.Sin((p.x * 0.8f + p.y * 0.6f) * 34f));
                    float b = Mathf.Abs(Mathf.Sin((p.z * 0.9f - p.y * 0.4f) * 30f));
                    float band = (p.x + p.z) > 0 ? a : b;
                    return band > 0.75f ? dark : main;
                });
                var strand = new List<Vector3>();
                for (int i = 0; i <= 14; i++)
                {
                    float t = i / 14f;
                    strand.Add(new Vector3(0.22f + t * 0.35f, Mathf.Lerp(0.08f, 0.03f, t), -0.18f + Mathf.Sin(t * 6f) * 0.12f));
                }
                mb.Tube(strand, 0.025f, 0.022f, main, 6, true);
                var n1 = new List<Vector3> { new Vector3(-0.42f, 0.45f, -0.2f), new Vector3(0.38f, 0.32f, 0.22f) };
                mb.Tube(n1, 0.022f, 0.022f, Palette.WoodLight, 6, true);
                var n2 = new List<Vector3> { new Vector3(-0.38f, 0.32f, 0.25f), new Vector3(0.42f, 0.46f, -0.15f) };
                mb.Tube(n2, 0.022f, 0.022f, Palette.WoodLight, 6, true);
                mb.Ellipsoid(new Vector3(-0.42f, 0.45f, -0.2f), Vector3.one * 0.04f, Palette.Accent, 8, 6);
                mb.Ellipsoid(new Vector3(-0.38f, 0.32f, 0.25f), Vector3.one * 0.04f, Palette.Accent, 8, 6);
                return mb.ToMesh("Yarn");
            });
        }

        public static Mesh Clutter(int variant)
        {
            variant = ((variant % 4) + 4) % 4;
            return Cached("clutter" + variant, () =>
            {
                var mb = new MeshBuilder();
                // left-behind socks, lying flat: cream, with a cuff, heel, toe and stripes in one strong colour (cream
                // stands out on every mat), so what has to be tidied up is a sock at a glance
                Color[] strong = { Palette.Hex("#E8463C"), Palette.Hex("#2F7BE0"), Palette.Hex("#8B55DB"), Palette.Hex("#C2347E") };
                Color c0 = Palette.Hex("#FFF6E6"), c1 = strong[variant], dark = UiKit.Shade(c1, -0.55f);
                float F(Vector3 p)
                {
                    float leg = Sdf.Taper(p, new Vector3(-0.17f, 0.1f, 0.34f), new Vector3(-0.14f, 0.1f, -0.1f), 0.125f, 0.13f);
                    float foot = Sdf.Taper(p, new Vector3(-0.12f, 0.1f, -0.17f), new Vector3(0.24f, 0.1f, -0.25f), 0.135f, 0.12f);
                    float d = Sdf.SMin(leg, foot, 0.06f);
                    d = Sdf.SMax(d, p.z - 0.4f, 0.02f);                                             // the open end
                    d = Mathf.Min(d, Sdf.RoundBox(p - new Vector3(-0.17f, 0.1f, 0.35f), new Vector3(0.15f, 0.12f, 0.055f), 0.05f));  // the turned cuff
                    d = Sdf.SMax(d, -Sdf.Ellipsoid(p - new Vector3(-0.17f, 0.1f, 0.42f), new Vector3(0.1f, 0.075f, 0.05f)), 0.01f);
                    return Sdf.SMax(d, 0.012f - p.y, 0.02f);
                }
                return SdfMesher.Build(F, new Bounds(new Vector3(0.02f, 0.12f, 0.02f), new Vector3(0.84f, 0.32f, 0.92f)), 0.02f, (p, n) =>
                {
                    if (p.z > 0.375f && Mathf.Abs(p.x + 0.17f) < 0.095f && Mathf.Abs(p.y - 0.1f) < 0.07f) return dark;
                    if (p.z > 0.285f) return c1;
                    if (p.x > 0.2f) return c1;                                                      // toe
                    if ((new Vector2(p.x + 0.2f, p.z + 0.24f)).magnitude < 0.13f) return c1;        // heel
                    float along = p.z > -0.05f && p.x < 0f ? p.z : p.x + 0.01f;
                    return Mathf.Repeat(along * 8.4f + 0.1f, 1f) < 0.42f ? c1 : c0;
                }, "Sock" + variant);
            });
        }

        public static Mesh Pillow(int cells, Color main, Color stripe)
        {
            return Cached("pillow" + cells + main, () =>
            {
                float hw = cells * 0.5f - 0.07f, hd = 0.4f;
                float F(Vector3 p)
                {
                    float puff = Mathf.Clamp01(1f - (p.x / hw) * (p.x / hw)) * Mathf.Clamp01(1f - (p.z / hd) * (p.z / hd));
                    return Sdf.RoundBox(p - new Vector3(0, 0.06f, 0), new Vector3(hw, 0.045f, hd), 0.045f) - puff * 0.05f;
                }
                var b = new Bounds(new Vector3(0, 0.07f, 0), new Vector3(hw * 2 + 0.1f, 0.3f, hd * 2 + 0.1f));
                return SdfMesher.Build(F, b, 0.035f, (p, n) => Mathf.Repeat(p.x * 4f, 1f) < 0.2f ? stripe : main, "Pillow" + cells);
            });
        }

        public static Mesh BigPillow(float width)
        {
            return Cached("bigpillow" + width.ToString("F2"), () =>
            {
                float hw = width * 0.5f, hd = 0.38f;
                float F(Vector3 p)
                {
                    float puff = Mathf.Clamp01(1f - (p.x / hw) * (p.x / hw)) * Mathf.Clamp01(1f - (p.z / hd) * (p.z / hd));
                    return Sdf.RoundBox(p - new Vector3(0, 0.12f, 0), new Vector3(hw, 0.08f, hd), 0.08f) - puff * 0.09f;
                }
                var b = new Bounds(new Vector3(0, 0.15f, 0), new Vector3(width + 0.2f, 0.5f, hd * 2 + 0.2f));
                return SdfMesher.Build(F, b, 0.045f, (p, n) =>
                {
                    float edge = Mathf.Max(Mathf.Abs(p.x) / hw, Mathf.Abs(p.z) / hd);
                    return edge > 0.93f ? Palette.Fabric[6] : Palette.Linen;
                }, "BigPillow");
            });
        }

        public static Mesh Plant(int variant)
        {
            return Cached("plant" + variant, () =>
            {
                var mb = new MeshBuilder();
                var pot = new[] { new Vector2(0f, 0f), new Vector2(0.24f, 0f), new Vector2(0.3f, 0.36f), new Vector2(0.34f, 0.4f), new Vector2(0.34f, 0.46f), new Vector2(0.29f, 0.46f), new Vector2(0.27f, 0.42f), new Vector2(0f, 0.42f) };
                mb.Lathe(Vector3.zero, pot, new[] { Palette.Pot, Palette.Pot, Palette.Pot, Palette.Pot, Palette.Pot, Palette.Pot, Palette.WoodDark, Palette.WoodDark }, 24);
                var rnd = new System.Random(variant + 11);
                int leaves = 7 + variant % 3;
                for (int i = 0; i < leaves; i++)
                {
                    float a = i * 360f / leaves + (float)rnd.NextDouble() * 20f;
                    float tilt = 35f + (float)rnd.NextDouble() * 25f;
                    float len = 0.42f + (float)rnd.NextDouble() * 0.2f;
                    Quaternion q = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(tilt, 0f, 0f);
                    Vector3 c = new Vector3(0f, 0.45f, 0f) + q * new Vector3(0f, len * 0.6f, 0f);
                    Color lc = i % 2 == 0 ? Palette.Leaf : Palette.LeafDark;
                    mb.Ellipsoid(c, new Vector3(0.11f, len * 0.55f, 0.035f), lc, 12, 10, q);
                }
                return mb.ToMesh("Plant");
            });
        }

        public static Mesh Lamp(bool on)
        {
            return Cached("lamp" + on, () =>
            {
                var mb = new MeshBuilder();
                var basep = new[] { new Vector2(0f, 0f), new Vector2(0.2f, 0f), new Vector2(0.21f, 0.04f), new Vector2(0.12f, 0.1f), new Vector2(0.15f, 0.28f), new Vector2(0.06f, 0.42f), new Vector2(0.04f, 0.6f), new Vector2(0f, 0.6f) };
                mb.Lathe(Vector3.zero, basep, new[] { Palette.Props, Palette.Props, Palette.PropsDark, Palette.Props, Palette.Props, Palette.Props, Palette.Brass, Palette.Brass }, 20);
                var shade = new[] { new Vector2(0.36f, 0.5f), new Vector2(0.38f, 0.52f), new Vector2(0.2f, 0.9f), new Vector2(0.18f, 0.92f) };
                Color sc = on ? Palette.Hex("#FFF3D6") : Palette.Fabric[2];
                mb.Lathe(Vector3.zero, shade, new[] { sc, sc, sc, sc }, 24);
                return mb.ToMesh("Lamp");
            });
        }

        public static Mesh Mug()
        {
            return Cached("mug", () =>
            {
                var mb = new MeshBuilder();
                var prof = new[] { new Vector2(0f, 0f), new Vector2(0.14f, 0f), new Vector2(0.15f, 0.02f), new Vector2(0.15f, 0.26f), new Vector2(0.13f, 0.26f), new Vector2(0.13f, 0.2f), new Vector2(0f, 0.2f) };
                mb.Lathe(Vector3.zero, prof, new[] { Palette.Fabric[3], Palette.Fabric[3], Palette.Fabric[3], Palette.Fabric[3], Palette.Fabric[3], Palette.WoodDark, Palette.WoodDark }, 20);
                var handle = new List<Vector3>();
                for (int i = 0; i <= 8; i++)
                {
                    float a = Mathf.Lerp(-1.2f, 1.2f, i / 8f);
                    handle.Add(new Vector3(0.15f + Mathf.Cos(a) * 0.08f, 0.13f + Mathf.Sin(a) * 0.07f, 0f));
                }
                mb.Tube(handle, 0.022f, 0.022f, Palette.Fabric[3], 6, true);
                return mb.ToMesh("Mug");
            });
        }
    }
}

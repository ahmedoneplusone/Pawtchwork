using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // v1.2 set dressing for every setting, all procedural and seen from above, y = 0 at floor level:
    // bedroom (bed frame, tufted headboard, pillows, nightstand, teddy), garden picnic (basket, fruit, cupcakes,
    // lemonade, daisies, bushes, sun hat), tatami room (low table with tea and dango, zabuton, bonsai, andon,
    // folding fan, blossom vase), cabin (stone fireplace, flames, logs, firewood, knitting basket, lantern) and
    // campsite (fire pit, tent, log seats, mushrooms, pines, marshmallow stick).
    public static partial class DecorFactory
    {
        // a convex polygon facing `outward`
        static void Face(MeshBuilder mb, Color c, Vector3 outward, params Vector3[] poly)
        {
            var idx = new int[poly.Length];
            for (int i = 0; i < poly.Length; i++) idx[i] = mb.Vert(poly[i], outward, c, Vector2.zero);
            for (int i = 1; i + 1 < poly.Length; i++)
            {
                Vector3 nn = Vector3.Cross(poly[i] - poly[0], poly[i + 1] - poly[0]);
                if (Vector3.Dot(nn, outward) >= 0f) mb.Tri(idx[0], idx[i], idx[i + 1]);
                else mb.Tri(idx[0], idx[i + 1], idx[i]);
            }
        }

        // ------------------------------------------------------------------ bedroom
        // low wooden bed under the patchwork quilt: a frame plate and rounded side rails
        public static Mesh BedFrame(float w, float d)
        {
            return Cached("bedframe" + w.ToString("F2") + "x" + d.ToString("F2"), () =>
            {
                var mb = new MeshBuilder();
                Color wood = H("#D49561"), woodL = H("#E8B07A");
                mb.RoundBox(new Vector3(0f, 0.006f, 0.15f), new Vector3(w + 0.56f, 0.012f, d + 0.5f), 0.05f, wood, 1);
                for (int s = -1; s <= 1; s += 2)
                    mb.RoundBox(new Vector3(s * (w * 0.5f + 0.17f), 0.07f, 0.15f), new Vector3(0.16f, 0.14f, d + 0.5f), 0.06f, woodL, 2);
                mb.RoundBox(new Vector3(0f, 0.07f, -d * 0.5f - 0.17f), new Vector3(w + 0.5f, 0.14f, 0.16f), 0.06f, woodL, 2);
                return mb.ToMesh("BedFrame");
            });
        }

        public static Mesh Headboard(float w)
        {
            return Cached("headboard" + w.ToString("F2"), () =>
            {
                var mb = new MeshBuilder();
                Color wood = H("#C98552"), pad = H("#F7B9CB"), padD = H("#E996AE"), btn = H("#FFE3EC");
                mb.RoundBox(new Vector3(0f, 0.62f, 0f), new Vector3(w + 0.76f, 1.24f, 0.22f), 0.1f, wood, 3);
                mb.RoundBox(new Vector3(0f, 0.66f, -0.1f), new Vector3(w + 0.3f, 0.9f, 0.14f), 0.12f, pad, 3, (p, n) => n.y > 0.6f ? Color.Lerp(pad, Color.white, 0.2f) : pad);
                for (int i = 0; i < 5; i++)
                    for (int r = 0; r < 2; r++)
                    {
                        float x = (i - 2) * (w + 0.1f) / 5f + (r == 1 ? (w + 0.1f) / 10f : 0f);
                        if (r == 1 && i == 4) continue;
                        mb.Ellipsoid(new Vector3(x, 0.48f + r * 0.32f, -0.175f), new Vector3(0.035f, 0.035f, 0.02f), padD, 8, 6);
                    }
                mb.Ellipsoid(new Vector3(0f, 1.26f, 0f), new Vector3(0.12f, 0.06f, 0.08f), btn, 10, 6);
                return mb.ToMesh("Headboard");
            });
        }

        public static Mesh BedPillow(float width, int variant)
        {
            return Cached("bedpillow" + width.ToString("F2") + variant, () =>
            {
                var mb = new MeshBuilder();
                Color c = variant == 0 ? H("#FFFDF8") : H("#FFF1D9"), trim = variant == 0 ? H("#A8D8F0") : H("#FFC2D4");
                mb.RoundBox(new Vector3(0f, 0.16f, 0f), new Vector3(width, 0.24f, 0.56f), 0.12f, c, 4, (p, n) =>
                {
                    float e = Mathf.Min(width * 0.5f - Mathf.Abs(p.x), 0.28f - Mathf.Abs(p.z));
                    return e < 0.05f ? trim : (Mathf.Abs(p.z) < 0.02f && n.y > 0.5f ? Color.Lerp(c, trim, 0.25f) : c);
                });
                return mb.ToMesh("BedPillow");
            });
        }

        public static Mesh Nightstand(bool lampOn)
        {
            return Cached("nightstand" + lampOn, () =>
            {
                var mb = new MeshBuilder();
                Color wood = H("#F0BC86"), woodD = H("#D59C66"), knob = H("#F2C14E"), mint = H("#7FC8B8");
                mb.RoundBox(new Vector3(0f, 0.3f, 0f), new Vector3(0.8f, 0.6f, 0.64f), 0.07f, wood, 2, (p, n) => n.z < -0.5f && Mathf.Abs(p.y - 0.02f) < 0.015f ? woodD : wood);
                mb.Ellipsoid(new Vector3(0f, 0.16f, -0.33f), new Vector3(0.05f, 0.05f, 0.03f), knob, 10, 6);
                mb.Ellipsoid(new Vector3(0f, 0.44f, -0.33f), new Vector3(0.05f, 0.05f, 0.03f), knob, 10, 6);
                Vector3 lc = new Vector3(-0.17f, 0f, 0.1f);
                mb.Lathe(lc, new[] { new Vector2(0f, 0.6f), new Vector2(0.13f, 0.6f), new Vector2(0.12f, 0.64f), new Vector2(0.03f, 0.68f), new Vector2(0.025f, 0.9f), new Vector2(0f, 0.9f) },
                    new[] { mint, mint, mint, knob, knob, knob }, 18);
                Color shade = lampOn ? H("#FFF1C9") : H("#FFD3DF");
                mb.Lathe(lc, new[] { new Vector2(0.23f, 0.84f), new Vector2(0.24f, 0.85f), new Vector2(0.15f, 1.08f), new Vector2(0.14f, 1.09f), new Vector2(0f, 1.09f) },
                    new[] { shade, shade, shade, shade, shade }, 22);
                Vector3 cc = new Vector3(0.2f, 0f, -0.06f);
                Color pink = H("#FF8FA6");
                mb.Lathe(cc, new[] { new Vector2(0f, 0.6f), new Vector2(0.12f, 0.6f), new Vector2(0.13f, 0.62f), new Vector2(0.13f, 0.73f), new Vector2(0.11f, 0.75f), new Vector2(0f, 0.75f) },
                    new[] { pink, pink, pink, pink, Color.white, Color.white }, 18);
                mb.RoundBox(cc + new Vector3(0f, 0.755f, 0.035f), new Vector3(0.014f, 0.008f, 0.08f), 0.004f, Palette.Ink, 1);
                mb.RoundBox(cc + new Vector3(0.03f, 0.755f, 0f), new Vector3(0.07f, 0.008f, 0.014f), 0.004f, Palette.Ink, 1);
                for (int s = -1; s <= 1; s += 2) mb.Ellipsoid(cc + new Vector3(s * 0.09f, 0.78f, 0.08f), new Vector3(0.045f, 0.03f, 0.045f), knob, 10, 6);
                return mb.ToMesh("Nightstand");
            });
        }

        // a plush teddy napping on its back, like the cats
        public static Mesh Teddy()
        {
            return Cached("teddy", () =>
            {
                var mb = new MeshBuilder();
                mb.Xf = Matrix4x4.TRS(new Vector3(0f, 0.13f, 0f), Quaternion.Euler(65f, 0f, 0f), Vector3.one);
                Color fur = H("#D49A63"), furD = H("#B87D48"), muz = H("#F3D9B5"), bow = H("#FF7AA2");
                mb.Ellipsoid(new Vector3(0f, 0.2f, 0f), new Vector3(0.24f, 0.22f, 0.2f), fur, 18, 12);
                mb.Ellipsoid(new Vector3(0f, 0.2f, -0.11f), new Vector3(0.14f, 0.13f, 0.11f), muz, 14, 10);
                mb.Ellipsoid(new Vector3(0f, 0.5f, 0.02f), new Vector3(0.19f, 0.17f, 0.17f), fur, 18, 12);
                for (int s = -1; s <= 1; s += 2)
                {
                    mb.Ellipsoid(new Vector3(s * 0.14f, 0.64f, 0.04f), new Vector3(0.065f, 0.065f, 0.045f), furD, 10, 8);
                    mb.Ellipsoid(new Vector3(s * 0.23f, 0.25f, -0.05f), new Vector3(0.07f, 0.12f, 0.07f), fur, 12, 8, Quaternion.Euler(0f, 0f, s * 30f));
                    mb.Ellipsoid(new Vector3(s * 0.13f, 0.06f, -0.15f), new Vector3(0.08f, 0.07f, 0.11f), fur, 12, 8);
                    mb.Ellipsoid(new Vector3(s * 0.13f, 0.06f, -0.255f), new Vector3(0.05f, 0.05f, 0.02f), muz, 10, 6);
                    mb.Ellipsoid(new Vector3(s * 0.065f, 0.54f, -0.145f), new Vector3(0.022f, 0.026f, 0.015f), Palette.Ink, 8, 6);
                    mb.Ellipsoid(new Vector3(s * 0.06f, 0.36f, -0.12f), new Vector3(0.05f, 0.035f, 0.03f), bow, 10, 6);
                }
                mb.Ellipsoid(new Vector3(0f, 0.46f, -0.14f), new Vector3(0.075f, 0.06f, 0.05f), muz, 12, 8);
                mb.Ellipsoid(new Vector3(0f, 0.48f, -0.185f), new Vector3(0.025f, 0.018f, 0.015f), Palette.Ink, 8, 6);
                return mb.ToMesh("Teddy");
            });
        }

        public static Mesh RoundRug(float radius, Color inner, Color outer)
        {
            return Cached("roundrug" + radius.ToString("F2") + inner, () =>
            {
                var mb = new MeshBuilder();
                mb.Disc(new Vector3(0f, 0.004f, 0f), radius, inner, outer, 48);
                mb.Disc(new Vector3(0f, 0.006f, 0f), radius * 0.72f, Color.Lerp(inner, Color.white, 0.25f), inner, 48);
                for (int i = 0; i < 36; i++)
                {
                    float a = i * 10f * Mathf.Deg2Rad;
                    mb.Ellipsoid(new Vector3(Mathf.Cos(a) * radius, 0.01f, Mathf.Sin(a) * radius), new Vector3(0.09f, 0.02f, 0.09f), outer, 8, 4);
                }
                return mb.ToMesh("RoundRug");
            });
        }

        // ------------------------------------------------------------------ garden picnic
        public static Mesh PicnicBasket()
        {
            return Cached("basket", () =>
            {
                var mb = new MeshBuilder();
                Color wick = H("#D89B56"), wickD = H("#B87A3A"), cloth = H("#E2505C");
                mb.RoundBox(new Vector3(0f, 0.22f, 0f), new Vector3(0.95f, 0.44f, 0.62f), 0.08f, wick, 2, (p, n) =>
                {
                    float along = Mathf.Abs(n.x) > 0.5f ? p.z : p.x;
                    float row = Mathf.Repeat(p.y * 8f, 1f) < 0.5f ? 0.5f : 0f;
                    return Mathf.Repeat(along * 9f + row, 1f) < 0.5f ? wick : wickD;
                });
                mb.RoundBox(new Vector3(-0.24f, 0.47f, 0f), new Vector3(0.47f, 0.06f, 0.64f), 0.03f, wickD, 2);
                mb.RoundBox(new Vector3(0.24f, 0.47f, 0f), new Vector3(0.47f, 0.06f, 0.64f), 0.03f, wickD, 2);
                mb.RoundBox(new Vector3(0.28f, 0.49f, -0.3f), new Vector3(0.3f, 0.05f, 0.16f), 0.03f, cloth, 2, (p, n) =>
                    (Mathf.Repeat(p.x * 14f, 1f) < 0.5f) ^ (Mathf.Repeat(p.z * 14f, 1f) < 0.5f) ? cloth : Color.white);
                var hp = new List<Vector3>();
                for (int i = 0; i <= 12; i++) { float a = Mathf.PI * i / 12f; hp.Add(new Vector3(Mathf.Cos(a) * 0.36f, 0.5f + Mathf.Sin(a) * 0.3f, 0f)); }
                mb.Tube(hp, 0.035f, 0.035f, wickD, 6, true);
                return mb.ToMesh("PicnicBasket");
            });
        }

        public static Mesh Apple(bool green)
        {
            return Cached("apple" + green, () =>
            {
                var mb = new MeshBuilder();
                Color a = green ? H("#9BD35A") : H("#F0464F"), hi = green ? H("#C9EC8E") : H("#FF8086");
                mb.Ellipsoid(new Vector3(0f, 0.13f, 0f), new Vector3(0.15f, 0.13f, 0.15f), a, 16, 10, null, (p, n) => n.y > 0.55f && n.x < -0.05f ? hi : a);
                mb.Tube(new List<Vector3> { new Vector3(0f, 0.24f, 0f), new Vector3(0.01f, 0.31f, 0.02f) }, 0.012f, 0.01f, H("#6B4226"), 5, false);
                mb.Ellipsoid(new Vector3(0.05f, 0.29f, 0.03f), new Vector3(0.05f, 0.012f, 0.025f), Palette.Leaf, 8, 4, Quaternion.Euler(0f, -30f, 20f));
                return mb.ToMesh("Apple");
            });
        }

        public static Mesh Cupcake(int variant)
        {
            return Cached("cupcake" + variant, () =>
            {
                var mb = new MeshBuilder();
                Color cup = variant == 0 ? H("#7FC8F0") : H("#FFB3C7"), cupD = Color.Lerp(cup, Palette.Ink, 0.15f);
                Color frost = variant == 0 ? H("#FFE1EC") : H("#FFF3D2");
                mb.Lathe(Vector3.zero, new[] { new Vector2(0f, 0f), new Vector2(0.11f, 0f), new Vector2(0.15f, 0.14f), new Vector2(0f, 0.14f) }, new[] { cupD, cupD, cup, cup }, 16);
                mb.Ellipsoid(new Vector3(0f, 0.17f, 0f), new Vector3(0.16f, 0.07f, 0.16f), frost, 16, 8);
                mb.Ellipsoid(new Vector3(0f, 0.23f, 0f), new Vector3(0.11f, 0.06f, 0.11f), frost, 14, 8);
                mb.Ellipsoid(new Vector3(0f, 0.28f, 0f), new Vector3(0.06f, 0.05f, 0.06f), frost, 12, 6);
                mb.Ellipsoid(new Vector3(0f, 0.34f, 0f), new Vector3(0.045f, 0.045f, 0.045f), H("#E8303F"), 10, 8);
                var rnd = new System.Random(variant + 3);
                Color[] sp = { H("#FFD23F"), H("#5AA9FF"), H("#7BD389"), H("#FF7AA2") };
                for (int i = 0; i < 10; i++)
                {
                    float a = (float)rnd.NextDouble() * 6.28f, r = 0.05f + (float)rnd.NextDouble() * 0.09f;
                    mb.RoundBox(new Vector3(Mathf.Cos(a) * r, 0.235f - r * 0.35f, Mathf.Sin(a) * r), new Vector3(0.035f, 0.014f, 0.014f), 0.006f, sp[i % 4], 1);
                }
                return mb.ToMesh("Cupcake");
            });
        }

        public static Mesh Watermelon()
        {
            return Cached("melon", () =>
            {
                var mb = new MeshBuilder();
                var prof = new[] { new Vector2(0f, 0f), new Vector2(0.42f, 0f), new Vector2(0.45f, 0.05f), new Vector2(0.44f, 0.08f), new Vector2(0.4f, 0.1f), new Vector2(0.36f, 0.11f), new Vector2(0f, 0.11f) };
                Color rind = H("#3E9B4F"), rindL = H("#62BF68"), white = H("#F4F7E8"), red = H("#FF5F6D");
                mb.Lathe(Vector3.zero, prof, new[] { rind, rind, rindL, white, white, red, red }, 10, -35f, 70f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = s * 35f * Mathf.Deg2Rad;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 outward = new Vector3(-dir.z, 0f, dir.x) * -s;
                    Face(mb, red, outward, Vector3.zero, dir * 0.36f + Vector3.up * 0.11f, Vector3.up * 0.11f);
                    Face(mb, red, outward, Vector3.zero, dir * 0.42f, dir * 0.36f + Vector3.up * 0.11f);
                }
                for (int i = 0; i < 6; i++)
                {
                    float a = (-24f + i * 9.5f) * Mathf.Deg2Rad, r = 0.17f + (i % 2) * 0.09f;
                    mb.Ellipsoid(new Vector3(Mathf.Cos(a) * r, 0.112f, Mathf.Sin(a) * r), new Vector3(0.018f, 0.006f, 0.011f), Palette.Ink, 6, 4, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
                }
                return mb.ToMesh("Watermelon");
            });
        }

        public static Mesh Pitcher()
        {
            return Cached("pitcher", () =>
            {
                var mb = new MeshBuilder();
                Color glass = H("#E6F6FF"), lem = H("#FFE36E");
                mb.Lathe(Vector3.zero, new[] { new Vector2(0f, 0f), new Vector2(0.16f, 0f), new Vector2(0.18f, 0.05f), new Vector2(0.19f, 0.3f), new Vector2(0.17f, 0.42f), new Vector2(0.15f, 0.44f), new Vector2(0f, 0.38f) },
                    new[] { lem, lem, lem, lem, glass, glass, lem }, 20);
                mb.Tube(new List<Vector3> { new Vector3(-0.18f, 0.34f, 0f), new Vector3(-0.3f, 0.3f, 0f), new Vector3(-0.3f, 0.14f, 0f), new Vector3(-0.18f, 0.1f, 0f) }, 0.03f, 0.03f, glass, 6, true);
                mb.Ellipsoid(new Vector3(0.05f, 0.395f, 0.02f), new Vector3(0.07f, 0.012f, 0.07f), H("#FFF7C2"), 12, 4);
                return mb.ToMesh("Pitcher");
            });
        }

        public static Mesh Daisies(int seed)
        {
            return Cached("daisies" + seed, () =>
            {
                var mb = new MeshBuilder();
                var rnd = new System.Random(seed);
                for (int i = 0; i < 7; i++)
                {
                    var q = Quaternion.Euler(-12f, i * 51f, 0f);
                    mb.Ellipsoid(q * new Vector3(0f, 0.03f, 0.13f), new Vector3(0.05f, 0.015f, 0.14f), i % 2 == 0 ? Palette.Leaf : Palette.LeafDark, 8, 4, q);
                }
                Color[] pet = { Color.white, Color.white, H("#FFD3E2"), H("#FFF0A6") };
                for (int f = 0; f < 4; f++)
                {
                    float a = (float)rnd.NextDouble() * 6.28f, r = 0.05f + (float)rnd.NextDouble() * 0.12f;
                    Vector3 c = new Vector3(Mathf.Cos(a) * r, 0.1f + (float)rnd.NextDouble() * 0.08f, Mathf.Sin(a) * r);
                    mb.Tube(new List<Vector3> { new Vector3(c.x * 0.3f, 0f, c.z * 0.3f), c }, 0.01f, 0.008f, Palette.LeafDark, 4, false);
                    Color pc = pet[rnd.Next(pet.Length)];
                    for (int p = 0; p < 7; p++)
                    {
                        var q = Quaternion.Euler(0f, p * 360f / 7f, 0f);
                        mb.Ellipsoid(c + q * new Vector3(0f, 0f, 0.045f), new Vector3(0.022f, 0.008f, 0.04f), pc, 6, 4, q);
                    }
                    mb.Ellipsoid(c + Vector3.up * 0.008f, new Vector3(0.024f, 0.014f, 0.024f), H("#FFC23D"), 8, 5);
                }
                return mb.ToMesh("Daisies");
            });
        }

        public static Mesh Bush(int seed)
        {
            return Cached("bush" + seed, () =>
            {
                var mb = new MeshBuilder();
                var rnd = new System.Random(seed + 40);
                var tops = new List<Vector4>();
                for (int i = 0; i < 9; i++)
                {
                    float a = (float)rnd.NextDouble() * 6.28f, r = (float)rnd.NextDouble() * 0.45f;
                    float s = 0.28f + (float)rnd.NextDouble() * 0.18f;
                    Color c = i % 3 == 0 ? Palette.LeafLight : (i % 3 == 1 ? Palette.Leaf : Palette.LeafDark);
                    var ctr = new Vector3(Mathf.Cos(a) * r, s * 0.8f + (0.45f - r) * 0.3f, Mathf.Sin(a) * r);
                    mb.Ellipsoid(ctr, new Vector3(s, s * 0.85f, s), c, 14, 10);
                    tops.Add(new Vector4(ctr.x, ctr.y, ctr.z, s));
                }
                Color bloom = seed % 2 == 0 ? H("#FF7FA8") : Color.white;
                for (int i = 0; i < 12; i++)
                {
                    var t = tops[rnd.Next(tops.Count)];
                    float a = (float)rnd.NextDouble() * 6.28f, el = 0.5f + (float)rnd.NextDouble() * 0.9f;
                    var dir = new Vector3(Mathf.Cos(a) * Mathf.Cos(el), Mathf.Sin(el) * 0.85f, Mathf.Sin(a) * Mathf.Cos(el));
                    mb.Ellipsoid(new Vector3(t.x, t.y, t.z) + dir * t.w, Vector3.one * 0.045f, bloom, 8, 6);
                }
                return mb.ToMesh("Bush");
            });
        }

        public static Mesh SunHat()
        {
            return Cached("sunhat", () =>
            {
                var mb = new MeshBuilder();
                Color straw = H("#F2D28B"), strawD = H("#D9B467"), ribbon = H("#FF7AA2");
                var prof = new[] { new Vector2(0f, 0.02f), new Vector2(0.62f, 0.02f), new Vector2(0.64f, 0.04f), new Vector2(0.6f, 0.06f), new Vector2(0.3f, 0.08f), new Vector2(0.29f, 0.12f), new Vector2(0.29f, 0.19f), new Vector2(0.24f, 0.28f), new Vector2(0f, 0.3f) };
                mb.Lathe(Vector3.zero, prof, new[] { strawD, strawD, straw, straw, straw, ribbon, ribbon, straw, straw }, 28);
                mb.Ellipsoid(new Vector3(0.24f, 0.14f, -0.18f), new Vector3(0.09f, 0.05f, 0.06f), ribbon, 10, 6, Quaternion.Euler(0f, 40f, 0f));
                mb.Ellipsoid(new Vector3(0.34f, 0.12f, -0.12f), new Vector3(0.09f, 0.05f, 0.06f), ribbon, 10, 6, Quaternion.Euler(0f, -20f, 0f));
                return mb.ToMesh("SunHat");
            });
        }

        // ------------------------------------------------------------------ tatami room
        public static Mesh LowTable()
        {
            return Cached("lowtable", () =>
            {
                var mb = new MeshBuilder();
                Color wood = H("#8A4E2E"), woodL = H("#A9653D"), woodD = H("#6B3A20");
                mb.Lathe(Vector3.zero, new[] { new Vector2(0f, 0.3f), new Vector2(0.62f, 0.3f), new Vector2(0.64f, 0.32f), new Vector2(0.64f, 0.36f), new Vector2(0.62f, 0.38f), new Vector2(0f, 0.38f) },
                    new[] { woodD, woodD, wood, woodL, woodL, woodL }, 36);
                for (int i = 0; i < 4; i++)
                {
                    float a = (45f + i * 90f) * Mathf.Deg2Rad;
                    mb.RoundBox(new Vector3(Mathf.Cos(a) * 0.42f, 0.15f, Mathf.Sin(a) * 0.42f), new Vector3(0.07f, 0.3f, 0.07f), 0.02f, woodD, 1);
                }
                Color glaze = H("#7FB8A4"), glazeD = H("#5E9A86"), tea = H("#9BC27A");
                Vector3 pc = new Vector3(-0.2f, 0f, 0.15f);
                mb.Lathe(pc, new[] { new Vector2(0f, 0.38f), new Vector2(0.1f, 0.38f), new Vector2(0.15f, 0.44f), new Vector2(0.15f, 0.52f), new Vector2(0.1f, 0.58f), new Vector2(0.05f, 0.6f), new Vector2(0f, 0.62f) },
                    new[] { glazeD, glazeD, glaze, glaze, glaze, glazeD, glazeD }, 18);
                mb.Tube(new List<Vector3> { pc + new Vector3(0.14f, 0.48f, 0f), pc + new Vector3(0.22f, 0.53f, 0.02f) }, 0.025f, 0.018f, glaze, 6, true);
                mb.Tube(new List<Vector3> { pc + new Vector3(0f, 0.6f, -0.12f), pc + new Vector3(0f, 0.68f, 0f), pc + new Vector3(0f, 0.6f, 0.12f) }, 0.015f, 0.015f, H("#B98A4E"), 5, true);
                var cup = new[] { new Vector2(0f, 0.38f), new Vector2(0.05f, 0.38f), new Vector2(0.07f, 0.47f), new Vector2(0.06f, 0.47f), new Vector2(0f, 0.43f) };
                mb.Lathe(new Vector3(0.2f, 0f, 0.25f), cup, new[] { glazeD, glazeD, glaze, glaze, tea }, 14);
                mb.Lathe(new Vector3(0.3f, 0f, 0.03f), cup, new[] { glazeD, glazeD, glaze, glaze, tea }, 14);
                mb.Lathe(new Vector3(0.02f, 0f, -0.28f), new[] { new Vector2(0f, 0.38f), new Vector2(0.17f, 0.38f), new Vector2(0.2f, 0.4f), new Vector2(0f, 0.395f) },
                    new[] { Color.white, Color.white, Color.white, Color.white }, 20);
                AddDango(mb, new Vector3(-0.02f, 0.44f, -0.31f), 20f);
                AddDango(mb, new Vector3(0.08f, 0.44f, -0.23f), 35f);
                return mb.ToMesh("LowTable");
            });
        }

        static void AddDango(MeshBuilder mb, Vector3 c, float yaw)
        {
            Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            mb.Tube(new List<Vector3> { c - dir * 0.16f, c + dir * 0.16f }, 0.008f, 0.008f, H("#E8C48A"), 4, false);
            Color[] cols = { H("#FFB3C7"), H("#FFF8EE"), H("#A8D88A") };
            for (int i = 0; i < 3; i++) mb.Ellipsoid(c + dir * (-0.08f + i * 0.075f), Vector3.one * 0.038f, cols[i], 10, 8);
        }

        public static Mesh Zabuton(int variant)
        {
            return Cached("zabuton" + variant, () =>
            {
                var mb = new MeshBuilder();
                Color c = variant == 0 ? H("#D9667A") : H("#5A7BC0"), d = Color.Lerp(c, Palette.Ink, 0.2f);
                mb.RoundBox(new Vector3(0f, 0.08f, 0f), new Vector3(0.82f, 0.16f, 0.82f), 0.07f, c, 3, (p, n) =>
                    n.y > 0.5f && (Mathf.Abs(Mathf.Abs(p.x) - 0.3f) < 0.012f || Mathf.Abs(Mathf.Abs(p.z) - 0.3f) < 0.012f) ? d : c);
                mb.Ellipsoid(new Vector3(0f, 0.165f, 0f), new Vector3(0.05f, 0.025f, 0.05f), H("#F2C14E"), 8, 5);
                return mb.ToMesh("Zabuton");
            });
        }

        public static Mesh Bonsai()
        {
            return Cached("bonsai", () =>
            {
                var mb = new MeshBuilder();
                Color pot = H("#3E5C8A"), potD = H("#2E466C"), soil = H("#5B3A25"), bark = H("#7A5034");
                mb.RoundBox(new Vector3(0f, 0.09f, 0f), new Vector3(0.6f, 0.18f, 0.42f), 0.04f, pot, 2, (p, n) => n.y < 0.5f && p.y < -0.05f ? potD : pot);
                mb.RoundBox(new Vector3(0f, 0.18f, 0f), new Vector3(0.52f, 0.02f, 0.34f), 0.01f, soil, 1);
                mb.Tube(new List<Vector3> { new Vector3(0f, 0.17f, 0f), new Vector3(0.06f, 0.3f, 0f), new Vector3(-0.04f, 0.42f, 0.02f), new Vector3(0.08f, 0.55f, 0.03f) }, 0.05f, 0.03f, bark, 7, true);
                mb.Tube(new List<Vector3> { new Vector3(0.02f, 0.38f, 0.01f), new Vector3(-0.18f, 0.45f, 0f) }, 0.03f, 0.02f, bark, 6, true);
                Vector3[] pads = { new Vector3(0.1f, 0.6f, 0.03f), new Vector3(-0.2f, 0.5f, 0f), new Vector3(0.22f, 0.48f, -0.04f), new Vector3(-0.05f, 0.67f, 0.05f) };
                for (int i = 0; i < pads.Length; i++) mb.Ellipsoid(pads[i], new Vector3(0.17f, 0.07f, 0.14f), i % 2 == 0 ? Palette.Leaf : Palette.LeafLight, 14, 8);
                return mb.ToMesh("Bonsai");
            });
        }

        public static Mesh Andon()
        {
            return Cached("andon", () =>
            {
                var mb = new MeshBuilder();
                Color wood = H("#5B3420"), paper = H("#FFF3D8");
                mb.RoundBox(new Vector3(0f, 0.04f, 0f), new Vector3(0.5f, 0.08f, 0.5f), 0.02f, wood, 1);
                mb.RoundBox(new Vector3(0f, 0.5f, 0f), new Vector3(0.42f, 0.84f, 0.42f), 0.02f, paper, 2, (p, n) =>
                    Mathf.Abs(n.y) < 0.5f && (Mathf.Abs(p.y) < 0.012f || Mathf.Abs(Mathf.Abs(p.y) - 0.21f) < 0.01f) ? wood : paper);
                mb.RoundBox(new Vector3(0f, 0.94f, 0f), new Vector3(0.48f, 0.05f, 0.48f), 0.02f, wood, 1);
                for (int i = 0; i < 4; i++)
                {
                    float sx = (i % 2 == 0 ? 1f : -1f) * 0.215f, sz = (i < 2 ? 1f : -1f) * 0.215f;
                    mb.RoundBox(new Vector3(sx, 0.5f, sz), new Vector3(0.04f, 0.9f, 0.04f), 0.01f, wood, 1);
                }
                return mb.ToMesh("Andon");
            });
        }

        public static Mesh FoldingFan()
        {
            return Cached("fan", () =>
            {
                var mb = new MeshBuilder();
                var prof = new[] { new Vector2(0.06f, 0.012f), new Vector2(0.45f, 0.012f), new Vector2(0.45f, 0.024f), new Vector2(0.06f, 0.024f) };
                for (int i = 0; i < 10; i++)
                {
                    Color c = i % 2 == 0 ? H("#E2505C") : H("#FFF3E6");
                    mb.Lathe(Vector3.zero, prof, new[] { c, c, c, c }, 2, -75f + i * 15f, 15f);
                }
                mb.Ellipsoid(new Vector3(0f, 0.02f, 0f), new Vector3(0.05f, 0.02f, 0.05f), H("#3A2A20"), 8, 4);
                return mb.ToMesh("Fan");
            });
        }

        public static Mesh BlossomVase()
        {
            return Cached("blossom", () =>
            {
                var mb = new MeshBuilder();
                Color vase = H("#F4EEE2"), vaseD = H("#D9CFBD"), bark = H("#6B4632");
                mb.Lathe(Vector3.zero, new[] { new Vector2(0f, 0f), new Vector2(0.12f, 0f), new Vector2(0.16f, 0.12f), new Vector2(0.1f, 0.3f), new Vector2(0.07f, 0.38f), new Vector2(0.09f, 0.42f), new Vector2(0f, 0.4f) },
                    new[] { vaseD, vaseD, vase, vase, vase, vaseD, vaseD }, 18);
                var br = new List<Vector3> { new Vector3(0f, 0.38f, 0f), new Vector3(0.1f, 0.6f, 0.05f), new Vector3(0.32f, 0.78f, 0.1f), new Vector3(0.5f, 0.82f, 0.16f) };
                var br2 = new List<Vector3> { new Vector3(0.1f, 0.6f, 0.05f), new Vector3(-0.08f, 0.8f, 0f), new Vector3(-0.2f, 0.86f, -0.04f) };
                mb.Tube(br, 0.025f, 0.012f, bark, 6, true);
                mb.Tube(br2, 0.018f, 0.01f, bark, 5, true);
                var rnd = new System.Random(8);
                for (int i = 0; i < 18; i++)
                {
                    float t = (float)rnd.NextDouble();
                    Vector3 p = i % 2 == 0 ? Vector3.Lerp(br[1], br[3], t) : Vector3.Lerp(br2[0], br2[2], t);
                    p += new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() * 0.5f, (float)rnd.NextDouble() - 0.5f) * 0.09f;
                    mb.Ellipsoid(p, new Vector3(0.045f, 0.03f, 0.045f), i % 3 == 0 ? Color.white : H("#FFB7CF"), 8, 5);
                }
                return mb.ToMesh("Blossom");
            });
        }

        // ------------------------------------------------------------------ cabin
        public static Mesh Fireplace(float width)
        {
            return Cached("fireplace" + width.ToString("F1"), () =>
            {
                var mb = new MeshBuilder();
                Color[] stones = { H("#B9AFA6"), H("#A39890"), H("#CFC6BC"), H("#958A84") };
                var rnd = new System.Random(3);
                float hw = width * 0.5f;
                for (int row = 0; row < 5; row++)
                {
                    float x = -hw + (row % 2) * 0.12f;
                    while (x < hw - 0.08f)
                    {
                        float sw = 0.32f + (float)rnd.NextDouble() * 0.25f;
                        float cx = Mathf.Min(x + sw * 0.5f, hw - sw * 0.5f);
                        x += sw;
                        if (row >= 1 && row <= 3 && Mathf.Abs(cx) < 0.66f) continue;
                        mb.RoundBox(new Vector3(cx, 0.15f + row * 0.28f, 0.1f + (float)rnd.NextDouble() * 0.04f), new Vector3(sw - 0.03f, 0.26f, 0.6f), 0.08f, stones[rnd.Next(stones.Length)], 2);
                    }
                }
                mb.RoundBox(new Vector3(0f, 0.55f, 0.3f), new Vector3(1.3f, 0.95f, 0.3f), 0.04f, H("#2A1E22"), 1);
                mb.RoundBox(new Vector3(0f, 1.47f, 0.05f), new Vector3(width + 0.3f, 0.14f, 0.82f), 0.04f, H("#7A4428"), 2);
                mb.RoundBox(new Vector3(0f, 0.03f, -0.48f), new Vector3(width * 0.8f, 0.06f, 0.72f), 0.04f, H("#8E847E"), 2);
                for (int i = 0; i < 3; i++)
                {
                    float top = 1.68f + i * 0.05f;
                    mb.Lathe(new Vector3(-hw + 0.3f + i * 0.15f, 0f, 0.05f), new[] { new Vector2(0f, 1.54f), new Vector2(0.045f, 1.54f), new Vector2(0.045f, top), new Vector2(0f, top) },
                        new[] { H("#FFF4E0"), H("#FFF4E0"), H("#FFF4E0"), H("#FFF4E0") }, 10);
                }
                mb.Ellipsoid(new Vector3(hw - 0.35f, 1.62f, 0.05f), new Vector3(0.16f, 0.1f, 0.14f), Palette.Leaf, 12, 8);
                mb.Lathe(new Vector3(hw - 0.35f, 0f, 0.05f), new[] { new Vector2(0f, 1.54f), new Vector2(0.1f, 1.54f), new Vector2(0.12f, 1.62f), new Vector2(0f, 1.62f) },
                    new[] { Palette.Pot, Palette.Pot, Palette.Pot, Palette.Pot }, 12);
                return mb.ToMesh("Fireplace");
            });
        }

        // teardrop flames, drawn with an emissive material and wobbled by RoomView
        public static Mesh Flames()
        {
            return Cached("flames", () =>
            {
                var mb = new MeshBuilder();
                Color o = H("#FF7E2A"), y = H("#FFD04A"), core = H("#FFF3B0");
                var prof = new[] { new Vector2(0f, 0f), new Vector2(0.14f, 0.05f), new Vector2(0.17f, 0.16f), new Vector2(0.12f, 0.32f), new Vector2(0.05f, 0.46f), new Vector2(0f, 0.56f) };
                mb.Lathe(Vector3.zero, prof, new[] { o, o, o, o, o, o }, 14);
                var small = new Vector2[prof.Length];
                for (int i = 0; i < prof.Length; i++) small[i] = prof[i] * 0.66f;
                mb.Lathe(new Vector3(0.13f, 0f, 0.03f), small, new[] { o, o, o, o, y, y }, 12);
                mb.Lathe(new Vector3(-0.12f, 0f, 0.02f), small, new[] { o, o, o, o, y, y }, 12);
                for (int i = 0; i < prof.Length; i++) small[i] = prof[i] * 0.55f;
                mb.Lathe(new Vector3(0f, 0f, -0.1f), small, new[] { y, y, y, core, core, core }, 12);
                return mb.ToMesh("Flames");
            });
        }

        public static Mesh Logs()
        {
            return Cached("logs", () =>
            {
                var mb = new MeshBuilder();
                Color bark = H("#6B4226");
                for (int i = 0; i < 3; i++)
                {
                    float a = (20f + i * 60f) * Mathf.Deg2Rad;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.34f;
                    float yy = 0.07f + i * 0.035f;
                    mb.Tube(new List<Vector3> { -d + Vector3.up * yy, d + Vector3.up * yy }, 0.07f, 0.07f, bark, 8, true);
                }
                return mb.ToMesh("Logs");
            });
        }

        public static Mesh FirewoodStack()
        {
            return Cached("firewood", () =>
            {
                var mb = new MeshBuilder();
                Color bark = H("#7A4B2C"), barkD = H("#5E3820"), end = H("#E3B47C");
                int[] rows = { 4, 3, 2 };
                for (int r = 0; r < rows.Length; r++)
                    for (int i = 0; i < rows[r]; i++)
                    {
                        float x = (i - (rows[r] - 1) * 0.5f) * 0.25f;
                        float y = 0.12f + r * 0.21f;
                        Color c = (i + r) % 2 == 0 ? bark : barkD;
                        mb.Tube(new List<Vector3> { new Vector3(x, y, -0.36f), new Vector3(x, y, 0.36f) }, 0.12f, 0.12f, c, 8, false, t => t < 0.02f || t > 0.98f ? end : c);
                        mb.Xf = Matrix4x4.TRS(new Vector3(x, y, -0.36f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one);
                        mb.Disc(Vector3.zero, 0.12f, H("#F2CF9C"), end, 12);
                        mb.Xf = Matrix4x4.identity;
                    }
                return mb.ToMesh("Firewood");
            });
        }

        public static Mesh KnitBasket()
        {
            return Cached("knitbasket", () =>
            {
                var mb = new MeshBuilder();
                Color wick = H("#C98B4E"), wickD = H("#A86E38");
                mb.Lathe(Vector3.zero, new[] { new Vector2(0f, 0f), new Vector2(0.3f, 0f), new Vector2(0.38f, 0.22f), new Vector2(0.4f, 0.26f), new Vector2(0.36f, 0.26f), new Vector2(0.33f, 0.2f), new Vector2(0f, 0.2f) },
                    new[] { wickD, wickD, wick, wickD, wickD, wick, wickD }, 24);
                var needles = new MeshBuilder();
                needles.Tube(new List<Vector3> { new Vector3(-0.1f, 0.3f, -0.05f), new Vector3(0.36f, 0.6f, 0.12f) }, 0.012f, 0.012f, H("#F2C14E"), 5, true);
                needles.Tube(new List<Vector3> { new Vector3(0.05f, 0.3f, -0.12f), new Vector3(0.42f, 0.54f, -0.02f) }, 0.012f, 0.012f, H("#F2C14E"), 5, true);
                return Combine("KnitBasket", mb.ToMesh("KnitBasketBody"),
                    Xf(PropFactory.Yarn(H("#E2505C"), H("#B83A45")), new Vector3(-0.1f, 0.12f, 0.05f), 30f, 0.55f),
                    Xf(PropFactory.Yarn(H("#7FC8B8"), H("#5AA595")), new Vector3(0.13f, 0.12f, -0.07f), 120f, 0.5f),
                    needles.ToMesh("Needles"));
            });
        }

        public static Mesh Lantern()
        {
            return Cached("lantern", () =>
            {
                var mb = new MeshBuilder();
                Color metal = H("#3E4A5A"), glass = H("#FFE7A8");
                mb.Lathe(Vector3.zero, new[] { new Vector2(0f, 0f), new Vector2(0.16f, 0f), new Vector2(0.16f, 0.06f), new Vector2(0f, 0.06f) }, new[] { metal, metal, metal, metal }, 16);
                mb.Lathe(Vector3.zero, new[] { new Vector2(0f, 0.06f), new Vector2(0.12f, 0.06f), new Vector2(0.13f, 0.2f), new Vector2(0.12f, 0.34f), new Vector2(0f, 0.34f) }, new[] { glass, glass, glass, glass, glass }, 16);
                mb.Lathe(Vector3.zero, new[] { new Vector2(0f, 0.34f), new Vector2(0.15f, 0.34f), new Vector2(0.08f, 0.44f), new Vector2(0f, 0.46f) }, new[] { metal, metal, metal, metal }, 16);
                var h = new List<Vector3>();
                for (int i = 0; i <= 8; i++) { float a = Mathf.PI * i / 8f; h.Add(new Vector3(Mathf.Cos(a) * 0.1f, 0.46f + Mathf.Sin(a) * 0.1f, 0f)); }
                mb.Tube(h, 0.012f, 0.012f, metal, 5, true);
                return mb.ToMesh("Lantern");
            });
        }

        public static Mesh LanternGlass()
        {
            return Cached("lanternGlass", () =>
            {
                var mb = new MeshBuilder();
                Color glass = H("#FFE7A8");
                mb.Lathe(Vector3.zero, new[] { new Vector2(0f, 0.07f), new Vector2(0.125f, 0.07f), new Vector2(0.135f, 0.2f), new Vector2(0.125f, 0.33f), new Vector2(0f, 0.33f) }, new[] { glass, glass, glass, glass, glass }, 16);
                return mb.ToMesh("LanternGlass");
            });
        }

        // ------------------------------------------------------------------ campsite
        public static Mesh FirePit()
        {
            return Cached("firepit", () =>
            {
                var mb = new MeshBuilder();
                Color[] st = { H("#9A928C"), H("#B3ABA4"), H("#837A75") };
                for (int i = 0; i < 11; i++)
                {
                    float a = i * 360f / 11f * Mathf.Deg2Rad;
                    mb.Ellipsoid(new Vector3(Mathf.Cos(a) * 0.56f, 0.08f, Mathf.Sin(a) * 0.56f), new Vector3(0.15f, 0.1f, 0.13f), st[i % 3], 10, 7, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
                }
                mb.Disc(new Vector3(0f, 0.012f, 0f), 0.46f, H("#2A1E1C"), H("#4A3A33"), 24);
                Color bark = H("#6B4226");
                for (int i = 0; i < 5; i++)
                {
                    float a = (i * 72f + 10f) * Mathf.Deg2Rad;
                    mb.Tube(new List<Vector3> { new Vector3(Mathf.Cos(a) * 0.36f, 0.03f, Mathf.Sin(a) * 0.36f), new Vector3(Mathf.Cos(a) * 0.05f, 0.4f, Mathf.Sin(a) * 0.05f) }, 0.05f, 0.035f, bark, 6, true);
                }
                return mb.ToMesh("FirePit");
            });
        }

        public static Mesh Tent()
        {
            return Cached("tent", () =>
            {
                var mb = new MeshBuilder();
                Color a = H("#F28A3D"), aD = H("#D96C25"), door = H("#6B3F2E"), trim = H("#FFE3B0");
                float W = 1.0f, L = 1.7f, Ht = 1.15f;
                Vector3 r0 = new Vector3(0f, Ht, -L * 0.5f), r1 = new Vector3(0f, Ht, L * 0.5f);
                Vector3 bl0 = new Vector3(-W, 0f, -L * 0.5f), bl1 = new Vector3(-W, 0f, L * 0.5f), br0 = new Vector3(W, 0f, -L * 0.5f), br1 = new Vector3(W, 0f, L * 0.5f);
                Vector3 nl = new Vector3(-Ht, W, 0f).normalized, nr = new Vector3(Ht, W, 0f).normalized;
                Face(mb, a, nl, r0, r1, bl1, bl0);
                Face(mb, aD, nr, r0, br0, br1, r1);
                Face(mb, Color.Lerp(a, trim, 0.25f), Vector3.back, r0, bl0, br0);
                Face(mb, Color.Lerp(aD, Palette.Ink, 0.1f), Vector3.forward, r1, br1, bl1);
                Vector3 off = new Vector3(0f, 0f, -0.006f);
                Face(mb, door, Vector3.back, r0 * 0.62f + off + new Vector3(0f, 0f, -L * 0.5f * 0.38f), new Vector3(-W * 0.45f, 0f, -L * 0.5f) + off, new Vector3(W * 0.45f, 0f, -L * 0.5f) + off);
                mb.Tube(new List<Vector3> { r0 + Vector3.up * 0.02f, r1 + Vector3.up * 0.02f }, 0.03f, 0.03f, trim, 6, true);
                mb.Tube(new List<Vector3> { r0, r0 + Vector3.up * 0.35f }, 0.015f, 0.015f, H("#8A5A3A"), 5, true);
                Face(mb, H("#FFD23F"), Vector3.back, r0 + Vector3.up * 0.35f, r0 + new Vector3(0.28f, 0.27f, 0f), r0 + Vector3.up * 0.19f);
                Face(mb, H("#FFD23F"), Vector3.forward, r0 + Vector3.up * 0.35f, r0 + Vector3.up * 0.19f, r0 + new Vector3(0.28f, 0.27f, 0f));
                return mb.ToMesh("Tent");
            });
        }

        public static Mesh LogSeat(float len)
        {
            return Cached("logseat" + len.ToString("F1"), () =>
            {
                var mb = new MeshBuilder();
                Color bark = H("#7A4B2C"), end = H("#E0B27A");
                mb.Tube(new List<Vector3> { new Vector3(-len * 0.5f, 0.17f, 0f), new Vector3(len * 0.5f, 0.17f, 0f) }, 0.17f, 0.17f, bark, 12, false);
                for (int s = -1; s <= 1; s += 2)
                {
                    mb.Xf = Matrix4x4.TRS(new Vector3(s * len * 0.5f, 0.17f, 0f), Quaternion.Euler(0f, 0f, s * -90f), Vector3.one);
                    mb.Disc(Vector3.zero, 0.17f, H("#F2CF9C"), end, 16);
                    mb.Xf = Matrix4x4.identity;
                }
                return mb.ToMesh("LogSeat");
            });
        }

        public static Mesh Mushroom(int variant)
        {
            return Cached("mushroom" + variant, () =>
            {
                var mb = new MeshBuilder();
                Color cap = variant == 0 ? H("#E8433F") : H("#F2A33A"), stem = H("#FFF4E2");
                mb.Lathe(Vector3.zero, new[] { new Vector2(0f, 0f), new Vector2(0.06f, 0f), new Vector2(0.05f, 0.14f), new Vector2(0f, 0.14f) }, new[] { stem, stem, stem, stem }, 10);
                mb.Ellipsoid(new Vector3(0f, 0.15f, 0f), new Vector3(0.14f, 0.09f, 0.14f), cap, 14, 8, null, (p, n) => n.y < 0f ? H("#F7E6D0") : cap);
                var rnd = new System.Random(variant + 9);
                for (int i = 0; i < 6; i++)
                {
                    float a = (float)rnd.NextDouble() * 6.28f, r = (float)rnd.NextDouble() * 0.09f;
                    float yy = 0.15f + 0.09f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r / (0.14f * 0.14f)));
                    mb.Ellipsoid(new Vector3(Mathf.Cos(a) * r, yy, Mathf.Sin(a) * r), new Vector3(0.022f, 0.01f, 0.022f), Color.white, 6, 4);
                }
                return mb.ToMesh("Mushroom");
            });
        }

        public static Mesh PineTree()
        {
            return Cached("pine", () =>
            {
                var mb = new MeshBuilder();
                Color d = H("#2E6B45"), m = H("#3F8A57"), l = H("#5BAA6E"), trunk = H("#6B4226");
                mb.Lathe(Vector3.zero, new[] { new Vector2(0f, 0f), new Vector2(0.1f, 0f), new Vector2(0.08f, 0.5f), new Vector2(0f, 0.5f) }, new[] { trunk, trunk, trunk, trunk }, 8);
                for (int k = 0; k < 4; k++)
                {
                    float y0 = 0.3f + k * 0.42f, r = 0.85f - k * 0.18f;
                    mb.Lathe(Vector3.zero, new[] { new Vector2(0f, y0), new Vector2(r, y0 + 0.05f), new Vector2(r * 0.96f, y0 + 0.12f), new Vector2(0f, y0 + 0.75f) }, new[] { d, d, m, l }, 14);
                }
                return mb.ToMesh("Pine");
            });
        }

        public static Mesh Marshmallow()
        {
            return Cached("marshmallow", () =>
            {
                var mb = new MeshBuilder();
                Vector3 tip = new Vector3(0.62f, 0.34f, 0f);
                mb.Tube(new List<Vector3> { new Vector3(-0.3f, 0.02f, 0f), tip }, 0.015f, 0.012f, H("#A8784A"), 5, true);
                mb.Xf = Matrix4x4.TRS(tip, Quaternion.Euler(0f, 0f, -60f), Vector3.one);
                mb.Lathe(Vector3.zero, new[] { new Vector2(0f, -0.06f), new Vector2(0.055f, -0.06f), new Vector2(0.065f, -0.03f), new Vector2(0.065f, 0.03f), new Vector2(0.055f, 0.06f), new Vector2(0f, 0.06f) },
                    new[] { H("#F2C48A"), H("#F2C48A"), Color.white, Color.white, H("#FFF6EC"), H("#FFF6EC") }, 12);
                mb.Xf = Matrix4x4.identity;
                return mb.ToMesh("Marshmallow");
            });
        }
    }
}

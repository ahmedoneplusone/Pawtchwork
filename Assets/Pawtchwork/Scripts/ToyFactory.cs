using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // The plush toys cats take to bed. A plush is as big as a square of the quilt, about as fat as the cat that
    // holds it, and has a sewn face of its own. It is drawn with its cat's material (vertex colours), so it shares
    // the cat's wobble, outline and warning stripes, and cat and plush read as one piece with a shape of its own.
    // Every model sits on the quilt at the origin with its head towards +z.
    // The names in ToyKind are older than the plush versions: Cushion is the heart, Blanket the cloud, Book the
    // carrot, Slipper the whale and Rock the star.
    public static class ToyFactory
    {
        static readonly Dictionary<ToyKind, Mesh> _cache = new Dictionary<ToyKind, Mesh>();
        // the sewn faces are a mesh of their own, so the plush can be fuzzy without its eyes growing fur
        static readonly Dictionary<ToyKind, Mesh> _faces = new Dictionary<ToyKind, Mesh>();
        static MeshBuilder _fb;

        public static Mesh FaceMesh(ToyKind kind)
        {
            Mesh(kind);
            return _faces.TryGetValue(kind, out var f) ? f : null;
        }
        static Color H(string hex) => Palette.Hex(hex);
        static readonly Color Blush = Palette.Hex("#FF8FA8");

        public static Mesh Mesh(ToyKind kind)
        {
            if (_cache.TryGetValue(kind, out var m) && m != null) return m;
            var mb = new MeshBuilder();
            _fb = new MeshBuilder();
            switch (kind)
            {
                case ToyKind.NightLight: Big(mb, 1.42f, 1.3f, 1.42f); NightLight(mb); break;
                case ToyKind.Cushion: Big(mb, 1.15f, 1.25f, 1.05f, 0.02f); Heart(mb); break;
                case ToyKind.Blanket: Big(mb, 1.05f, 1.25f, 1.3f, -0.06f); Cloud(mb); break;
                case ToyKind.Book: Big(mb, 1.45f, 1.25f, 1f); Carrot(mb); break;
                case ToyKind.Mouse: Big(mb, 1.75f, 1.6f, 1.15f, 0.02f); Mouse(mb); break;
                case ToyKind.Doughnut: Big(mb, 1.3f, 1.45f, 1.3f); Doughnut(mb); DoughnutFace(mb); break;
                case ToyKind.Sock: Big(mb, 1.25f, 1.6f, 1.05f, -0.03f, -0.08f); Sock(mb); break;
                case ToyKind.Bunny: Big(mb, 1.38f, 1.3f, 0.98f, -0.03f); Plush(mb, H("#FFF4EE"), H("#FFD3DC"), H("#FF9FB6"), true); break;
                case ToyKind.Slipper: Big(mb, 1.25f, 1.2f, 1f, 0.03f); Whale(mb); break;
                case ToyKind.Fish: Big(mb, 1.25f, 1.25f, 1f); Fish(mb); break;
                case ToyKind.Rock: Big(mb, 1.1f, 1.25f, 1.1f); Star(mb); break;
                case ToyKind.YarnBall: Big(mb, 1.4f, 1.2f, 1.4f, 0f, -0.06f); YarnBall(mb); break;
                case ToyKind.Scarf: Big(mb, 1.35f, 2f, 1f); Scarf(mb); break;
                case ToyKind.BigFish: Big(mb, 1.3f, 1.25f, 1.98f, 0.5f); Fish(mb); break;
                default: Big(mb, 1.38f, 1.3f, 1.1f, -0.02f); Plush(mb, H("#D2925A"), H("#F6DDB8"), H("#FF7AA2"), false); break;
            }
            mb.Xf = Matrix4x4.identity;
            m = mb.ToMesh("Toy_" + kind);
            CatFactory.SetPart(m, CatFactory.PartPlain);
            _cache[kind] = m;
            var fm = _fb.ToMesh("ToyFace_" + kind);
            if (fm.vertexCount > 0) { CatFactory.SetPart(fm, CatFactory.PartPlain); _faces[kind] = fm; }
            _fb = null;
            return m;
        }

        // the older, smaller models are blown up to plush size: wider and taller, and shifted along z when asked
        static void Big(MeshBuilder mb, float sx, float sy, float sz, float dz = 0f, float dx = 0f)
        {
            mb.Xf = Matrix4x4.TRS(new Vector3(dx, 0f, dz), Quaternion.identity, new Vector3(sx, sy, sz));
            _fb.Xf = mb.Xf;
        }

        // a sewn face on top of a plush: two bead eyes with a glint, a small smile and blushing cheeks
        static void Face(MeshBuilder body, float x, float y, float z, float s = 1f, bool sleepy = false)
        {
            var mb = _fb; y += 0.03f;
            for (int k = -1; k <= 1; k += 2)
            {
                if (sleepy) mb.Ellipsoid(new Vector3(x + k * 0.09f * s, y, z + 0.03f * s), new Vector3(0.045f, 0.014f, 0.014f) * s, Palette.Ink, 8, 6);
                else
                {
                    mb.Ellipsoid(new Vector3(x + k * 0.09f * s, y, z + 0.03f * s), new Vector3(0.034f, 0.02f, 0.04f) * s, Palette.Ink, 10, 6);
                    mb.Ellipsoid(new Vector3(x + k * 0.09f * s - 0.01f * s, y + 0.016f * s, z + 0.045f * s), new Vector3(0.012f, 0.008f, 0.012f) * s, Color.white, 6, 4);
                }
                mb.Ellipsoid(new Vector3(x + k * 0.17f * s, y - 0.012f * s, z - 0.035f * s), new Vector3(0.05f, 0.012f, 0.034f) * s, Blush, 10, 6);
            }
            var smile = new List<Vector3>();
            for (int i = 0; i <= 6; i++) { float a = Mathf.Lerp(-1f, 1f, i / 6f); smile.Add(new Vector3(x + a * 0.04f * s, y + 0.004f, z - (0.045f + 0.02f * (1f - a * a)) * s)); }
            mb.Tube(smile, 0.009f * s, 0.009f * s, Palette.Ink, 5, true);
        }

        // the classic fish, side on and lying flat like a pillow: a round head with one big eye, scales, a back fin
        // and a belly fin, and a forked tail. Turquoise and yellow, so it stands out on a ginger cat.
        static void Fish(MeshBuilder mb)
        {
            Color body = H("#2EC4D6"), dark = H("#1FA5B8"), belly = H("#E9FBFF"), fin = H("#FFC23D"), finD = H("#F2A21F");
            System.Func<Vector3, Vector3, Color> skin = (p, n) =>
            {
                if (p.x < -0.13f) return belly;                                          // pale belly side
                if (p.z > 0.2f) return Mathf.Abs(p.z - 0.21f) < 0.018f ? dark : body;     // head, with the gill line
                float row = Mathf.Repeat(p.z * 9f + (Mathf.Repeat(p.x * 9f, 2f) < 1f ? 0f : 0.5f), 1f);
                return row < 0.16f ? dark : body;                                         // scales
            };
            for (int k = -1; k <= 1; k += 2)                                              // forked tail
                mb.Ellipsoid(new Vector3(k * 0.12f, 0.09f, -0.39f), new Vector3(0.085f, 0.055f, 0.17f), k < 0 ? fin : finD, 12, 8, Quaternion.Euler(0f, k * 36f, 0f));
            mb.Ellipsoid(new Vector3(0.27f, 0.08f, -0.02f), new Vector3(0.1f, 0.045f, 0.2f), fin, 12, 8, Quaternion.Euler(0f, 18f, 0f));     // back fin
            mb.Ellipsoid(new Vector3(-0.27f, 0.08f, 0.04f), new Vector3(0.075f, 0.04f, 0.12f), finD, 12, 8, Quaternion.Euler(0f, -24f, 0f)); // belly fin
            mb.Ellipsoid(new Vector3(0f, 0.11f, -0.2f), new Vector3(0.17f, 0.115f, 0.2f), body, 16, 10, null, skin);
            mb.Ellipsoid(new Vector3(0f, 0.14f, 0.09f), new Vector3(0.3f, 0.16f, 0.36f), body, 24, 14, null, skin);
            // the face goes on the face mesh: one big eye, a cheek and a smile at the nose
            var fb = _fb;
            fb.Ellipsoid(new Vector3(0.06f, 0.305f, 0.27f), new Vector3(0.08f, 0.02f, 0.08f), Color.white, 14, 6);
            fb.Ellipsoid(new Vector3(0.065f, 0.318f, 0.28f), new Vector3(0.048f, 0.016f, 0.05f), Palette.Ink, 12, 6);
            fb.Ellipsoid(new Vector3(0.05f, 0.332f, 0.298f), new Vector3(0.016f, 0.008f, 0.016f), Color.white, 8, 4);
            fb.Ellipsoid(new Vector3(-0.06f, 0.3f, 0.2f), new Vector3(0.05f, 0.012f, 0.036f), Blush, 10, 6);
            var smile = new List<Vector3>();
            for (int i = 0; i <= 6; i++) { float a = i / 6f; smile.Add(new Vector3(-0.1f + a * 0.1f, 0.262f - a * a * 0.03f + 0.03f, 0.4f - (1f - a) * 0.05f)); }
            fb.Tube(smile, 0.011f, 0.011f, Palette.Ink, 5, true);
        }

        // a plush carrot: three soft rings getting thinner, a tuft of leaves on top
        static void Carrot(MeshBuilder mb)
        {
            Color c = H("#FF9A3D"), cd = H("#F07F22"), leaf = H("#5DBB4E"), leafD = H("#3F9A3A");
            System.Func<Vector3, Vector3, Color> rings = (p, n) => Mathf.Repeat(p.z * 9f, 1f) < 0.12f ? cd : c;
            mb.Ellipsoid(new Vector3(0f, 0.18f, 0.13f), new Vector3(0.29f, 0.19f, 0.27f), c, 20, 12, null, rings);
            mb.Ellipsoid(new Vector3(0f, 0.15f, -0.12f), new Vector3(0.22f, 0.155f, 0.25f), c, 18, 12, null, rings);
            mb.Ellipsoid(new Vector3(0f, 0.115f, -0.34f), new Vector3(0.13f, 0.11f, 0.17f), c, 14, 10, null, rings);
            for (int k = -1; k <= 1; k++)
                mb.Ellipsoid(new Vector3(k * 0.11f, 0.14f, 0.4f - Mathf.Abs(k) * 0.03f), new Vector3(0.075f, 0.07f, 0.13f), k == 0 ? leaf : leafD, 12, 8, Quaternion.Euler(0f, k * 30f, 0f));
            Face(mb, 0f, 0.355f, 0.11f, 1f);
        }

        // a puffy yellow star with five fat arms
        static void Star(MeshBuilder mb)
        {
            Color y = H("#FFD34D"), yd = H("#F5B62E");
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f;
                Vector3 d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                mb.Ellipsoid(d * 0.29f + Vector3.up * 0.13f, new Vector3(0.135f, 0.115f, 0.2f), yd, 14, 10, Quaternion.Euler(0f, a, 0f));
            }
            mb.Ellipsoid(new Vector3(0f, 0.17f, 0f), new Vector3(0.28f, 0.18f, 0.28f), y, 20, 12);
            Face(mb, 0f, 0.342f, 0f, 1f);
        }

        // a white cloud made of five puffs, pale blue underneath
        static void Cloud(MeshBuilder mb)
        {
            Color w = H("#FFFFFF"), sh = H("#CFE4FF");
            System.Func<Vector3, Vector3, Color> under = (p, n) => n.y < 0.15f ? sh : w;
            mb.Ellipsoid(new Vector3(-0.27f, 0.14f, -0.06f), new Vector3(0.2f, 0.15f, 0.2f), w, 16, 10, null, under);
            mb.Ellipsoid(new Vector3(0.27f, 0.14f, -0.06f), new Vector3(0.2f, 0.15f, 0.2f), w, 16, 10, null, under);
            mb.Ellipsoid(new Vector3(-0.12f, 0.16f, 0.2f), new Vector3(0.22f, 0.17f, 0.21f), w, 16, 10, null, under);
            mb.Ellipsoid(new Vector3(0.16f, 0.15f, 0.17f), new Vector3(0.19f, 0.16f, 0.19f), w, 16, 10, null, under);
            mb.Ellipsoid(new Vector3(0f, 0.18f, -0.03f), new Vector3(0.3f, 0.19f, 0.27f), w, 20, 12, null, under);
            Face(mb, 0f, 0.362f, -0.04f, 1f, true);
        }

        // a round blue whale with a white tummy stripe, flippers and tail flukes
        static void Whale(MeshBuilder mb)
        {
            Color b = H("#5B9BE6"), bd = H("#3F7FD0"), w = H("#EAF4FF");
            mb.Ellipsoid(new Vector3(0f, 0.19f, 0.07f), new Vector3(0.32f, 0.21f, 0.37f), b, 22, 14, null, (p, n) => n.y < -0.1f ? w : b);
            mb.Ellipsoid(new Vector3(0f, 0.12f, -0.31f), new Vector3(0.13f, 0.11f, 0.16f), b, 12, 8);
            for (int k = -1; k <= 1; k += 2)
            {
                mb.Ellipsoid(new Vector3(k * 0.13f, 0.1f, -0.44f), new Vector3(0.13f, 0.06f, 0.085f), bd, 12, 8, Quaternion.Euler(0f, k * 28f, 0f));   // flukes
                mb.Ellipsoid(new Vector3(k * 0.35f, 0.1f, 0.03f), new Vector3(0.09f, 0.055f, 0.14f), bd, 12, 8, Quaternion.Euler(0f, k * 30f, 0f));    // flippers
            }
            for (int k = 0; k < 3; k++)
                mb.Ellipsoid(new Vector3((k - 1) * 0.055f, 0.4f + (k == 1 ? 0.03f : 0f), -0.08f), Vector3.one * 0.03f, w, 8, 6);                       // spout
            Face(mb, 0f, 0.385f, 0.2f, 1.1f);
        }

        // a pink heart cushion
        static void Heart(MeshBuilder mb)
        {
            Color p = H("#FF7AA2"), pd = H("#F0598A");
            for (int k = -1; k <= 1; k += 2)
                mb.Ellipsoid(new Vector3(k * 0.17f, 0.16f, 0.15f), new Vector3(0.25f, 0.17f, 0.26f), p, 18, 12, Quaternion.Euler(0f, k * 20f, 0f));
            mb.Ellipsoid(new Vector3(0f, 0.15f, -0.1f), new Vector3(0.3f, 0.16f, 0.27f), p, 18, 12);
            mb.Ellipsoid(new Vector3(0f, 0.12f, -0.33f), new Vector3(0.14f, 0.11f, 0.15f), pd, 14, 10);
            Face(mb, 0f, 0.318f, 0.02f, 1.05f);
        }

        static void DoughnutFace(MeshBuilder mb)
        {
            mb.Xf = Matrix4x4.identity; _fb.Xf = Matrix4x4.identity;
            Face(mb, 0f, 0.395f, 0.3f, 0.8f);
        }

        // a plush lying on its back like the cats: a teddy (round ears) or a bunny (long ears)
        static void Plush(MeshBuilder mb, Color fur, Color pale, Color bow, bool bunny)
        {
            Color dark = Color.Lerp(fur, H("#5A3A2A"), bunny ? 0.12f : 0.3f);
            mb.Ellipsoid(new Vector3(0f, 0.14f, -0.1f), new Vector3(0.21f, 0.14f, 0.24f), fur, 18, 12);            // body
            mb.Ellipsoid(new Vector3(0f, 0.22f, -0.1f), new Vector3(0.13f, 0.08f, 0.16f), pale, 14, 10);            // tummy
            mb.Ellipsoid(new Vector3(0f, 0.16f, 0.19f), new Vector3(0.19f, 0.15f, 0.17f), fur, 18, 12);             // head
            mb.Ellipsoid(new Vector3(0f, 0.25f, 0.16f), new Vector3(0.09f, 0.06f, 0.075f), pale, 12, 8);            // muzzle
            mb.Ellipsoid(new Vector3(0f, 0.3f, 0.175f), new Vector3(0.03f, 0.02f, 0.022f), Palette.Ink, 8, 6);       // nose
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Ellipsoid(new Vector3(s * 0.085f, 0.285f, 0.25f), new Vector3(0.026f, 0.02f, 0.03f), Palette.Ink, 8, 6);       // eyes
                if (bunny)
                {
                    mb.Ellipsoid(new Vector3(s * 0.1f, 0.13f, 0.4f), new Vector3(0.062f, 0.05f, 0.14f), fur, 12, 8, Quaternion.Euler(0f, s * 14f, 0f));
                    mb.Ellipsoid(new Vector3(s * 0.1f, 0.165f, 0.4f), new Vector3(0.034f, 0.02f, 0.1f), bow, 10, 6, Quaternion.Euler(0f, s * 14f, 0f));
                }
                else
                {
                    mb.Ellipsoid(new Vector3(s * 0.15f, 0.17f, 0.32f), new Vector3(0.075f, 0.07f, 0.07f), fur, 12, 8);
                    mb.Ellipsoid(new Vector3(s * 0.15f, 0.215f, 0.32f), new Vector3(0.042f, 0.03f, 0.04f), dark, 10, 6);
                }
                mb.Ellipsoid(new Vector3(s * 0.25f, 0.12f, -0.03f), new Vector3(0.075f, 0.07f, 0.12f), fur, 12, 8, Quaternion.Euler(0f, s * 28f, 0f));   // arms
                mb.Ellipsoid(new Vector3(s * 0.13f, 0.11f, -0.33f), new Vector3(0.085f, 0.08f, 0.1f), fur, 12, 8);                                   // legs
                mb.Ellipsoid(new Vector3(s * 0.13f, 0.175f, -0.35f), new Vector3(0.05f, 0.03f, 0.055f), pale, 10, 6);                                // foot pads
                mb.Ellipsoid(new Vector3(s * 0.065f, 0.27f, 0.05f), new Vector3(0.06f, 0.035f, 0.04f), bow, 10, 6, Quaternion.Euler(0f, s * 20f, 0f));    // bow tie
            }
            mb.Ellipsoid(new Vector3(0f, 0.285f, 0.05f), new Vector3(0.03f, 0.03f, 0.03f), Color.Lerp(bow, Palette.Ink, 0.25f), 8, 6);
            if (bunny) mb.Ellipsoid(new Vector3(0f, 0.1f, -0.36f), Vector3.one * 0.06f, Color.white, 10, 8);
        }

        // a ball of wool the cat carries about, with a loose end
        static void YarnBall(MeshBuilder mb)
        {
            Color a = H("#FF7AA2"), b = H("#FFB3C8");
            mb.Ellipsoid(new Vector3(0f, 0.27f, 0f), Vector3.one * 0.27f, a, 22, 14, null, (p, n) =>
                Mathf.Repeat((n.x * 1.3f + n.y * 0.9f + n.z * 0.4f) * 5f, 1f) < 0.5f ? a : b);
            var pts = new List<Vector3>();
            for (int i = 0; i <= 10; i++) { float t = i / 10f; pts.Add(new Vector3(0.2f + t * 0.2f, 0.035f, -0.12f + Mathf.Sin(t * 7f) * 0.07f - t * 0.16f)); }
            mb.Tube(pts, 0.03f, 0.03f, a, 8, true);
        }

        // a long knitted scarf, two squares long: it starts in this square and trails into the next one along +z
        static void Scarf(MeshBuilder mb)
        {
            Color a = H("#3DB8A8"), b = H("#FFF3DA"), c = H("#FF8FA3");
            var pts = new List<Vector3>();
            for (int i = 0; i <= 28; i++)
            {
                float t = i / 28f;
                pts.Add(new Vector3(Mathf.Sin(t * Mathf.PI * 2.2f) * 0.2f, 0.075f, -0.36f + t * 1.72f));
            }
            mb.Tube(pts, 0.115f, 0.115f, a, 12, true, t => t < 0.06f || t > 0.94f ? c : (Mathf.Repeat(t * 11f, 1f) < 0.5f ? a : b));
            // fringe at both ends
            for (int e = 0; e < 2; e++)
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 p = pts[e == 0 ? 0 : pts.Count - 1];
                    float dz = e == 0 ? -1f : 1f;
                    mb.Tube(new List<Vector3> { p + new Vector3(k * 0.06f, -0.02f, dz * 0.08f), p + new Vector3(k * 0.08f, -0.04f, dz * 0.17f) }, 0.022f, 0.018f, c, 6, true);
                }
        }

        // a little dome lamp with a sleepy moon face
        static void NightLight(MeshBuilder mb)
        {
            Color glow = H("#FFE58A"), glowHot = H("#FFF6CF"), wood = H("#B8693A");
            mb.Lathe(Vector3.zero, new[] { new Vector2(0f, 0f), new Vector2(0.29f, 0f), new Vector2(0.31f, 0.04f), new Vector2(0.29f, 0.09f), new Vector2(0f, 0.09f) },
                new[] { wood, wood, wood, wood, wood }, 24);
            mb.Ellipsoid(new Vector3(0f, 0.1f, 0f), new Vector3(0.27f, 0.24f, 0.27f), glow, 20, 12, null, (p, n) => n.y > 0.55f ? glowHot : glow);
            for (int s = -1; s <= 1; s += 2)
                mb.Ellipsoid(new Vector3(s * 0.1f, 0.315f, 0.03f), new Vector3(0.045f, 0.015f, 0.016f), H("#C98A2E"), 8, 6);     // closed eyes
            mb.Ellipsoid(new Vector3(0f, 0.325f, -0.08f), new Vector3(0.04f, 0.012f, 0.02f), H("#C98A2E"), 8, 6);                // smile
            for (int s = -1; s <= 1; s += 2)
                mb.Ellipsoid(new Vector3(s * 0.17f, 0.265f, -0.06f), new Vector3(0.04f, 0.015f, 0.03f), H("#FFB3A0"), 8, 6);     // cheeks
        }

        static void Mouse(MeshBuilder mb)
        {
            Color g = H("#B5AEC2"), pink = H("#F59AB0");
            mb.Ellipsoid(new Vector3(0f, 0.15f, -0.02f), new Vector3(0.22f, 0.16f, 0.3f), g, 18, 12);
            mb.Ellipsoid(new Vector3(0f, 0.13f, 0.27f), new Vector3(0.1f, 0.09f, 0.1f), g, 12, 8);
            mb.Ellipsoid(new Vector3(0f, 0.14f, 0.365f), Vector3.one * 0.04f, pink, 10, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Ellipsoid(new Vector3(s * 0.15f, 0.24f, 0.13f), new Vector3(0.1f, 0.03f, 0.1f), g, 12, 6, Quaternion.Euler(0f, 0f, -s * 22f));
                mb.Ellipsoid(new Vector3(s * 0.15f, 0.262f, 0.13f), new Vector3(0.065f, 0.02f, 0.065f), pink, 10, 6, Quaternion.Euler(0f, 0f, -s * 22f));
                mb.Ellipsoid(new Vector3(s * 0.07f, 0.225f, 0.27f), Vector3.one * 0.026f, Palette.Ink, 8, 6);
            }
            var tail = new List<Vector3>();
            for (int i = 0; i <= 12; i++) { float t = i / 12f; tail.Add(new Vector3(Mathf.Sin(t * 5.5f) * 0.11f, 0.05f, -0.28f - t * 0.16f)); }
            mb.Tube(tail, 0.03f, 0.018f, pink, 8, true);
        }

        static void Doughnut(MeshBuilder mb)
        {
            Color dough = H("#E7A85C"), icing = H("#FF8FB3");
            var ring = new List<Vector3>(); var top = new List<Vector3>();
            for (int i = 0; i <= 28; i++)
            {
                float a = i / 28f * Mathf.PI * 2f;
                ring.Add(new Vector3(Mathf.Cos(a) * 0.235f, 0.13f, Mathf.Sin(a) * 0.235f));
                float wob = 1f + 0.05f * Mathf.Sin(a * 5f);
                top.Add(new Vector3(Mathf.Cos(a) * 0.235f, 0.175f, Mathf.Sin(a) * 0.235f) * 1f + new Vector3(0f, 0f, 0f) * wob);
            }
            mb.Tube(ring, 0.13f, 0.13f, dough, 14, false);
            mb.Tube(top, 0.105f, 0.105f, icing, 12, false);
            Color[] sp = { H("#FFF4D6"), H("#7FD6C2"), H("#FFD23F"), H("#8CB8FF"), H("#C7A6F7") };
            for (int i = 0; i < 14; i++)
            {
                float a = i * 2.39996f, r = 0.235f + 0.05f * Mathf.Sin(i * 1.7f);
                mb.Ellipsoid(new Vector3(Mathf.Cos(a) * r, 0.272f, Mathf.Sin(a) * r), new Vector3(0.034f, 0.012f, 0.013f), sp[i % sp.Length], 6, 4, Quaternion.Euler(0f, i * 47f, 0f));
            }
        }

        // one stripy sock, heel and toe in a second colour
        static void Sock(MeshBuilder mb)
        {
            Color red = H("#F2594B"), white = H("#FFF6EA"), blue = H("#3D8BEA");
            var pts = new List<Vector3>();
            for (int i = 0; i <= 6; i++) pts.Add(new Vector3(-0.17f, 0.13f, 0.34f - i * 0.075f));
            for (int i = 1; i <= 8; i++) { float a = i / 8f * Mathf.PI * 0.5f; pts.Add(new Vector3(-0.17f + Mathf.Sin(a) * 0.17f, 0.13f, -0.11f - (1f - Mathf.Cos(a)) * 0.17f)); }
            for (int i = 1; i <= 4; i++) pts.Add(new Vector3(i * 0.075f, 0.13f, -0.28f));
            mb.Tube(pts, 0.125f, 0.13f, red, 14, true, t => t < 0.1f ? blue : (t > 0.88f ? blue : (t > 0.44f && t < 0.6f ? blue : (Mathf.Repeat(t * 9f, 1f) < 0.5f ? red : white))));
        }
    }
}

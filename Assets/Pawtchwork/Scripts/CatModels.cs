using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // The cast's own heads and outfits (made by DevTools/concepts/cats/export.py): each cat has its own skull and ears,
    // a painted coat for its face, and what it always wears. Resources/Cats/cat_N.bytes holds five meshes: the head,
    // the bits that belong to the face, the hat, the thing round the neck, the whiskers. The eyes, nose and mouth are
    // still drawn by the cat shader, so every cat can blink, look, yawn and sleep.
    public static class CatModels
    {
        public enum Piece { Head, Face, Hat, Neck, Whiskers }

        public sealed class Head
        {
            public float gap, eyeZ, eyeR, tall, left, earX, earZ, wide, high;       // head space (x right, z up)
            public string iris, iris2, leftIris, leftIris2;
            public bool swirl;
        }

        // clothes on the body: kind 1 pyjamas, 2 a starry cape, 3 a raincoat, 4 a jumper (PawCloth in the cat shader)
        public struct Cloth { public int kind; public float from, to, open; public string a, b; }

        public static readonly Head[] Heads =
        {
            new Head { gap = 0.1984f, eyeZ = -0.0064f, eyeR = 0.1184f, tall = 1.08f, left = 1f, earX = 0.2688f, earZ = 0.192f, wide = 0.4224f, high = 0.32f, iris = "#1657c8", iris2 = "#6fdcff", leftIris = "#1657c8", leftIris2 = "#6fdcff", swirl = false },
            new Head { gap = 0.1728f, eyeZ = -0.0192f, eyeR = 0.1312f, tall = 1.1f, left = 1f, earX = 0.256f, earZ = 0.2048f, wide = 0.3968f, high = 0.32f, iris = "#2f9e34", iris2 = "#d9ff72", leftIris = "#2f9e34", leftIris2 = "#d9ff72", swirl = false },
            new Head { gap = 0.1696f, eyeZ = -0.0128f, eyeR = 0.1088f, tall = 1f, left = 1f, earX = 0.2304f, earZ = 0.2112f, wide = 0.3968f, high = 0.32f, iris = "#c26a10", iris2 = "#ffe066", leftIris = "#c26a10", leftIris2 = "#ffe066", swirl = false },
            new Head { gap = 0.1664f, eyeZ = -0.0128f, eyeR = 0.0992f, tall = 0.95f, left = 1f, earX = 0.2816f, earZ = 0.1536f, wide = 0.4224f, high = 0.2944f, iris = "#d44a10", iris2 = "#ffc04a", leftIris = "#d44a10", leftIris2 = "#ffc04a", swirl = false },
            new Head { gap = 0.1696f, eyeZ = 0f, eyeR = 0.128f, tall = 1.16f, left = 1f, earX = 0.2624f, earZ = 0.192f, wide = 0.3968f, high = 0.32f, iris = "#2f9a56", iris2 = "#b8f08a", leftIris = "#2f9a56", leftIris2 = "#b8f08a", swirl = false },
            new Head { gap = 0.1632f, eyeZ = -0.0064f, eyeR = 0.0992f, tall = 1f, left = 1f, earX = 0.224f, earZ = 0.224f, wide = 0.3712f, high = 0.3328f, iris = "#0f8f86", iris2 = "#8af5df", leftIris = "#0f8f86", leftIris2 = "#8af5df", swirl = false },
            new Head { gap = 0.1568f, eyeZ = -0f, eyeR = 0.112f, tall = 1.05f, left = 1f, earX = 0.2432f, earZ = 0.1728f, wide = 0.3584f, high = 0.32f, iris = "#1f78d8", iris2 = "#9deaff", leftIris = "#1f78d8", leftIris2 = "#9deaff", swirl = false },
            new Head { gap = 0.0978f, eyeZ = -0.023f, eyeR = 0.0633f, tall = 1f, left = 1f, earX = 0.23f, earZ = 0.2415f, wide = 0.46f, high = 0.322f, iris = "#3d8f33", iris2 = "#c0f57a", leftIris = "#3d8f33", leftIris2 = "#c0f57a", swirl = false },
            new Head { gap = 0.1696f, eyeZ = -0.0192f, eyeR = 0.1056f, tall = 1.08f, left = 1f, earX = 0.2432f, earZ = 0.1984f, wide = 0.3968f, high = 0.32f, iris = "#b87a00", iris2 = "#ffe95a", leftIris = "#b87a00", leftIris2 = "#ffe95a", swirl = false },
            new Head { gap = 0.1792f, eyeZ = -0.0512f, eyeR = 0.1312f, tall = 1.12f, left = 1f, earX = 0.2112f, earZ = 0.2112f, wide = 0.4096f, high = 0.3328f, iris = "#2f86e8", iris2 = "#b5f0ff", leftIris = "#2f86e8", leftIris2 = "#b5f0ff", swirl = false },
            new Head { gap = 0.1728f, eyeZ = -0.0128f, eyeR = 0.1088f, tall = 1.05f, left = 0.76f, earX = 0.2432f, earZ = 0.2048f, wide = 0.3968f, high = 0.32f, iris = "#c98a08", iris2 = "#fff07a", leftIris = "#1a8f7c", leftIris2 = "#8cf5d8", swirl = false },
            new Head { gap = 0.1728f, eyeZ = -0.0064f, eyeR = 0.1088f, tall = 1.08f, left = 1f, earX = 0.256f, earZ = 0.2048f, wide = 0.4352f, high = 0.32f, iris = "#3f9a34", iris2 = "#c8f582", leftIris = "#3f9a34", leftIris2 = "#c8f582", swirl = false },
            new Head { gap = 0.1856f, eyeZ = 0f, eyeR = 0.1248f, tall = 1.02f, left = 1f, earX = 0.256f, earZ = 0.2048f, wide = 0.3968f, high = 0.32f, iris = "#5b3fc4", iris2 = "#a6f5c8", leftIris = "#5b3fc4", leftIris2 = "#a6f5c8", swirl = true },
            new Head { gap = 0.1376f, eyeZ = -0.0512f, eyeR = 0.096f, tall = 0.95f, left = 1f, earX = 0.192f, earZ = 0.3072f, wide = 0.32f, high = 0.4096f, iris = "#c79400", iris2 = "#fff27a", leftIris = "#c79400", leftIris2 = "#fff27a", swirl = false },
            new Head { gap = 0.1696f, eyeZ = -0.0192f, eyeR = 0.1152f, tall = 1.12f, left = 1f, earX = 0.224f, earZ = 0.2304f, wide = 0.4096f, high = 0.32f, iris = "#1f9a78", iris2 = "#a8ffd9", leftIris = "#1f9a78", leftIris2 = "#a8ffd9", swirl = false },
        };

        public static Cloth ClothFor(int coat)
        {
            switch (coat)
            {
                case 1: return new Cloth { kind = 2, from = 0.2f, to = 1.12f, open = 0.1f, a = "#5B4BD6", b = "#FFE27A" };
                case 3: return new Cloth { kind = 3, from = 0.2f, to = 1.12f, open = 0.07f, a = "#FFC92E", b = "#FFF3C4" };
                case 7: return new Cloth { kind = 4, from = 0.2f, to = 1.02f, open = 0f, a = "#9B5CC9", b = "#FFE9F4" };
                case 12: return new Cloth { kind = 2, from = 0.2f, to = 1.12f, open = 0.1f, a = "#7B4BE0", b = "#FFE48A" };
                case 13: return new Cloth { kind = 1, from = 0.2f, to = 1.24f, open = 0f, a = "#7CC4F8", b = "#FFFFFF" };
                default: return default;
            }
        }

        // extras in the fur: 1 stars, 2 a waffle tummy, 3 rosettes
        public static int FurExtra(int coat) => coat == 1 ? 1 : coat == 8 ? 2 : coat == 12 ? 3 : 0;
        public static bool PaleTummy(int coat) => coat != 1 && coat != 10;

        static readonly Dictionary<int, Mesh[]> _sets = new Dictionary<int, Mesh[]>();
        static readonly Mesh[] None = new Mesh[5];

        public static Mesh Get(int coat, Piece piece) => Set(coat)[(int)piece];
        public static bool Has(int coat, Piece piece) => Get(coat, piece) != null;
        public static Texture2D Coat(int coat) => Art.Tex("Cats/coat_" + coat);

        static Mesh[] Set(int coat)
        {
            if (coat < 0 || coat >= Heads.Length) return None;
            if (_sets.TryGetValue(coat, out var set) && set[0] != null) return set;
            set = new Mesh[5];
            var data = Art.Bytes("Cats/cat_" + coat);
            if (data != null && data.Length > 8 && data[0] == 'N' && data[1] == 'C') Read(data, coat, set);
            _sets[coat] = set;
            return set;
        }

        static void Read(byte[] d, int coat, Mesh[] set)
        {
            int o = 4, n = System.BitConverter.ToInt32(d, o); o += 4;
            for (int g = 0; g < n && g < set.Length; g++)
            {
                int vn = System.BitConverter.ToInt32(d, o), tn = System.BitConverter.ToInt32(d, o + 4); o += 8;
                var v = new Vector3[vn]; var c = new Color[vn]; var uv1 = new List<Vector4>(vn); var tri = new int[tn * 3];
                for (int i = 0; i < vn; i++, o += 6)
                    v[i] = new Vector3(System.BitConverter.ToInt16(d, o) / 20000f, System.BitConverter.ToInt16(d, o + 2) / 20000f, System.BitConverter.ToInt16(d, o + 4) / 20000f);
                // vertex colours are read as linear by the cat shader (MeshBuilder stores them the same way)
                for (int i = 0; i < vn; i++, o += 3) c[i] = new Color(d[o] / 255f, d[o + 1] / 255f, d[o + 2] / 255f, 1f).linear;
                float part = g == (int)Piece.Head ? CatFactory.PartHead : CatFactory.PartPlain;
                for (int i = 0; i < vn; i++, o++) uv1.Add(new Vector4(0f, part, 0f, (sbyte)d[o] / 127f));
                for (int i = 0; i < tri.Length; i++, o += 2) tri[i % 3 == 0 ? i : i % 3 == 1 ? i + 1 : i - 1] = System.BitConverter.ToUInt16(d, o);     // the models wind the other way
                if (vn == 0) continue;
                var m = new Mesh { name = "Cat" + coat + "_" + (Piece)g };
                m.vertices = v; m.colors = c; m.uv = new Vector2[vn]; m.SetUVs(1, uv1); m.triangles = tri;
                m.RecalculateNormals(); m.RecalculateBounds();
                set[g] = m;
            }
        }

        // the face rig's numbers follow the new heads (called once by Cast)
        public static void Fit(Persona[] cast)
        {
            for (int i = 0; i < cast.Length && i < Heads.Length; i++)
            {
                var h = Heads[i]; var p = cast[i];
                float s = i == 7 ? 0.82f : 1f;              // Plum's small face in the middle of a very big head
                p.faceScale = s;
                p.eyeGap = h.gap / s; p.eyeY = (h.eyeZ + 0.045f) / s - 0.045f; p.eyeSize = h.eyeR / 0.09f / Look.EyeBoost / s; p.eyeTall = h.tall; p.eyeLeft = h.left;
                p.mark = FaceMark.None;                     // painted on, or worn
            }
        }

        // the material's part: painted head, two-tone eyes, fur extras, clothes
        public static void Dress(Material m, int coat, bool clothes)
        {
            if (coat < 0 || coat >= Heads.Length) return;
            var h = Heads[coat];
            var tex = Coat(coat);
            if (tex != null) { m.SetTexture("_FaceTex", tex); m.SetVector("_FaceMap", new Vector4(-0.62f, -0.46f, 1f / 1.24f, 1f)); }
            Eyes(m, Palette.Hex(h.iris), Palette.Hex(h.iris2), Palette.Hex(h.leftIris), Palette.Hex(h.leftIris2));
            m.SetVector("_EyeFx", new Vector4(h.swirl ? 1f : 0f, 0f, 0f, 0f));
            var b = m.GetVector("_BodyA");
            m.SetVector("_BodyA", new Vector4(0f, b.y, FurExtra(coat), PaleTummy(coat) ? 1f : 0f));
            m.SetVector("_EarPivot", new Vector4(h.earX, h.earZ, 0f, 0f));
            var c = clothes ? ClothFor(coat) : default;
            m.SetVector("_ClothC", new Vector4(c.from, c.to, c.kind, c.open));
            if (c.kind > 0) { m.SetColor("_ClothA", Palette.Hex(c.a)); m.SetColor("_ClothB", Palette.Hex(c.b)); }
        }

        public static void Eyes(Material m, Color top, Color bottom, Color leftTop, Color leftBottom)
        {
            m.SetColor("_EyeColor", top); m.SetColor("_EyeColor2", bottom);
            m.SetColor("_EyeColorB", leftTop); m.SetColor("_EyeColorB2", leftBottom);
        }

        // one plain colour (your own cat's eyes): deeper at the top, brighter at the bottom
        public static void Eyes(Material m, Color c)
        {
            Color top = Color.Lerp(c, Color.black, 0.35f), bottom = Color.Lerp(c, Color.white, 0.45f);
            Eyes(m, top, bottom, top, bottom);
        }
    }
}

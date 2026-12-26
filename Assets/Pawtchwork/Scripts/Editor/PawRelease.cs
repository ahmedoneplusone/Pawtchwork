using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Pawtchwork.EditorTools
{
    // v1.2 release prep: display/body fonts + outline presets, the painted app icon for every platform
    // (Android adaptive foreground/background, round and legacy; iOS), version numbers and an audio reimport.
    public static class PawRelease
    {
        const string Root = "Assets/Pawtchwork";
        const string Fonts = Root + "/Resources/Fonts";
        const string IconDir = Root + "/Icon";

        [MenuItem("Pawtchwork/Prepare v1.2 Release")]
        public static string Prepare()
        {
            var log = new List<string>();
            log.Add(MakeFonts());
            log.Add(MakeIcons());
            log.Add(SetVersion());
            AssetDatabase.ImportAsset(Root + "/Resources/Audio", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
            string s = string.Join("\n", log);
            Debug.Log("[PawRelease]\n" + s);
            return s;
        }

        public static string SetVersion()
        {
            PlayerSettings.bundleVersion = "2.2.0";
            PlayerSettings.Android.bundleVersionCode = 20;
            PlayerSettings.iOS.buildNumber = "20";
            return "version 2.2.0 (20)";
        }

        // ------------------------------------------------------------------ fonts
        public static string MakeFonts()
        {
            var r = new List<string>
            {
                MakeFont(Fonts + "/LilitaOne-Regular.ttf", Fonts + "/LilitaOne SDF.asset"),
                MakeFont(Fonts + "/Fredoka-SemiBold.ttf", Fonts + "/Fredoka SDF.asset"),
                MakeFont(Fonts + "/Fredoka-Bold.ttf", Fonts + "/FredokaBold SDF.asset"),
            };
            r.Add(MakePreset(Fonts + "/LilitaOne SDF.asset", Fonts + "/LilitaOne Outline.mat", 0.24f, true, 0.18f));
            r.Add(MakePreset(Fonts + "/LilitaOne SDF.asset", Fonts + "/LilitaOne NameTag.mat", 0.3f, false, 0.2f));
            r.Add(MakePreset(Fonts + "/FredokaBold SDF.asset", Fonts + "/FredokaBold Outline.mat", 0.22f, false, 0.12f));
            return string.Join("; ", r);
        }

        static string MakeFont(string ttfPath, string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null) return "font ok: " + Path.GetFileName(assetPath);
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null) return "MISSING ttf " + ttfPath;
            var fa = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (fa == null) return "CreateFontAsset failed for " + ttfPath;
            fa.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(fa, assetPath);
            if (fa.material != null) { fa.material.name = fa.name + " Material"; AssetDatabase.AddObjectToAsset(fa.material, fa); }
            if (fa.atlasTextures != null)
                foreach (var t in fa.atlasTextures)
                    if (t != null) { t.name = fa.name + " Atlas"; AssetDatabase.AddObjectToAsset(t, fa); }
            fa.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·…’");
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return "font created: " + Path.GetFileName(assetPath);
        }

        // outline (+ drop shadow) material presets saved as assets, so the shader variants ship in builds
        static string MakePreset(string fontPath, string matPath, float outline, bool underlay, float dilate)
        {
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (fa == null || fa.material == null) return "MISSING font for " + Path.GetFileName(matPath);
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            bool create = m == null;
            if (create) m = new Material(fa.material);
            else { m.shader = fa.material.shader; m.CopyPropertiesFromMaterial(fa.material); }
            m.name = Path.GetFileNameWithoutExtension(matPath);
            m.EnableKeyword(ShaderUtilities.Keyword_Outline);
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, outline);
            m.SetColor(ShaderUtilities.ID_OutlineColor, Palette.Ink);
            m.SetFloat(ShaderUtilities.ID_FaceDilate, dilate);
            if (underlay)
            {
                m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                m.SetColor(ShaderUtilities.ID_UnderlayColor, Palette.WithAlpha(Palette.Ink, 0.55f));
                m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.75f);
                m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.35f);
                m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.05f);
            }
            if (create) AssetDatabase.CreateAsset(m, matPath);
            else EditorUtility.SetDirty(m);
            return (create ? "preset created: " : "preset updated: ") + Path.GetFileName(matPath);
        }

        // ------------------------------------------------------------------ app icon
        static Color H(string s) => Palette.Hex(s);

        static float Sm(float d, float px) => Mathf.Clamp01(0.5f - d / px);

        static float Ellipse(Vector2 p, Vector2 c, Vector2 r)
        {
            Vector2 q = new Vector2((p.x - c.x) / r.x, (p.y - c.y) / r.y);
            return (q.magnitude - 1f) * Mathf.Min(r.x, r.y);
        }

        static float RoundRect(Vector2 p, Vector2 c, Vector2 half, float rad)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - c.x) - half.x + rad, Mathf.Abs(p.y - c.y) - half.y + rad);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - rad;
        }

        static float Seg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        static float Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d = Mathf.Min(Seg(p, a, b), Mathf.Min(Seg(p, b, c), Seg(p, c, a)));
            float s1 = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
            float s2 = (c.x - b.x) * (p.y - b.y) - (c.y - b.y) * (p.x - b.x);
            float s3 = (a.x - c.x) * (p.y - c.y) - (a.y - c.y) * (p.x - c.x);
            bool inside = (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
            return inside ? -d : d;
        }

        static Color Over(Color dst, Color src, float a)
        {
            a *= src.a;
            float outA = a + dst.a * (1f - a);
            if (outA <= 1e-5f) return new Color(0, 0, 0, 0);
            Color c = (src * a + dst * dst.a * (1f - a)) / outA;
            c.a = outA;
            return c;
        }

        // patchwork quilt background: pastel patches with stitches on a warm cream ground
        static Color Background(Vector2 p, float px)
        {
            Color c = Color.Lerp(H("#FFF1DE"), H("#FFE2CC"), (1f - p.y) * 0.5f);
            Color[] cols = { H("#FF9EB8"), H("#FFCF6E"), H("#86D9C8"), H("#9CC8FF"), H("#C7A6F7"), H("#FFB38A"), H("#B4E58C"), H("#FF8F8F"), H("#FFCF6E") };
            float cell = 2f / 3f, gap = 0.035f;
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                {
                    Vector2 ctr = new Vector2(-1f + cell * (i + 0.5f), -1f + cell * (j + 0.5f));
                    float d = RoundRect(p, ctr, Vector2.one * (cell * 0.5f - gap), 0.09f);
                    if (d > px) continue;
                    Color pc = cols[(i + j * 3) % cols.Length];
                    Vector2 l = p - ctr;
                    int pat = (i * 2 + j) % 3;
                    if (pat == 0 && Mathf.Repeat(l.x * 7f + 100f, 1f) < 0.45f) pc = Color.Lerp(pc, Color.white, 0.35f);
                    if (pat == 1) { Vector2 g = new Vector2(Mathf.Repeat(l.x * 6f + 100.5f, 1f) - 0.5f, Mathf.Repeat(l.y * 6f + 100.5f, 1f) - 0.5f); if (g.magnitude < 0.2f) pc = Color.Lerp(pc, Color.white, 0.55f); }
                    if (pat == 2 && Mathf.Repeat((l.x + l.y) * 5f + 100f, 1f) < 0.4f) pc = Color.Lerp(pc, Color.white, 0.3f);
                    float stitch = Mathf.Abs(d + 0.045f) - 0.008f;
                    float along = Mathf.Abs(l.x) > Mathf.Abs(l.y) ? l.y : l.x;
                    if (stitch < 0f && Mathf.Repeat(along * 16f + 100f, 1f) < 0.55f) pc = Color.Lerp(pc, Color.white, 0.9f);
                    float edge = Mathf.Clamp01(-d / 0.08f);
                    pc *= Mathf.Lerp(0.88f, 1f, edge);
                    pc.a = 1f;
                    c = Over(c, pc, Sm(d, px));
                }
            c.a = 1f;
            return c;
        }

        // a sleepy marmalade cat face with a little "z" (k scales the face)
        static Color Foreground(Vector2 p, float px, float k)
        {
            Vector2 q = p / k;
            float pq = px / k;
            Color ink = H("#3E2C3F"), fur = H("#F7A33C"), mark = H("#DD7428"), cream = H("#FFF3E2"), pink = H("#F7A0A8"), nose = H("#F4848E");
            Color c = new Color(0, 0, 0, 0);
            float head = Ellipse(q, new Vector2(0f, -0.1f), new Vector2(0.66f, 0.54f));
            float earL = Tri(q, new Vector2(-0.6f, 0.06f), new Vector2(-0.44f, 0.66f), new Vector2(-0.12f, 0.36f)) - 0.05f;
            float earR = Tri(q, new Vector2(0.6f, 0.06f), new Vector2(0.44f, 0.66f), new Vector2(0.12f, 0.36f)) - 0.05f;
            float body = Mathf.Min(head, Mathf.Min(earL, earR));
            // soft drop shadow, ink outline, fur
            c = Over(c, H("#5B3A4A"), Sm(Ellipse(q, new Vector2(0.02f, -0.16f), new Vector2(0.7f, 0.57f)) - 0.02f, pq * 6f) * 0.25f);
            c = Over(c, ink, Sm(body - 0.045f, pq));
            c = Over(c, fur, Sm(body, pq));
            float innerL = Tri(q, new Vector2(-0.5f, 0.14f), new Vector2(-0.42f, 0.54f), new Vector2(-0.2f, 0.34f)) - 0.02f;
            float innerR = Tri(q, new Vector2(0.5f, 0.14f), new Vector2(0.42f, 0.54f), new Vector2(0.2f, 0.34f)) - 0.02f;
            c = Over(c, pink, Sm(Mathf.Max(Mathf.Min(innerL, innerR), head * -1f - 0.02f), pq));
            // tabby forehead stripes
            float st = Mathf.Min(RoundRect(q, new Vector2(0f, 0.27f), new Vector2(0.045f, 0.11f), 0.045f),
                Mathf.Min(RoundRect(q, new Vector2(-0.16f, 0.24f), new Vector2(0.04f, 0.085f), 0.04f), RoundRect(q, new Vector2(0.16f, 0.24f), new Vector2(0.04f, 0.085f), 0.04f)));
            c = Over(c, mark, Sm(Mathf.Max(st, head), pq));
            for (int s = -1; s <= 1; s += 2)
            {
                float cheek = RoundRect(q, new Vector2(s * 0.6f, -0.12f), new Vector2(0.09f, 0.03f), 0.03f);
                c = Over(c, mark, Sm(Mathf.Max(cheek, head), pq));
            }
            // muzzle, blush
            float muz = Mathf.Min(Ellipse(q, new Vector2(-0.1f, -0.27f), new Vector2(0.16f, 0.12f)), Ellipse(q, new Vector2(0.1f, -0.27f), new Vector2(0.16f, 0.12f)));
            c = Over(c, cream, Sm(muz, pq));
            for (int s = -1; s <= 1; s += 2) c = Over(c, H("#FF8FA3"), Sm(Ellipse(q, new Vector2(s * 0.4f, -0.2f), new Vector2(0.1f, 0.06f)), pq * 3f) * 0.75f);
            // sleepy closed eyes (smiling arcs)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 e = q - new Vector2(s * 0.26f, -0.04f);
                float arc = Mathf.Abs(e.magnitude - 0.1f) - 0.026f;
                if (e.y > 0.01f) arc = Mathf.Max(arc, (e.y - 0.01f) * 2f);
                c = Over(c, ink, Sm(arc, pq));
            }
            // nose and mouth
            c = Over(c, nose, Sm(Ellipse(q, new Vector2(0f, -0.18f), new Vector2(0.06f, 0.04f)), pq));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 m = q - new Vector2(s * 0.055f, -0.25f);
                float ma = Mathf.Abs(m.magnitude - 0.055f) - 0.014f;
                if (m.y > 0.005f) ma = Mathf.Max(ma, (m.y - 0.005f) * 2f);
                c = Over(c, ink, Sm(ma, pq));
            }
            // whiskers
            for (int s = -1; s <= 1; s += 2)
                for (int w = 0; w < 2; w++)
                {
                    Vector2 a = new Vector2(s * 0.32f, -0.24f - w * 0.06f), b = new Vector2(s * 0.62f, -0.2f - w * 0.12f);
                    c = Over(c, ink, Sm(Seg(q, a, b) - 0.01f, pq) * 0.7f);
                }
            // "z" bubble
            Vector2 zc = new Vector2(0.62f, 0.66f);
            c = Over(c, ink, Sm(Ellipse(q, zc, new Vector2(0.2f, 0.2f)) - 0.035f, pq));
            c = Over(c, Color.white, Sm(Ellipse(q, zc, new Vector2(0.2f, 0.2f)), pq));
            Vector2 z0 = zc + new Vector2(-0.08f, 0.07f), z1 = zc + new Vector2(0.08f, 0.07f), z2 = zc + new Vector2(-0.08f, -0.07f), z3 = zc + new Vector2(0.08f, -0.07f);
            float zd = Mathf.Min(Seg(q, z0, z1), Mathf.Min(Seg(q, z1, z2), Seg(q, z2, z3))) - 0.025f;
            c = Over(c, H("#8C7BF0"), Sm(zd, pq));
            return c;
        }

        static Texture2D SavePng(string path, System.Func<Vector2, float, Color> paint, int S = 1024)
        {
            var px = new Color[S * S];
            float pix = 2f / S;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / S * 2f - 1f, (y + 0.5f) / S * 2f - 1f);
                    px[y * S + x] = paint(p, pix);
                }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.isReadable = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D ImportIcon(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.isReadable = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static string MakeIcons()
        {
            Directory.CreateDirectory(IconDir);
            // The Nyatto icon (from 2.0.4, chosen 14 Nov 2026): T06, a tuxedo kitten with teal eyes peeking over the quilt with a pink
            // yarn ball. Drawn as SVG and rendered with Chromium by Tools/Icon/Cute (make_unity_icons_t06.py), kept as PNGs in the Icon
            // folder: the full icon plus the Android adaptive background (the quilt, full bleed) and foreground (cat, front quilt, yarn,
            // at 62% so circle masks keep the ears and the yarn). They are only (re)imported here, never regenerated.
            // 2.0.3 had the ginger J-piece cat from Tools/Icon/LPiece (backup in _pawtools/icon_backup_203).
            var full = ImportIcon(IconDir + "/AppIcon.png");
            var bg = ImportIcon(IconDir + "/AppIconBackground.png");
            var fg = ImportIcon(IconDir + "/AppIconForeground.png");

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);
            PlayerSettings.SetIcons(NamedBuildTarget.iOS, new[] { full }, IconKind.Any);

            var t = NamedBuildTarget.Android;
            var adaptive = PlayerSettings.GetPlatformIcons(t, AndroidPlatformIconKind.Adaptive);
            foreach (var icon in adaptive) icon.SetTextures(bg, fg);
            PlayerSettings.SetPlatformIcons(t, AndroidPlatformIconKind.Adaptive, adaptive);
            AssetDatabase.SaveAssets();
            return $"icons: adaptive {adaptive.Length} (Unity 6.6 builds round/legacy launcher icons from the adaptive layers)";
        }
    }
}

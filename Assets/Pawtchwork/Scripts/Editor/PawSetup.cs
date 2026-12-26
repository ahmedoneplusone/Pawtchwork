using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;

namespace Pawtchwork.EditorTools
{
    // One-shot project setup + build entry points. Safe to run repeatedly.
    public static class PawSetup
    {
        const string Root = "Assets/Pawtchwork";
        const string ScenePath = Root + "/Scenes/Main.unity";
        const string IconPath = Root + "/Icon/AppIcon.png";
        public const string BundleId = "com.alhaq.meowsaic";

        [MenuItem("Pawtchwork/1. Import TMP Essentials")]
        public static string ImportTmp()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) return "TMP essentials already present";
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            return "TMP essentials import started";
        }

        [MenuItem("Pawtchwork/2. Setup Project")]
        public static string Run()
        {
            var log = new List<string>();
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Icon");
            Directory.CreateDirectory(Root + "/Resources/Fonts");
            log.Add(MakeFonts());
            log.Add(MakeScene());
            log.Add(ConfigurePlayer());
            log.Add(ConfigureUrp());
            log.Add(PawRelease.MakeIcons());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            string s = string.Join("\n", log);
            Debug.Log("[PawSetup]\n" + s);
            return s;
        }

        // ------------------------------------------------------------------ fonts
        static string MakeFonts()
        {
            string a = MakeFont(Root + "/Resources/Fonts/Sniglet-ExtraBold.ttf", Root + "/Resources/Fonts/SnigletBold SDF.asset");
            string b = MakeFont(Root + "/Resources/Fonts/Sniglet-Regular.ttf", Root + "/Resources/Fonts/SnigletRegular SDF.asset");
            return a + "; " + b;
        }

        static string MakeFont(string ttfPath, string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null) return "font ok: " + Path.GetFileName(assetPath);
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null) return "MISSING ttf " + ttfPath;
            var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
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

        // ------------------------------------------------------------------ scene
        static string MakeScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Pawtchwork");
            go.AddComponent<GameController>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            return "scene saved: " + ScenePath;
        }

        // ------------------------------------------------------------------ player settings
        static string ConfigurePlayer()
        {
            PlayerSettings.companyName = "Alhaq";
            PlayerSettings.productName = "Nyatto";      // renamed from Meowsaic on 14 Nov 2026; the bundle id stays com.alhaq.meowsaic
            PlayerSettings.bundleVersion = "2.3.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.Android.bundleVersionCode = 21;
            PlayerSettings.iOS.buildNumber = "21";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.runInBackground = true;
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.backgroundColor = Palette.Wall;
            return "player settings: " + BundleId + ", portrait, IL2CPP, ARM64";
        }

        // ------------------------------------------------------------------ URP assets
        static string ConfigureUrp()
        {
            var report = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                var so = new SerializedObject(asset);
                bool mobile = path.Contains("Mobile");
                Set(so, "m_SupportsHDR", true, report);
                SetInt(so, "m_MSAA", 4, report);
                Set(so, "m_MainLightShadowsSupported", true, report);
                SetInt(so, "m_MainLightShadowmapResolution", 2048, report);
                SetFloat(so, "m_ShadowDistance", 32f, report);
                SetInt(so, "m_ShadowCascadeCount", mobile ? 1 : 2, report);
                Set(so, "m_SoftShadowsSupported", true, report);
                SetFloat(so, "m_RenderScale", 1f, report);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                report.Add("tuned " + Path.GetFileName(path));
            }
            // quality: use the mobile tier on device and in the Editor so captures match phones
            var names = QualitySettings.names;
            int mobileIdx = System.Array.FindIndex(names, n => n.ToLower().Contains("mobile"));
            if (mobileIdx >= 0)
            {
                QualitySettings.SetQualityLevel(mobileIdx, true);
                var qs = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("ProjectSettings/QualitySettings.asset"));
                var map = qs.FindProperty("m_PerPlatformDefaultQuality");
                if (map != null)
                {
                    for (int i = 0; i < map.arraySize; i++)
                    {
                        var e = map.GetArrayElementAtIndex(i);
                        var k = e.FindPropertyRelative("first");
                        var v = e.FindPropertyRelative("second");
                        if (k != null && v != null && (k.stringValue == "Android" || k.stringValue == "iPhone" || k.stringValue == "Standalone"))
                            v.intValue = mobileIdx;
                    }
                    qs.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            report.Add("quality tiers: " + string.Join(",", names) + " -> " + (mobileIdx >= 0 ? names[mobileIdx] : "unchanged"));
            return string.Join("; ", report);
        }

        static void Set(SerializedObject so, string prop, bool v, List<string> r) { var p = so.FindProperty(prop); if (p != null) p.boolValue = v; else r.Add("missing " + prop); }
        static void SetInt(SerializedObject so, string prop, int v, List<string> r) { var p = so.FindProperty(prop); if (p != null) p.intValue = v; else r.Add("missing " + prop); }
        static void SetFloat(SerializedObject so, string prop, float v, List<string> r) { var p = so.FindProperty(prop); if (p != null) p.floatValue = v; else r.Add("missing " + prop); }

        // ------------------------------------------------------------------ app icon (painted, original "Mochi" face on quilt patches)
        static string MakeIcon()
        {
            const int S = 1024;
            var px = new Color[S * S];
            Color[] patch = { Palette.Fabric[0], Palette.Fabric[1], Palette.Fabric[2], Palette.Fabric[3] };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
                    int q = (u < 0.5f ? 0 : 1) + (v < 0.5f ? 0 : 2);
                    Color c = patch[q];
                    float cu = Mathf.Repeat(u * 2f, 1f), cv = Mathf.Repeat(v * 2f, 1f);
                    // tiny dots on two patches
                    if (q == 1 || q == 2)
                    {
                        float du = Mathf.Repeat(u * 12f, 1f) - 0.5f, dv = Mathf.Repeat(v * 12f, 1f) - 0.5f;
                        if (du * du + dv * dv < 0.04f) c = Color.Lerp(c, Color.white, 0.55f);
                    }
                    float edge = Mathf.Min(Mathf.Min(cu, 1 - cu), Mathf.Min(cv, 1 - cv));
                    bool stitchLine = edge > 0.055f && edge < 0.068f;
                    bool dash = Mathf.Repeat((cu + cv) * 18f, 1f) < 0.55f;
                    if (stitchLine && dash) c = Color.Lerp(c, Palette.Thread, 0.85f);
                    px[y * S + x] = c;
                }
            // face
            Vector2 C = new Vector2(0.5f, 0.44f);
            Color fur = Palette.Coats[0].baseC, patchC = Palette.Coats[0].mark, outline = Palette.Hex("#5C4A63");
            float Face(Vector2 p) { Vector2 d = p - C; return Mathf.Sqrt(d.x * d.x / (0.34f * 0.34f) + d.y * d.y / (0.28f * 0.28f)) - 1f; }
            float Ear(Vector2 p, float s)
            {
                Vector2 a = new Vector2(0.5f + s * 0.17f, 0.6f), b = new Vector2(0.5f + s * 0.31f, 0.86f), c2 = new Vector2(0.5f + s * 0.34f, 0.56f);
                return Tri(p, a, b, c2) - 0.035f;
            }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / S, (y + 0.5f) / S);
                    float face = Face(p) * 0.28f;
                    float ears = Mathf.Min(Ear(p, -1f), Ear(p, 1f));
                    float body = Mathf.Min(face, ears);
                    Color c = px[y * S + x];
                    float px1 = 1.5f / S;
                    if (body < 0.012f) c = Color.Lerp(c, outline, Mathf.Clamp01((0.012f - body) / px1));
                    if (body < 0f)
                    {
                        Color fc = fur;
                        Vector2 pp = p - new Vector2(0.66f, 0.62f);
                        if (pp.magnitude < 0.16f) fc = patchC;
                        float inner = Mathf.Min(Ear(p + new Vector2(0f, 0.02f), -1f) + 0.03f, Ear(p + new Vector2(0f, 0.02f), 1f) + 0.03f);
                        if (inner < 0f && face > 0f) fc = Palette.InnerEar;
                        c = Color.Lerp(c, fc, Mathf.Clamp01(-body / px1));
                    }
                    // blush
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector2 b = p - new Vector2(0.5f + s * 0.2f, 0.38f);
                        if (b.x * b.x / 0.0036f + b.y * b.y / 0.0016f < 1f && body < 0f) c = Color.Lerp(c, Palette.Blush, 0.6f);
                    }
                    // happy closed eyes (arches)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector2 e = p - new Vector2(0.5f + s * 0.13f, 0.44f);
                        float ring = Mathf.Abs(e.magnitude - 0.055f);
                        if (ring < 0.012f && e.y > -0.005f) c = Color.Lerp(c, Palette.Eye, Mathf.Clamp01((0.012f - ring) / px1));
                    }
                    // nose + mouth
                    Vector2 n = p - new Vector2(0.5f, 0.385f);
                    if (n.x * n.x / 0.0009f + n.y * n.y / 0.0004f < 1f) c = Palette.Coats[0].nose;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector2 m = p - new Vector2(0.5f + s * 0.028f, 0.36f);
                        float ring = Mathf.Abs(m.magnitude - 0.028f);
                        if (ring < 0.007f && m.y < 0.004f) c = Color.Lerp(c, Palette.Mouth, Mathf.Clamp01((0.007f - ring) / px1));
                    }
                    px[y * S + x] = c;
                }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(IconPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(IconPath);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            return "icon: " + IconPath;
        }

        static float Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            // signed distance to a triangle (negative inside)
            Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
            Vector2 v0 = p - a, v1 = p - b, v2 = p - c;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(Vector2.Min(new Vector2(pq0.sqrMagnitude, s * (v0.x * e0.y - v0.y * e0.x)),
                new Vector2(pq1.sqrMagnitude, s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(pq2.sqrMagnitude, s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        // ------------------------------------------------------------------ editor convenience: portrait phone Game view
        [MenuItem("Pawtchwork/Game View: Phone Portrait")]
        public static string SetPortraitGameView() => SetGameViewSize(1080, 1920, "Pawtchwork Phone 1080x1920");

        public static string SetGameViewSize(int w, int h, string label)
        {
            var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
            var asm = typeof(UnityEditor.Editor).Assembly;
            var gvType = asm.GetType("UnityEditor.GameView");
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var sizeType = asm.GetType("UnityEditor.GameViewSize");
            var sizeKind = asm.GetType("UnityEditor.GameViewSizeType");
            if (gvType == null || sizesType == null || sizeType == null || sizeKind == null) return "game view types not found";
            var single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var instance = single.GetProperty("instance", flags).GetValue(null);
            var groupType = (GameViewSizeGroupType)sizesType.GetProperty("currentGroupType", flags).GetValue(instance);
            var group = sizesType.GetMethod("GetGroup", flags).Invoke(instance, new object[] { (int)groupType });
            var gtype = group.GetType();
            int total = (int)gtype.GetMethod("GetTotalCount", flags).Invoke(group, null);
            int found = -1;
            for (int i = 0; i < total; i++)
            {
                var s = gtype.GetMethod("GetGameViewSize", flags).Invoke(group, new object[] { i });
                int sw = (int)sizeType.GetProperty("width", flags).GetValue(s), sh = (int)sizeType.GetProperty("height", flags).GetValue(s);
                if (sw == w && sh == h) { found = i; break; }
            }
            if (found < 0)
            {
                var ctor = sizeType.GetConstructor(new[] { sizeKind, typeof(int), typeof(int), typeof(string) });
                var size = ctor.Invoke(new object[] { System.Enum.ToObject(sizeKind, 1), w, h, label });
                gtype.GetMethod("AddCustomSize", flags).Invoke(group, new[] { size });
                found = (int)gtype.GetMethod("GetTotalCount", flags).Invoke(group, null) - 1;
            }
            var gv = EditorWindow.GetWindow(gvType, false, "Game", false);
            var prop = gvType.GetProperty("selectedSizeIndex", flags);
            if (prop != null) prop.SetValue(gv, found);
            else gvType.GetMethod("SizeSelectionCallback", flags)?.Invoke(gv, new object[] { found, null });
            gv.Repaint();
            return "game view size index " + found + " (" + w + "x" + h + ")";
        }

        // ------------------------------------------------------------------ builds
        [MenuItem("Pawtchwork/Build Android APK")]
        public static string BuildAndroid()
        {
            Directory.CreateDirectory("Builds/Android");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Android/Pawtchwork.apk",
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(opts);
            return Summ(report);
        }

        [MenuItem("Pawtchwork/Export iOS Xcode Project")]
        public static string BuildIos()
        {
            Directory.CreateDirectory("Builds/iOS");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/iOS/Pawtchwork",
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            return Summ(report);
        }

        static string Summ(BuildReport r)
        {
            var s = r.summary;
            string msg = $"{s.platform}: {s.result} · {s.totalSize / (1024f * 1024f):F1} MB · {s.totalTime.TotalSeconds:F0}s · errors {s.totalErrors} · {s.outputPath}";
            Debug.Log("[PawBuild] " + msg);
            return msg;
        }
    }
}

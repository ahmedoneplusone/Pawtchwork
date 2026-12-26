using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Pawtchwork
{
    // A cat's portrait, taken from its real 3D head: ears up, facing us, with one smooth ink line drawn round it (the
    // whiskers get only a thin one). The fifteen pictures in Resources/Cut were made with it; your own cat's is made
    // on the phone, because it can wear any coat, eyes, hat and collar.
    public static class Portrait
    {
        const int Layer = 31;

        static Vector4 Box(Bounds bb, Quaternion q, Vector3 o)
        {
            var v = new Vector4(1e9f, 1e9f, -1e9f, -1e9f);
            for (int i = 0; i < 8; i++)
            {
                var p = new Vector3((i & 1) == 0 ? bb.min.x : bb.max.x, (i & 2) == 0 ? bb.min.y : bb.max.y, (i & 4) == 0 ? bb.min.z : bb.max.z);
                var l = Quaternion.Inverse(q) * (p - o);
                v.x = Mathf.Min(v.x, l.x); v.y = Mathf.Min(v.y, l.y); v.z = Mathf.Max(v.z, l.x); v.w = Mathf.Max(v.w, l.y);
            }
            return v;
        }

        static Color32[] Grab(Camera cam, RenderTexture rt, Color bg)
        {
            cam.backgroundColor = bg;
            cam.Render();
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = was;
            var px = t.GetPixels32();
            UnityEngine.Object.Destroy(t);
            return px;
        }

        public static IEnumerator Make(CatDef def, int size, Action<Texture2D> done)
        {
            var go = new GameObject("Portrait");
            var cv = go.AddComponent<CatView>();
            cv.Init(def, 190);
            cv.Teleport(new Vector3(400f, 0f, 400f), 0, 1f);
            cv.ShowBubbles(false);
            for (int f = 0; f < 3; f++) yield return null;
            if (go == null) yield break;
            cv.enabled = false;
            foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = Layer;
            var head = cv.HeadT;
            Renderer whiskers = null;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.transform.IsChildOf(head)) { r.enabled = false; continue; }
                if (r.name == "Whiskers") whiskers = r;
                // only the head itself: the ink shell round it is drawn afterwards, smoothly
                if (r.sharedMaterials.Length > 1) r.sharedMaterials = new[] { r.sharedMaterials[0] };
                if (r.name.EndsWith("Ink")) r.enabled = false;
            }
            Vector3 faceN = head.up, earsUp = head.forward, hc = head.position;
            var rot = Quaternion.LookRotation(-faceN, earsUp);
            Vector4 hb = new Vector4(-0.4f, -0.4f, 0.4f, 0.4f), cb = new Vector4(1e9f, 1e9f, -1e9f, -1e9f);
            foreach (var r in head.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r == whiskers) continue;
                var bx = Box(r.bounds, rot, hc);
                if (r.name == "HeadMesh") hb = bx;
                cb = new Vector4(Mathf.Min(cb.x, bx.x), Mathf.Min(cb.y, bx.y), Mathf.Max(cb.z, bx.z), Mathf.Max(cb.w, bx.w));
            }
            // your own cat's collar, bow or scarf peeks out under its chin
            if (def.own && cv.NeckT != null)
            {
                var n = cv.NeckT;
                n.SetParent(head, false);
                bool fish = def.look.NeckKind == Accessory.Fish;
                n.localPosition = new Vector3(0f, 0.2f, fish ? -0.17f : def.look.NeckKind == Accessory.Bow ? -0.335f : -0.3f); n.localRotation = Quaternion.identity; n.localScale = Vector3.one;
                foreach (var r in n.GetComponentsInChildren<Renderer>())
                {
                    r.enabled = true;
                    if (r.sharedMaterials.Length > 1) r.sharedMaterials = new[] { r.sharedMaterials[0] };
                    var bx = Box(r.bounds, rot, hc);
                    cb.y = Mathf.Min(cb.y, bx.y);
                }
            }
            float half = Mathf.Max((hb.z - hb.x) / 0.76f * 0.5f, (cb.w - cb.y) / 0.9f * 0.5f);
            Vector2 mid = new Vector2((hb.x + hb.z) * 0.5f, (cb.y + cb.w) * 0.5f);
            Texture2D pic = Shoot(rot, hc + rot * new Vector3(mid.x, mid.y, 0f) + faceN * 6f, half * 1.12f, size, whiskers);
            UnityEngine.Object.Destroy(go);
            yield return null;
            done(pic);
        }

        // one thing alone (a hat, a collar), a little from the front
        public static IEnumerator Thing(Mesh mesh, Material mat, int size, Action<Texture2D> done)
        {
            var go = new GameObject("Thing") { layer = Layer };
            go.transform.position = new Vector3(420f, 0f, 400f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            yield return null;
            var rot = Quaternion.LookRotation(new Vector3(0f, -1f, 0.25f), Vector3.forward);
            var c = r.bounds.center;
            var b = Box(r.bounds, rot, c);
            var pic = Shoot(rot, c - rot * Vector3.forward * 6f, Mathf.Max(b.z - b.x, b.w - b.y) * 0.5f * 1.1f, size, null);
            UnityEngine.Object.Destroy(go);
            done(pic);
        }

        static Texture2D Shoot(Quaternion rot, Vector3 at, float half, int size, Renderer whiskers)
        {
            var camGo = new GameObject("PortraitCam");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.cullingMask = 1 << Layer;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 20f;
            cam.orthographicSize = half;
            camGo.transform.rotation = rot;
            camGo.transform.position = at;
            int R = size * 2;
            var rt = new RenderTexture(R, R, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;

            // the same soft daylight for every portrait, whatever room is on the screen
            var keepMask = Shader.GetGlobalTexture("_PawLightMask");
            var keepDir = Shader.GetGlobalVector("_PawLightDir");
            Look.PortraitLight(true);
            if (whiskers != null) whiskers.enabled = false;
            var b0 = Grab(cam, rt, Color.black); var w0 = Grab(cam, rt, Color.white);
            var b1 = b0; var w1 = w0;
            if (whiskers != null) { whiskers.enabled = true; b1 = Grab(cam, rt, Color.black); w1 = Grab(cam, rt, Color.white); }
            Look.PortraitLight(false);
            Shader.SetGlobalTexture("_PawLightMask", keepMask); Shader.SetGlobalVector("_PawLightDir", keepDir);
            cam.targetTexture = null;
            UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(camGo);
            return Compose(b0, w0, b1, w1, R, size);
        }

        static float A(Color32 b, Color32 w) => Mathf.Clamp01(1f - ((w.r - b.r) + (w.g - b.g) + (w.b - b.b)) / 765f);

        static Texture2D Compose(Color32[] b0, Color32[] w0, Color32[] b1, Color32[] w1, int R, int size)
        {
            var headA = new float[R * R]; var allA = new float[R * R];
            for (int i = 0; i < headA.Length; i++) { headA[i] = A(b0[i], w0[i]); allA[i] = A(b1[i], w1[i]); }
            // the ears' thin edges are a little stepped: a soft smoothing of the shape gives an even line
            headA = Smooth(headA, R, Mathf.Max(1, R / 160));
            var dHead = Distance(headA, R); var dAll = Distance(allA, R);
            float line = R * 0.0165f, thin = R * 0.0042f;
            Color ink = Palette.Hex("#33201A");
            var outPx = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = 0, g = 0, b = 0, al = 0;
                    for (int yy = 0; yy < 2; yy++)
                        for (int xx = 0; xx < 2; xx++)
                        {
                            int i = (y * 2 + yy) * R + x * 2 + xx;
                            float a = allA[i];
                            float o = Mathf.Max(Mathf.Clamp01(line + 0.5f - dHead[i]), Mathf.Clamp01(thin + 0.5f - dAll[i]));
                            // premultiplied: the cat over the ink line
                            r += b1[i].r / 255f + ink.r * o * (1f - a);
                            g += b1[i].g / 255f + ink.g * o * (1f - a);
                            b += b1[i].b / 255f + ink.b * o * (1f - a);
                            al += a + o * (1f - a);
                        }
                    outPx[y * size + x] = al > 1e-3f ? new Color(Mathf.Clamp01(r / al), Mathf.Clamp01(g / al), Mathf.Clamp01(b / al), al / 4f) : new Color(ink.r, ink.g, ink.b, 0f);
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Portrait", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            tex.SetPixels(outPx);
            tex.Apply(true);
            return tex;
        }

        static float[] Smooth(float[] a, int n, int r)
        {
            var t = new float[a.Length];
            for (int twice = 0; twice < 2; twice++)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    int sx = pass == 0 ? 1 : n, sy = pass == 0 ? n : 1;
                    for (int j = 0; j < n; j++)
                    {
                        float sum = 0f;
                        for (int i = -r; i < n; i++)
                        {
                            if (i + r < n) sum += a[j * sy + (i + r) * sx];
                            if (i - r - 1 >= 0) sum -= a[j * sy + (i - r - 1) * sx];
                            if (i >= 0) t[j * sy + i * sx] = sum / (2 * r + 1);
                        }
                    }
                    var k = a; a = t; t = k;
                }
            }
            return a;
        }

        // how far each pixel is from the shape (exact, two passes of the parabola method)
        static float[] Distance(float[] a, int n)
        {
            const float Far = 1e8f;
            var f = new float[n * n];
            for (int i = 0; i < f.Length; i++) f[i] = a[i] > 0.5f ? 0f : Far;
            var row = new float[n]; var d = new float[n]; var v = new int[n]; var z = new float[n + 1];
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < n; k++)
                {
                    for (int i = 0; i < n; i++) row[i] = pass == 0 ? f[i * n + k] : f[k * n + i];
                    int j = 0; v[0] = 0; z[0] = -Far; z[1] = Far;
                    for (int q = 1; q < n; q++)
                    {
                        float s;
                        while (true)
                        {
                            s = ((row[q] + (float)q * q) - (row[v[j]] + (float)v[j] * v[j])) / (2f * q - 2f * v[j]);
                            if (s > z[j] || j == 0) break;
                            j--;
                        }
                        if (s <= z[j]) { v[j] = q; z[j + 1] = Far; continue; }
                        j++; v[j] = q; z[j] = s; z[j + 1] = Far;
                    }
                    j = 0;
                    for (int q = 0; q < n; q++) { while (z[j + 1] < q) j++; d[q] = (q - v[j]) * (float)(q - v[j]) + row[v[j]]; }
                    for (int i = 0; i < n; i++) if (pass == 0) f[i * n + k] = d[i]; else f[k * n + i] = d[i];
                }
            for (int i = 0; i < f.Length; i++) f[i] = Mathf.Sqrt(f[i]);
            return f;
        }
    }
}

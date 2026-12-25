using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Pawtchwork;
// Bakes a portrait of every cat from its real 3D model (play mode). arg.txt: "<first> <last> <out dir> [size] [margin]"
// e.g. "0 14 C:\Games\Unity\Pawtchwork\Screenshots\bake 256 1.12". Each cat is built far from the scene, left to settle
// for a few frames (eyes open, resting face), then rendered from in front of its face four times (with and without the
// cat, over black and over white) so the background can be taken out exactly, even through the game's post-processing.
string[] a = System.IO.File.ReadAllText(@"C:\Games\Unity\_pawtools\arg.txt").Trim().Split(' ');
int first = int.Parse(a[0]), last = int.Parse(a[1]);
string outDir = a[2];
int size = a.Length > 3 ? int.Parse(a[3]) : 256;
float margin = a.Length > 4 ? float.Parse(a[4], System.Globalization.CultureInfo.InvariantCulture) : 1.12f;
float fillK = a.Length > 5 ? float.Parse(a[5], System.Globalization.CultureInfo.InvariantCulture) : 1.5f;
float expo = a.Length > 6 ? float.Parse(a[6], System.Globalization.CultureInfo.InvariantCulture) : 1.18f;
Directory.CreateDirectory(outDir);
var gc = GameController.I;
var headField = typeof(CatView).GetField("_head", BindingFlags.NonPublic | BindingFlags.Instance);
const int Layer = 31, R = 1024;

// a renderer's box as seen by a camera turned `q`, around `o`: (min x, min y, max x, max y)
Vector4 Box(Bounds bb, Quaternion q, Vector3 o)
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

Color[] Grab(Camera cam, RenderTexture rt, Color bg)
{
    cam.backgroundColor = bg;
    cam.Render();
    var was = RenderTexture.active;
    RenderTexture.active = rt;
    var t = new Texture2D(R, R, TextureFormat.RGBAFloat, false);
    t.ReadPixels(new Rect(0, 0, R, R), 0, 0);
    t.Apply();
    RenderTexture.active = was;
    var px = t.GetPixels();
    Object.Destroy(t);
    return px;
}

IEnumerator Bake()
{
    var log = new System.Text.StringBuilder();
    // neutral daylight for the portraits (the title screen's own evening light tints them blue), put back at the end
    Look.ApplyMood(Palette.ChapterMood(1), RenderSettings.sun);
    yield return null;
    for (int c = first; c <= last; c++)
    {
        var def = new CatDef { name = Cast.All[c].name, coat = c, shape = "L3" };
        var go = new GameObject("Bake_" + c);
        var cv = go.AddComponent<CatView>();
        cv.Init(def, 0);
        Vector3 spot = new Vector3(400f + c * 12f, 0f, 400f);
        cv.Teleport(spot, 0, 1f);
        cv.ShowBubbles(false);
        foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = Layer;
        foreach (var n in new[] { "NameTag", "ContactShadow", "Bubbles", "Badge" })
            foreach (var tr in go.GetComponentsInChildren<Transform>(true)) if (tr.name == n) tr.gameObject.SetActive(false);
        for (int f = 0; f < 4; f++) yield return null;

        var head = (Transform)headField.GetValue(cv);
        // head only: everything that is not on the head (body, paws, tail) stays out of the picture
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            if (!r.transform.IsChildOf(head)) r.enabled = false;
        // frame, seen straight onto the face, ears up: every head the same width in the picture (the head mesh, ears
        // included), unless a tall hat needs more room; whiskers may run off the sides
        Vector3 faceN = head.up, earsUp = head.forward;
        var rot = Quaternion.LookRotation(-faceN, earsUp);
        Vector3 hc = head.position;
        Vector4 hb = new Vector4(-0.4f, -0.4f, 0.4f, 0.4f), cb = new Vector4(1e9f, 1e9f, -1e9f, -1e9f);
        foreach (var r in head.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.name == "Whiskers") continue;
            var bx = Box(r.bounds, rot, hc);
            if (r.name == "HeadMesh") hb = bx;
            cb = new Vector4(Mathf.Min(cb.x, bx.x), Mathf.Min(cb.y, bx.y), Mathf.Max(cb.z, bx.z), Mathf.Max(cb.w, bx.w));
        }
        float half = (hb.z - hb.x) / 0.76f * 0.5f;
        half = Mathf.Max(half, (cb.w - cb.y) / 0.94f * 0.5f);
        Vector2 mid = new Vector2((hb.x + hb.z) * 0.5f, (cb.y + cb.w) * 0.5f);
        Bounds b = new Bounds(hc, Vector3.zero);
        var camGo = new GameObject("BakeCam");
        var cam = camGo.AddComponent<Camera>();
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.None;
        data.renderShadows = true;
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.cullingMask = 1 << Layer;
        cam.nearClipPlane = 0.05f; cam.farClipPlane = 20f;
        cam.allowHDR = true;
        cam.orthographicSize = half * margin;
        camGo.transform.rotation = rot;
        camGo.transform.position = b.center + rot * new Vector3(mid.x, mid.y, 0f) + faceN * 6f;
        var rt = new RenderTexture(R, R, 24, RenderTextureFormat.ARGBHalf);
        cam.targetTexture = rt;
        // a soft fill from just above the camera, so dark coats still read at icon size (it only reaches this cat)
        var fillGo = new GameObject("BakeFill");
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Point;
        fill.range = 4f;
        fill.intensity = fillK;
        fill.color = new Color(1f, 0.96f, 0.9f);
        fill.shadows = LightShadows.None;
        fillGo.transform.position = hc + faceN * 1.6f + earsUp * 0.6f;

        var onB = Grab(cam, rt, Color.black);
        var onW = Grab(cam, rt, Color.white);
        go.SetActive(false);
        var bgB = Grab(cam, rt, Color.black);
        var bgW = Grab(cam, rt, Color.white);
        go.SetActive(true);

        // out: alpha from how much the background shows through, colour with the background taken out; then down to
        // the final size (box filter: the render is 1024 across)
        int k = R / size;
        var outPx = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Color acc = Color.clear;
                for (int yy = 0; yy < k; yy++)
                    for (int xx = 0; xx < k; xx++)
                    {
                        int i = (y * k + yy) * R + (x * k + xx);
                        float dW = (onW[i].r - onB[i].r + onW[i].g - onB[i].g + onW[i].b - onB[i].b) / 3f;
                        float dBg = Mathf.Max(1e-3f, (bgW[i].r - bgB[i].r + bgW[i].g - bgB[i].g + bgW[i].b - bgB[i].b) / 3f);
                        float al = Mathf.Clamp01(1f - dW / dBg);
                        // premultiplied colour: what the cat adds over the black background
                        Color pm = new Color(Mathf.Max(0f, onB[i].r - (1f - al) * bgB[i].r), Mathf.Max(0f, onB[i].g - (1f - al) * bgB[i].g), Mathf.Max(0f, onB[i].b - (1f - al) * bgB[i].b), al);
                        acc += pm;
                    }
                acc /= (k * k);
                Color o = acc.a > 1e-4f ? new Color(acc.r / acc.a, acc.g / acc.a, acc.b / acc.a, acc.a) : new Color(0.29f, 0.21f, 0.31f, 0f);
                // a touch brighter and richer than in the scene, so the faces read at icon size
                if (acc.a > 1e-4f)
                {
                    o.r *= expo; o.g *= expo; o.b *= expo;
                    float lum = 0.2126f * o.r + 0.7152f * o.g + 0.0722f * o.b;
                    o.r = lum + (o.r - lum) * 1.1f; o.g = lum + (o.g - lum) * 1.1f; o.b = lum + (o.b - lum) * 1.1f;
                }
                o.r = Mathf.Clamp01(Mathf.LinearToGammaSpace(o.r)); o.g = Mathf.Clamp01(Mathf.LinearToGammaSpace(o.g)); o.b = Mathf.Clamp01(Mathf.LinearToGammaSpace(o.b));
                outPx[y * size + x] = o;
            }
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels(outPx);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(outDir, "face_" + c + ".png"), tex.EncodeToPNG());
        Object.Destroy(tex);
        log.Append(c).Append(' ').Append(Cast.All[c].name).Append(" faceN ").Append(faceN.ToString("F2")).Append(" ears ").Append(earsUp.ToString("F2")).Append(" | ");

        cam.targetTexture = null;
        Object.Destroy(rt);
        Object.Destroy(camGo);
        Object.Destroy(fillGo);
        Object.Destroy(go);
        yield return null;
    }
    File.WriteAllText(Path.Combine(outDir, "bake_log.txt"), log.ToString());
    Look.ApplyMood(Palette.MoodFor(gc.Scene), RenderSettings.sun);
}
gc.StartCoroutine(Bake());
"baking " + first + ".." + last + " into " + outDir + " at " + size + " (" + QualitySettings.activeColorSpace + ")"

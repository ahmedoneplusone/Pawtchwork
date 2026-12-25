using System.IO;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Pawtchwork
{
    // The share card: a polaroid of the finished quilt with its sleeping cats and the Nyatto logo under it, handed to the
    // phone's share sheet. iOS: UIActivityViewController (Plugins/iOS/PawShare.mm; Editor/PawShareBuild.cs adds the
    // photo-library line to Info.plist, which "Save Image" needs). Android: saved to Pictures/Nyatto through MediaStore
    // (no permission needed from Android 10 on) and sent with ACTION_SEND; older phones share the words only. In the
    // editor the card is written to Screenshots/share_card.png.
    public static class Share
    {
        public const string Text = "My cats are all tucked in! #Nyatto";
        const int W = 1080, H = 1350, Pad = 60, Photo = 960;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void _PawShare(string path, string text);
#endif

        // the camera's picture of the quilt (cropped square around it), on a cream card with the logo underneath
        public static Texture2D MakeCard(Camera cam, Bounds focus)
        {
            int rw = 1440, rh = Mathf.Max(1, Mathf.RoundToInt(rw * (float)Screen.height / Mathf.Max(1, Screen.width)));
            var shot = RenderTexture.GetTemporary(rw, rh, 24, RenderTextureFormat.ARGB32);
            var keep = cam.targetTexture;
            cam.targetTexture = shot;
            cam.Render();
            cam.targetTexture = keep;

            Vector2 mn = Vector2.one, mx = Vector2.zero;
            for (int i = 0; i < 8; i++)
            {
                var c = new Vector3((i & 1) == 0 ? focus.min.x : focus.max.x, (i & 2) == 0 ? focus.min.y : focus.max.y, (i & 4) == 0 ? focus.min.z : focus.max.z);
                Vector3 v = cam.WorldToViewportPoint(c);
                mn = Vector2.Min(mn, v); mx = Vector2.Max(mx, v);
            }
            Vector2 mid = (mn + mx) * 0.5f;
            float side = Mathf.Min(Mathf.Max((mx.x - mn.x) * rw, (mx.y - mn.y) * rh) * 1.12f, Mathf.Min(rw, rh));
            float x0 = Mathf.Clamp(mid.x * rw - side * 0.5f, 0f, rw - side), y0 = Mathf.Clamp(mid.y * rh - side * 0.5f, 0f, rh - side);
            var src = new Rect(x0 / rw, y0 / rh, side / rw, side / rh);

            var card = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32);
            var was = RenderTexture.active;
            RenderTexture.active = card;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, W, H, 0);
            GL.Clear(true, true, new Color(1f, 0.965f, 0.918f));
            var ink = Solid(new Color(0.29f, 0.21f, 0.31f));
            Graphics.DrawTexture(new Rect(Pad - 8, Pad - 8, Photo + 16, Photo + 16), ink);
            Graphics.DrawTexture(new Rect(Pad, Pad, Photo, Photo), shot, src, 0, 0, 0, 0);
            var logo = Resources.Load<Texture2D>("Art/Logo");
            if (logo != null)
            {
                float lw = 600f, lh = lw * logo.height / logo.width;
                float ly = Pad + Photo + (H - Pad - Photo - lh) * 0.5f;
                Graphics.DrawTexture(new Rect((W - lw) * 0.5f, ly, lw, lh), logo);
            }
            GL.PopMatrix();
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(card);
            RenderTexture.ReleaseTemporary(shot);
            Object.Destroy(ink);
            return tex;
        }

        static Texture2D Solid(Color c)
        {
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = c;
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        // name: the file in the editor (Screenshots/<name>.png)
        public static void Send(Texture2D card, string text, string name = "share_card")
        {
            byte[] png = card.EncodeToPNG();
#if UNITY_EDITOR
            string p = Path.GetFullPath(Path.Combine(Application.dataPath, "../Screenshots/" + name + ".png"));
            File.WriteAllBytes(p, png);
            Debug.Log("[Share] card written to " + p + " | " + text);
#elif UNITY_IOS
            string p = Path.Combine(Application.temporaryCachePath, "Nyatto.png");
            File.WriteAllBytes(p, png);
            _PawShare(p, text);
#elif UNITY_ANDROID
            AndroidShare(png, text);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static void AndroidShare(byte[] png, string text)
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                {
                    AndroidJavaObject uri = null;
                    try { uri = SaveToPictures(activity, png); }
                    catch (System.Exception e) { Debug.LogWarning("[Share] could not save the picture: " + e.Message); }
                    if (uri != null)
                    {
                        intent.Call<AndroidJavaObject>("setType", "image/png");
                        intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri);
                        intent.Call<AndroidJavaObject>("addFlags", 1);      // FLAG_GRANT_READ_URI_PERMISSION
                    }
                    else intent.Call<AndroidJavaObject>("setType", "text/plain");
                    intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text);
                    using (var intents = new AndroidJavaClass("android.content.Intent"))
                    using (var chooser = intents.CallStatic<AndroidJavaObject>("createChooser", intent, "Nyatto"))
                        activity.Call("startActivity", chooser);
                    uri?.Dispose();
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[Share] " + e.Message); }
        }

        // into the phone's Pictures/Nyatto folder (a picture the player keeps, too); null on phones older than Android 10
        static AndroidJavaObject SaveToPictures(AndroidJavaObject activity, byte[] png)
        {
            using (var ver = new AndroidJavaClass("android.os.Build$VERSION"))
                if (ver.GetStatic<int>("SDK_INT") < 29) return null;
            using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
            using (var values = new AndroidJavaObject("android.content.ContentValues"))
            using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
            {
                values.Call("put", "_display_name", "Nyatto_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                values.Call("put", "mime_type", "image/png");
                values.Call("put", "relative_path", "Pictures/Nyatto");
                AndroidJavaObject uri;
                using (var collection = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
                    uri = resolver.Call<AndroidJavaObject>("insert", collection, values);
                if (uri == null) return null;
                using (var os = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                {
                    os.Call("write", (sbyte[])(System.Array)png);
                    os.Call("close");
                }
                return uri;
            }
        }
#endif
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // Pictures from Resources. The Linux test copy (never shipped) may read a newer version of a picture straight from
    // the project folder named in NYATTO_ART, so art can be tried without building the game again.
    public static class Art
    {
        public static Texture2D Tex(string path)
        {
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
            var fresh = Fresh(path);
            if (fresh != null) return fresh;
#endif
            return Resources.Load<Texture2D>(path);
        }

        public static byte[] Bytes(string path)
        {
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
            string dir = System.Environment.GetEnvironmentVariable("NYATTO_ART");
            if (!string.IsNullOrEmpty(dir) && System.IO.File.Exists(dir + "/" + path + ".bytes")) return System.IO.File.ReadAllBytes(dir + "/" + path + ".bytes");
#endif
            var ta = Resources.Load<TextAsset>(path);
            return ta != null ? ta.bytes : null;
        }

        public static string Text(string path)
        {
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
            string dir = System.Environment.GetEnvironmentVariable("NYATTO_ART");
            if (!string.IsNullOrEmpty(dir) && System.IO.File.Exists(dir + "/" + path + ".txt")) return System.IO.File.ReadAllText(dir + "/" + path + ".txt");
#endif
            var ta = Resources.Load<TextAsset>(path);
            return ta != null ? ta.text : null;
        }

#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
        static readonly Dictionary<string, Texture2D> _fresh = new Dictionary<string, Texture2D>();
        static Texture2D Fresh(string path)
        {
            if (_fresh.TryGetValue(path, out var t) && t != null) return t;
            string dir = System.Environment.GetEnvironmentVariable("NYATTO_ART");
            if (string.IsNullOrEmpty(dir)) return null;
            foreach (var ext in new[] { ".png", ".jpg" })
            {
                string f = dir + "/" + path + ext;
                if (!System.IO.File.Exists(f)) continue;
                t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = path, filterMode = FilterMode.Trilinear, wrapMode = path.StartsWith("Floors") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp };
                t.LoadImage(System.IO.File.ReadAllBytes(f));
                return _fresh[path] = t;
            }
            return null;
        }
#endif
    }
}

using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace Pawtchwork.EditorTools
{
    // iOS 18 shows its own dark and tinted app icons. Unity writes only the ordinary one, so after an iOS build the
    // icon set in the Xcode project is replaced by the modern three-picture one (one 1024 picture for each look; Xcode
    // makes every size from them).
    public static class PawIconBuild
    {
        const string From = "Assets/Pawtchwork/Icon/";

        [PostProcessBuild(102)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string set = Path.Combine(path, "Unity-iPhone/Images.xcassets/AppIcon.appiconset");
            if (!Directory.Exists(set)) { Debug.LogWarning("[Icon] no icon set at " + set); return; }
            foreach (var n in new[] { "AppIcon", "AppIconDark", "AppIconTinted" })
                if (!File.Exists(From + n + ".png")) { Debug.LogWarning("[Icon] missing " + n); return; }
            foreach (var f in Directory.GetFiles(set)) File.Delete(f);
            foreach (var n in new[] { "AppIcon", "AppIconDark", "AppIconTinted" }) File.Copy(From + n + ".png", Path.Combine(set, n + ".png"));
            string One(string file, string look) =>
                "    {\n" + (look == null ? "" : "      \"appearances\" : [ { \"appearance\" : \"luminosity\", \"value\" : \"" + look + "\" } ],\n") +
                "      \"filename\" : \"" + file + ".png\",\n      \"idiom\" : \"universal\",\n      \"platform\" : \"ios\",\n      \"size\" : \"1024x1024\"\n    }";
            File.WriteAllText(Path.Combine(set, "Contents.json"),
                "{\n  \"images\" : [\n" + One("AppIcon", null) + ",\n" + One("AppIconDark", "dark") + ",\n" + One("AppIconTinted", "tinted") +
                "\n  ],\n  \"info\" : { \"author\" : \"xcode\", \"version\" : 1 }\n}\n");
            Debug.Log("[Icon] light, dark and tinted icons written");
        }
    }
}

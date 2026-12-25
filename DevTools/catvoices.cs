using UnityEngine;
using UnityEditor;
// reimport the cat voices after they were replaced on disk, and list them with their lengths
var names = new System.Collections.Generic.List<string>();
foreach (var pre in new[] { "mew_0", "trill_0", "nope_0" })
    for (int i = 1; i <= 8; i++)
    {
        string p = "Assets/Pawtchwork/Resources/Audio/Cat/" + pre + i + ".ogg";
        if (!System.IO.File.Exists(p)) continue;
        AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
        var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
        names.Add(pre + i + " " + (c != null ? c.length.ToString("F2") + "s" : "missing"));
    }
string.Join(", ", names)

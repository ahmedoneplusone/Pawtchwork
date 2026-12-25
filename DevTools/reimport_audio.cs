using UnityEditor;
using UnityEngine;
AssetDatabase.ImportAsset("Assets/Pawtchwork/Resources/Audio", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
var sb = new System.Text.StringBuilder();
int n = 0;
foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Pawtchwork/Resources/Audio" }))
{
    var path = AssetDatabase.GUIDToAssetPath(guid);
    var imp = (AudioImporter)AssetImporter.GetAtPath(path);
    var s = imp.defaultSampleSettings;
    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    if (n < 4 || path.Contains("purr_01") || path.Contains("win_01"))
        sb.AppendLine(path + " load=" + s.loadType + " fmt=" + s.compressionFormat + " q=" + s.quality + " len=" + clip.length.ToString("0.00") + " ch=" + clip.channels + " hz=" + clip.frequency);
    n++;
}
"clips=" + n + "\n" + sb

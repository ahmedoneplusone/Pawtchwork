using UnityEditor;
using UnityEngine;
// reimport the Blender floors (Resources/Floors) so PawFloorImport's settings apply, and report them
AssetDatabase.Refresh();
var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Pawtchwork/Resources/Floors" });
string r = "";
foreach (var g in guids)
{
    var path = AssetDatabase.GUIDToAssetPath(g);
    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
    var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    r += System.IO.Path.GetFileNameWithoutExtension(path) + " " + (t != null ? t.width + "x" + t.height + " " + t.wrapMode + " " + t.format : "?") + " | ";
}
r

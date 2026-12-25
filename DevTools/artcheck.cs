using UnityEngine;
using UnityEditor;
AssetDatabase.Refresh();
AssetDatabase.ImportAsset("Assets/Pawtchwork/Resources/Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
var sb = new System.Text.StringBuilder();
foreach (var n in new[] { "Logo", "LogoBlink" })
{
    var p = "Assets/Pawtchwork/Resources/Art/" + n + ".png";
    var imp = AssetImporter.GetAtPath(p) as TextureImporter;
    var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    sb.Append(n + ": " + (t != null ? t.width + "x" + t.height + " " + t.format + " mips=" + t.mipmapCount : "MISSING")
        + (imp != null ? " npot=" + imp.npotScale + " comp=" + imp.textureCompression + " alphaT=" + imp.alphaIsTransparency : " no importer") + " | ");
}
var box = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Pawtchwork/Resources/Art/LogoBlinkBox.txt");
sb.Append("box=" + (box != null ? box.text.Trim() : "MISSING"));
return sb.ToString();

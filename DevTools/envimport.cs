using UnityEditor;
using UnityEngine;
// import settings for the Blender-rendered prop pictures (Resources/Env): clamp, mipmaps, see-through edges kept clean
AssetDatabase.Refresh();
var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Pawtchwork/Resources/Env" });
int n = 0;
foreach (var g in guids)
{
    var path = AssetDatabase.GUIDToAssetPath(g);
    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
    if (ti == null) continue;
    ti.textureType = TextureImporterType.Default;
    ti.sRGBTexture = true;
    ti.alphaSource = TextureImporterAlphaSource.FromInput;
    ti.alphaIsTransparency = true;
    ti.mipmapEnabled = true;
    ti.wrapMode = TextureWrapMode.Clamp;
    ti.filterMode = FilterMode.Trilinear;
    ti.anisoLevel = 4;
    ti.maxTextureSize = 1024;
    ti.npotScale = TextureImporterNPOTScale.None;
    ti.textureCompression = TextureImporterCompression.CompressedHQ;
    ti.SaveAndReimport();
    n++;
}
"env pictures set up: " + n

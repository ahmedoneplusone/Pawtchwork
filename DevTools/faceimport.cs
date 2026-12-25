using UnityEditor;
using UnityEngine;
// import settings for the baked portraits (Resources/Cut/face_N.png): clean edges when scaled down, no wrapping
AssetDatabase.Refresh();
string r = "";
for (int c = 0; c < 15; c++)
{
    string p = "Assets/Pawtchwork/Resources/Cut/face_" + c + ".png";
    var ti = AssetImporter.GetAtPath(p) as TextureImporter;
    if (ti == null) { r += c + ":missing "; continue; }
    ti.textureType = TextureImporterType.Default;
    ti.alphaIsTransparency = true;
    ti.mipmapEnabled = true;
    ti.wrapMode = TextureWrapMode.Clamp;
    ti.filterMode = FilterMode.Trilinear;
    ti.maxTextureSize = 256;
    ti.SaveAndReimport();
    r += c + " ";
}
"imported " + r

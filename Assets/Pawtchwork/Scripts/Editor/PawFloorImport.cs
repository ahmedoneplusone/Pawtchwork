using UnityEditor;
using UnityEngine;

namespace Pawtchwork.EditorTools
{
    // The floors rendered in Blender (Resources/Floors) tile across the whole room: repeat, mip maps, a sharp
    // anisotropic filter for the slanted view, and good compression.
    sealed class PawFloorImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith("Assets/Pawtchwork/Resources/Floors/")) return;
            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaSource = TextureImporterAlphaSource.None;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 8;
            imp.maxTextureSize = 1024;   // ~130-170 pixels a square: a phone shows about 120; half the download of 2048
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}

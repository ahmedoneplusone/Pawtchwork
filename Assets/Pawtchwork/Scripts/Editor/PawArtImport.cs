using UnityEditor;
using UnityEngine;

namespace Pawtchwork.EditorTools
{
    // Drawn art under Resources/Art (the logo and its blink patch) is shown as it was painted: keep the exact
    // pixel size (no power-of-two rescale), no block compression, and mip maps for small screens.
    sealed class PawArtImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            // the wallpaper previews (GameController3.BakeWallpapers): shown about their own size, no alpha, compressed
            if (path.StartsWith("Assets/Pawtchwork/Resources/Walls/"))
            {
                var wi = (TextureImporter)assetImporter;
                wi.textureType = TextureImporterType.Default;
                wi.alphaSource = TextureImporterAlphaSource.None;
                wi.mipmapEnabled = false;
                wi.npotScale = TextureImporterNPOTScale.None;
                wi.wrapMode = TextureWrapMode.Clamp;
                wi.filterMode = FilterMode.Bilinear;
                wi.maxTextureSize = 1024;
                wi.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
            if (!path.StartsWith("Assets/Pawtchwork/Resources/Art/")) return;
            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = true;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Trilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}

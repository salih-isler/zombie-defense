using UnityEditor;
using UnityEngine;

namespace ZombieDefense.Editor
{
    /// <summary>Arayüz simgeleri: küçükken de net kalsın diye mipmap'li ve sıkıştırmasız (256 x 256, beş adet).</summary>
    public sealed class IconImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            bool ui = assetPath.StartsWith("Assets/Art/Resources/Arayuz/"); if (!ui && !assetPath.StartsWith("Assets/Art/Resources/Ikonlar/")) return; var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default; t.alphaIsTransparency = true; t.mipmapEnabled = true; t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp; t.textureCompression = TextureImporterCompression.Uncompressed; t.npotScale = TextureImporterNPOTScale.None; t.maxTextureSize = ui ? 2048 : 256;
        }
    }
}

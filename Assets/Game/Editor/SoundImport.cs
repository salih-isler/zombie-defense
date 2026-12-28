using UnityEditor;
using UnityEngine;

namespace ZombieDefense.Editor
{
    /// <summary>Kısa sesler gecikmesin diye açılmış durur (ADPCM), uzun döngüler bellekte sıkışık kalır (Vorbis).</summary>
    public sealed class SoundImport : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Art/Resources/Sesler/")) return; var a = (AudioImporter)assetImporter; bool loop = !char.IsDigit(System.IO.Path.GetFileNameWithoutExtension(assetPath)[^1]);
            a.forceToMono = false; var s = a.defaultSampleSettings; s.preloadAudioData = true; s.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = 0.5f; a.defaultSampleSettings = s;
        }
    }
}

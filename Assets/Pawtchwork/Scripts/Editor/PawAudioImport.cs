using UnityEditor;
using UnityEngine;

namespace Pawtchwork.EditorTools
{
    // Import settings for Resources/Audio:
    //  Music   stereo, streamed from disk, Vorbis (no big decoded buffers in memory)
    //  Jingle  stereo, decoded up front, high-quality Vorbis
    //  Sfx     mono, uncompressed PCM, decoded up front (crisp, zero-latency taps)
    //  Cat     mono, decoded up front, high-quality Vorbis (snores and purr loops)
    public sealed class PawAudioImport : AssetPostprocessor
    {
        public override uint GetVersion() => 3;

        void OnPreprocessAudio()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.Contains("/Resources/Audio/")) return;
            var imp = (AudioImporter)assetImporter;
            var s = imp.defaultSampleSettings;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            if (p.Contains("/Music/"))
            {
                imp.forceToMono = false;
                imp.loadInBackground = true;
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                s.preloadAudioData = false;
            }
            else if (p.Contains("/Jingle/"))
            {
                imp.forceToMono = false;
                imp.loadInBackground = false;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.85f;
                s.preloadAudioData = true;
            }
            else if (p.Contains("/Sfx/"))
            {
                imp.forceToMono = true;
                imp.loadInBackground = false;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.PCM;
                s.preloadAudioData = true;
            }
            else
            {
                imp.forceToMono = true;
                imp.loadInBackground = false;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.82f;
                s.preloadAudioData = true;
            }
            imp.defaultSampleSettings = s;
        }
    }
}

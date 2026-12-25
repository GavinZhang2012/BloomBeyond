using UnityEditor;
using UnityEngine;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Import settings for the generated audio (Tools/Audio/make_audio.py → Resources/Audio):
    ///   Music, Cutscenes   streamed from disk (long; never decoded into memory all at once)
    ///   SFX                decoded on load, mono (short; ready to play the instant they're needed)
    /// </summary>
    internal sealed class AudioImport : AssetPostprocessor
    {
        private const string Root = "Assets/_BloomBeyond/Resources/Audio/";

        public override uint GetVersion() => 1;

        private void OnPreprocessAudio()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(Root)) return;
            var ai = (AudioImporter)assetImporter;
            AudioImporterSampleSettings s = ai.defaultSampleSettings;
            if (p.StartsWith(Root + "SFX/"))
            {
                ai.forceToMono = true;
                ai.loadInBackground = false;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
            }
            else
            {
                ai.forceToMono = false;
                ai.loadInBackground = true;
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
            }
            s.preloadAudioData = p.StartsWith(Root + "SFX/");
            ai.defaultSampleSettings = s;
        }
    }
}

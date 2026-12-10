using System.IO;
using UnityEditor;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Sets good import settings for the game's sound files automatically (when they are imported or reimported):
    /// the soundtracks are streamed from disk (a few minutes of music would otherwise sit in memory decompressed),
    /// short effects and the engine loop are mono and decompressed for instant, cheap playback on Quest.
    /// Works for .wav, .mp3 and .ogg (WAV is the safest source format). Right-click the files > Reimport to apply it to files imported before this script existed.
    /// </summary>
    public class AudioImportRules : AssetPostprocessor
    {
        /// <summary>Calls of the start countdown: any file in a Resources/Countdown/&lt;language&gt;/ folder (see CountdownVoice).</summary>
        static bool IsCountdownVoice(string path) =>
            path.Replace('\\', '/').Contains("/Resources/" + CountdownVoice.Folder + "/");

        /// <summary>Announcer lines: any file in a Resources/Announcer/&lt;language&gt;/ folder (see AnnouncerVoice).</summary>
        static bool IsAnnouncerVoice(string path) =>
            path.Replace('\\', '/').Contains("/Resources/" + AnnouncerVoice.Folder + "/");

        void OnPreprocessAudio()
        {
            string name = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            var importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings s = importer.defaultSampleSettings;

            if (name == GameAudio.Music || name == GameAudio.RaceMusic)
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                importer.forceToMono = false;
                importer.loadInBackground = true;
            }
            else if (System.Array.IndexOf(GameAudio.Effects, name) >= 0 || IsCountdownVoice(assetPath) || IsAnnouncerVoice(assetPath))
            {
                // 3D sounds are mono anyway; half the memory and correct positioning
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                importer.forceToMono = true;
            }
            else return;

            // Load the sample data with the scene instead of on first play: on Quest the first Play()
            // of a clip that is not loaded yet can stay silent.
            s.preloadAudioData = true;

            importer.defaultSampleSettings = s;
        }
    }
}

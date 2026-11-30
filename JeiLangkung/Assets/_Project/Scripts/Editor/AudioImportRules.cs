using UnityEditor;
using UnityEngine;

namespace JeiLangkung.Editor
{
    /// <summary>
    /// Pengaturan impor audio di Assets/_Project/Audio. Musik di-stream dari disk supaya tidak memenuhi memori;
    /// efek pendek didekompresi saat dimuat supaya langsung berbunyi tepat pada momennya.
    /// Aturan ini berlaku setiap kali file diimpor ulang; ubah di sini, bukan di Inspector.
    /// </summary>
    public sealed class AudioImportRules : AssetPostprocessor
    {
        private const string Folder = "Assets/_Project/Audio/";

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (AudioImporter)assetImporter;
            bool music = assetPath.StartsWith(Folder + "Musik/");
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = music ? .7f : 1;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = music;
        }
    }
}

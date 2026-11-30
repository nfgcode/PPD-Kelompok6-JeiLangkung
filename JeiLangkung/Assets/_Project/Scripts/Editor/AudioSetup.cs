using UnityEditor;
using UnityEngine;

namespace JeiLangkung.Editor
{
    /// <summary>Memasang musik dan efek dari Assets/_Project/Audio ke konfigurasi; slot yang sudah diisi tim dipertahankan.</summary>
    public static class AudioSetup
    {
        public const string RitualMusic = "Assets/_Project/Audio/Musik/Latar-ritual.ogg";
        public const string BridgeMusic = "Assets/_Project/Audio/Musik/Peralihan-babak.mp3";
        public const string Jumpscare = "Assets/_Project/Audio/Efek/Jumpscare.mp3";
        private const string RitualConfig = "Assets/_Project/Data/RitualConfig.asset";
        private const string OpeningConfig = "Assets/_Project/Data/OpeningConfig.asset";

        [MenuItem("JeiLangkung/Pasang audio")]
        public static void Assign()
        {
            AssetDatabase.Refresh();
            Fill(RitualConfig, ("music", RitualMusic), ("needleMusic", BridgeMusic), ("jumpscareSound", Jumpscare));
            Fill(OpeningConfig, ("bridgeMusic", BridgeMusic));
            AssetDatabase.SaveAssets();
            Debug.Log("Audio terpasang pada konfigurasi. Slot yang sudah diisi tim dipertahankan.");
        }

        private static void Fill(string configPath, params (string field, string clip)[] slots)
        {
            Object config = AssetDatabase.LoadMainAssetAtPath(configPath);
            if (config == null) return;
            var data = new SerializedObject(config);
            foreach ((string field, string clip) in slots)
            {
                SerializedProperty property = data.FindProperty(field);
                if (property.objectReferenceValue != null) continue;
                AudioClip value = AssetDatabase.LoadAssetAtPath<AudioClip>(clip);
                if (value == null) Debug.LogWarning("Audio tidak ditemukan: " + clip);
                else property.objectReferenceValue = value;
            }
            if (data.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(config);
        }
    }
}

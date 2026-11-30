using JeiLangkung.Opening;
using JeiLangkung.Ritual;
using UnityEditor;
using UnityEngine;

namespace JeiLangkung.Editor
{
    /// <summary>
    /// Menimpa teks, naskah, dan angka konfigurasi dengan nilai bawaan kode. Referensi aset (font, audio) dipertahankan.
    /// Dipakai saat struktur cerita berubah, misalnya pemeran menjadi tiga tokoh dan minigame jarum ditambahkan.
    /// </summary>
    public static class ConfigDefaults
    {
        public const string RitualConfigPath = "Assets/_Project/Data/RitualConfig.asset";
        public const string OpeningConfigPath = "Assets/_Project/Data/OpeningConfig.asset";

        [MenuItem("JeiLangkung/Terapkan teks bawaan (menimpa isian tim)")]
        public static void ApplyAll()
        {
            Apply<RitualConfig>(RitualConfigPath);
            Apply<OpeningConfig>(OpeningConfigPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Teks bawaan diterapkan ke RitualConfig dan OpeningConfig.");
        }

        public static void Apply<T>(string path) where T : ScriptableObject
        {
            T config = AssetDatabase.LoadAssetAtPath<T>(path);
            if (config == null)
            {
                Debug.LogWarning("Konfigurasi tidak ditemukan: " + path);
                return;
            }
            T fresh = ScriptableObject.CreateInstance<T>();
            try
            {
                var target = new SerializedObject(config);
                SerializedProperty property = new SerializedObject(fresh).GetIterator();
                for (bool enter = true; property.NextVisible(enter); enter = false)
                {
                    if (property.propertyPath == "m_Script" || property.propertyType == SerializedPropertyType.ObjectReference) continue;
                    target.CopyFromSerializedProperty(property);
                }
                target.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(config);
            }
            finally
            {
                Object.DestroyImmediate(fresh);
            }
        }
    }
}

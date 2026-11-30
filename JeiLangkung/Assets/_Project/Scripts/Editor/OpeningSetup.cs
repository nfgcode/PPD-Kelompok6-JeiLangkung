using System.IO;
using System.Linq;
using JeiLangkung.Opening;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace JeiLangkung.Editor
{
    public static class OpeningSetup
    {
        private const string Root = "Assets/_Project";
        public const string MenuPath = Root + "/Scenes/FirstScreen.unity";
        public const string StoryPath = Root + "/Scenes/Scene1_Kilo15.unity";

        [MenuItem("JeiLangkung/Siapkan pembuka")]
        public static void Setup()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                AssetDatabase.importPackageCompleted += ResourcesImported;
                string package = Directory.GetFiles("Library/PackageCache", "TMP Essential Resources.unitypackage", SearchOption.AllDirectories).First();
                AssetDatabase.ImportPackage(package, false);
                return;
            }
            Directory.CreateDirectory(Root + "/Data");
            Directory.CreateDirectory(Root + "/Scenes");
            AssetDatabase.Refresh();
            TMP_FontAsset font = GetFont("VT323-Regular");
            string path = Root + "/Data/OpeningConfig.asset";
            OpeningConfig config = AssetDatabase.LoadAssetAtPath<OpeningConfig>(path);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<OpeningConfig>();
                AssetDatabase.CreateAsset(config, path);
            }
            FillPixelStyle(config, font);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            config = AssetDatabase.LoadAssetAtPath<OpeningConfig>(path);
            if (config == null) throw new System.Exception("OpeningConfig tidak bisa dibaca sebagai asset.");
            CreateScene(MenuPath, true);
            CreateScene(StoryPath, false);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuPath, true), new EditorBuildSettingsScene(StoryPath, true) }
                .Concat(EditorBuildSettings.scenes.Where(scene => scene.path != MenuPath && scene.path != StoryPath)).ToArray();
            PlayerSettings.productName = "JeiLangkung";
            PlayerSettings.companyName = "Kelompok 6 ITK";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            AudioSetup.Assign();
            Debug.Log("Pembuka siap: FirstScreen dan Scene1_Kilo15. Scene yang sudah ada dipertahankan.");
            if (!Application.isBatchMode) EditorSceneManager.OpenScene(MenuPath);
        }

        private static void ResourcesImported(string package)
        {
            AssetDatabase.importPackageCompleted -= ResourcesImported;
            try
            {
                Setup();
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        public static void PrepareBatch()
        {
            bool ready = File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset");
            Setup();
            if (ready) EditorApplication.Exit(0);
        }

        /// <summary>Batch: render lapisan piksel menu dan kos ke test-results/opening-preview untuk ditinjau.</summary>
        public static void RenderPreviews()
        {
            Setup();
            string folder = Path.GetFullPath("../test-results/opening-preview");
            Directory.CreateDirectory(folder);
            foreach (string old in Directory.GetFiles(folder, "*.png")) File.Delete(old);
            var renderer = new OpeningRenderer();
            try
            {
                // Bayangan boneka di dinding menu memakai siluet frame sebelumnya.
                renderer.RenderMenu(.95f, new OpeningLook());
                renderer.RenderMenu(1, new OpeningLook());
                RitualSetup.Save(renderer.Pixels, Path.Combine(folder, "01-menu.png"));
                renderer.RenderMenu(6, new OpeningLook());
                RitualSetup.Save(renderer.Pixels, Path.Combine(folder, "02-menu-mata.png"));
                Debug.Log("PREVIEW_OK: " + folder);
            }
            finally
            {
                renderer.Dispose();
            }
        }

        /// <summary>Mengisi font yang masih kosong; isian yang sudah diubah tim dipertahankan.</summary>
        private static void FillPixelStyle(OpeningConfig config, TMP_FontAsset font)
        {
            var data = new SerializedObject(config);
            SerializedProperty field = data.FindProperty("pixelFont");
            if (field.objectReferenceValue == null) field.objectReferenceValue = font;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static TMP_FontAsset GetFont(string name)
        {
            string path = Root + "/Art/Fonts/" + name + " SDF.asset";
            TMP_FontAsset asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (asset != null) return asset;
            Font source = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Art/Fonts/" + name + ".ttf");
            asset = TMP_FontAsset.CreateFontAsset(source, 80, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            asset.name = name + " SDF";
            string characters = new string(Enumerable.Range(32, 224).Select(i => (char)i).ToArray()) + "…–—•";
            asset.TryAddCharacters(characters, out string missing);
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(asset, path);
            foreach (Texture2D texture in asset.atlasTextures) AssetDatabase.AddObjectToAsset(texture, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            if (!string.IsNullOrEmpty(missing)) Debug.Log("Glyph di luar teks pembuka tidak tersedia pada " + name + ": " + missing);
            return asset;
        }

        private static void CreateScene(string path, bool menu)
        {
            if (File.Exists(path))
            {
                Scene existing = EditorSceneManager.OpenScene(path);
                OpeningController opening = existing.GetRootGameObjects().SelectMany(obj => obj.GetComponentsInChildren<OpeningController>()).FirstOrDefault();
                if (opening == null) return;
                SerializedObject reference = new SerializedObject(opening);
                if (reference.FindProperty("config").objectReferenceValue != null) return;
                // Pergantian scene dapat melepas asset yang belum direferensikan scene.
                reference.FindProperty("config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<OpeningConfig>(Root + "/Data/OpeningConfig.asset");
                reference.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(existing);
                EditorSceneManager.SaveScene(existing);
                return;
            }
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor = Color.black;
            var controller = new GameObject("Opening", typeof(OpeningController));
            SerializedObject data = new SerializedObject(controller.GetComponent<OpeningController>());
            data.FindProperty("config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<OpeningConfig>(Root + "/Data/OpeningConfig.asset");
            data.FindProperty("menuScreen").boolValue = menu;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, path);
        }

        /// <summary>Build pengembangan Windows untuk pemeriksaan otomatis (--smoke-test dan --ritual-smoke).</summary>
        public static void BuildWindows()
        {
            string output = Build(BuildTarget.StandaloneWindows64, "../Builds/Windows/JeiLangkung.exe", BuildOptions.Development);
            Debug.Log("BUILD_OK: " + output);
        }

        /// <summary>Build rilis untuk itch.io: Windows 64-bit dan macOS, tanpa mode pengembangan.</summary>
        public static void BuildRelease()
        {
            string windows = Build(BuildTarget.StandaloneWindows64, "../Builds/Release/Windows/JeiLangkung.exe", BuildOptions.None);
            string mac = Build(BuildTarget.StandaloneOSX, "../Builds/Release/macOS/JeiLangkung.app", BuildOptions.None);
            Debug.Log("RELEASE_OK: " + windows + " | " + mac);
        }

        private static string Build(BuildTarget target, string path, BuildOptions options)
        {
            Setup();
            RitualSetup.Setup();
            string output = Path.GetFullPath(path);
            string folder = Path.GetDirectoryName(output);
            Directory.CreateDirectory(folder);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MenuPath, StoryPath, RitualSetup.ScenePath },
                locationPathName = output,
                target = target,
                options = options
            });
            if (report.summary.result != BuildResult.Succeeded) throw new System.Exception("Build gagal: " + report.summary.result);
            string licenses = Path.Combine(folder, "Licenses");
            Directory.CreateDirectory(licenses);
            foreach (string license in Directory.GetFiles(Root + "/Art/Fonts", "*-OFL.txt"))
                File.Copy(license, Path.Combine(licenses, Path.GetFileName(license)), true);
            string tmpLicense = "Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt";
            if (File.Exists(tmpLicense)) File.Copy(tmpLicense, Path.Combine(licenses, "LiberationSans-OFL.txt"), true);
            string emojiNotice = "Assets/TextMesh Pro/Sprites/EmojiOne Attribution.txt";
            if (File.Exists(emojiNotice)) File.Copy(emojiNotice, Path.Combine(licenses, "EmojiOne Attribution.txt"), true);
            string packageRoot = Directory.GetDirectories("Library/PackageCache", "com.unity.ugui@*").First();
            File.Copy(Path.Combine(packageRoot, "LICENSE.md"), Path.Combine(licenses, "uGUI-LICENSE.md"), true);
            File.WriteAllText(Path.Combine(folder, "CARA-BERMAIN.txt"), HowToPlay);
            return output;
        }

        private const string HowToPlay =
            "JEILANGKUNG - DIKALA MALAM, MASA KELAM\n\n" +
            "Cerita fiksi horor budaya lokal. Memuat gelap total, cahaya berkedip, jumpscare dengan kilatan, dan suara keras. " +
            "Redup halus di menu jeda (Esc) mengurangi kedip, kilatan, dan guncangan.\n\n" +
            "Windows: jalankan JeiLangkung.exe; semua file pendamping harus tetap di folder yang sama. macOS: buka JeiLangkung.app " +
            "(klik kanan lalu Open bila macOS menolak aplikasi dari pengembang tak dikenal).\n\n" +
            "Tokoh: Raka (kamu), Ayu, dan Dimas. Satu malam di kos Km 15, Balikpapan, dari pukul 20.00 sampai Subuh.\n\n" +
            "Kontrol umum: Spasi, Enter, atau klik untuk lanjut. Esc untuk jeda. Tombol di panel kanan juga bisa diklik.\n" +
            "Scene 1: E untuk membuka dan menyimpan HP, lalu menyalakan lilin. Klik mainan di rak untuk mencari kertas. " +
            "Panah atas atau Enter untuk naik ke meja ritual.\n" +
            "Ritual: klik lilin atau tombol Tekan untuk menyalakan lilin. Tombol Bicara untuk bertanya; pensil bergerak sendiri. " +
            "Panah bawah untuk melihat kamar dan mencari kertas petunjuk di rak, panah atas untuk kembali ke meja. " +
            "Saat boneka meronta, A/D, panah kiri/kanan, atau mouse menjaga kepalanya di dalam genggaman. " +
            "Cabut jarum: arahkan mouse lalu tahan klik, atau pilih dengan A/D lalu tahan Spasi. Pilihan: tekan 1 atau 2.\n\n" +
            "Lilin besar di samping papan adalah sisa waktu. Tiap babak lilinnya makin pendek.\n\n" +
            "Lisensi font dan pustaka ada di folder Licenses.\n";
    }
}

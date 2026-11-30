using System.IO;
using System.Linq;
using JeiLangkung.Ritual;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JeiLangkung.Editor
{
    public static class RitualSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Scene2_Ritual.unity";
        private const string ConfigPath = "Assets/_Project/Data/RitualConfig.asset";

        [MenuItem("JeiLangkung/Siapkan Scene 2 ritual")]
        public static void Setup()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            TMP_FontAsset font = OpeningSetup.GetFont("VT323-Regular");
            RitualConfig config = AssetDatabase.LoadAssetAtPath<RitualConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<RitualConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            var data = new SerializedObject(config);
            if (data.FindProperty("pixelFont").objectReferenceValue == null)
            {
                data.FindProperty("pixelFont").objectReferenceValue = font;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(ConfigPath, ImportAssetOptions.ForceSynchronousImport);
            CreateScene();
            if (EditorBuildSettings.scenes.All(scene => scene.path != ScenePath))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
            AudioSetup.Assign();
            Debug.Log("Scene 2 ritual siap. Scene dan konfigurasi yang sudah ada dipertahankan.");
        }

        /// <summary>Config dimuat setelah scene dibuka; asset yang dimuat sebelum pergantian scene bisa terlepas.</summary>
        private static void CreateScene()
        {
            if (File.Exists(ScenePath))
            {
                Scene existing = EditorSceneManager.OpenScene(ScenePath);
                RitualController current = existing.GetRootGameObjects().SelectMany(obj => obj.GetComponentsInChildren<RitualController>()).FirstOrDefault();
                if (current == null) return;
                var reference = new SerializedObject(current);
                if (reference.FindProperty("config").objectReferenceValue != null) return;
                reference.FindProperty("config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<RitualConfig>(ConfigPath);
                reference.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(existing);
                EditorSceneManager.SaveScene(existing);
                return;
            }
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RitualConfig config = AssetDatabase.LoadAssetAtPath<RitualConfig>(ConfigPath);
            var camera = new GameObject("Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor = Color.black;
            var controller = new GameObject("Ritual", typeof(RitualController));
            var serialized = new SerializedObject(controller.GetComponent<RitualController>());
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        /// <summary>Menimpa naskah, angka, dan teks RitualConfig dengan nilai bawaan kode; klip audio dan font dipertahankan.</summary>
        public static void ApplyDefaultScript()
        {
            ConfigDefaults.Apply<RitualConfig>(ConfigPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Naskah bawaan Scene 2 diterapkan.");
        }

        /// <summary>
        /// Batch: menyusuri naskah bawaan satu malam dengan pemain teladan dan merender lapisan piksel pada momen penting ke
        /// test-results/ritual-preview untuk ditinjau, lalu akhir TINGGAL dan akhir lilin padam.
        /// </summary>
        public static void RenderPreviews()
        {
            RitualConfig config = AssetDatabase.LoadAssetAtPath<RitualConfig>(ConfigPath);
            string folder = Path.GetFullPath("../test-results/ritual-preview");
            Directory.CreateDirectory(folder);
            foreach (string old in Directory.GetFiles(folder, "*.png")) File.Delete(old);
            var flow = new RitualFlow(config.Steps, config.Tuning, 7);
            var renderer = new RitualRenderer();
            float time = 0;
            int count = 0;
            RitualInput Bot()
            {
                if (flow.Grip != null)
                {
                    float gap = flow.Grip.Marker - flow.Grip.Center;
                    return RitualInput.Steering(Mathf.Abs(gap) < .03f ? 0 : Mathf.Sign(gap));
                }
                return flow.Needles != null ? RitualInput.Pull(flow.Needles.Next(-1, 1)) : RitualInput.None;
            }
            RitualView View(float outSeconds = -1)
            {
                RitualView view = RitualView.Default;
                view.SelectedNeedle = flow.Needles?.Next(-1, 1) ?? -1;
                view.OutSeconds = outSeconds;
                return view;
            }
            void Run(float seconds)
            {
                for (float t = 0; t < seconds && !flow.Ended; t += 1 / 30f)
                {
                    flow.Tick(1 / 30f, Bot());
                    time += 1 / 30f;
                    renderer.Render(flow, time, 1 / 30f, View());
                    flow.ClearEvents();
                }
            }
            void Shot(string name, RitualView view)
            {
                renderer.Render(flow, time, 0, view);
                Save(renderer.Pixels, Path.Combine(folder, $"{++count:00}-{name}.png"));
            }
            bool At(RitualStepKind kind) => flow.Stage == RitualStage.Playing && flow.Step.kind == kind;
            // Satu tindakan pemain teladan; tanda dan jeda berjalan lewat Run.
            void Act()
            {
                switch (flow.Step.kind)
                {
                    case RitualStepKind.LightCandles: flow.LightCandle(); Run(.15f); break;
                    case RitualStepKind.Question:
                        if (flow.Phase == QuestionPhase.Waiting) flow.Ask();
                        else if (flow.Phase == QuestionPhase.Answered) flow.Advance();
                        Run(.1f);
                        break;
                    case RitualStepKind.Write when flow.Phase == QuestionPhase.Answered: flow.Advance(); Run(.1f); break;
                    case RitualStepKind.Choice: flow.Choose(true); Run(.1f); break;
                    case RitualStepKind.Clue:
                        if (flow.Phase == QuestionPhase.Answered) flow.Advance();
                        else flow.Search(flow.Step.slot);
                        Run(.2f);
                        break;
                    case RitualStepKind.Chapter:
                    case RitualStepKind.Line:
                    case RitualStepKind.Phone:
                    case RitualStepKind.Notebook:
                        flow.Advance();
                        Run(.2f);
                        break;
                    default: Run(.2f); break;
                }
            }
            void PlayUntil(System.Func<bool> done)
            {
                for (int guard = 0; guard < 4000 && !done() && !flow.Ended; guard++) Act();
            }
            try
            {
                Shot("peringatan", View());
                flow.Advance();
                Run(.3f);
                Shot("babak-2-judul", View());
                PlayUntil(() => At(RitualStepKind.LightCandles));
                flow.LightCandle(0);
                Run(.5f);
                Shot("lilin-pertama", View());
                PlayUntil(() => At(RitualStepKind.Line) && flow.LitCount == RitualFlow.CandleCount);
                Run(.6f);
                Shot("empat-lilin-bayangan", View());
                PlayUntil(() => At(RitualStepKind.Question));
                flow.Ask();
                Run(config.Tuning.answerSeconds * .3f);
                Shot("pensil-bergerak", View());
                PlayUntil(() => flow.Phase == QuestionPhase.Answered);
                Run(.5f);
                Shot("jawaban-ya", View());
                RitualView paused = View();
                paused.Paused = true;
                Shot("jeda", paused);
                PlayUntil(() => flow.SignAge(RitualSign.FlameLean) >= 0);
                Run(1.2f);
                Shot("api-condong", View());
                PlayUntil(() => At(RitualStepKind.Grip));
                Run(1.5f);
                Shot("genggaman", View());
                PlayUntil(() => At(RitualStepKind.Needles));
                Run(.4f);
                Shot("jarum", View());
                PlayUntil(() => flow.Lamp);
                Run(RitualRenderer.LampDelay + .2f);
                Shot("lampu-berkedip", View());
                Run(1.5f);
                Shot("lampu-harapan-palsu", View());
                PlayUntil(() => At(RitualStepKind.Phone));
                Run(.3f);
                Shot("hp-di-meja", View());
                PlayUntil(() => !flow.Lamp);
                Run(.3f);
                Shot("lampu-akan-padam", View());
                Run(1.8f);
                Shot("gelap-total", View());
                PlayUntil(() => flow.ChapterNumber == 2);
                Shot("babak-3-judul", View());
                PlayUntil(() => flow.LitCount == RitualFlow.CandleCount);
                Run(.8f);
                Shot("babak-3-lilin-cadangan", View());
                PlayUntil(() => At(RitualStepKind.Write));
                Run(1.2f);
                Shot("pensil-menulis", View());
                PlayUntil(() => flow.Phase == QuestionPhase.Answered);
                Run(.6f);
                Shot("tulisan-belum-tunggu", View());
                PlayUntil(() => flow.SignAge(RitualSign.FourthShadow) >= 0);
                Run(1);
                Shot("bayangan-keempat-muncul", View());
                Run(3);
                Shot("bayangan-keempat", View());
                PlayUntil(() => At(RitualStepKind.Grip));
                Run(1.5f);
                Shot("genggaman-babak-3", View());
                PlayUntil(() => flow.SignAge(RitualSign.DoorOpen) >= 0);
                Run(3.6f);
                for (int i = 0; i < 20 && Mathf.Repeat(time, 6.5f) >= 2.6f; i++) Run(.25f);
                Shot("pintu-terbuka-mata", View());
                PlayUntil(() => flow.ChapterNumber == 3);
                Shot("babak-4-judul", View());
                PlayUntil(() => flow.SignAge(RitualSign.ShadowReach) >= 0);
                Run(4);
                Shot("bayangan-menjulur", View());
                PlayUntil(() => At(RitualStepKind.Choice));
                Shot("pilihan", View());
                PlayUntil(() => flow.SignAge(RitualSign.Dawn) >= 0);
                Run(2.5f);
                Shot("azan-subuh", View());
                PlayUntil(() => flow.Lamp);
                Run(2.5f);
                Shot("listrik-kembali", View());
                PlayUntil(() => flow.SignAge(RitualSign.PencilYa) >= 0);
                Run(2.6f);
                Shot("pensil-ke-ya", View());
                PlayUntil(() => flow.Ended);
                Shot("subuh-selesai", View());

                // Akhir TINGGAL dari Babak 4.
                flow.Reset();
                renderer.Reset();
                flow.StartAtChapter(3);
                PlayUntil(() => At(RitualStepKind.Choice));
                flow.Choose(false);
                Shot("tinggal-ditulis", View(RitualRenderer.BanishPreroll * .5f));
                Shot("tinggal", View(RitualRenderer.BanishPreroll * .85f));
                Shot("tinggal-mata", View(RitualRenderer.BanishPreroll + JumpscareTimeline.EyesOpen + .15f));

                // Akhir lilin padam.
                flow.Reset();
                renderer.Reset();
                flow.StartAtChapter(1);
                PlayUntil(() => flow.LitCount == RitualFlow.CandleCount);
                flow.Candles.Penalize(flow.Candles.SecondsPerCandle * 3.9f);
                Run(.5f);
                Shot("lilin-terakhir-redup", View());
                flow.Candles.Penalize(flow.Candles.SecondsPerCandle);
                flow.Tick(.01f, RitualInput.None);
                Shot("gelap", View(.6f));
                Shot("mata-menyala", View(JumpscareTimeline.EyesOpen + .15f));
                Shot("menerjang", View(JumpscareTimeline.LungeStart + .18f));
                Shot("jumpscare", View(JumpscareTimeline.Impact + .3f));
                Shot("derau", View(JumpscareTimeline.StaticStart + .1f));
                Shot("layar-akhir", View(JumpscareTimeline.MenuAt + 1));
                Debug.Log("PREVIEW_OK: " + folder);
            }
            finally
            {
                renderer.Dispose();
            }
        }
        /// <summary>Menyimpan bidang 480 x 270 (baris teratas di indeks 0) sebagai PNG tiga kali lebih besar.</summary>
        internal static void Save(Color32[] pixels, string path)
        {
            const int scale = 3;
            int w = RitualRenderer.Width, h = RitualRenderer.Height;
            var output = new Color32[w * h * scale * scale];
            for (int y = 0; y < h * scale; y++)
                for (int x = 0; x < w * scale; x++)
                    output[y * w * scale + x] = pixels[(h - 1 - y / scale) * w + x / scale];
            var texture = new Texture2D(w * scale, h * scale, TextureFormat.RGBA32, false);
            texture.SetPixels32(output);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }
    }
}

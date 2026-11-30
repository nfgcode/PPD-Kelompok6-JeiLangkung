#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JeiLangkung.Ritual
{
    /// <summary>
    /// Pemeriksaan ritual khusus development build, aktif hanya melalui argumen --ritual-smoke folder. Memainkan satu malam
    /// penuh dengan keyboard tiruan sampai Subuh, lalu memeriksa akhir TINGGAL (lewat Ulangi babak) dan akhir lilin padam.
    /// </summary>
    public sealed class RitualSmokeRunner : MonoBehaviour
    {
        private string output;
        private bool failed;
        private Keyboard keyboard;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "--ritual-smoke");
            if (index < 0 || index + 1 >= args.Length) return;
            var obj = new GameObject("Ritual smoke verification");
            DontDestroyOnLoad(obj);
            var runner = obj.AddComponent<RitualSmokeRunner>();
            runner.output = args[index + 1];
            Directory.CreateDirectory(runner.output);
            runner.StartCoroutine(runner.Run());
        }

        private static RitualController Controller => FindFirstObjectByType<RitualController>();
        private static RitualFlow Flow => Controller.Flow;

        private void Check(bool value, string message)
        {
            if (value) return;
            failed = true;
            File.AppendAllText(Path.Combine(output, "report.txt"), "FAIL: " + message + "\n");
        }

        private void Click(string name)
        {
            foreach (Button button in FindObjectsByType<Button>(FindObjectsSortMode.None))
                if (button.name == name && button.isActiveAndEnabled && button.interactable) { button.onClick.Invoke(); return; }
            Check(false, "Tombol tidak tersedia: " + name);
        }

        private IEnumerator Press(Key key = Key.Space)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        /// <summary>Menekan A atau D mengikuti kepala boneka di bar genggaman.</summary>
        private IEnumerator Steer(Func<bool> done, float seconds = 60)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < until)
            {
                GripBar grip = Flow.Grip;
                float gap = grip == null ? 0 : grip.Marker - grip.Center;
                InputSystem.QueueStateEvent(keyboard, Mathf.Abs(gap) < .03f ? new KeyboardState() : new KeyboardState(gap < 0 ? Key.A : Key.D));
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Check(done(), "Genggaman selesai");
        }

        /// <summary>Menahan Spasi untuk mencabut jarum terpilih sampai kondisi terpenuhi.</summary>
        private IEnumerator Pull(Func<bool> done, float seconds = 40)
        {
            float until = Time.realtimeSinceStartup + seconds;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Check(done(), "Jarum tercabut");
        }

        /// <summary>Satu tindakan pemain sesuai langkah yang sedang berjalan.</summary>
        private IEnumerator Act()
        {
            RitualStep step = Flow.Step;
            switch (step.kind)
            {
                case RitualStepKind.Grip: yield return Steer(() => Flow.Step.kind != RitualStepKind.Grip || Flow.Ended); break;
                case RitualStepKind.Needles: yield return Pull(() => Flow.Needles == null); break;
                case RitualStepKind.Choice: yield return Press(Key.Digit1); break;
                case RitualStepKind.Wait: yield return null; break;
                case RitualStepKind.Clue when Flow.Phase != QuestionPhase.Answered:
                    Controller.Search(Flow.Step.slot);
                    yield return null;
                    break;
                case RitualStepKind.Question when Flow.Phase == QuestionPhase.Answering:
                case RitualStepKind.Write when Flow.Phase == QuestionPhase.Answering:
                    yield return null;
                    break;
                default: yield return Press(); break;
            }
        }

        /// <summary>Bermain otomatis sampai kondisi terpenuhi atau ritual berakhir.</summary>
        private IEnumerator PlayUntil(Func<bool> done, float seconds = 120)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done() && !Flow.Ended && Time.realtimeSinceStartup < until) yield return Act();
        }

        private bool At(RitualStepKind kind) => Flow.Stage == RitualStage.Playing && Flow.Step.kind == kind;
        private bool AtSign(RitualSign sign) => Flow.SignAge(sign) >= 0;

        private IEnumerator Capture(string name)
        {
            // Render ke texture agar verifikasi tidak bergantung pada jendela desktop yang tersembunyi.
            Camera camera = Camera.main;
            Canvas canvas = Controller.GetComponentInChildren<Canvas>();
            var target = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
            target.Create();
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            Canvas.ForceUpdateCanvases();
            yield return null;
            Canvas.ForceUpdateCanvases();
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var shot = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            shot.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
            target.Release();
            Destroy(target);
            File.WriteAllBytes(Path.Combine(output, name + ".png"), shot.EncodeToPNG());
            Destroy(shot);
            yield return null;
        }

        private IEnumerator Reload(Action before)
        {
            RitualController previous = Controller;
            before();
            // Tunggu scene yang dimuat ulang, bukan jeda tetap; komputer yang sibuk bisa lebih lambat.
            for (float until = Time.realtimeSinceStartup + 4; (Controller == null || Controller == previous) && Time.realtimeSinceStartup < until;) yield return null;
            yield return null;
        }

        private IEnumerator Run()
        {
            File.WriteAllText(Path.Combine(output, "report.txt"), "START\n");
            foreach (string old in Directory.GetFiles(output, "*.png")) File.Delete(old);
            keyboard = InputSystem.AddDevice<Keyboard>();
            SceneManager.LoadScene(RitualController.SceneName);
            yield return new WaitForSecondsRealtime(.5f);
            Check(Controller != null && Flow.Stage == RitualStage.Warning, "Ritual dimulai dari peringatan konten");
            yield return Capture("01-peringatan");
            yield return Press();
            Check(At(RitualStepKind.Chapter) && Flow.ChapterNumber == 1, "Layar judul Babak 2");
            yield return Capture("02-babak-2");
            Time.timeScale = 2.5f;
            yield return PlayUntil(() => Flow.Candles.Running);
            yield return PlayUntil(() => At(RitualStepKind.Question));
            yield return Press();
            for (float until = Time.realtimeSinceStartup + 8; Flow.Phase != QuestionPhase.Answered && Time.realtimeSinceStartup < until;) yield return null;
            yield return new WaitForSecondsRealtime(.4f);
            yield return Capture("03-jawaban-ya");
            Click("Pause");
            Check(Controller.IsPaused, "Jeda terbuka");
            yield return Capture("04-jeda");
            Click("Resume");
            yield return PlayUntil(() => At(RitualStepKind.Grip));
            yield return Steer(() => Flow.Grip != null && Flow.Grip.Progress > .5f, 30);
            yield return Capture("05-genggaman");
            yield return PlayUntil(() => At(RitualStepKind.Needles));
            yield return new WaitForSecondsRealtime(.3f);
            yield return Capture("06-jarum");
            yield return PlayUntil(() => Flow.Lamp);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Capture("07-lampu-harapan-palsu");
            yield return PlayUntil(() => At(RitualStepKind.Phone));
            yield return new WaitForSecondsRealtime(.3f);
            yield return Capture("08-hp-diperpanjang");
            yield return PlayUntil(() => !Flow.Lamp);
            yield return new WaitForSecondsRealtime(1);
            Check(!Flow.Lamp, "Lampu padam lagi setelah harapan palsu");
            yield return Capture("09-padam-lagi");
            yield return PlayUntil(() => At(RitualStepKind.Clue));
            yield return Press();
            Check(Controller.InRoom, "Spasi pada langkah petunjuk membawa ke kamar");
            yield return new WaitForSecondsRealtime(.3f);
            yield return Capture("09b-kamar-rak");
            Controller.Search(Flow.Step.slot == 0 ? 1 : 0); yield return null;
            Check(Flow.Phase != QuestionPhase.Answered, "Mainan yang salah tidak menyimpan kertas");
            Controller.Search(Flow.Step.slot); yield return null;
            Check(Flow.Phase == QuestionPhase.Answered && Flow.Clues.Count > 0, "Kertas petunjuk ditemukan di balik mainan");
            yield return new WaitForSecondsRealtime(.2f);
            yield return Capture("09c-kertas-petunjuk");
            yield return PlayUntil(() => Flow.ChapterNumber == 2);
            yield return Capture("10-babak-3");
            yield return PlayUntil(() => At(RitualStepKind.Write) && Flow.Phase == QuestionPhase.Answered);
            yield return new WaitForSecondsRealtime(.3f);
            Check(Flow.PaperText.Length > 0, "Pensil menulis sendiri");
            yield return Capture("11-pensil-menulis");
            yield return PlayUntil(() => AtSign(RitualSign.FourthShadow) && At(RitualStepKind.Line));
            yield return new WaitForSecondsRealtime(1.4f);
            yield return Capture("12-bayangan-keempat");
            yield return PlayUntil(() => At(RitualStepKind.Clue) && Flow.Phase == QuestionPhase.Answered);
            yield return Capture("13-buku-catatan-teko");
            yield return PlayUntil(() => Flow.ChapterNumber == 3);
            yield return PlayUntil(() => At(RitualStepKind.Choice));
            yield return Capture("14-pilihan");
            yield return PlayUntil(() => Flow.Ended, 180);
            Check(Flow.Stage == RitualStage.Complete, "Satu malam selesai sampai Subuh");
            for (float until = Time.realtimeSinceStartup + 8; GameObject.Find("Subuh") == null && Time.realtimeSinceStartup < until;) yield return null;
            Check(GameObject.Find("Subuh") != null, "Akhir Subuh tampil");
            yield return new WaitForSecondsRealtime(.8f);
            yield return Capture("15-subuh");
            Time.timeScale = 1;
            yield return Reload(() => Click("Replay"));
            Check(Flow.Stage == RitualStage.Warning && Flow.LitCount == 0, "Malam 2 dimulai lagi dari awal");

            // Akhir TINGGAL: mulai dari Babak 4 seperti pilihan Ulangi babak, lalu usir boneka.
            yield return Reload(() =>
            {
                RitualController.PendingChapter = 3;
                SceneManager.LoadScene(RitualController.SceneName);
            });
            Check(Flow.ChapterNumber == 3 && At(RitualStepKind.Chapter), "Ulangi babak mulai di Babak 4");
            Time.timeScale = 2.5f;
            yield return PlayUntil(() => At(RitualStepKind.Choice));
            Time.timeScale = 1;
            yield return Press(Key.Digit2);
            Check(Flow.Stage == RitualStage.Banished, "Mengusir boneka memicu akhir TINGGAL");
            yield return new WaitForSecondsRealtime(RitualRenderer.BanishPreroll * .9f);
            yield return Capture("16-tinggal");
            for (float until = Time.realtimeSinceStartup + 10; GameObject.Find("Akhir buruk") == null && Time.realtimeSinceStartup < until;) yield return null;
            Check(GameObject.Find("Akhir buruk") != null, "Pilihan setelah akhir TINGGAL");
            yield return new WaitForSecondsRealtime(JumpscareTimeline.MenuInputDelay + .4f);
            yield return Capture("17-tinggal-akhir");

            // Akhir lilin padam dari Babak 4 yang diulang.
            yield return Reload(() => Click("Replay"));
            Check(Flow.ChapterNumber == 3, "Ulangi babak kembali ke Babak 4");
            yield return PlayUntil(() => Flow.Candles.Running);
            Flow.Candles.Penalize(Flow.Candles.Total);
            yield return new WaitForSecondsRealtime(JumpscareTimeline.Impact + .3f);
            yield return Capture("18-jumpscare");
            for (float until = Time.realtimeSinceStartup + 6; GameObject.Find("Akhir buruk") == null && Time.realtimeSinceStartup < until;) yield return null;
            Check(GameObject.Find("Akhir buruk") != null, "Pilihan setelah lilin padam");
            yield return new WaitForSecondsRealtime(JumpscareTimeline.MenuInputDelay + .4f);
            yield return Capture("19-lilin-padam");
            Screen.SetResolution(1024, 768, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.7f);
            yield return Capture("20-lilin-padam-4x3");
            InputSystem.RemoveDevice(keyboard);
            if (!failed) File.AppendAllText(Path.Combine(output, "report.txt"),
                "PASS: peringatan, Babak 2-4, jawaban, jeda, genggaman, jarum, lampu harapan palsu, HP, padam lagi, tulisan pensil, bayangan keempat, kamar, kertas petunjuk, buku catatan, pilihan, Subuh, Malam 2, ulangi babak, TINGGAL, lilin padam, resize.\n");
            Application.Quit(failed ? 1 : 0);
        }
    }
}
#endif

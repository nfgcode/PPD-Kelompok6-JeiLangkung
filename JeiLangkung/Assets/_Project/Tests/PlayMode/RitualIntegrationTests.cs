using System;
using System.Collections;
using System.Linq;
using JeiLangkung.Audio;
using JeiLangkung.Opening;
using JeiLangkung.Ritual;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace JeiLangkung.Tests
{
    public sealed class RitualIntegrationTests
    {
        private Keyboard keyboard;
        private InputSettings.BackgroundBehavior oldBackground;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;
#endif
        [UnitySetUp]
        public IEnumerator Setup()
        {
            oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            oldEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            keyboard = InputSystem.AddDevice<Keyboard>();
            StopBridgeMusic();
            RitualController.PendingChapter = 0;
            SceneManager.LoadScene(RitualController.SceneName);
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            StopBridgeMusic();
            RitualController.PendingChapter = 0;
            Time.timeScale = 1;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = oldBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = oldEditorInput;
#endif
            yield return null;
        }

        private static RitualController Controller => Object.FindFirstObjectByType<RitualController>();
        private static RitualFlow Flow => Controller.Flow;

        /// <summary>Musik peralihan hidup melewati pergantian scene, jadi dibersihkan agar tidak terbawa ke test lain.</summary>
        private static void StopBridgeMusic()
        {
            foreach (BridgeMusic bridge in Object.FindObjectsByType<BridgeMusic>(FindObjectsSortMode.None)) Object.Destroy(bridge.gameObject);
        }

        /// <summary>Sumber musik latar gamelan pada controller ritual.</summary>
        private static AudioSource RitualMusic =>
            Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).FirstOrDefault(s => s.loop && s.clip != null && s.clip.name == "Latar-ritual" && s.GetComponent<RitualController>() != null);

        private static void Click(string name)
        {
            foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                if (button.name == name && button.isActiveAndEnabled && button.interactable)
                { button.onClick.Invoke(); return; }
            Assert.Fail("Tombol tidak tersedia: " + name);
        }

        private IEnumerator Press(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator PressWhile(Func<bool> condition, int limit = 12)
        {
            for (int i = 0; i < limit && condition(); i++) yield return Press(Key.Space);
        }

        /// <summary>Menekan A atau D lewat perangkat keyboard seperti pemain yang mengikuti kepala boneka di bar.</summary>
        private IEnumerator HoldGrip(Func<bool> done, float realSeconds = 60)
        {
            float until = Time.realtimeSinceStartup + realSeconds;
            while (!done() && Time.realtimeSinceStartup < until)
            {
                GripBar grip = Flow.Grip;
                float gap = grip == null ? 0 : grip.Marker - grip.Center;
                KeyboardState state = Mathf.Abs(gap) < .03f ? new KeyboardState() : new KeyboardState(gap < 0 ? Key.A : Key.D);
                InputSystem.QueueStateEvent(keyboard, state);
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Assert.That(done(), Is.True, "Genggaman tidak selesai dalam batas waktu.");
        }

        /// <summary>Menahan Spasi; jarum terpilih berpindah sendiri ke jarum tersisa setelah tercabut.</summary>
        private IEnumerator PullNeedles(float realSeconds = 40)
        {
            float until = Time.realtimeSinceStartup + realSeconds;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            while (Flow.Needles != null && Time.realtimeSinceStartup < until) yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Assert.That(Flow.Needles, Is.Null, "Kesepuluh jarum tercabut dalam batas waktu.");
        }

        /// <summary>Pemain teladan dengan keyboard: satu tindakan untuk langkah yang sedang berjalan, menerima pilihan ritual.</summary>
        private IEnumerator Act()
        {
            switch (Flow.Step.kind)
            {
                case RitualStepKind.Grip: yield return HoldGrip(() => Flow.Step.kind != RitualStepKind.Grip || Flow.Ended); break;
                case RitualStepKind.Needles: yield return PullNeedles(); break;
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
                default: yield return Press(Key.Space); break;
            }
        }

        private IEnumerator PlayUntil(Func<bool> done, float realSeconds = 150)
        {
            float until = Time.realtimeSinceStartup + realSeconds;
            while (!done() && !Flow.Ended && Time.realtimeSinceStartup < until) yield return Act();
            Assert.That(done(), Is.True, "Kondisi tidak tercapai saat bermain otomatis; langkah terakhir: " + Flow.Step.kind);
        }

        private static bool At(RitualStepKind kind) => Flow.Stage == RitualStage.Playing && Flow.Step.kind == kind;

        /// <summary>Satu malam penuh dengan keyboard: tiga babak, lampu harapan palsu, sampai Subuh, lalu Malam 2.</summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator KeyboardPlaythroughToDawnWithPauseAndNextNight()
        {
            Assert.That(Flow.Stage, Is.EqualTo(RitualStage.Warning));
            yield return Press(Key.Space);
            Assert.That(At(RitualStepKind.Chapter) && Flow.ChapterNumber == 1, Is.True, "Layar judul Babak 2 setelah peringatan.");
            Assert.That(Flow.Candles.Running, Is.False, "Waktu belum berjalan di layar judul.");
            yield return PressWhile(() => !At(RitualStepKind.LightCandles));
            for (int i = 0; i < RitualFlow.CandleCount; i++) yield return Press(Key.Space);
            Assert.That(Flow.LitCount, Is.EqualTo(RitualFlow.CandleCount));
            Assert.That(Flow.Candles.Running, Is.True);

            Click("Pause");
            Assert.That(Controller.IsPaused, Is.True);
            float burned = Flow.Candles.Elapsed;
            int step = Flow.StepIndex;
            yield return new WaitForSecondsRealtime(.4f);
            yield return Press(Key.Space);
            Assert.That(Flow.Candles.Elapsed, Is.EqualTo(burned), "Lilin berhenti selama jeda.");
            Assert.That(Flow.StepIndex, Is.EqualTo(step), "Dialog tidak maju selama jeda.");
            int flicker = PlayerPrefs.GetInt(OpeningController.FlickerKey, 0);
            Click("ReduceFlicker");
            Assert.That(PlayerPrefs.GetInt(OpeningController.FlickerKey, 0), Is.EqualTo(1 - flicker), "Redup halus tersimpan.");
            Click("ReduceFlicker");
            Assert.That(PlayerPrefs.GetInt(OpeningController.FlickerKey, 0), Is.EqualTo(flicker));
            Click("Resume");
            Assert.That(Controller.IsPaused, Is.False);

            Time.timeScale = 2.5f;
            yield return PlayUntil(() => At(RitualStepKind.Question));
            Assert.That(Flow.Step.speaker, Is.EqualTo("Ayu"), "Ayu yang menanyakan keberadaan Jelangkung.");
            yield return PlayUntil(() => Flow.Answers.Count == 1 && At(RitualStepKind.Line));
            Assert.That(RitualMusic.isPlaying, Is.True, "Gamelan mulai setelah Jelangkung menjawab.");
            yield return PlayUntil(() => Flow.Lamp);
            Assert.That(Flow.Candles.Running, Is.False, "Selama lampu menyala, lilin tidak lagi menjadi batas waktu.");
            yield return PlayUntil(() => !Flow.Lamp);
            yield return PlayUntil(() => Flow.ChapterNumber == 2);
            Assert.That(Flow.LitCount, Is.Zero, "Babak 3 memakai lilin baru.");
            yield return PlayUntil(() => Flow.ChapterNumber == 3, 200);
            yield return PlayUntil(() => Flow.Stage == RitualStage.Complete, 200);
            Assert.That(Flow.Answers.All(a => a == RitualAnswer.Ya), Is.True, "Si Penunggu selalu menjawab YA.");
            Assert.That(Flow.Lamp, Is.True, "Listrik kembali saat Subuh.");
            float until = Time.realtimeSinceStartup + 8;
            while (GameObject.Find("Subuh") == null && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(GameObject.Find("Subuh"), Is.Not.Null, "Akhir Subuh tampil dengan pilihan.");
            Time.timeScale = 1;
            yield return new WaitForSecondsRealtime(JumpscareTimeline.MenuInputDelay + .3f);
            Click("Replay");
            yield return null;
            yield return null;
            Assert.That(Flow.Stage, Is.EqualTo(RitualStage.Warning), "Malam 2 dimulai lagi dari awal.");
            Assert.That(Flow.LitCount, Is.Zero);
        }

        /// <summary>Ulangi babak membawa keadaan babak sebelumnya; mengusir boneka memicu akhir TINGGAL.</summary>
        [UnityTest, Timeout(200000)]
        public IEnumerator ChapterReplayAndBanishedEnding()
        {
            RitualController.PendingChapter = 3;
            SceneManager.LoadScene(RitualController.SceneName);
            yield return null;
            yield return null;
            Assert.That(At(RitualStepKind.Chapter) && Flow.ChapterNumber == 3, Is.True, "Mulai langsung di layar Babak 4.");
            Assert.That(Flow.SignAge(RitualSign.FourthShadow), Is.GreaterThan(0), "Bayangan keempat dari Babak 3 masih ada.");
            Assert.That(Flow.PaperText, Is.Not.Empty, "Tulisan pensil Babak 3 masih di kertas.");
            Time.timeScale = 2.5f;
            yield return PlayUntil(() => At(RitualStepKind.Choice));
            Time.timeScale = 1;
            yield return Press(Key.Digit2);
            Assert.That(Flow.Stage, Is.EqualTo(RitualStage.Banished));
            Assert.That(Flow.PaperText, Is.EqualTo("TINGGAL"));
            float until = Time.realtimeSinceStartup + 12;
            while (GameObject.Find("Akhir buruk") == null && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(GameObject.Find("Akhir buruk"), Is.Not.Null, "Pilihan akhir tampil setelah TINGGAL dan kejutan.");
            yield return new WaitForSecondsRealtime(JumpscareTimeline.MenuInputDelay + .4f);
            Click("Replay");
            yield return null;
            yield return null;
            Assert.That(Flow.ChapterNumber, Is.EqualTo(3), "Ulangi babak kembali ke awal Babak 4.");
            Assert.That(Flow.Stage, Is.EqualTo(RitualStage.Playing));
        }

        [UnityTest]
        public IEnumerator LastCandleOutShowsEndingOnce()
        {
            yield return PressWhile(() => !At(RitualStepKind.LightCandles));
            for (int i = 0; i < RitualFlow.CandleCount; i++) yield return Press(Key.Space);
            Flow.Candles.Penalize(Flow.Candles.Total);
            yield return null;
            Assert.That(Flow.Stage, Is.EqualTo(RitualStage.CandlesOut));
            yield return Press(Key.Space);
            Assert.That(Flow.Stage, Is.EqualTo(RitualStage.CandlesOut), "Input ritual ditolak setelah lilin padam.");
            Controller.ShowPause();
            Assert.That(Controller.IsPaused, Is.False, "Jeda tidak dibuka setelah ritual berakhir.");
            // Waktu permainan tidak pernah mendahului waktu nyata, jadi di sini kejutan pasti belum selesai.
            yield return new WaitForSecondsRealtime(JumpscareTimeline.LungeStart);
            Assert.That(GameObject.Find("Akhir buruk"), Is.Null, "Pilihan akhir belum tampil selama kejutan.");
            float until = Time.realtimeSinceStartup + 8;
            while (GameObject.Find("Akhir buruk") == null && Time.realtimeSinceStartup < until) yield return null;
            GameObject ending = GameObject.Find("Akhir buruk");
            Assert.That(ending, Is.Not.Null, "Pilihan akhir tampil setelah kejutan.");
            var group = ending.GetComponent<CanvasGroup>();
            Assert.That(group.interactable, Is.False, "Tombol akhir belum menerima input tepat saat layar akhir muncul.");
            yield return new WaitForSecondsRealtime(JumpscareTimeline.MenuInputDelay + .4f);
            Assert.That(group.interactable, Is.True, "Tombol akhir menerima input setelah jeda singkat.");
            Assert.That(group.alpha, Is.EqualTo(1).Within(.01f), "Layar akhir sudah tampil penuh.");
            Click("BackToMenu");
            yield return null;
            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(OpeningController.MenuScene));
        }

        [UnityTest]
        public IEnumerator SceneOneEndingOpensRitual()
        {
            SceneManager.LoadScene(OpeningController.StoryScene);
            yield return null;
            yield return null;
            var opening = Object.FindFirstObjectByType<OpeningController>();
            while (opening.Flow.Stage == OpeningStage.Intro) opening.Advance();
            opening.ShowPhone();
            opening.ReadMessage();
            yield return new WaitUntil(() => opening.Flow.Stage == OpeningStage.FindLight);
            opening.LightCandle();
            while (opening.Flow.Stage == OpeningStage.Window || opening.Flow.Stage == OpeningStage.Aftermath) opening.Advance();
            opening.Search((int)JeiLangkung.Figma.ShelfItem.Boneka);
            opening.Advance();
            Assert.That(opening.Flow.Stage, Is.EqualTo(OpeningStage.Complete));
            Assert.That(BridgeMusic.IsPlaying, Is.True, "Musik peralihan mulai di layar Bersambung Scene 1.");
            AudioClip bridge = BridgeMusic.Clip;
            Click("ToRitual");
            yield return null;
            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(RitualController.SceneName));
            Assert.That(Flow.Stage, Is.EqualTo(RitualStage.Warning));
            Assert.That(BridgeMusic.IsPlaying && BridgeMusic.Clip == bridge, Is.True, "Musik peralihan berlanjut tanpa mulai ulang ke layar awal Scene 2.");
            yield return Press(Key.Space);
            Assert.That(BridgeMusic.IsPlaying, Is.True, "Musik peralihan masih mengiringi layar judul Babak 2.");
            yield return Press(Key.Space);
            yield return new WaitForSecondsRealtime(3);
            Assert.That(BridgeMusic.Clip, Is.Null, "Musik peralihan selesai memudar setelah babak dimulai.");
            Assert.That(RitualMusic.isPlaying, Is.False, "Gamelan menunggu sampai Jelangkung menjawab.");
        }

        [UnityTest]
        public IEnumerator RitualMusicStopsWhenLastCandleGoesOut()
        {
            AudioSource music = RitualMusic;
            Assert.That(music, Is.Not.Null, "Musik latar gamelan terpasang di scene.");
            Assert.That(music.isPlaying, Is.False, "Layar peringatan konten masih tanpa musik.");
            Time.timeScale = 3;
            yield return PressWhile(() => !At(RitualStepKind.LightCandles));
            for (int i = 0; i < RitualFlow.CandleCount; i++) yield return Press(Key.Space);
            yield return PlayUntil(() => At(RitualStepKind.Question));
            Assert.That(music.isPlaying, Is.False, "Selama mantra belum ada musik.");
            yield return Press(Key.Space);
            yield return new WaitUntil(() => Flow.Phase == QuestionPhase.Answered);
            yield return Press(Key.Space);
            Assert.That(music.isPlaying, Is.True, "Musik mulai setelah jawaban pertama.");
            Click("Pause");
            Assert.That(music.isPlaying, Is.False, "Musik berhenti selama jeda.");
            Click("Resume");
            Assert.That(music.isPlaying, Is.True);
            Flow.Candles.Penalize(Flow.Candles.Total);
            yield return new WaitForSecondsRealtime(.5f);
            Assert.That(music.isPlaying, Is.False, "Musik terputus saat lilin terakhir padam, sehingga hening sebelum kejutan.");
        }

        [UnityTest]
        public IEnumerator MenuFadesBridgeMusic()
        {
            AudioClip clip = AudioClip.Create("Uji peralihan", 22050, 1, 22050, false);
            BridgeMusic.Play(clip, .5f);
            SceneManager.LoadScene(OpeningController.MenuScene);
            yield return null;
            yield return null;
            Assert.That(BridgeMusic.IsPlaying, Is.False, "Masuk menu judul memudarkan musik peralihan.");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(BridgeMusic.Clip, Is.Null, "Musik peralihan selesai memudar di menu.");
            Object.Destroy(clip);
        }
    }
}

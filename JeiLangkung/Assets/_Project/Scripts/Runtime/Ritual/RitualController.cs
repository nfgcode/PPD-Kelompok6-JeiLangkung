using System;
using JeiLangkung.Audio;
using JeiLangkung.Figma;
using JeiLangkung.Opening;
using JeiLangkung.Pixel;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace JeiLangkung.Ritual
{
    /// <summary>
    /// Menghubungkan aturan ritual ke input, tampilan Figma (meja Charlie dan kamar), HUD Figma, audio, dan perpindahan scene.
    /// Gambar piksel lama tetap dipakai untuk layar jarum dari dekat dan jumpscare.
    /// </summary>
    public sealed class RitualController : MonoBehaviour
    {
        public const string SceneName = OpeningController.RitualScene;
        private const string GripHint = "A/D, panah kiri/kanan, atau mouse: jaga kepala boneka di dalam genggaman.";
        private const string NeedleHint = "Arahkan mouse ke jarum lalu tahan klik, atau pilih dengan A/D lalu tahan Spasi.";
        private const string NextHint = "Spasi atau klik: lanjut";
        private const float BridgeFade = 2.5f;
        private const float DawnMenuAt = 2.2f;
        /// <summary>
        /// Babak tempat ritual dimulai saat scene dimuat berikutnya; 0 berarti dari awal dengan layar peringatan.
        /// Diisi oleh pilihan "Ulangi babak" supaya pemain tidak perlu mengulang malam dari awal.
        /// </summary>
        public static int PendingChapter { get; set; }
        [SerializeField] private RitualConfig config;
        private RitualRenderer pixels;
        private RitualAudio sound;
        private PixelUi ui;
        private FigmaHud hud;
        private RitualStageView stage;
        private RectTransform hudGroup, warning, pause, ending, dawnPanel, chapterCard, overlay;
        private CanvasGroup endingGroup, dawnGroup;
        private TMP_Text endingText, chapterTitle, chapterClock;
        private PixelButton flickerButton, endingReplay, dawnReplay, pauseReplay;
        private GameObject pendingSelection;
        private string shownState, notice, overlayFor, searchText;
        private float time, outSeconds = -1, dawnSeconds = -1, noticeUntil, selectAt, volume;
        private bool paused, loading, reducedFlicker, pointerActive, roomView;
        private int hoveredCandle = -1, hoveredSlot = -1, selectedNeedle = -1;
        public RitualFlow Flow { get; private set; }
        public bool IsPaused => paused;
        /// <summary>Kamar sedang dilihat (mencari kertas di rak); selain itu meja Charlie.</summary>
        public bool InRoom => roomView;
        /// <summary>Jarum yang sedang dipilih pemain, atau -1.</summary>
        public int SelectedNeedle => selectedNeedle;

        private void Awake()
        {
            if (config == null || !config.IsValid)
            {
                Debug.LogError("Konfigurasi ritual belum lengkap. Jalankan JeiLangkung/Siapkan Scene 2 ritual di Editor.");
                enabled = false;
                return;
            }
            Application.targetFrameRate = 60;
            reducedFlicker = PlayerPrefs.GetInt(OpeningController.FlickerKey, 0) == 1;
            volume = Mathf.Clamp01(PlayerPrefs.GetFloat(OpeningController.VolumeKey, .55f));
            Flow = new RitualFlow(config.Steps, config.Tuning, Environment.TickCount);
            pixels = new RitualRenderer();
            sound = new RitualAudio(gameObject, volume, config);
            BuildCanvas();
            sound.Start();
            int chapter = PendingChapter;
            PendingChapter = 0;
            if (chapter > 0 && Flow.StartAtChapter(chapter)) BridgeMusic.FadeOut(1);
            Refresh();
        }

        private void Update()
        {
            if (loading) return;
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (paused) Resume();
                else ShowPause();
            }
            Vector2 point = default;
            bool onScene = mouse != null && ToDesign(mouse.position.ReadValue(), out point);
            bool playing = Flow.Stage == RitualStage.Playing;
            hoveredCandle = !paused && playing && !roomView && Flow.Step.kind == RitualStepKind.LightCandles && onScene ? Unlit(RitualStageView.CandleAt(point)) : -1;
            hoveredSlot = !paused && roomView && Flow.CanSearch && onScene ? Shelf.At(point) : -1;
            float delta = paused ? 0 : Mathf.Min(Time.deltaTime, .1f), previousOut = outSeconds, previousLamp = Flow.LampAge;
            RitualInput input = RitualInput.None;
            if (!paused)
            {
                bool pressed = keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame);
                bool clicked = mouse != null && mouse.leftButton.wasPressedThisFrame && !ui.PointerOverButton(mouse.position.ReadValue());
                if (clicked && hoveredCandle >= 0) Flow.LightCandle(hoveredCandle);
                else if (clicked && hoveredSlot >= 0) Search(hoveredSlot);
                else if (pressed || clicked) Primary();
                if (keyboard != null && keyboard.digit1Key.wasPressedThisFrame) Choose(true);
                if (keyboard != null && keyboard.digit2Key.wasPressedThisFrame) Choose(false);
                if (keyboard != null && keyboard.downArrowKey.wasPressedThisFrame) ToRoom();
                if (keyboard != null && keyboard.upArrowKey.wasPressedThisFrame) ToTable();
                input = ReadInput(keyboard, mouse, onScene, point);
                Flow.Tick(delta, input);
                time += delta;
                if (outSeconds >= 0) outSeconds += delta;
                if (dawnSeconds >= 0) dawnSeconds += delta;
            }
            // Genggaman dan jarum butuh kedua tangan di meja: kamar ditinggalkan.
            if (roomView && !Flow.CanSearch) roomView = false;
            HandleEvents();
            PlayLampCues(previousLamp, Flow.LampAge);
            if (outSeconds >= 0) UpdateBadEnding(previousOut);
            if (dawnSeconds >= 0)
            {
                if (dawnSeconds >= DawnMenuAt && !dawnPanel.gameObject.activeSelf) ShowDawn();
                if (dawnPanel.gameObject.activeSelf) Reveal(dawnGroup, dawnSeconds - DawnMenuAt);
            }
            if (pendingSelection != null && Time.unscaledTime >= selectAt)
            {
                EventSystem.current.SetSelectedGameObject(pendingSelection);
                pendingSelection = null;
            }
            sound.UpdateLoops(Flow, delta);
            float steer = input.Steer;
            if (Flow.Grip != null && !float.IsNaN(input.Pointer) && Mathf.Abs(input.Pointer - Flow.Grip.Center) > .02f) steer = Mathf.Sign(input.Pointer - Flow.Grip.Center);
            var view = new RitualView
            {
                Paused = paused, HoveredCandle = -1, SelectedNeedle = selectedNeedle, Steer = steer,
                OutSeconds = outSeconds, ReducedFlicker = reducedFlicker
            };
            pixels.Render(Flow, time, delta, view);
            UpdateViews(delta, steer);
            Refresh();
        }

        /// <summary>Lilin yang belum menyala, atau -1.</summary>
        private int Unlit(int candle) => candle >= 0 && !Flow.IsLit(candle) ? candle : -1;

        /// <summary>Posisi pointer dalam satuan desain Figma di bidang adegan kiri atas.</summary>
        private bool ToDesign(Vector2 screen, out Vector2 point)
        {
            point = default;
            if (ui.Root == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(ui.Root, screen, null, out Vector2 local)) return false;
            point = new Vector2(local.x / FigmaHud.Scale, (1080 - local.y) / FigmaHud.Scale);
            return point.x >= 0 && point.y >= 0 && point.x < FigmaHud.SceneWidth && point.y < FigmaHud.SceneHeight;
        }

        /// <summary>
        /// Gambar Figma tampil saat ritual berjalan dan saat Subuh; gambar piksel penuh untuk peringatan, judul babak, jarum dari
        /// dekat, dan jumpscare.
        /// </summary>
        private void UpdateViews(float delta, float steer)
        {
            bool playing = Flow.Stage == RitualStage.Playing;
            bool card = playing && Flow.Step.kind == RitualStepKind.Chapter;
            bool pixel = Flow.Stage == RitualStage.Warning || outSeconds >= 0 || Flow.Needles != null || card;
            stage.SetVisible(!pixel && !roomView, !pixel && roomView);
            hudGroup.gameObject.SetActive(Flow.Stage != RitualStage.Warning && !card && outSeconds < 0 && dawnSeconds < DawnMenuAt);
            if (!pixel) stage.Update(Flow, time, delta, hoveredSlot, hoveredCandle, steer, reducedFlicker, RitualRenderer.LampLevel(Flow, reducedFlicker));
        }

        private void UpdateBadEnding(float previous)
        {
            float offset = Flow.Stage == RitualStage.Banished ? RitualRenderer.BanishPreroll : 0;
            if (offset > 0 && JumpscareTimeline.Crossed(previous, outSeconds, 0)) sound.Scratch();
            if (offset > 0 && JumpscareTimeline.Crossed(previous, outSeconds, offset)) sound.Play(RitualEvent.CandlesOut, Flow);
            PlayScareCues(previous - offset, outSeconds - offset);
            float shown = outSeconds - offset - JumpscareTimeline.MenuAt;
            if (shown >= 0 && !ending.gameObject.activeSelf) ShowBadEnding();
            if (ending.gameObject.activeSelf) Reveal(endingGroup, shown);
        }

        /// <summary>
        /// Genggaman: A/D atau panah menggeser dengan kecepatan tetap; mouse yang digerakkan mengambil alih sampai tombol arah ditekan lagi.
        /// Jarum: mouse memilih jarum yang ditunjuk, A/D atau panah berpindah jarum; klik kiri atau Spasi ditahan untuk mencabut.
        /// </summary>
        private RitualInput ReadInput(Keyboard keyboard, Mouse mouse, bool onScene, Vector2 design)
        {
            var input = RitualInput.None;
            float steer = 0;
            bool leftDown = false, rightDown = false;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) steer -= 1;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) steer += 1;
                leftDown = keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame;
                rightDown = keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;
            }
            if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > .25f) pointerActive = true;
            if (steer != 0) pointerActive = false;
            input.Steer = steer;
            if (Flow.Grip != null && pointerActive && onScene)
                input.Pointer = (design.x - RitualStageView.BarX) / RitualStageView.BarW;

            NeedleBoard board = Flow.Needles;
            if (board == null) { selectedNeedle = -1; return input; }
            Vector2 point = default;
            bool onPicture = mouse != null && ui.ToPicture(mouse.position.ReadValue(), out point);
            if (selectedNeedle < 0 || board.IsRemoved(selectedNeedle)) selectedNeedle = board.Next(selectedNeedle, 1);
            int hovered = onPicture ? NeedleUnderPointer(board, point) : -1;
            if (hovered >= 0 && pointerActive) selectedNeedle = hovered;
            if (leftDown) selectedNeedle = board.Next(selectedNeedle, -1);
            else if (rightDown) selectedNeedle = board.Next(selectedNeedle, 1);
            bool mouseHold = mouse != null && mouse.leftButton.isPressed && hovered >= 0 && hovered == selectedNeedle;
            bool keyHold = keyboard != null && keyboard.spaceKey.isPressed;
            input.Needle = selectedNeedle;
            input.Pulling = mouseHold || keyHold;
            return input;
        }

        private static int NeedleUnderPointer(NeedleBoard board, Vector2 point)
        {
            int best = -1;
            float bestDistance = 7;
            for (int i = 0; i < NeedleBoard.Count; i++)
            {
                if (board.IsRemoved(i)) continue;
                Vector2 head = RitualRenderer.NeedleHeadAtRest(i, out Vector2 entry);
                Vector2 along = head - entry;
                float t = Mathf.Clamp01(Vector2.Dot(point - entry, along) / along.sqrMagnitude);
                float distance = Vector2.Distance(point, entry + along * t);
                if (distance < bestDistance) { bestDistance = distance; best = i; }
            }
            return best;
        }

        /// <summary>Tindakan utama Spasi/klik sesuai langkah yang sedang berjalan.</summary>
        public void Primary()
        {
            if (paused || loading) return;
            if (Flow.Stage == RitualStage.Warning)
            {
                Flow.Advance();
                return;
            }
            if (Flow.Stage != RitualStage.Playing) return;
            switch (Flow.Step.kind)
            {
                case RitualStepKind.Chapter:
                    BridgeMusic.FadeOut(BridgeFade);
                    sound.FadeChapterMusic(BridgeFade);
                    Flow.Advance();
                    break;
                case RitualStepKind.Line:
                case RitualStepKind.Phone:
                case RitualStepKind.Write:
                case RitualStepKind.Notebook:
                    Flow.Advance();
                    break;
                case RitualStepKind.Clue:
                    // Kertas yang sudah dibaca disimpan dan ritual lanjut; selama belum ketemu, Spasi membawa ke kamar.
                    if (Flow.Phase == QuestionPhase.Answered)
                    {
                        Flow.Advance();
                        searchText = null;
                    }
                    else ToRoom();
                    break;
                case RitualStepKind.LightCandles:
                    roomView = false;
                    Flow.LightCandle();
                    break;
                case RitualStepKind.Question:
                    roomView = false;
                    if (Flow.Phase == QuestionPhase.Waiting) Flow.Ask();
                    else if (Flow.Phase == QuestionPhase.Answered) Flow.Advance();
                    break;
            }
        }

        /// <summary>Memeriksa mainan di rak kamar.</summary>
        public void Search(int slot)
        {
            if (paused || loading || !Flow.CanSearch) return;
            if (!Flow.Search(slot)) searchText = Shelf.Nothing(slot);
        }

        /// <summary>Panah bawah: turun melihat kamar dan rak mainan.</summary>
        public void ToRoom()
        {
            if (paused || loading || !Flow.CanSearch) return;
            roomView = true;
        }

        /// <summary>Panah atas: kembali ke meja Charlie.</summary>
        public void ToTable()
        {
            if (paused || loading) return;
            roomView = false;
        }

        /// <summary>Pilihan pada langkah Choice: 1 melanjutkan ritual, 2 mengusir entitas dengan kasar.</summary>
        public void Choose(bool accept)
        {
            if (paused || loading || Flow.Stage != RitualStage.Playing || Flow.Step.kind != RitualStepKind.Choice) return;
            Flow.Choose(accept);
        }

        private void HandleEvents()
        {
            foreach (RitualEvent value in Flow.Events)
            {
                sound.Play(value, Flow);
                switch (value)
                {
                    case RitualEvent.Slipped: Notice("Genggaman lepas. Lilin terbakar lebih cepat."); break;
                    case RitualEvent.CandlesOut: outSeconds = 0; break;
                    case RitualEvent.Banished: outSeconds = 0; break;
                    case RitualEvent.Completed: dawnSeconds = 0; roomView = false; break;
                    case RitualEvent.ClueFound: sound.Scratch(); break;
                    case RitualEvent.ChapterStarted: roomView = false; stage.Reset(); break;
                }
            }
            sound.Signs(Flow.NewSigns);
            foreach (RitualSign sign in Flow.NewSigns)
            {
                if (sign == RitualSign.PhoneBuzz) Notice("HP Raka bergetar.");
                else if (sign == RitualSign.DoorOpen) Notice("Engsel pintu berderit.");
                else if (sign == RitualSign.Knock) Notice("Tiga ketukan di pintu.");
                else if (sign == RitualSign.WindowShadow) Notice("Ada bayangan lewat di jendela.");
                // Teror di dinding kamar: pandangan dipaksa ke kamar supaya bayangan keempat terlihat.
                if ((sign == RitualSign.FourthShadow || sign == RitualSign.ShadowReach) && Flow.CanSearch) roomView = true;
            }
            Flow.ClearEvents();
        }

        private void Notice(string text)
        {
            notice = text;
            noticeUntil = time + 2.5f;
        }

        /// <summary>Kotak dialog, potret, dan panel pilihan Figma sesuai langkah.</summary>
        private void Refresh()
        {
            bool noticeActive = notice != null && time < noticeUntil;
            int removed = Flow.Needles?.Removed ?? -1;
            bool banishWriting = Flow.Stage == RitualStage.Banished && outSeconds < RitualRenderer.BanishPreroll;
            string state = $"{Flow.Stage}/{Flow.StepIndex}/{Flow.Phase}/{Flow.LitCount}/{removed}/{noticeActive}/{paused}/{Flow.PaperShown}/{Flow.Page}/{banishWriting}/{roomView}/{searchText}";
            if (state == shownState) return;
            shownState = state;
            bool playing = Flow.Stage == RitualStage.Playing;
            RitualStep step = Flow.Step;
            bool card = playing && step.kind == RitualStepKind.Chapter;
            warning.gameObject.SetActive(Flow.Stage == RitualStage.Warning);
            chapterCard.gameObject.SetActive(card);
            if (card)
            {
                chapterTitle.text = step.text;
                chapterClock.text = string.IsNullOrEmpty(step.speaker) ? "" : step.speaker + " WITA";
            }
            RefreshOverlay(playing ? step : default);
            string who = "", what = "", how = "";
            bool character = false;
            if (playing)
            {
                switch (step.kind)
                {
                    case RitualStepKind.Line:
                        who = step.speaker; what = step.text; how = NextHint; character = true;
                        break;
                    case RitualStepKind.Wait:
                        what = step.text;
                        break;
                    case RitualStepKind.LightCandles:
                        who = $"Lilin {Flow.LitCount}/{RitualFlow.CandleCount}"; what = step.text;
                        how = "Klik lilin di sudut papan, tombol Tekan, atau Spasi. Waktu berjalan sejak lilin pertama.";
                        break;
                    case RitualStepKind.Grip:
                        who = "Genggaman"; what = step.text; how = GripHint;
                        break;
                    case RitualStepKind.Needles:
                        who = $"Jarum {removed}/{NeedleBoard.Count}"; what = step.text; how = NeedleHint;
                        break;
                    case RitualStepKind.Question:
                        who = step.speaker; what = step.text; character = true;
                        how = Flow.Phase == QuestionPhase.Waiting ? $"Tekan Bicara, Spasi, atau klik: {step.speaker} bertanya" : "Pensil bergerak sendiri...";
                        if (Flow.Phase == QuestionPhase.Answered)
                        {
                            who = "Kertas"; character = false;
                            what = $"Pensil menunjuk {(step.answer == RitualAnswer.Ya ? "YA" : "TIDAK")}.";
                            how = NextHint;
                        }
                        break;
                    case RitualStepKind.Write:
                        who = "Kertas";
                        what = Flow.Phase == QuestionPhase.Answered ? $"Pensil menulis sendiri: {Flow.PaperText}" : "Pensil bergerak sendiri dan mulai menulis...";
                        how = Flow.Phase == QuestionPhase.Answered ? NextHint : "";
                        break;
                    case RitualStepKind.Phone:
                        who = "HP"; what = $"Pesan baru di grup {step.speaker}."; how = "Spasi atau klik: simpan HP";
                        break;
                    case RitualStepKind.Notebook:
                        who = "Buku"; what = $"Halaman {Flow.Page + 1} dari {Flow.PageCount}";
                        how = Flow.Page + 1 < Flow.PageCount ? "Spasi atau klik: halaman berikutnya" : "Spasi atau klik: tutup buku";
                        break;
                    case RitualStepKind.Choice:
                        who = step.speaker; what = step.text; character = true; how = "Tekan 1 atau 2, atau klik pilihan di kanan.";
                        break;
                    case RitualStepKind.Clue:
                        if (Flow.Phase == QuestionPhase.Answered)
                        {
                            who = "Kertas"; what = "Terselip di balik " + Shelf.Name(step.slot).ToLowerInvariant() + ".";
                            how = "Spasi atau klik: simpan kertas";
                        }
                        else
                        {
                            who = "Raka"; what = searchText ?? step.speaker;
                            how = roomView ? "Klik mainan di rak. Panah atas: kembali ke meja." : "Panah bawah atau tombol panah: lihat kamar";
                        }
                        break;
                }
                if (roomView && step.kind != RitualStepKind.Clue && searchText != null) { who = "Raka"; what = searchText; character = false; }
                if (noticeActive) how = notice;
            }
            else if (banishWriting)
            {
                who = "Kertas"; what = "Pensil menulis sendiri, makin cepat...";
            }
            float fear = RitualRenderer.Fear(Flow, RitualRenderer.LampLevel(Flow, reducedFlicker));
            hud.Say(who, what, how);
            hud.Face(who, character ? MoodFor(step, fear) : KosArt.Expression(fear));
            RefreshOptions(playing, step);
        }

        /// <summary>Ekspresi potret pembicara: dari rasa takut malam itu, dengan beberapa kalimat yang jelas marah atau senang.</summary>
        private static string MoodFor(RitualStep step, float fear)
        {
            string text = step.text ?? "";
            if (text.Contains("!") && fear > .3f) return "marah";
            if (text.Contains("NYALA") || text.Contains("Syukurlah")) return "senang";
            return KosArt.Expression(fear);
        }

        private void RefreshOptions(bool playing, RitualStep step)
        {
            (string, string, Action) pauseItem = ("Pause", "Jeda (Esc)", ShowPause);
            if (!playing)
            {
                hud.Options(pauseItem);
                return;
            }
            if (step.kind == RitualStepKind.Choice)
            {
                hud.Options(("Accept", "1 " + step.accept, () => Choose(true)), ("Refuse", "2 " + step.refuse, () => Choose(false)), pauseItem);
                return;
            }
            (string, string, Action) next = ("Next", "Lanjut", Primary);
            if (roomView) hud.Options(next, ("Table", "Ke meja", ToTable), pauseItem);
            else if (Flow.CanSearch) hud.Options(next, ("Room", "Lihat kamar", ToRoom), pauseItem);
            else hud.Options(next, pauseItem);
        }

        /// <summary>Layar HP, buku catatan, dan kertas petunjuk dibuat ulang setiap kali langkah atau halaman berganti.</summary>
        private void RefreshOverlay(RitualStep step)
        {
            bool phone = step.kind == RitualStepKind.Phone, book = step.kind == RitualStepKind.Notebook;
            bool paper = step.kind == RitualStepKind.Clue && Flow.Phase == QuestionPhase.Answered;
            string key = phone || book || paper ? $"{Flow.StepIndex}/{Flow.Page}/{paper}" : null;
            if (key == overlayFor) return;
            overlayFor = key;
            if (overlay != null) Destroy(overlay.gameObject);
            overlay = null;
            if (phone) BuildPhone(step);
            else if (book) BuildPaper(RitualFlow.NotebookPages(step.text)[Mathf.Clamp(Flow.Page, 0, Mathf.Max(0, Flow.PageCount - 1))]);
            else if (paper) BuildPaper(step.text);
            hudGroup.SetAsLastSibling();
        }

        /// <summary>Chat buatan sendiri tanpa merek: layar HP dengan baterai dan sinyal yang melemah.</summary>
        private void BuildPhone(RitualStep step)
        {
            overlay = PixelUi.Group("HP", ui.Root);
            FigmaHud.Box(overlay, 0, 0, FigmaHud.SceneWidth, FigmaHud.SceneHeight, new Color(0, 0, 0, .5f));
            FigmaHud.Box(overlay, 150, 8, 180, 286, new Color32(24, 24, 28, 255));
            FigmaHud.Box(overlay, 158, 22, 164, 262, new Color32(236, 236, 232, 255));
            FigmaHud.Box(overlay, 158, 22, 164, 30, new Color32(64, 66, 70, 255));
            hud.Text(overlay, step.speaker, 166, 22, 150, 30, 30, Color.white);
            hud.Text(overlay, $"{RitualRenderer.ClockText(Flow)}   Sinyal lemah   {Flow.Battery}%", 166, 54, 150, 14, 22, new Color32(90, 90, 90, 255));
            hud.Text(overlay, PixelUi.Chat(step.text), 166, 70, 150, 210, 26, new Color32(30, 30, 30, 255), TextAlignmentOptions.TopLeft);
        }

        /// <summary>Kertas lusuh atau halaman buku catatan di tengah adegan.</summary>
        private void BuildPaper(string text)
        {
            overlay = PixelUi.Group("Kertas", ui.Root);
            FigmaHud.Box(overlay, 0, 0, FigmaHud.SceneWidth, FigmaHud.SceneHeight, new Color(0, 0, 0, .55f));
            FigmaHud.Box(overlay, 84, 16, 310, 268, new Color32(92, 80, 60, 255));
            FigmaHud.Box(overlay, 88, 20, 302, 260, new Color32(222, 212, 186, 255));
            hud.Text(overlay, text, 100, 28, 278, 244, 36, new Color32(48, 40, 30, 255), TextAlignmentOptions.TopLeft);
        }

        private void PlayScareCues(float previous, float now)
        {
            if (JumpscareTimeline.Crossed(previous, now, JumpscareTimeline.EyesOpen)) sound.Breath();
            if (JumpscareTimeline.Crossed(previous, now, JumpscareTimeline.LungeStart)) sound.Scream(reducedFlicker);
            if (JumpscareTimeline.Crossed(previous, now, JumpscareTimeline.StaticStart)) sound.Static(reducedFlicker);
        }

        private void PlayLampCues(float previous, float now)
        {
            if (now < 0 || previous < 0 && now > .2f) return;
            const float start = RitualRenderer.LampDelay;
            if (JumpscareTimeline.Crossed(previous, now, start)) sound.LampFlick();
            if (!reducedFlicker && (JumpscareTimeline.Crossed(previous, now, start + .32f) || JumpscareTimeline.Crossed(previous, now, start + .62f))) sound.LampFlick();
            if (Flow.Lamp && JumpscareTimeline.Crossed(previous, now, start + RitualRenderer.LampFlicker)) sound.LightsOn();
        }

        private void ShowBadEnding()
        {
            ending.gameObject.SetActive(true);
            endingText.text = Flow.Stage == RitualStage.Banished ? config.BanishedText : config.CandlesOutText;
            endingReplay.SetCaption(ReplayCaption);
            endingGroup.alpha = 0;
            endingGroup.interactable = false;
            SelectLater(endingReplay.gameObject, JumpscareTimeline.MenuInputDelay);
        }

        private void ShowDawn()
        {
            dawnPanel.gameObject.SetActive(true);
            dawnGroup.alpha = 0;
            dawnGroup.interactable = false;
            SelectLater(dawnReplay.gameObject, JumpscareTimeline.MenuInputDelay);
        }

        private static void Reveal(CanvasGroup group, float shown)
        {
            group.alpha = Mathf.Clamp01(shown / .5f);
            if (!group.interactable && shown >= JumpscareTimeline.MenuInputDelay) group.interactable = true;
        }

        private void SelectLater(GameObject target, float delay = .35f)
        {
            pendingSelection = target;
            selectAt = Time.unscaledTime + delay;
        }

        public void ShowPause()
        {
            if (loading || paused || Flow.Ended || Flow.Stage == RitualStage.Warning) return;
            paused = true;
            sound.Pause(true);
            pauseReplay.SetCaption(ReplayCaption);
            pause.gameObject.SetActive(true);
            pause.SetAsLastSibling();
            EventSystem.current.SetSelectedGameObject(pause.GetComponentInChildren<PixelButton>().gameObject);
        }

        public void Resume()
        {
            if (!paused) return;
            paused = false;
            sound.Pause(false);
            pause.gameObject.SetActive(false);
            EventSystem.current.SetSelectedGameObject(null);
        }

        private void ToggleFlicker()
        {
            reducedFlicker = !reducedFlicker;
            PlayerPrefs.SetInt(OpeningController.FlickerKey, reducedFlicker ? 1 : 0);
            PlayerPrefs.Save();
            flickerButton.SetCaption(FlickerCaption);
        }

        private string FlickerCaption => reducedFlicker ? "Redup halus: aktif" : "Redup halus: nonaktif";
        private string ReplayCaption => Flow.ChapterNumber > 1 ? $"Ulangi babak {Flow.ChapterNumber + 1}" : "Main lagi";

        public void Replay()
        {
            PendingChapter = Flow.ChapterNumber > 1 ? Flow.ChapterNumber : 0;
            Load(SceneName);
        }

        public void NextNight()
        {
            PendingChapter = 0;
            Load(SceneName);
        }

        public void BackToMenu()
        {
            PendingChapter = 0;
            Load(OpeningController.MenuScene);
        }

        private void Load(string scene)
        {
            if (loading) return;
            loading = true;
            PlayerPrefs.Save();
            SceneManager.LoadScene(scene);
        }

        private void BuildCanvas()
        {
            ui = new PixelUi(config.PixelFont);
            ui.BuildStage(transform, pixels.Texture, "Meja ritual");
            RectTransform root = ui.Root;
            hudGroup = PixelUi.Group("HUD Figma", root);
            hud = new FigmaHud(ui, hudGroup);
            stage = new RitualStageView(hud, root, ToRoom, ToTable, Primary);
            hudGroup.SetAsLastSibling();

            warning = PixelUi.Group("Peringatan", root);
            ui.Text(warning, config.WarningTitle, 240, 650, 1440, 90, 68, PixelPalette.White);
            ui.Text(warning, config.ContentWarning, 240, 330, 1440, 300, 40, PixelPalette.White, TextAlignmentOptions.TopLeft);
            ui.Text(warning, NextHint, 240, 240, 1440, 50, 30, PixelPalette.Light);

            chapterCard = PixelUi.Group("Judul babak", root);
            chapterClock = ui.Text(chapterCard, "", 240, 640, 1440, 56, 40, PixelPalette.Light, TextAlignmentOptions.Center);
            chapterTitle = ui.Text(chapterCard, "", 240, 520, 1440, 110, 76, PixelPalette.White, TextAlignmentOptions.Center);
            ui.Text(chapterCard, NextHint, 240, 300, 1440, 50, 30, PixelPalette.Light, TextAlignmentOptions.Center);
            chapterCard.gameObject.SetActive(false);

            ending = PixelUi.Group("Akhir buruk", root);
            endingGroup = ending.gameObject.AddComponent<CanvasGroup>();
            endingText = ui.Text(ending, "", 240, 292, 1440, 90, 66, PixelPalette.White, TextAlignmentOptions.Center);
            endingReplay = ui.Button(ending, "Replay", "Main lagi", 690, 196, 540, 64, Replay);
            ui.Button(ending, "BackToMenu", "Kembali ke menu", 690, 116, 540, 64, BackToMenu);
            ending.gameObject.SetActive(false);

            dawnPanel = PixelUi.Group("Subuh", root);
            dawnGroup = dawnPanel.gameObject.AddComponent<CanvasGroup>();
            PixelUi.Box(dawnPanel, 0, 0, 1920, 190, new Color32(14, 14, 14, 255));
            ui.Text(dawnPanel, config.DawnText, 48, 96, 1100, 60, 52, PixelPalette.White);
            ui.Text(dawnPanel, config.NextNightText, 48, 40, 1100, 44, 30, PixelPalette.Light);
            dawnReplay = ui.Button(dawnPanel, "Replay", "Malam 2", 1160, 100, 340, 64, NextNight);
            ui.Button(dawnPanel, "BackToMenu", "Kembali ke menu", 1160, 24, 340, 64, BackToMenu);
            dawnPanel.gameObject.SetActive(false);

            pause = PixelUi.Group("Jeda", root);
            PixelUi.Box(pause, 0, 0, 1920, 1080, new Color(0, 0, 0, .6f));
            PixelUi.Box(pause, 556, 276, 808, 528, PixelPalette.Light);
            PixelUi.Box(pause, 560, 280, 800, 520, PixelPalette.Black);
            ui.Text(pause, "Jeda", 608, 700, 700, 72, 68, PixelPalette.White);
            ui.Button(pause, "Resume", "Lanjut", 608, 610, 704, 64, Resume);
            flickerButton = ui.Button(pause, "ReduceFlicker", FlickerCaption, 608, 530, 704, 64, ToggleFlicker);
            pauseReplay = ui.Button(pause, "PauseReplay", "Main ulang", 608, 450, 704, 64, Replay);
            ui.Button(pause, "PauseMenu", "Menu judul", 608, 370, 704, 64, BackToMenu);
            ui.Text(pause, "Esc: kembali bermain", 608, 300, 704, 40, 30, PixelPalette.Light);
            pause.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            pixels?.Dispose();
            sound?.Dispose();
        }
    }
}

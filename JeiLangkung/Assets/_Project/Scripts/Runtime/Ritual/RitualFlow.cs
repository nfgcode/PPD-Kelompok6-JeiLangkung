using System;
using System.Collections.Generic;

namespace JeiLangkung.Ritual
{
    /// <summary>
    /// Complete: ritual ditutup sampai Subuh (akhir pahit). CandlesOut: lilin terakhir padam. Banished: entitas diusir kasar
    /// dan ritual tidak ditutup (akhir TINGGAL).
    /// </summary>
    public enum RitualStage { Warning, Playing, Complete, CandlesOut, Banished }
    /// <summary>Tahap pertanyaan, juga dipakai untuk pensil yang menulis sendiri (Answering berarti sedang menulis).</summary>
    public enum QuestionPhase { Waiting, Answering, Answered }
    public enum RitualEvent
    {
        Advanced, CandleLit, CandleBurnedOut, GripStarted, Held, Slipped, Asked, Answered, Sign, Completed, CandlesOut,
        MusicCue, NeedlesStarted, NeedlePulled, NeedleScare, NeedlesCleared,
        ChapterStarted, LampOn, LampOff, PhoneOpened, WriteStarted, Written, PageTurned, Banished,
        /// <summary>Kertas petunjuk ditemukan di balik mainan.</summary>
        ClueFound,
        /// <summary>Mainan diperiksa, tetapi tidak ada apa-apa.</summary>
        SearchedNothing
    }

    /// <summary>Aturan Scene 2 sampai akhir malam; tidak bergantung pada UI, scene, atau waktu Unity.</summary>
    public sealed class RitualFlow
    {
        public const int CandleCount = 4;
        private readonly RitualStep[] steps;
        private readonly RitualTuning tuning;
        private readonly int seed;
        private readonly bool[] lit = new bool[CandleCount];
        private readonly int[] litOrder = new int[CandleCount];
        private readonly float[] signAge = new float[Enum.GetValues(typeof(RitualSign)).Length];
        private readonly List<RitualAnswer> answers = new List<RitualAnswer>();
        private readonly List<RitualEvent> events = new List<RitualEvent>();
        private readonly List<RitualSign> newSigns = new List<RitualSign>();
        private Random random;
        private int burning;
        private float answerElapsed, waitElapsed;

        public RitualStage Stage { get; private set; }
        public int StepIndex { get; private set; }
        public RitualStep Step => steps[Math.Min(StepIndex, steps.Length - 1)];
        public QuestionPhase Phase { get; private set; }
        public CandleTimer Candles { get; private set; }
        /// <summary>Genggaman yang sedang berlangsung, atau null.</summary>
        public GripBar Grip { get; private set; }
        /// <summary>Minigame cabut jarum yang sedang berlangsung, atau null.</summary>
        public NeedleBoard Needles { get; private set; }
        public int LitCount { get; private set; }
        public int Slips { get; private set; }
        /// <summary>Babak yang sedang berjalan, dihitung dari langkah Chapter (1 untuk babak pertama ritual); 0 sebelum babak apa pun.</summary>
        public int ChapterNumber { get; private set; }
        /// <summary>Jam cerita dari langkah Chapter terakhir, misalnya "23.47".</summary>
        public string Clock { get; private set; } = "";
        /// <summary>Lampu kamar menyala (listrik kembali).</summary>
        public bool Lamp { get; private set; }
        /// <summary>Detik sejak lampu terakhir berubah, atau -1 bila belum pernah berubah.</summary>
        public float LampAge { get; private set; }
        /// <summary>Lilin sudah ditiup; nyalanya hilang meskipun belum habis.</summary>
        public bool CandlesBlown { get; private set; }
        /// <summary>Tulisan pensil di kertas; tetap ada sampai tulisan berikutnya.</summary>
        public string PaperText { get; private set; } = "";
        /// <summary>Jumlah huruf tulisan pensil yang sudah tampak.</summary>
        public int PaperShown { get; private set; }
        /// <summary>Halaman buku catatan yang sedang dibaca.</summary>
        public int Page { get; private set; }
        public int PageCount { get; private set; }
        private readonly List<string> clues = new List<string>();
        /// <summary>Isi kertas petunjuk yang sudah ditemukan, urut sesuai ditemukan; bisa dibaca ulang.</summary>
        public IReadOnlyList<string> Clues => clues;
        /// <summary>Baterai HP Raka dalam persen; berkurang setiap kali HP dibuka.</summary>
        public int Battery { get; private set; }
        public IReadOnlyList<RitualAnswer> Answers => answers;
        public IReadOnlyList<RitualEvent> Events => events;
        /// <summary>Tanda horor yang muncul sejak ClearEvents terakhir, untuk suara dan keterangan teks.</summary>
        public IReadOnlyList<RitualSign> NewSigns => newSigns;
        public bool Ended => Stage == RitualStage.Complete || Stage == RitualStage.CandlesOut || Stage == RitualStage.Banished;
        /// <summary>Perjalanan pensil sejak pertanyaan diajukan sampai berhenti di jawaban, 0 sampai 1.</summary>
        public float PencilTravel => Phase == QuestionPhase.Answered ? 1 :
            Phase == QuestionPhase.Answering ? Math.Min(1, answerElapsed / tuning.answerSeconds) : 0;
        /// <summary>Jumlah langkah Chapter di naskah; dipakai untuk mengulang dari awal babak.</summary>
        public int ChapterCount { get; }

        public RitualFlow(RitualStep[] steps, RitualTuning tuning, int seed)
        {
            if (steps == null || steps.Length == 0) throw new ArgumentException("Naskah ritual kosong.", nameof(steps));
            this.steps = steps;
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            this.seed = seed;
            foreach (RitualStep step in steps) if (step.kind == RitualStepKind.Chapter) ChapterCount++;
            Reset();
        }

        public void Reset()
        {
            random = new Random(seed);
            Candles = new CandleTimer(CandleCount, tuning.secondsPerCandle);
            Stage = RitualStage.Warning;
            StepIndex = 0;
            Phase = QuestionPhase.Waiting;
            Grip = null;
            Needles = null;
            Slips = 0;
            ChapterNumber = 0;
            Clock = "";
            Lamp = false;
            LampAge = -1;
            PaperText = "";
            PaperShown = 0;
            Page = PageCount = 0;
            Battery = tuning.batteryStart;
            clues.Clear();
            answerElapsed = waitElapsed = 0;
            ClearCandles();
            for (int i = 0; i < signAge.Length; i++) signAge[i] = -1;
            answers.Clear();
            events.Clear();
            newSigns.Clear();
        }

        private void ClearCandles()
        {
            Array.Clear(lit, 0, lit.Length);
            LitCount = 0;
            burning = 0;
            CandlesBlown = false;
        }

        public void ClearEvents()
        {
            events.Clear();
            newSigns.Clear();
        }
        public bool IsLit(int candle) => lit[candle];
        /// <summary>Urutan menyala sebuah lilin, atau -1 bila belum dinyalakan.</summary>
        public int OrderOf(int candle) => Array.IndexOf(litOrder, candle, 0, LitCount);
        /// <summary>Detik sejak tanda horor muncul, atau -1 bila belum muncul.</summary>
        public float SignAge(RitualSign sign) => signAge[(int)sign];

        /// <summary>
        /// Mulai langsung dari awal babak ke-<paramref name="chapter"/> (1 = babak pertama) tanpa layar peringatan, misalnya
        /// saat pemain mengulang babak. Tanda, lampu, dan tulisan dari babak sebelumnya diterapkan seolah sudah lama terjadi.
        /// </summary>
        public bool StartAtChapter(int chapter)
        {
            int found = 0;
            for (int i = 0; i < steps.Length; i++)
            {
                RitualStep step = steps[i];
                if (step.kind == RitualStepKind.Chapter && ++found == chapter)
                {
                    Stage = RitualStage.Playing;
                    ChapterNumber = chapter - 1;
                    ClearEvents();
                    EnterStep(i);
                    return true;
                }
                // Keadaan yang terbawa ke babak berikutnya.
                if (step.kind == RitualStepKind.Sign) signAge[(int)step.sign] = 100;
                else if (step.kind == RitualStepKind.LampOn) { Lamp = true; LampAge = 100; }
                else if (step.kind == RitualStepKind.LampOff) { Lamp = false; LampAge = 100; }
                else if (step.kind == RitualStepKind.Write) { PaperText = step.text ?? ""; PaperShown = PaperText.Length; }
                else if (step.kind == RitualStepKind.Phone) Battery = Math.Max(1, Battery - tuning.batteryPerCheck);
                else if (step.kind == RitualStepKind.Clue) clues.Add(step.text ?? "");
            }
            Reset();
            return false;
        }

        public bool Advance()
        {
            if (Stage == RitualStage.Warning)
            {
                Stage = RitualStage.Playing;
                Raise(RitualEvent.Advanced);
                EnterStep(0);
                return true;
            }
            if (Stage != RitualStage.Playing) return false;
            switch (Step.kind)
            {
                case RitualStepKind.Line:
                case RitualStepKind.Chapter:
                case RitualStepKind.Phone:
                    break;
                case RitualStepKind.Question:
                case RitualStepKind.Write:
                    if (Phase != QuestionPhase.Answered) return false;
                    break;
                case RitualStepKind.Clue:
                    if (Phase != QuestionPhase.Answered) return false;
                    break;
                case RitualStepKind.Notebook:
                    if (Page + 1 < PageCount)
                    {
                        Page++;
                        Raise(RitualEvent.PageTurned);
                        return true;
                    }
                    break;
                default:
                    return false;
            }
            Raise(RitualEvent.Advanced);
            EnterStep(StepIndex + 1);
            return true;
        }

        /// <summary>Menyalakan lilin tertentu, atau lilin berikutnya bila index negatif.</summary>
        public bool LightCandle(int index = -1)
        {
            if (Stage != RitualStage.Playing || Step.kind != RitualStepKind.LightCandles) return false;
            if (index < 0) index = Array.IndexOf(lit, false);
            if (index < 0 || index >= CandleCount || lit[index]) return false;
            lit[index] = true;
            litOrder[LitCount++] = index;
            // Waktu mulai berjalan sejak lilin pertama, sesuai storytelling Scene 1.
            if (LitCount == 1) Candles.Start();
            Raise(RitualEvent.CandleLit);
            if (LitCount == CandleCount) EnterStep(StepIndex + 1);
            return true;
        }

        /// <summary>Pertanyaan diajukan; pensil lalu bergerak sendiri tanpa perlu input.</summary>
        public bool Ask()
        {
            if (Stage != RitualStage.Playing || Step.kind != RitualStepKind.Question || Phase != QuestionPhase.Waiting) return false;
            Phase = QuestionPhase.Answering;
            answerElapsed = 0;
            Raise(RitualEvent.Asked);
            return true;
        }

        /// <summary>
        /// Pilihan pemain pada langkah Choice. Menerima melanjutkan ritual; menolak berarti entitas diusir kasar,
        /// ritual tidak ditutup, dan pensil akan menulis TINGGAL.
        /// </summary>
        public bool Choose(bool accept)
        {
            if (Stage != RitualStage.Playing || Step.kind != RitualStepKind.Choice) return false;
            Raise(RitualEvent.Advanced);
            if (accept)
            {
                EnterStep(StepIndex + 1);
                return true;
            }
            Grip = null;
            Needles = null;
            Candles.Stop();
            PaperText = "TINGGAL";
            PaperShown = 0;
            Stage = RitualStage.Banished;
            Raise(RitualEvent.Banished);
            return true;
        }

        /// <summary>
        /// Mainan di rak boleh diperiksa saat ritual berjalan, kecuali ketika kedua tangan memegang boneka (genggaman, jarum),
        /// saat memilih, saat layar judul babak, atau saat HP dan buku catatan sedang dibaca.
        /// </summary>
        public bool CanSearch
        {
            get
            {
                if (Stage != RitualStage.Playing) return false;
                switch (Step.kind)
                {
                    case RitualStepKind.Chapter:
                    case RitualStepKind.Grip:
                    case RitualStepKind.Needles:
                    case RitualStepKind.Choice:
                    case RitualStepKind.Phone:
                    case RitualStepKind.Notebook:
                        return false;
                    default:
                        return true;
                }
            }
        }

        /// <summary>
        /// Memeriksa mainan di rak. Pada langkah Clue, mainan yang benar menyimpan kertas petunjuk: kertas ditemukan dan
        /// menunggu dibaca. Mengembalikan true hanya bila kertas ditemukan.
        /// </summary>
        public bool Search(int slot)
        {
            if (!CanSearch || slot < 0) return false;
            if (Step.kind == RitualStepKind.Clue && Phase != QuestionPhase.Answered && slot == Step.slot)
            {
                Phase = QuestionPhase.Answered;
                clues.Add(Step.text ?? "");
                Raise(RitualEvent.ClueFound);
                return true;
            }
            Raise(RitualEvent.SearchedNothing);
            return false;
        }

        public void Tick(float seconds, RitualInput input)
        {
            if (Stage == RitualStage.Warning || seconds <= 0) return;
            // Lampu dan tanda tetap menua setelah ritual selesai supaya kedip lampu Subuh tidak membeku di tengah.
            for (int i = 0; i < signAge.Length; i++) if (signAge[i] >= 0) signAge[i] += seconds;
            if (LampAge >= 0) LampAge += seconds;
            if (Stage != RitualStage.Playing) return;
            if (Candles.Tick(seconds) || Candles.Expired) { BurnOut(); return; }
            NoteBurnedCandles();
            switch (Step.kind)
            {
                case RitualStepKind.Question when Phase == QuestionPhase.Answering: TickAnswer(seconds); break;
                case RitualStepKind.Write when Phase == QuestionPhase.Answering: TickWrite(seconds); break;
                case RitualStepKind.Wait:
                    waitElapsed += seconds;
                    if (waitElapsed >= Step.seconds) EnterStep(StepIndex + 1);
                    break;
            }
            if (Grip != null) TickGrip(seconds, input);
            if (Needles != null) TickNeedles(seconds, input);
        }

        private void TickAnswer(float seconds)
        {
            answerElapsed += seconds;
            if (answerElapsed < tuning.answerSeconds) return;
            Phase = QuestionPhase.Answered;
            answers.Add(Step.answer);
            Raise(RitualEvent.Answered);
        }

        private void TickWrite(float seconds)
        {
            answerElapsed += seconds;
            PaperShown = Math.Min(PaperText.Length, (int)(answerElapsed / tuning.writeSecondsPerLetter));
            if (PaperShown < PaperText.Length) return;
            Phase = QuestionPhase.Answered;
            Raise(RitualEvent.Written);
        }

        private void TickGrip(float seconds, RitualInput input)
        {
            GripResult result = Grip.Tick(seconds, input.Steer, input.Pointer);
            if (result == GripResult.Held)
            {
                Grip = null;
                Raise(RitualEvent.Held);
                EnterStep(StepIndex + 1);
            }
            else if (result == GripResult.Slipped)
            {
                Slips++;
                Raise(RitualEvent.Slipped);
                if (Candles.Penalize(tuning.slipPenaltySeconds)) { BurnOut(); return; }
                NoteBurnedCandles();
                StartGrip();
            }
        }

        private void TickNeedles(float seconds, RitualInput input)
        {
            switch (Needles.Tick(seconds, input.Needle, input.Pulling))
            {
                case NeedleResult.Pulled: Raise(RitualEvent.NeedlePulled); break;
                case NeedleResult.Scare:
                    Raise(RitualEvent.NeedlePulled);
                    Raise(RitualEvent.NeedleScare);
                    break;
                case NeedleResult.Cleared:
                    Raise(RitualEvent.NeedlePulled);
                    Raise(RitualEvent.NeedlesCleared);
                    EnterStep(StepIndex + 1);
                    break;
            }
        }

        /// <summary>Langkah yang berjalan sendiri tanpa menunggu input.</summary>
        private static bool Instant(RitualStepKind kind) =>
            kind == RitualStepKind.Sign || kind == RitualStepKind.Music || kind == RitualStepKind.LampOn || kind == RitualStepKind.LampOff;

        private void EnterStep(int index)
        {
            while (index < steps.Length && Instant(steps[index].kind))
            {
                RitualStep instant = steps[index];
                switch (instant.kind)
                {
                    case RitualStepKind.Music: Raise(RitualEvent.MusicCue); break;
                    case RitualStepKind.LampOn:
                        Lamp = true;
                        LampAge = 0;
                        // Selama listrik ada, lilin tidak lagi menjadi batas waktu.
                        Candles.Stop();
                        Raise(RitualEvent.LampOn);
                        break;
                    case RitualStepKind.LampOff:
                        Lamp = false;
                        LampAge = 0;
                        Raise(RitualEvent.LampOff);
                        break;
                    default:
                        signAge[(int)instant.sign] = 0;
                        newSigns.Add(instant.sign);
                        if (instant.sign == RitualSign.BlowCandles)
                        {
                            CandlesBlown = true;
                            Candles.Stop();
                        }
                        Raise(RitualEvent.Sign);
                        break;
                }
                index++;
            }
            Grip = null;
            Needles = null;
            Phase = QuestionPhase.Waiting;
            answerElapsed = waitElapsed = 0;
            if (index >= steps.Length)
            {
                StepIndex = steps.Length - 1;
                Stage = RitualStage.Complete;
                Candles.Stop();
                Raise(RitualEvent.Completed);
                return;
            }
            StepIndex = index;
            switch (Step.kind)
            {
                case RitualStepKind.LightCandles when LitCount == CandleCount: EnterStep(index + 1); break;
                case RitualStepKind.Grip: StartGrip(); break;
                case RitualStepKind.Needles:
                    Needles = new NeedleBoard(tuning.needles, random);
                    Raise(RitualEvent.NeedlesStarted);
                    break;
                case RitualStepKind.Chapter: StartChapter(); break;
                case RitualStepKind.Phone:
                    Battery = Math.Max(1, Battery - tuning.batteryPerCheck);
                    Raise(RitualEvent.PhoneOpened);
                    break;
                case RitualStepKind.Write:
                    PaperText = Step.text ?? "";
                    PaperShown = 0;
                    Phase = PaperText.Length == 0 ? QuestionPhase.Answered : QuestionPhase.Answering;
                    Raise(RitualEvent.WriteStarted);
                    break;
                case RitualStepKind.Notebook:
                    Page = 0;
                    PageCount = Math.Max(1, NotebookPages(Step.text).Length);
                    break;
            }
        }

        /// <summary>Babak baru: lilin lama padam, empat lilin baru menunggu dinyalakan dengan lama per lilin babak ini.</summary>
        private void StartChapter()
        {
            ChapterNumber++;
            Clock = Step.speaker ?? "";
            float perCandle = Step.seconds > 0 ? Step.seconds : tuning.CandleSeconds(ChapterNumber);
            Candles = new CandleTimer(CandleCount, perCandle);
            ClearCandles();
            Raise(RitualEvent.ChapterStarted);
        }

        /// <summary>Halaman buku catatan: teks dipisah baris yang hanya berisi ---.</summary>
        public static string[] NotebookPages(string text)
        {
            if (string.IsNullOrEmpty(text)) return new[] { "" };
            string[] pages = text.Replace("\r", "").Split(new[] { "\n---\n" }, StringSplitOptions.None);
            for (int i = 0; i < pages.Length; i++) pages[i] = pages[i].Trim('\n');
            return pages;
        }

        private void StartGrip()
        {
            Grip = new GripBar(tuning.grip, Step.agitation, random);
            Raise(RitualEvent.GripStarted);
        }

        private void NoteBurnedCandles()
        {
            while (burning < Candles.Burning) { burning++; Raise(RitualEvent.CandleBurnedOut); }
        }

        private void BurnOut()
        {
            Grip = null;
            Needles = null;
            Stage = RitualStage.CandlesOut;
            Raise(RitualEvent.CandlesOut);
        }

        private void Raise(RitualEvent value) => events.Add(value);
    }
}

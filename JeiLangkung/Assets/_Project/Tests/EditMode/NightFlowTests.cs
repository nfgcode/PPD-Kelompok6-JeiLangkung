using System;
using System.Linq;
using JeiLangkung.Pixel;
using JeiLangkung.Ritual;
using NUnit.Framework;
using UnityEngine;

namespace JeiLangkung.Tests
{
    /// <summary>Aturan malam yang panjang: babak, lampu harapan palsu, tulisan pensil, buku catatan, pilihan, dan ulangi babak.</summary>
    public sealed class NightFlowTests
    {
        private const float Frame = 1 / 60f;

        private static RitualTuning Tuning() => new RitualTuning { secondsPerCandle = 50, slipPenaltySeconds = 12 };

        private static RitualStep[] Night() => new[]
        {
            RitualStep.Chapter("21.24", "Babak 2", 40),
            RitualStep.LightCandles("Nyalakan lilin."),
            RitualStep.LampOn(),
            RitualStep.Sign(RitualSign.BlowCandles),
            RitualStep.Line("Dimas", "Nyala!"),
            RitualStep.LampOff(),
            RitualStep.Wait(1, "Gelap total."),
            RitualStep.Chapter("23.47", "Babak 3", 20),
            RitualStep.LightCandles("Lilin cadangan."),
            RitualStep.Write("BELUM"),
            RitualStep.Sign(RitualSign.FourthShadow),
            RitualStep.Notebook("Halaman satu\n---\nHalaman dua"),
            RitualStep.Chapter("04.12", "Babak 4", 30),
            RitualStep.LightCandles("Lilin terakhir."),
            RitualStep.Choice("Dimas", "Lempar saja?", "Tetap pegang", "Lempar"),
            RitualStep.Line("Ayu", "Pulang tak diantar.")
        };

        private static void LightAll(RitualFlow flow)
        {
            for (int i = 0; i < RitualFlow.CandleCount; i++) flow.LightCandle(i);
        }

        private static void Tick(RitualFlow flow, float seconds)
        {
            for (float t = 0; t < seconds; t += Frame) flow.Tick(Frame, RitualInput.None);
        }

        /// <summary>Pemain teladan untuk naskah bawaan: menjawab, menjaga genggaman, mencabut jarum, menerima pilihan ritual.</summary>
        private static void Play(RitualFlow flow, Func<bool> until, float limit = 900)
        {
            for (float t = 0; t < limit && !until() && !flow.Ended; t += Frame)
            {
                switch (flow.Step.kind)
                {
                    case RitualStepKind.Chapter:
                    case RitualStepKind.Line:
                    case RitualStepKind.Phone:
                    case RitualStepKind.Notebook:
                        flow.Advance();
                        break;
                    case RitualStepKind.LightCandles: flow.LightCandle(); break;
                    case RitualStepKind.Question:
                        if (flow.Phase == QuestionPhase.Waiting) flow.Ask();
                        else if (flow.Phase == QuestionPhase.Answered) flow.Advance();
                        break;
                    case RitualStepKind.Write when flow.Phase == QuestionPhase.Answered: flow.Advance(); break;
                    case RitualStepKind.Choice: flow.Choose(true); break;
                    case RitualStepKind.Clue:
                        if (flow.Phase == QuestionPhase.Answered) flow.Advance();
                        else flow.Search(flow.Step.slot);
                        break;
                }
                RitualInput input = RitualInput.None;
                if (flow.Grip != null)
                {
                    float gap = flow.Grip.Marker - flow.Grip.Center;
                    input = RitualInput.Steering(Math.Abs(gap) < .03f ? 0 : Math.Sign(gap));
                }
                else if (flow.Needles != null) input = RitualInput.Pull(flow.Needles.Next(-1, 1));
                flow.Tick(Frame, input);
            }
        }

        [Test]
        public void ChapterStartsFreshCandlesWithItsOwnDuration()
        {
            var flow = new RitualFlow(Night(), Tuning(), 3);
            flow.Advance();
            Assert.That(flow.Step.kind, Is.EqualTo(RitualStepKind.Chapter));
            Assert.That(flow.ChapterNumber, Is.EqualTo(1));
            Assert.That(flow.Clock, Is.EqualTo("21.24"));
            Assert.That(flow.Candles.SecondsPerCandle, Is.EqualTo(40));
            Tick(flow, 2);
            Assert.That(flow.Candles.Elapsed, Is.Zero, "Waktu belum berjalan di layar judul babak.");
            flow.Advance();
            LightAll(flow);
            Tick(flow, 1);
            Play(flow, () => flow.ChapterNumber == 2);
            Assert.That(flow.Clock, Is.EqualTo("23.47"));
            Assert.That(flow.LitCount, Is.Zero, "Babak baru memakai empat lilin baru.");
            Assert.That(flow.Candles.Running, Is.False);
            Assert.That(flow.Candles.Elapsed, Is.Zero);
            Assert.That(flow.Candles.SecondsPerCandle, Is.EqualTo(20));
        }

        [Test]
        public void FalseHopeLampStopsCandlesThenGoesDarkAgain()
        {
            var flow = new RitualFlow(Night(), Tuning(), 3);
            flow.Advance();
            flow.Advance();
            LightAll(flow);
            Assert.That(flow.Lamp, Is.True, "Lampu menyala setelah lilin dinyalakan.");
            Assert.That(flow.Candles.Running, Is.False, "Selama listrik ada, lilin bukan batas waktu.");
            Assert.That(flow.CandlesBlown, Is.True);
            Assert.That(flow.NewSigns, Does.Contain(RitualSign.BlowCandles));
            Assert.That(RitualRenderer.LampLevel(flow, false), Is.Zero, "Lampu masih gelap sesaat sebelum berkedip.");
            Tick(flow, RitualRenderer.LampDelay + RitualRenderer.LampFlicker + .1f);
            Assert.That(RitualRenderer.LampLevel(flow, false), Is.EqualTo(1));
            flow.ClearEvents();
            flow.Advance();
            Assert.That(flow.Lamp, Is.False, "Lampu padam lagi.");
            Assert.That(flow.Events, Does.Contain(RitualEvent.LampOff));
            Assert.That(RitualRenderer.LampLevel(flow, false), Is.EqualTo(1), "Lampu tetap menyala sesaat sebelum padam.");
            Assert.That(flow.Step.kind, Is.EqualTo(RitualStepKind.Wait));
            Assert.That(flow.Advance(), Is.False, "Jeda hening tidak bisa dilewati.");
            Tick(flow, 2);
            Assert.That(flow.Step.kind, Is.EqualTo(RitualStepKind.Chapter), "Jeda selesai sendiri.");
            Assert.That(RitualRenderer.LampLevel(flow, false), Is.Zero);
        }

        [Test]
        public void PencilWritesByItselfThenWaitsAndTheTextStays()
        {
            var flow = new RitualFlow(Night(), Tuning(), 3);
            flow.StartAtChapter(2);
            flow.Advance();
            LightAll(flow);
            Assert.That(flow.Step.kind, Is.EqualTo(RitualStepKind.Write));
            Assert.That(flow.PaperShown, Is.Zero);
            Assert.That(flow.Advance(), Is.False, "Tulisan belum selesai.");
            Tick(flow, Tuning().writeSecondsPerLetter * 2.5f);
            Assert.That(flow.PaperShown, Is.EqualTo(2), "Huruf muncul sendiri tanpa input.");
            Tick(flow, Tuning().writeSecondsPerLetter * 4);
            Assert.That(flow.Phase, Is.EqualTo(QuestionPhase.Answered));
            Assert.That(flow.PaperShown, Is.EqualTo(5));
            Assert.That(flow.Advance(), Is.True);
            Assert.That(flow.PaperText, Is.EqualTo("BELUM"), "Tulisan tetap di kertas setelah lanjut.");
            Assert.That(flow.SignAge(RitualSign.FourthShadow), Is.Zero);
        }

        [Test]
        public void NotebookTurnsEveryPageBeforeContinuing()
        {
            var flow = new RitualFlow(Night(), Tuning(), 3);
            flow.StartAtChapter(2);
            Play(flow, () => flow.Step.kind == RitualStepKind.Notebook);
            Assert.That(flow.PageCount, Is.EqualTo(2));
            Assert.That(RitualFlow.NotebookPages(flow.Step.text), Is.EqualTo(new[] { "Halaman satu", "Halaman dua" }));
            flow.Advance();
            Assert.That(flow.Page, Is.EqualTo(1));
            Assert.That(flow.Step.kind, Is.EqualTo(RitualStepKind.Notebook));
            flow.Advance();
            Assert.That(flow.Step.kind, Is.EqualTo(RitualStepKind.Chapter));
        }

        [Test]
        public void RefusingTheChoiceBanishesAndWritesTinggal()
        {
            var flow = new RitualFlow(Night(), Tuning(), 3);
            flow.StartAtChapter(3);
            flow.Advance();
            LightAll(flow);
            Assert.That(flow.Step.kind, Is.EqualTo(RitualStepKind.Choice));
            Assert.That(flow.Advance(), Is.False, "Pilihan harus dipilih, bukan dilewati.");
            flow.ClearEvents();
            Assert.That(flow.Choose(false), Is.True);
            Assert.That(flow.Stage, Is.EqualTo(RitualStage.Banished));
            Assert.That(flow.Ended, Is.True);
            Assert.That(flow.PaperText, Is.EqualTo("TINGGAL"));
            Assert.That(flow.Candles.Running, Is.False);
            Assert.That(flow.Events.Count(e => e == RitualEvent.Banished), Is.EqualTo(1));
            Assert.That(flow.Choose(true), Is.False, "Tidak ada pilihan lagi setelah akhir.");
        }

        [Test]
        public void AcceptingTheChoiceContinuesTheRitual()
        {
            var flow = new RitualFlow(Night(), Tuning(), 3);
            flow.StartAtChapter(3);
            flow.Advance();
            LightAll(flow);
            Assert.That(flow.Choose(true), Is.True);
            Assert.That(flow.Stage, Is.EqualTo(RitualStage.Playing));
            Assert.That(flow.Step.kind, Is.EqualTo(RitualStepKind.Line));
            flow.Advance();
            Assert.That(flow.Stage, Is.EqualTo(RitualStage.Complete));
        }

        [Test]
        public void StartAtChapterCarriesEarlierStateAndSkipsTheWarning()
        {
            var flow = new RitualFlow(Night(), Tuning(), 3);
            Assert.That(flow.StartAtChapter(3), Is.True);
            Assert.That(flow.Stage, Is.EqualTo(RitualStage.Playing));
            Assert.That(flow.ChapterNumber, Is.EqualTo(3));
            Assert.That(flow.Step.text, Is.EqualTo("Babak 4"));
            Assert.That(flow.Lamp, Is.False, "Lampu padam sejak akhir Babak 2.");
            Assert.That(flow.SignAge(RitualSign.FourthShadow), Is.GreaterThan(0), "Bayangan keempat dari Babak 3 tetap ada.");
            Assert.That(flow.PaperText, Is.EqualTo("BELUM"));
            Assert.That(flow.Events, Does.Contain(RitualEvent.ChapterStarted));
            Assert.That(flow.StartAtChapter(9), Is.False, "Babak yang tidak ada kembali ke awal.");
            Assert.That(flow.Stage, Is.EqualTo(RitualStage.Warning));
        }

        /// <summary>Naskah bawaan dapat dimainkan sampai Subuh, dan Si Penunggu selalu menjawab YA.</summary>
        [Test]
        public void DefaultNightIsPlayableToDawn()
        {
            RitualStep[] steps = RitualConfig.DefaultSteps();
            var flow = new RitualFlow(steps, new RitualTuning(), 11);
            Assert.That(flow.ChapterCount, Is.EqualTo(3), "Babak 2, 3, dan 4.");
            flow.Advance();
            Play(flow, () => flow.Ended);
            Assert.That(flow.Stage, Is.EqualTo(RitualStage.Complete), "Malam selesai sampai Subuh, bukan lilin padam.");
            Assert.That(flow.Lamp, Is.True, "Listrik kembali saat Subuh.");
            Assert.That(flow.Answers.Count, Is.GreaterThanOrEqualTo(7));
            Assert.That(flow.Answers.All(a => a == RitualAnswer.Ya), Is.True, "Si Penunggu selalu menjawab YA.");
            Assert.That(flow.SignAge(RitualSign.PencilYa), Is.GreaterThanOrEqualTo(0), "Pensil bergerak sendiri ke YA di akhir.");
            Assert.That(steps.Count(s => s.kind == RitualStepKind.Choice), Is.EqualTo(1));
            Assert.That(flow.Battery, Is.LessThan(new RitualTuning().batteryStart), "Baterai HP berkurang setiap dibuka.");
            Assert.That(flow.Clues.Count, Is.EqualTo(steps.Count(s => s.kind == RitualStepKind.Clue)), "Semua kertas petunjuk ditemukan.");
        }

        /// <summary>Bayangan keempat menggelapkan dinding di antara bayangan boneka dan bayangan Dimas.</summary>
        [Test]
        public void FourthShadowDarkensTheWall()
        {
            RitualStep[] Script(bool haunted) => haunted
                ? new[] { RitualStep.LightCandles("Lilin."), RitualStep.Sign(RitualSign.FourthShadow), RitualStep.Line("Ayu", "Itu siapa?") }
                : new[] { RitualStep.LightCandles("Lilin."), RitualStep.Line("Ayu", "Itu siapa?") };
            int Count(bool haunted)
            {
                var flow = new RitualFlow(Script(haunted), Tuning(), 3);
                flow.Advance();
                LightAll(flow);
                flow.Tick(4, RitualInput.None);
                var renderer = new RitualRenderer();
                try
                {
                    var view = RitualView.Default;
                    view.ReducedFlicker = true;
                    renderer.Render(flow, 1, Frame, view);
                    int dark = 0;
                    for (int y = 20; y < 90; y++)
                        for (int x = 288; x < 326; x++)
                            if (renderer.Pixels[y * RitualRenderer.Width + x].Equals(PixelPalette.Black)) dark++;
                    return dark;
                }
                finally
                {
                    renderer.Dispose();
                }
            }
            Assert.That(Count(true), Is.GreaterThan(Count(false) + 150));
        }

        /// <summary>Bayangan benda jatuh di dinding pada posisi yang diperbesar dari titik cahaya, bukan di benda itu sendiri.</summary>
        [Test]
        public void WallShadowIsProjectedAwayFromTheLight()
        {
            var occluder = new float[KosArt.Width * KosArt.Height];
            var shadow = new float[occluder.Length];
            for (int y = 60; y < 70; y++)
                for (int x = 200; x < 210; x++) occluder[y * KosArt.Width + x] = 1;
            var origin = new Vector2(240, 110);
            KosArt.CastShadows(occluder, null, shadow, origin, 1.5f, .9f);
            float At(int x, int y) => shadow[y * KosArt.Width + x];
            Assert.That(At(205, 65), Is.EqualTo(1), "Benda sendiri tidak terkena bayangannya.");
            // Titik (205, 65) diproyeksikan menjauhi cahaya: 240 + (205 - 240) * 1,5 = 187,5 dan 110 + (65 - 110) * 1,5 = 42,5.
            Assert.That(At(187, 42), Is.LessThan(.2f), "Bayangan di dinding, menjauhi cahaya dan lebih besar.");
            Assert.That(At(300, 42), Is.EqualTo(1), "Dinding lain tetap terang.");
            Assert.That(At(187, 150), Is.EqualTo(1), "Meja tidak menerima bayangan dinding.");
        }

        [Test]
        public void ClockMovesThroughTheNight()
        {
            var flow = new RitualFlow(Night(), Tuning(), 3);
            flow.StartAtChapter(3);
            Assert.That(RitualRenderer.ClockText(flow), Is.EqualTo("04.12"));
            flow.Advance();
            LightAll(flow);
            Tick(flow, 60);
            Assert.That(RitualRenderer.ClockText(flow), Is.EqualTo("04.27"), "Satu menit permainan menjadi lima belas menit cerita.");
        }

        [Test]
        public void LilinBabak_TigaPuluhDetikLaluBerkurangLimaDetikTiapBabak()
        {
            // Arrange: naskah dan angka bawaan game.
            var tuning = new RitualTuning();
            var expected = new[] { 30f, 25f, 20f };

            for (int chapter = 1; chapter <= expected.Length; chapter++)
            {
                // Act
                var flow = new RitualFlow(RitualConfig.DefaultSteps(), tuning, 3);
                Assert.That(flow.StartAtChapter(chapter), Is.True);

                // Assert
                Assert.That(tuning.CandleSeconds(chapter), Is.EqualTo(expected[chapter - 1]), $"Aturan lilin babak ke-{chapter}.");
                Assert.That(flow.Candles.Total, Is.EqualTo(expected[chapter - 1] * RitualFlow.CandleCount).Within(.001f),
                    $"Empat lilin babak ke-{chapter} masing-masing {expected[chapter - 1]} detik.");
            }
            Assert.That(tuning.CandleSeconds(20), Is.EqualTo(RitualTuning.MinSecondsPerCandle), "Lilin tidak pernah kurang dari batas bawah.");
        }
    }
}

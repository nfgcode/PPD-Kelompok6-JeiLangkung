using System;
using System.Linq;
using JeiLangkung.Pixel;
using JeiLangkung.Ritual;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace JeiLangkung.Tests
{
    public sealed class RitualRulesTests
    {
        private const float Frame = 1 / 60f;

        private static RitualStep[] Script() => new[]
        {
            RitualStep.Line("Ayu", "Nyalakan lilinnya."),
            RitualStep.LightCandles("Nyalakan keempat lilin."),
            RitualStep.Question("Ayu", "Kamu ada di sini?", RitualAnswer.Ya),
            RitualStep.Music(),
            RitualStep.Sign(RitualSign.FlameLean),
            RitualStep.Line("Dimas", "Apinya miring."),
            RitualStep.Grip("Boneka meronta.", .5f),
            RitualStep.Needles("Cabut jarumnya."),
            RitualStep.Line("Ayu", "Pulang tak diantar.")
        };

        private static RitualTuning Tuning() => new RitualTuning { secondsPerCandle = 50, slipPenaltySeconds = 12 };

        /// <summary>Pemain yang memperhatikan: menekan arah kepala boneka sampai genggaman berada di bawahnya.</summary>
        private static float Attentive(GripBar grip) => Math.Abs(grip.Marker - grip.Center) < .03f ? 0 : Math.Sign(grip.Marker - grip.Center);

        /// <summary>Pemain yang memakai mouse dan menunjuk kepala boneka, sedikit terlambat.</summary>
        private static float Late(GripBar grip, ref float pointer, float seconds)
        {
            pointer += (grip.Marker - pointer) * Math.Min(1, seconds * 6);
            return pointer;
        }

        private static GripResult Play(GripBar grip, Func<GripBar, float> steer, float limit, out float seconds)
        {
            for (seconds = 0; seconds < limit; seconds += Frame)
            {
                GripResult result = grip.Tick(Frame, steer(grip));
                if (result != GripResult.None) return result;
            }
            return GripResult.None;
        }

        /// <summary>Masukan pemain teladan untuk langkah yang sedang berjalan.</summary>
        private static RitualInput Bot(RitualFlow flow)
        {
            if (flow.Grip != null) return RitualInput.Steering(Attentive(flow.Grip));
            if (flow.Needles != null) return RitualInput.Pull(flow.Needles.Next(-1, 1));
            return RitualInput.None;
        }

        private static void Run(RitualFlow flow, Func<bool> until, float limit = 60)
        {
            for (float t = 0; t < limit && !until() && !flow.Ended; t += Frame) flow.Tick(Frame, Bot(flow));
        }

        private static RitualFlow FlowAt(RitualStepKind kind)
        {
            var flow = new RitualFlow(Script(), Tuning(), 3);
            flow.Advance();
            flow.Advance();
            for (int i = 0; i < RitualFlow.CandleCount; i++) flow.LightCandle(i);
            for (int guard = 0; guard < 20 && flow.Step.kind != kind && !flow.Ended; guard++)
            {
                if (flow.Step.kind == RitualStepKind.Question)
                {
                    flow.Ask();
                    Run(flow, () => flow.Phase == QuestionPhase.Answered);
                    flow.Advance();
                }
                else if (flow.Step.kind == RitualStepKind.Line) flow.Advance();
                else
                {
                    int index = flow.StepIndex;
                    Run(flow, () => flow.StepIndex != index);
                }
            }
            Assert.That(flow.Step.kind, Is.EqualTo(kind));
            return flow;
        }

        [Test]
        public void CandlesBurnInOrderAndExpireOnce()
        {
            var timer = new CandleTimer(4, 10);
            Assert.That(timer.Tick(5), Is.False);
            Assert.That(timer.Elapsed, Is.Zero, "Lilin belum berjalan sebelum dinyalakan.");
            timer.Start();
            timer.Tick(15);
            Assert.That(timer.Burning, Is.EqualTo(1));
            Assert.That(timer.Wax(0), Is.Zero);
            Assert.That(timer.Wax(1), Is.EqualTo(.5f).Within(.001f));
            Assert.That(timer.Wax(2), Is.EqualTo(1));
            Assert.That(timer.Tick(24), Is.False);
            Assert.That(timer.Tick(2), Is.True);
            Assert.That(timer.Tick(1), Is.False, "Habis hanya dilaporkan sekali.");
            Assert.That(timer.Remaining, Is.Zero);
            Assert.That(timer.Running, Is.False);
        }

        /// <summary>Genggaman harus mudah: pemain yang memperhatikan selalu berhasil, rata-rata dalam beberapa detik.</summary>
        [TestCase(.3f)]
        [TestCase(.5f)]
        [TestCase(.8f)]
        public void AttentivePlayerHoldsTheDoll(float agitation)
        {
            var times = new float[20];
            for (int seed = 1; seed <= times.Length; seed++)
            {
                var grip = new GripBar(new GripTuning(), agitation, new Random(seed));
                GripResult result = Play(grip, Attentive, 20, out times[seed - 1]);
                Assert.That(result, Is.EqualTo(GripResult.Held), $"Seed {seed}: berhenti di {grip.Progress:0.00} setelah {times[seed - 1]:0.0} detik.");
            }
            Array.Sort(times);
            TestContext.Out.WriteLine($"Agitasi {agitation}: tercepat {times[0]:0.0} s, median {times[10]:0.0} s, terlama {times[19]:0.0} s");
            Assert.That(times[10], Is.LessThanOrEqualTo(8), "Median genggaman terlalu lama.");
        }

        [Test]
        public void MousePlayerWithReactionDelayHoldsTheDoll()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var grip = new GripBar(new GripTuning(), .5f, new Random(seed));
                float pointer = .5f;
                GripResult result = GripResult.None;
                for (float t = 0; t < 20 && result == GripResult.None; t += Frame)
                    result = grip.Tick(Frame, 0, Late(grip, ref pointer, Frame));
                Assert.That(result, Is.EqualTo(GripResult.Held), $"Seed {seed}");
            }
        }

        [Test]
        public void IgnoredGripSlips()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var grip = new GripBar(new GripTuning(), .5f, new Random(seed));
                Assert.That(Play(grip, _ => 0, 25, out _), Is.EqualTo(GripResult.Slipped), $"Seed {seed}");
            }
        }

        [Test]
        public void GripWarnsBeforeTheDollMoves()
        {
            var grip = new GripBar(new GripTuning(), .5f, new Random(2));
            while (!grip.Warning) grip.Tick(Frame, 0);
            float marker = grip.Marker;
            Assert.That(Math.Abs(grip.Target - grip.Center), Is.GreaterThan(grip.ZoneSize / 2), "Tujuan rontaan berada di luar genggaman.");
            for (float t = Frame; t < new GripTuning().warnSeconds - .05f; t += Frame) grip.Tick(Frame, 0);
            Assert.That(grip.Marker, Is.EqualTo(marker), "Boneka belum bergerak selama tanda arah tampil.");
        }

        [Test]
        public void GripHasNoInertiaAndFollowsThePointer()
        {
            var grip = new GripBar(new GripTuning(), .5f, new Random(1));
            grip.Tick(.1f, 1);
            float moved = grip.Center;
            grip.Tick(.1f, 0);
            Assert.That(grip.Center, Is.EqualTo(moved), "Genggaman berhenti saat tombol dilepas, tanpa meluncur.");
            for (int i = 0; i < 60; i++) grip.Tick(Frame, 0, 0f);
            Assert.That(grip.ZoneLeft, Is.EqualTo(0).Within(.001f), "Mouse di ujung kiri membawa genggaman ke tepi kiri bar.");
        }

        [Test]
        public void GripIsReproducibleWithSeed()
        {
            Play(new GripBar(new GripTuning(), .6f, new Random(9)), Attentive, 20, out float first);
            Play(new GripBar(new GripTuning(), .6f, new Random(9)), Attentive, 20, out float second);
            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void GripZoneStaysOnTrack()
        {
            var pattern = new Random(4);
            for (int seed = 1; seed <= 10; seed++)
            {
                var grip = new GripBar(new GripTuning(), .5f, new Random(seed));
                float steer = 0;
                for (int i = 0; i < 3000 && !grip.Finished; i++)
                {
                    if (i % 20 == 0) steer = pattern.Next(3) - 1;
                    grip.Tick(Frame, steer);
                    Assert.That(grip.ZoneLeft, Is.InRange(-.0001f, 1 - grip.ZoneSize + .0001f), $"Seed {seed}, frame {i}");
                    Assert.That(grip.Marker, Is.InRange(0f, 1f));
                    Assert.That(grip.Progress, Is.InRange(0f, 1f));
                }
            }
        }

        [Test]
        public void NeedleNeedsHoldingAndSinksBackWhenReleased()
        {
            var board = new NeedleBoard(new NeedleTuning(), new Random(1));
            for (float t = 0; t < .5f; t += Frame) board.Tick(Frame, 4, true);
            float half = board.Pull(4);
            Assert.That(half, Is.InRange(.4f, .7f));
            Assert.That(board.Removed, Is.Zero);
            for (float t = 0; t < .5f; t += Frame) board.Tick(Frame, 4, false);
            Assert.That(board.Pull(4), Is.LessThan(half), "Jarum yang dilepas masuk kembali.");
            Assert.That(board.Tick(Frame, 4, false), Is.EqualTo(NeedleResult.None));
        }

        [Test]
        public void AllTenNeedlesClearWithExactlyOneLightScare()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var tuning = new NeedleTuning();
                var board = new NeedleBoard(tuning, new Random(seed));
                Assert.That(board.ScareTurn, Is.InRange(tuning.scareEarliest, tuning.scareLatest));
                int scares = 0;
                NeedleResult last = NeedleResult.None;
                for (float t = 0; t < 40 && !board.Cleared; t += Frame)
                {
                    NeedleResult result = board.Tick(Frame, board.Next(-1, 1), true);
                    if (result == NeedleResult.Scare)
                    {
                        scares++;
                        Assert.That(board.Removed, Is.EqualTo(board.ScareTurn));
                        Assert.That(board.ScareAge, Is.Zero.Within(.001f));
                    }
                    if (board.ScareAge > 0) Assert.That(board.Active, Is.EqualTo(-1), "Jarum tidak bisa dicabut selama jumpscare ringan.");
                    if (result != NeedleResult.None) last = result;
                }
                Assert.That(board.Cleared, Is.True, $"Seed {seed}");
                Assert.That(scares, Is.EqualTo(1), $"Seed {seed}");
                Assert.That(last, Is.EqualTo(NeedleResult.Cleared));
                Assert.That(board.Next(0, 1), Is.EqualTo(-1));
            }
        }

        [Test]
        public void NeedleSelectionCyclesOverRemainingNeedles()
        {
            var board = new NeedleBoard(new NeedleTuning(), new Random(1));
            Assert.That(board.Next(-1, 1), Is.Zero);
            Assert.That(board.Next(0, -1), Is.EqualTo(NeedleBoard.Count - 1));
            for (float t = 0; t < 1.2f; t += Frame) board.Tick(Frame, 1, true);
            Assert.That(board.IsRemoved(1), Is.True);
            Assert.That(board.Next(0, 1), Is.EqualTo(2), "Jarum yang sudah tercabut dilewati.");
        }

        [Test]
        public void CandlesMustAllBeLitAndTimeStartsAtTheFirst()
        {
            var flow = new RitualFlow(Script(), Tuning(), 3);
            Assert.That(flow.Stage, Is.EqualTo(RitualStage.Warning));
            Assert.That(flow.LightCandle(), Is.False);
            flow.Advance();
            Assert.That(flow.LightCandle(), Is.False, "Lilin hanya dinyalakan pada langkahnya.");
            flow.Advance();
            Assert.That(flow.Candles.Running, Is.False);
            Assert.That(flow.LightCandle(2), Is.True);
            Assert.That(flow.Candles.Running, Is.True);
            Assert.That(flow.LightCandle(2), Is.False);
            flow.Tick(1, RitualInput.None);
            Assert.That(flow.Candles.Elapsed, Is.EqualTo(1).Within(.001f));
            flow.LightCandle();
            flow.LightCandle();
            Assert.That(flow.Step.kind, Is.EqualTo(RitualStepKind.LightCandles));
            flow.LightCandle();
            Assert.That(flow.Step.kind, Is.EqualTo(RitualStepKind.Question));
            Assert.That(flow.OrderOf(2), Is.Zero);
            Assert.That(flow.OrderOf(0), Is.EqualTo(1));
        }

        [Test]
        public void QuestionMovesThePencilByItselfThenMusicAndSignsFollow()
        {
            RitualFlow flow = FlowAt(RitualStepKind.Question);
            Assert.That(flow.Advance(), Is.False, "Pertanyaan harus diajukan dulu.");
            Assert.That(flow.Ask(), Is.True);
            Assert.That(flow.Ask(), Is.False, "Pertanyaan tidak boleh terulang saat pensil bergerak.");
            flow.Tick(Tuning().answerSeconds / 2, RitualInput.None);
            Assert.That(flow.PencilTravel, Is.EqualTo(.5f).Within(.01f), "Pensil bergerak tanpa input pemain.");
            flow.Tick(Tuning().answerSeconds, RitualInput.None);
            Assert.That(flow.Phase, Is.EqualTo(QuestionPhase.Answered));
            Assert.That(flow.Answers, Is.EqualTo(new[] { RitualAnswer.Ya }));
            flow.ClearEvents();
            Assert.That(flow.Advance(), Is.True);
            Assert.That(flow.Events.Count(e => e == RitualEvent.MusicCue), Is.EqualTo(1), "Gamelan mulai setelah Jelangkung menjawab.");
            Assert.That(flow.SignAge(RitualSign.FlameLean), Is.Zero);
            Assert.That(flow.Step.speaker, Is.EqualTo("Dimas"));
        }

        [Test]
        public void SlipBurnsCandleFasterAndRestartsGrip()
        {
            RitualFlow flow = FlowAt(RitualStepKind.Grip);
            float before = flow.Candles.Elapsed;
            for (float t = 0; t < 30 && flow.Slips == 0; t += Frame) flow.Tick(Frame, RitualInput.None);
            Assert.That(flow.Slips, Is.EqualTo(1));
            Assert.That(flow.Candles.Elapsed - before, Is.GreaterThan(12));
            Assert.That(flow.Grip, Is.Not.Null);
            Assert.That(flow.Grip.Progress, Is.EqualTo(new GripTuning().startProgress));
            Assert.That(flow.Events.Count(e => e == RitualEvent.Slipped), Is.EqualTo(1));
        }

        [Test]
        public void ClearingTheNeedlesLeadsToTheGoodEnding()
        {
            RitualFlow flow = FlowAt(RitualStepKind.Needles);
            Assert.That(flow.Needles, Is.Not.Null);
            flow.ClearEvents();
            Run(flow, () => flow.Needles == null);
            Assert.That(flow.Events.Count(e => e == RitualEvent.NeedlePulled), Is.EqualTo(NeedleBoard.Count));
            Assert.That(flow.Events.Count(e => e == RitualEvent.NeedleScare), Is.EqualTo(1));
            Assert.That(flow.Events.Count(e => e == RitualEvent.NeedlesCleared), Is.EqualTo(1));
            Assert.That(flow.Step.kind, Is.EqualTo(RitualStepKind.Line));
            flow.Advance();
            Assert.That(flow.Stage, Is.EqualTo(RitualStage.Complete));
            Assert.That(flow.Candles.Running, Is.False);
            float elapsed = flow.Candles.Elapsed;
            flow.Tick(5, RitualInput.Pull(0));
            Assert.That(flow.Candles.Elapsed, Is.EqualTo(elapsed));
            Assert.That(flow.Advance(), Is.False);
        }

        [Test]
        public void CandlesRunningOutDuringNeedlesIsGameOver()
        {
            RitualFlow flow = FlowAt(RitualStepKind.Needles);
            flow.Candles.Penalize(flow.Candles.Total);
            flow.Tick(Frame, RitualInput.Pull(0));
            Assert.That(flow.Stage, Is.EqualTo(RitualStage.CandlesOut));
            Assert.That(flow.Needles, Is.Null);
        }

        [Test]
        public void LastCandleOutEndsOnceAndRejectsInput()
        {
            RitualFlow flow = FlowAt(RitualStepKind.Grip);
            flow.ClearEvents();
            flow.Tick(500, RitualInput.Steering(1));
            Assert.That(flow.Stage, Is.EqualTo(RitualStage.CandlesOut));
            Assert.That(flow.Grip, Is.Null);
            Assert.That(flow.Events.Count(e => e == RitualEvent.CandlesOut), Is.EqualTo(1));
            flow.ClearEvents();
            flow.Tick(1, RitualInput.None);
            Assert.That(flow.Events, Is.Empty);
            Assert.That(flow.Advance() || flow.Ask() || flow.LightCandle(), Is.False);
        }

        [Test]
        public void ResetStartsAFreshSession()
        {
            RitualFlow flow = FlowAt(RitualStepKind.Grip);
            flow.Tick(30, RitualInput.None);
            flow.Reset();
            Assert.That(flow.Stage, Is.EqualTo(RitualStage.Warning));
            Assert.That(flow.LitCount, Is.Zero);
            Assert.That(flow.Slips, Is.Zero);
            Assert.That(flow.Candles.Elapsed, Is.Zero);
            Assert.That(flow.IsLit(0), Is.False);
            Assert.That(flow.SignAge(RitualSign.FlameLean), Is.EqualTo(-1));
            Assert.That(flow.Needles, Is.Null);
        }

        [Test]
        public void PixelFontMeasuresWordsOnPaper()
        {
            Assert.That(PixelFont.Measure("YA", 2), Is.EqualTo(22));
            Assert.That(PixelFont.Measure("TIDAK", 2), Is.EqualTo(58));
            Assert.That(PixelFont.Measure(""), Is.Zero);
        }

        [Test]
        public void LampFlickersThenStaysOn()
        {
            Assert.That(RitualRenderer.LampLevel(0, false), Is.Zero);
            Assert.That(RitualRenderer.LampLevel(RitualRenderer.LampDelay + .2f, false), Is.Zero, "Lampu sempat padam lagi saat berkedip.");
            Assert.That(RitualRenderer.LampLevel(RitualRenderer.LampDelay + RitualRenderer.LampFlicker, false), Is.EqualTo(1));
            float previous = 0;
            for (float t = 0; t < 3; t += Frame)
            {
                float level = RitualRenderer.LampLevel(t, true);
                Assert.That(level, Is.GreaterThanOrEqualTo(previous), "Redup halus: lampu menyala perlahan tanpa kedip.");
                previous = level;
            }
        }

        /// <summary>Piksel hitam di area kamar, tanpa strip atas dan panel dialog bawah.</summary>
        private static int DarkRoomPixels(RitualRenderer renderer)
        {
            int count = 0;
            for (int i = RitualRenderer.StripHeight * RitualRenderer.Width; i < RitualRenderer.PanelTop * RitualRenderer.Width; i++)
                if (renderer.Pixels[i].Equals(PixelPalette.Black)) count++;
            return count;
        }

        /// <summary>Meja ritual, layar jarum, dan kamar yang kembali terang tetap hanya memakai abu-abu, api kuning, dan mata merah.</summary>
        [Test]
        public void OnlyFlameAndEyesCarryColour()
        {
            var flow = new RitualFlow(Script(), Tuning(), 3);
            var renderer = new RitualRenderer();
            var greys = new[] { PixelPalette.Black, PixelPalette.Dark, PixelPalette.Light, PixelPalette.White };
            void AssertColours(string moment, bool expectColour)
            {
                Color32[] coloured = renderer.Pixels.Where(p => !greys.Contains(p)).Distinct().ToArray();
                if (expectColour) Assert.That(coloured, Is.Not.Empty, moment + ": api lilin atau mata harus tampil.");
                Assert.That(coloured.All(p => p.r > 200 && p.b < 180), Is.True, moment + ": warna di luar abu-abu hanya boleh api kuning atau mata merah.");
            }
            try
            {
                renderer.Render(flow, 0, Frame, RitualView.Default);
                Assert.That(renderer.Pixels.All(p => p.Equals(PixelPalette.Black)), Is.True, "Layar peringatan gelap penuh.");
                flow.Advance();
                flow.Advance();
                for (int i = 0; i < RitualFlow.CandleCount; i++) flow.LightCandle(i);
                renderer.Render(flow, 1, Frame, RitualView.Default);
                AssertColours("Meja ritual", true);

                flow = FlowAt(RitualStepKind.Needles);
                RitualView view = RitualView.Default;
                view.SelectedNeedle = 0;
                renderer.Render(flow, 2, Frame, view);
                Assert.That(renderer.Pixels.Count(p => p.Equals(PixelPalette.White)), Is.GreaterThan(30), "Jarum dan boneka terlihat dari dekat.");
                AssertColours("Cabut jarum", false);
                while (flow.Needles != null && flow.Needles.ScareAge < 0)
                {
                    flow.Tick(Frame, RitualInput.Pull(flow.Needles.Next(-1, 1)));
                    renderer.Render(flow, 3, Frame, view);
                }
                AssertColours("Jumpscare ringan", true);

                Run(flow, () => flow.Needles == null);
                flow.Advance();
                Assert.That(flow.Stage, Is.EqualTo(RitualStage.Complete));
                view = RitualView.Default;
                renderer.Render(flow, 4, Frame, view);
                int darkBefore = DarkRoomPixels(renderer);

                var lit = new RitualFlow(new[]
                {
                    RitualStep.Line("Ayu", "Nyalakan lilinnya."),
                    RitualStep.LightCandles("Nyalakan keempat lilin."),
                    RitualStep.LampOn(),
                    RitualStep.Line("Dimas", "Nyala!")
                }, Tuning(), 3);
                lit.Advance();
                lit.Advance();
                for (int i = 0; i < RitualFlow.CandleCount; i++) lit.LightCandle(i);
                lit.Tick(5, RitualInput.None);
                renderer.Render(lit, 5, Frame, view);
                AssertColours("Lampu menyala", true);
                Assert.That(DarkRoomPixels(renderer), Is.LessThan(darkBefore / 2), "Kamar jauh lebih terang setelah lampu menyala.");
            }
            finally
            {
                renderer.Dispose();
            }
        }
    }
}

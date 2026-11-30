using System.Linq;
using JeiLangkung.Pixel;
using JeiLangkung.Ritual;
using NUnit.Framework;
using UnityEngine;

namespace JeiLangkung.Tests
{
    public sealed class JumpscareTests
    {
        private static readonly Color32[] Allowed = { PixelPalette.Black, PixelPalette.Dark, PixelPalette.Light, PixelPalette.White, PixelPalette.EyeRed };
        private RitualRenderer renderer;
        private RitualFlow flow;

        [SetUp]
        public void Setup()
        {
            var steps = new[] { RitualStep.LightCandles("Nyalakan keempat lilin."), RitualStep.Line("Ayu", "Tunggu.") };
            flow = new RitualFlow(steps, new RitualTuning { secondsPerCandle = 50, slipPenaltySeconds = 12 }, 3);
            flow.Advance();
            for (int i = 0; i < RitualFlow.CandleCount; i++) flow.LightCandle(i);
            flow.Candles.Penalize(flow.Candles.Total);
            flow.Tick(.01f, RitualInput.None);
            Assert.That(flow.Stage, Is.EqualTo(RitualStage.CandlesOut));
            renderer = new RitualRenderer();
        }

        [TearDown]
        public void Cleanup() => renderer.Dispose();

        private Color32[] Frame(float seconds, bool reduced = false)
        {
            RitualView view = RitualView.Default;
            view.OutSeconds = seconds;
            view.ReducedFlicker = reduced;
            renderer.Render(flow, 10, 0, view);
            return (Color32[])renderer.Pixels.Clone();
        }

        private static float Covered(Color32[] pixels) => pixels.Count(p => !p.Equals(PixelPalette.Black)) / (float)pixels.Length;
        private static float Brightness(Color32[] pixels) => (float)pixels.Average(p => p.r);
        private static bool Same(Color32[] a, Color32[] b) => a.SequenceEqual(b);

        private static int RedOnSide(Color32[] pixels, bool left)
        {
            int count = 0;
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i].Equals(PixelPalette.EyeRed) && (i % RitualRenderer.Width < RitualRenderer.Width / 2) == left) count++;
            return count;
        }

        [Test]
        public void TimelineLeavesDarkBeforeAndTimeAfter()
        {
            Assert.That(JumpscareTimeline.EyesOpen, Is.GreaterThan(0), "Ada gelap total sebelum mata menyala.");
            Assert.That(JumpscareTimeline.LungeStart, Is.GreaterThan(JumpscareTimeline.EyesOpen));
            Assert.That(JumpscareTimeline.Impact, Is.GreaterThan(JumpscareTimeline.LungeStart));
            Assert.That(JumpscareTimeline.StaticStart, Is.GreaterThan(JumpscareTimeline.Impact));
            Assert.That(JumpscareTimeline.MenuAt, Is.GreaterThan(JumpscareTimeline.StaticStart));
            Assert.That(JumpscareTimeline.MenuInputDelay, Is.GreaterThan(0), "Klik panik saat kejutan tidak langsung memilih tombol.");
            Assert.That(JumpscareTimeline.Crossed(.8f, .95f, .9f), Is.True);
            Assert.That(JumpscareTimeline.Crossed(.9f, 1f, .9f), Is.False, "Tanda hanya terlewati sekali.");
            Assert.That(JumpscareTimeline.Crossed(-1, 0, .9f), Is.False);
        }

        [Test]
        public void OnlyGreysAndEyeRedThroughoutTheScare()
        {
            float[] moments = { 1f, 1.2f, 1.45f, 1.58f, 1.62f, 1.9f, 2.4f, 2.7f, 2.9f, 3.1f, 3.6f, 6f };
            foreach (bool reduced in new[] { false, true })
                foreach (float seconds in moments)
                {
                    Color32[] other = Frame(seconds, reduced).Where(p => !Allowed.Contains(p)).Distinct().ToArray();
                    Assert.That(other, Is.Empty, $"Detik {seconds}, redup halus {reduced}: hanya abu-abu dan merah mata.");
                }
        }

        [Test]
        public void FaceRushesFromTheDollToFillTheScreen()
        {
            Color32[] far = Frame(JumpscareTimeline.EyesOpen + .1f);
            Color32[] full = Frame(JumpscareTimeline.Impact + .3f);
            Assert.That(Covered(far), Is.LessThan(.05f), "Saat mata baru menyala, boneka masih kecil di tempatnya.");
            Assert.That(RedOnSide(far, true) + RedOnSide(far, false), Is.GreaterThan(0), "Mata merah terlihat di gelap.");
            Assert.That(Covered(full), Is.GreaterThan(.45f), "Wajah boneka memenuhi layar setelah menerjang.");
            Assert.That(RedOnSide(full, true), Is.GreaterThan(20), "Mata kiri besar menyala.");
            Assert.That(RedOnSide(full, false), Is.GreaterThan(20), "Mata kanan besar menyala.");
        }

        [Test]
        public void ScareAndEndingScreenAreAnimated()
        {
            float hold = JumpscareTimeline.Impact + .2f;
            Assert.That(Same(Frame(hold), Frame(hold + .1f)), Is.False, "Wajah bergerak selama kejutan.");
            Assert.That(Same(Frame(hold + .1f), Frame(hold + .2f)), Is.False);
            float after = JumpscareTimeline.MenuAt + 1;
            Assert.That(Same(Frame(after), Frame(after + .8f)), Is.False, "Layar akhir tidak diam.");
        }

        [Test]
        public void SameMomentAlwaysDrawsSameFrame()
        {
            Color32[] first = Frame(1.85f);
            Frame(3.7f);
            Assert.That(Same(first, Frame(1.85f)), Is.True, "Frame hanya ditentukan oleh waktu, sehingga pratinjau dapat diulang.");
        }

        [Test]
        public void ReducedFlickerDropsFlashAndNoise()
        {
            float flash = JumpscareTimeline.Impact + .02f;
            Assert.That(Brightness(Frame(flash)), Is.GreaterThan(Brightness(Frame(flash, true)) + 25), "Mode normal punya kilatan terang saat wajah tiba.");
            Color32[] quiet = Frame(JumpscareTimeline.StaticStart + .05f, true);
            Assert.That(quiet.All(p => p.Equals(PixelPalette.Black) || p.Equals(PixelPalette.EyeRed)), Is.True, "Redup halus mengganti derau statis dengan gelap.");
            Color32[] noisy = Frame(JumpscareTimeline.StaticStart + .05f);
            Assert.That(Covered(noisy), Is.GreaterThan(.3f), "Mode normal menampilkan derau statis.");
        }

        [Test]
        public void EndingScreenLeavesRoomForTextAndButtons()
        {
            Color32[] pixels = Frame(JumpscareTimeline.MenuAt + 1);
            Assert.That(RedOnSide(pixels, true) + RedOnSide(pixels, false), Is.GreaterThan(0), "Mata boneka masih mengawasi di layar akhir.");
            for (int y = 162; y < RitualRenderer.Height; y++)
                for (int x = 0; x < RitualRenderer.Width; x++)
                    Assert.That(pixels[y * RitualRenderer.Width + x], Is.EqualTo(PixelPalette.Black), $"Bawah layar akhir kosong untuk teks dan tombol (x {x}, y {y}).");
        }
    }
}

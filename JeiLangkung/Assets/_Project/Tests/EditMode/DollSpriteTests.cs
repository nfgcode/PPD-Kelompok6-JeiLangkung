using System.Linq;
using JeiLangkung.Pixel;
using JeiLangkung.Ritual;
using NUnit.Framework;
using UnityEngine;

namespace JeiLangkung.Tests
{
    /// <summary>Boneka bayi tiga tahap dari gambar tim: gambar termuat, tahap mengikuti babak, dan mata jatuh di dalam boneka.</summary>
    public sealed class DollSpriteTests
    {
        private static RitualTuning Tuning() => new RitualTuning { secondsPerCandle = 50, slipPenaltySeconds = 12 };

        private static RitualFlow NightAtChapter(int chapter)
        {
            var flow = new RitualFlow(RitualConfig.DefaultSteps(), Tuning(), 3);
            Assert.That(flow.StartAtChapter(chapter), Is.True, $"Naskah bawaan punya babak ke-{chapter}.");
            return flow;
        }

        [Test]
        public void SetiapTahap_TermuatDenganLatarTransparan([Values(1, 2, 3)] int stage)
        {
            DollSprite doll = DollSprite.Get(stage);

            Assert.That(doll.Stage, Is.EqualTo(stage));
            Assert.That(doll.Sample(2, 2, 0), Is.LessThan(0), "Sudut gambar transparan.");
            Assert.That(doll.Sample(DollSprite.Face.x, DollSprite.Face.y, 0), Is.GreaterThanOrEqualTo(0), "Titik wajah berada di dalam boneka.");
            for (int level = 0; level < 4; level++)
            {
                Assert.That(doll.Sample(doll.LeftEye.x, doll.LeftEye.y, level), Is.GreaterThanOrEqualTo(0), $"Mata kiri di dalam boneka, tingkat {level}.");
                Assert.That(doll.Sample(doll.RightEye.x, doll.RightEye.y, level), Is.GreaterThanOrEqualTo(0), $"Mata kanan di dalam boneka, tingkat {level}.");
            }
        }

        [Test]
        public void TigaTahap_BerbedaSatuSamaLain()
        {
            float Mean(int stage)
            {
                DollSprite doll = DollSprite.Get(stage);
                float sum = 0;
                int count = 0;
                for (int y = 0; y < DollSprite.Size; y += 4)
                    for (int x = 0; x < DollSprite.Size; x += 4)
                    {
                        float v = doll.Sample(x, y, 0);
                        if (v < 0) continue;
                        sum += v;
                        count++;
                    }
                return sum / count;
            }

            Assert.That(Mean(1), Is.GreaterThan(Mean(2) + .05f), "Boneka utuh lebih terang daripada boneka retak bertambal.");
            Assert.That(Mean(2), Is.Not.EqualTo(Mean(3)).Within(.001f), "Tahap 2 dan 3 memakai gambar berbeda.");
        }

        [Test]
        public void TahapBoneka_NaikMengikutiBabak()
        {
            Assert.That(RitualRenderer.DollStage(NightAtChapter(1)), Is.EqualTo(1), "Awal Babak 2: boneka utuh.");
            Assert.That(RitualRenderer.DollStage(NightAtChapter(2)), Is.EqualTo(2), "Babak 3: boneka retak bertambal.");
            Assert.That(RitualRenderer.DollStage(NightAtChapter(3)), Is.EqualTo(3), "Babak 4: boneka tengkorak.");
        }

        [Test]
        public void TahapBoneka_BerubahSetelahBonekaTersentak()
        {
            var steps = new[] { RitualStep.Chapter("21.24", "Babak 2", 40), RitualStep.Sign(RitualSign.DollStare), RitualStep.Line("Ayu", "Tunggu.") };
            var flow = new RitualFlow(steps, Tuning(), 3);
            Assert.That(flow.StartAtChapter(1), Is.True);
            Assert.That(RitualRenderer.DollStage(flow), Is.EqualTo(1), "Sebelum tanda, boneka masih utuh.");

            for (int i = 0; i < 600 && flow.SignAge(RitualSign.DollStare) < .5f; i++)
            {
                if (flow.SignAge(RitualSign.DollStare) < 0) flow.Advance();
                flow.Tick(1 / 60f, RitualInput.None);
            }

            Assert.That(flow.SignAge(RitualSign.DollStare), Is.GreaterThanOrEqualTo(.5f), "Tanda boneka tersentak sudah muncul.");
            Assert.That(RitualRenderer.DollStage(flow), Is.EqualTo(2), "Setelah tersentak, boneka menjadi retak bertambal.");
        }

        [Test]
        public void MejaRitual_MenggambarBonekaDiAtasMeja()
        {
            var flow = new RitualFlow(new[] { RitualStep.LightCandles("Nyalakan lilin."), RitualStep.Line("Ayu", "Tunggu.") }, Tuning(), 3);
            flow.Advance();
            for (int i = 0; i < RitualFlow.CandleCount; i++) flow.LightCandle(i);
            var renderer = new RitualRenderer();
            try
            {
                renderer.Render(flow, 1, 1 / 60f, RitualView.Default);
                Vector2 face = RitualRenderer.FaceAtRest;
                int lit = 0;
                for (int y = (int)face.y - 12; y <= (int)face.y + 12; y++)
                    for (int x = (int)face.x - 12; x <= (int)face.x + 12; x++)
                        if (!renderer.Pixels[y * RitualRenderer.Width + x].Equals(PixelPalette.Black)) lit++;

                Assert.That(lit, Is.GreaterThan(300), "Wajah boneka terlihat diterangi lilin di belakang kertas.");
                Assert.That(renderer.Pixels.Any(p => p.Equals(PixelPalette.EyeRed)), Is.False, "Mata tidak merah sebelum entitas menjawab.");
            }
            finally
            {
                renderer.Dispose();
            }
        }
    }
}

using System.Linq;
using JeiLangkung.Figma;
using JeiLangkung.Ritual;
using NUnit.Framework;
using UnityEngine;

namespace JeiLangkung.Tests
{
    /// <summary>Tampilan Figma: gambar tersedia, rak bisa diperiksa, kertas petunjuk, dan gerak pensil Charlie Charlie.</summary>
    public sealed class FigmaStageTests
    {
        private const float Frame = 1 / 60f;
        private static RitualTuning Tuning() => new RitualTuning { secondsPerCandle = 50, slipPenaltySeconds = 12 };

        [TestCase("kamar-rak")] [TestCase("kamar-belajar")] [TestCase("meja-latar")] [TestCase("meja-papan")] [TestCase("meja-kertas")]
        [TestCase("pensil")] [TestCase("lilin-kecil")] [TestCase("lilin-kecil-mati")] [TestCase("lilin-besar-badan")] [TestCase("tombol-bicara")]
        [TestCase("tombol-panah")] [TestCase("dinding-bata")] [TestCase("jendela-luar")] [TestCase("bayangan-keempat")]
        public void GambarFigma_Termuat(string name)
        {
            Texture2D texture = FigmaArt.Load(name);

            Assert.That(texture.width, Is.GreaterThan(8));
            Assert.That(texture.height, Is.GreaterThan(8));
        }

        [Test]
        public void PotretSetiapTokoh_EnamEkspresi()
        {
            foreach (string who in new[] { "raka", "ayu", "dimas" })
                foreach (string mood in new[] { "biasa", "senang", "bingung", "kaget", "marah", "sedih" })
                    Assert.That(FigmaArt.Exists($"wajah-{who}-{mood}"), Is.True, $"{who} {mood}");
        }

        [Test]
        public void Rak_SetiapMainanPunyaTempatYangBisaDiklik()
        {
            for (int slot = 0; slot < Shelf.Count; slot++)
            {
                Rect zone = Shelf.Zone(slot);
                Assert.That(Shelf.At(zone.center), Is.EqualTo(slot), Shelf.Name(slot));
                Assert.That(zone.xMax, Is.LessThanOrEqualTo(478), "Di dalam gambar kamar.");
            }
            Assert.That(Shelf.At(new Vector2(240, 250)), Is.EqualTo(-1), "Meja belajar bukan mainan.");
        }

        [Test]
        public void KertasPetunjuk_HanyaDiMainanYangBenar()
        {
            var steps = new[] { RitualStep.Clue(2, "Cari.", "Isi kertas."), RitualStep.Line("Ayu", "Ketemu.") };
            var flow = new RitualFlow(steps, Tuning(), 3);
            flow.Advance();

            Assert.That(flow.Advance(), Is.False, "Spasi saja tidak menemukan kertas.");
            Assert.That(flow.Search(0), Is.False);
            Assert.That(flow.Events, Has.Member(RitualEvent.SearchedNothing));
            Assert.That(flow.Search(2), Is.True);
            Assert.That(flow.Clues, Is.EqualTo(new[] { "Isi kertas." }));
            Assert.That(flow.Advance(), Is.True, "Kertas disimpan, ritual lanjut.");
            Assert.That(flow.Step.kind, Is.EqualTo(RitualStepKind.Line));
        }

        [Test]
        public void Rak_TidakBisaDiperiksaSaatGenggaman()
        {
            var steps = new[] { RitualStep.LightCandles("Lilin."), RitualStep.Grip("Tahan.", .3f), RitualStep.Line("Ayu", "Selesai.") };
            var flow = new RitualFlow(steps, Tuning(), 3);
            flow.Advance();
            for (int i = 0; i < RitualFlow.CandleCount; i++) flow.LightCandle(i);

            Assert.That(flow.Step.kind, Is.EqualTo(RitualStepKind.Grip));
            Assert.That(flow.CanSearch, Is.False, "Kedua tangan memegang boneka.");
        }

        [Test]
        public void NaskahBawaan_KertasPetunjukDiMainanYangAda()
        {
            RitualStep[] steps = RitualConfig.DefaultSteps();
            RitualStep[] clues = steps.Where(s => s.kind == RitualStepKind.Clue).ToArray();

            Assert.That(clues.Length, Is.EqualTo(3), "Babak 2, 3, dan 4 masing-masing satu kertas.");
            Assert.That(clues.All(c => c.slot >= 0 && c.slot < Shelf.Count && !string.IsNullOrEmpty(c.text)), Is.True);
            Assert.That(steps.Any(s => (s.text ?? "").Contains("lemari")), Is.False, "Boneka ditemukan di rak, bukan lemari.");
        }

        [Test]
        public void PensilCharlie_BerhentiDiYaSetelahPertanyaan()
        {
            var steps = new[] { RitualStep.LightCandles("Lilin."), RitualStep.Question("Ayu", "Ada di sini?", RitualAnswer.Ya), RitualStep.Line("Ayu", "YA.") };
            var flow = new RitualFlow(steps, Tuning(), 3);
            flow.Advance();
            for (int i = 0; i < RitualFlow.CandleCount; i++) flow.LightCandle(i);
            flow.Ask();
            var pencil = new CharliePencil();
            float time = 0, largest = 0;

            for (int i = 0; i < 360; i++)
            {
                flow.Tick(Frame, RitualInput.None);
                time += Frame;
                pencil.Update(flow, time, Frame);
                largest = Mathf.Max(largest, Mathf.Abs(pencil.Velocity));
            }

            float pointing = Mathf.Repeat(pencil.Angle - CharliePencil.YaAngle + Mathf.PI / 2, Mathf.PI) - Mathf.PI / 2;
            Assert.That(Mathf.Abs(pointing), Is.LessThan(.06f), "Pensil diam menunjuk YA.");
            Assert.That(largest, Is.LessThan(25), "Pensil berayun, tidak melompat.");
            Assert.That(Mathf.Abs(pencil.Velocity), Is.LessThan(.2f), "Pensil sudah tenang.");
        }
    }
}

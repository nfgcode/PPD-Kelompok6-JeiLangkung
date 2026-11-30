using JeiLangkung.Opening;
using NUnit.Framework;

namespace JeiLangkung.Tests
{
    /// <summary>Urutan Scene 1 mengikuti Figma: kamar, HP, padam, lilin, jendela, belajar, cari kertas, akhir.</summary>
    public sealed class OpeningFlowTests
    {
        private const int Clue = 3;

        private static OpeningFlow AtNotification()
        {
            var flow = new OpeningFlow(2, 1, 2, Clue);
            flow.Advance(); flow.Advance();
            return flow;
        }

        [Test]
        public void DialogKamar_SelesaiLaluHpBergetar()
        {
            OpeningFlow flow = AtNotification();

            Assert.That(flow.Stage, Is.EqualTo(OpeningStage.Notification));
            Assert.That(flow.Advance(), Is.False, "Pesan harus dibuka lewat HP.");
        }

        [Test]
        public void Padam_HanyaSetelahPesanDibukaDanSekaliSaja()
        {
            OpeningFlow flow = AtNotification();

            Assert.That(flow.ReadMessage(), Is.False);
            flow.OpenMessage();
            Assert.That(flow.ReadMessage(), Is.True);
            Assert.That(flow.ReadMessage(), Is.False);
            Assert.That(flow.LightCandle(), Is.False, "Lilin baru bisa dinyalakan setelah gelap.");
            Assert.That(flow.Stage, Is.EqualTo(OpeningStage.Blackout));
        }

        [Test]
        public void LilinMenyala_LaluJendelaBelajarDanMencariKertas()
        {
            OpeningFlow flow = AtNotification();
            flow.OpenMessage(); flow.ReadMessage(); flow.FinishBlackout();

            Assert.That(flow.LightCandle(), Is.True);
            Assert.That(flow.Stage, Is.EqualTo(OpeningStage.Window));
            flow.Advance();
            Assert.That(flow.Stage, Is.EqualTo(OpeningStage.Aftermath));
            flow.Advance(); flow.Advance();
            Assert.That(flow.Stage, Is.EqualTo(OpeningStage.Search));
            Assert.That(flow.Advance(), Is.False, "Kertas harus dicari sendiri.");
        }

        [Test]
        public void CariKertas_MainanSalahTidakMenyimpanKertas()
        {
            OpeningFlow flow = AtNotification();
            flow.OpenMessage(); flow.ReadMessage(); flow.FinishBlackout(); flow.LightCandle();
            for (int i = 0; i < 4; i++) flow.Advance();

            Assert.That(flow.Search(0), Is.False);
            Assert.That(flow.Stage, Is.EqualTo(OpeningStage.Search));
            Assert.That(flow.Searched & 1, Is.EqualTo(1), "Mainan yang sudah diperiksa dicatat.");
            Assert.That(flow.Search(Clue), Is.True);
            Assert.That(flow.Stage, Is.EqualTo(OpeningStage.Paper));
            Assert.That(flow.Advance(), Is.True, "Kertas disimpan.");
            Assert.That(flow.Stage, Is.EqualTo(OpeningStage.Complete));
            Assert.That(flow.Advance(), Is.False);
        }

        [Test]
        public void Reset_MengembalikanKeAwal()
        {
            OpeningFlow flow = AtNotification();
            flow.OpenMessage(); flow.ReadMessage();

            flow.Reset();

            Assert.That(flow.Stage, Is.EqualTo(OpeningStage.Intro));
            Assert.That(flow.LineIndex, Is.Zero);
            Assert.That(flow.MessageOpened, Is.False);
            Assert.That(flow.Searched, Is.Zero);
        }

        [Test]
        public void TindakanTerlaluCepat_TidakMelompatiPembuka()
        {
            var flow = new OpeningFlow(2, 1, 2, Clue);

            Assert.That(flow.OpenMessage(), Is.False);
            Assert.That(flow.FinishBlackout(), Is.False);
            Assert.That(flow.LightCandle(), Is.False);
            Assert.That(flow.Search(Clue), Is.False);
            Assert.That(flow.Stage, Is.EqualTo(OpeningStage.Intro));
        }

        [TestCase(0, 1, 2)] [TestCase(2, 0, 2)] [TestCase(2, 1, 0)]
        public void DialogKosong_Ditolak(int intro, int window, int after)
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new OpeningFlow(intro, window, after, Clue));
        }
    }
}

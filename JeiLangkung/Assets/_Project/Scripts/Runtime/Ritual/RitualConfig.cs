using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace JeiLangkung.Ritual
{
    /// <summary>
    /// Naskah dan angka ritual dari Babak 2 sampai Subuh. Dialog adalah teks prototype yang boleh diganti tim; isi buku catatan
    /// dan kalimat perpisahan sengaja dibiarkan sebagai placeholder sampai tim mengisinya (D-11).
    /// </summary>
    [CreateAssetMenu(menuName = "JeiLangkung/Konfigurasi ritual")]
    public sealed class RitualConfig : ScriptableObject
    {
        [SerializeField] private TMP_FontAsset pixelFont;
        [SerializeField] private RitualTuning tuning = new RitualTuning();
        [SerializeField] private string warningTitle = "Sebelum ritual dimulai";
        [SerializeField, TextArea(3, 6)] private string contentWarning =
            "JeiLangkung adalah cerita fiksi. Ritual Jelangkung di sini ditampilkan sebagai bagian dari cerita horor budaya lokal, bukan ajakan untuk mencobanya.\n\nPermainan ini memuat gelap total, cahaya berkedip, jumpscare dengan kilatan, dan suara keras. Redup halus di menu jeda (Esc) mengurangi kedip, kilatan, grain, dan guncangan.";
        [SerializeField] private string location = "Kos Km 15";
        [Tooltip("Teks akhir pahit: ritual ditutup saat Subuh, tetapi pemadaman akan kembali malam ini.")]
        [SerializeField, FormerlySerializedAs("lightsText")] private string dawnText = "Harapan tak kunjung usai.";
        [Tooltip("Baris kecil di bawah teks akhir Subuh; cerita kembali ke malam berikutnya.")]
        [SerializeField] private string nextNightText = "Malam 2. Pukul 21.00, lampu padam lagi.";
        [SerializeField] private string candlesOutText = "Lilin terakhir padam.";
        [Tooltip("Teks akhir saat entitas diusir kasar dan ritual tidak ditutup.")]
        [SerializeField] private string banishedText = "Ritual tidak ditutup. Ia TINGGAL.";
        [Tooltip("Musik latar gamelan; mulai pada langkah Music dan diulang terus, berhenti saat jeda dan saat lilin terakhir padam.")]
        [SerializeField] private AudioClip music;
        [SerializeField, Range(0, 1)] private float musicVolume = .5f;
        [Tooltip("Musik peralihan: menyambut jumpscare ringan saat jarum dicabut dan mengiringi layar judul babak.")]
        [SerializeField, FormerlySerializedAs("bridgeMusic")] private AudioClip needleMusic;
        [SerializeField, Range(0, 1), FormerlySerializedAs("bridgeVolume")] private float needleMusicVolume = .7f;
        [Tooltip("Teriakan saat boneka menerjang. Bila kosong, dipakai teriakan prosedural.")]
        [SerializeField] private AudioClip jumpscareSound;
        [Tooltip("Azan Subuh dari kejauhan untuk akhir pahit. Bila kosong, akhir tetap berjalan tanpa suara azan.")]
        [SerializeField] private AudioClip dawnSound;
        [SerializeField] private RitualStep[] steps = DefaultSteps();

        public TMP_FontAsset PixelFont => pixelFont;
        public RitualTuning Tuning => tuning;
        public string WarningTitle => warningTitle;
        public string ContentWarning => contentWarning;
        public string Location => location;
        public string DawnText => dawnText;
        public string NextNightText => nextNightText;
        public string CandlesOutText => candlesOutText;
        public string BanishedText => banishedText;
        public AudioClip Music => music;
        public float MusicVolume => musicVolume;
        public AudioClip NeedleMusic => needleMusic;
        public float NeedleMusicVolume => needleMusicVolume;
        public AudioClip JumpscareSound => jumpscareSound;
        public AudioClip DawnSound => dawnSound;
        public RitualStep[] Steps => steps;
        public bool IsValid => pixelFont != null && tuning != null && tuning.grip != null && tuning.needles != null && steps != null && steps.Length > 0;

        /// <summary>Naskah bawaan tiga babak ritual. Teks prototype; lihat D-11 untuk bagian yang menunggu tim.</summary>
        public static RitualStep[] DefaultSteps() => new[]
        {
            // Babak 2: Datang Tak Dijemput
            RitualStep.Chapter("21.24", "Babak 2: Datang Tak Dijemput"),
            RitualStep.Line("Ayu", "Empat lilin dulu, di setiap sudut kertas. Jangan sampai padam sebelum dia pulang."),
            RitualStep.LightCandles("Nyalakan keempat lilin di sudut kertas."),
            RitualStep.Line("Dimas", "Kertasnya sudah kugaris. YA, TIDAK, dua pensil di tengah. Puas kah?"),
            RitualStep.Line("Ayu", "Jangan bercanda di depan dia, Dim. Kita pegang tangannya. Raka, kamu jaga kepalanya."),
            RitualStep.Line("Ayu", "Aku cuma ingat mantra dari nenek. Ikuti saja, pelan-pelan."),
            RitualStep.Line("Ayu", "Jelangkung, jelangkung, di sini ada pesta kecil-kecilan."),
            RitualStep.Line("Ayu", "Datang tak dijemput, pulang tak diantar."),
            RitualStep.Wait(2.2f, "..."),
            RitualStep.Line("Dimas", "Tidak ada apa-apa. Sudah kubilang, ini cuma permainan."),
            RitualStep.Line("Ayu", "Kata kertas itu, satu per satu. Dan jangan tanya hal yang terlalu kita harapkan."),
            RitualStep.Question("Ayu", "Jelangkung... kamu ada di sini kah?", RitualAnswer.Ya),
            RitualStep.Music(),
            RitualStep.Line("Dimas", "Bah... siapa yang gerakkan pensilnya? Raka, kamu kah?"),
            RitualStep.Line("Raka", "Tanganku di kepala boneka dari tadi."),
            RitualStep.Sign(RitualSign.GlassRipple),
            RitualStep.Line("Dimas", "Airnya... bergetar sendiri."),
            RitualStep.Question("Ayu", "Kamu... penghuni kos ini kah?", RitualAnswer.Ya),
            RitualStep.Sign(RitualSign.FlameLean),
            RitualStep.Line("Dimas", "Apinya miring semua. Padahal kipas mati."),
            RitualStep.Line("Dimas", "Tanya soal lampu, Raka. Cuma itu yang kita mau tahu."),
            RitualStep.Line("Ayu", "Di kertas itu tertulis jangan tanya yang terlalu kita harapkan..."),
            RitualStep.Line("Dimas", "Itu cuma kertas lama, Yu. Tanya saja."),
            RitualStep.Question("Raka", "Apakah lampu akan menyala malam ini?", RitualAnswer.Ya),
            RitualStep.Line("Dimas", "YA, katanya. Kalian dengar? Sebentar lagi nyala."),
            RitualStep.Sign(RitualSign.WindowShadow),
            RitualStep.Line("Ayu", "Jangan lihat jendela. Tetap pegang bonekanya."),
            RitualStep.Sign(RitualSign.DollStare),
            RitualStep.Grip("Boneka meronta! Jaga kepalanya tetap di dalam genggaman sampai ia tenang.", .5f),
            RitualStep.Line("Ayu", "Ada jarum tertancap di badannya. Kata nenek, cabut semuanya supaya dia bisa pulang."),
            RitualStep.Line("Dimas", "Siapa yang tusuk boneka sebanyak ini..."),
            RitualStep.Needles("Cabut kesepuluh jarum sebelum lilin habis."),
            RitualStep.Line("Ayu", "Pulang... tak diantar."),
            RitualStep.LampOn(),
            RitualStep.Line("Dimas", "NYALA! Lampunya nyala! Sudah kubilang, kan?"),
            RitualStep.Line("Ayu", "Syukurlah... Tiup lilinnya, simpan buat nanti."),
            RitualStep.Sign(RitualSign.BlowCandles),
            RitualStep.Line("Raka", "Tunggu. Bonekanya masih hangat."),
            RitualStep.Sign(RitualSign.PhoneBuzz),
            RitualStep.Phone("Warga Kos Km 15",
                "Pak RT: Nyala kah di tempat kalian?\n" +
                "Bu Wati: Nyala sebentar ja, Pak. Di sini sudah padam lagi.\n" +
                "Pesan diteruskan: PEMBERITAHUAN. Pemadaman di wilayah Km 15 DIPERPANJANG sampai waktu yang belum dapat dipastikan."),
            RitualStep.LampOff(),
            RitualStep.Wait(2.6f, "Gelap total."),
            RitualStep.Line("Dimas", "...Tidak. Tidak, tidak, tidak."),
            RitualStep.Line("Ayu", "Dia bilang YA, Raka. Dia bilang lampunya menyala."),
            RitualStep.Line("Raka", "Kertas tadi... nomor lima. Jangan meniup lilin sebelum tamu pergi."),
            RitualStep.Line("Ayu", "Kita melanggarnya. Dia masih di sini."),
            RitualStep.Line("Dimas", "Jadi apa yang harus kita lakukan?"),
            RitualStep.Line("Ayu", "Pasti ada petunjuk lain. Raka, periksa rak sekali lagi."),
            RitualStep.Clue(0, "Turun ke kamar (panah bawah) dan periksa mainan di rak.",
                "Di balik sangkar, tulisan tangan yang sama:\n\n" +
                "Bila lilin ditiup sebelum tamu pergi, ia tidak pulang. Panggil lagi dengan lilin baru, " +
                "lalu antar dia pulang sebelum lilin terakhir padam."),
            RitualStep.Line("Ayu", "Lilin baru. Kita harus memulangkannya dengan benar. Ambil lilin cadangan."),

            // Babak 3: Harapan Tak Kunjung Usai
            RitualStep.Chapter("23.47", "Babak 3: Harapan Tak Kunjung Usai"),
            RitualStep.Line("Ayu", "Lilin cadangan tinggal empat, lebih pendek. Nyalakan, cepat."),
            RitualStep.LightCandles("Nyalakan lilin cadangan. Lilin ini lebih cepat habis."),
            RitualStep.Music(),
            RitualStep.Line("Dimas", "Kenapa dia bilang YA kalau lampunya mati lagi?"),
            RitualStep.Line("Ayu", "Mungkin maksudnya nanti. Tanya lagi, Raka. Pelan-pelan."),
            RitualStep.Question("Raka", "Lampu akan menyala lagi kah malam ini?", RitualAnswer.Ya),
            RitualStep.Question("Ayu", "Kamu yang membuat lampunya padam kah?", RitualAnswer.Ya),
            RitualStep.Line("Dimas", "YA lagi. Semua dia jawab YA."),
            RitualStep.Question("Dimas", "Kamu mau pulang kah?", RitualAnswer.Ya),
            RitualStep.Question("Dimas", "...Kamu mau tetap di sini?", RitualAnswer.Ya),
            RitualStep.Line("Ayu", "Pulang, YA. Tinggal, YA. Dia cuma mau kita terus bertanya."),
            RitualStep.Write("BELUM... TUNGGU"),
            RitualStep.Line("Dimas", "Pensilnya... menulis sendiri."),
            RitualStep.Sign(RitualSign.Knock),
            RitualStep.Wait(1.8f, "Tok. Tok. Tok."),
            RitualStep.Line("Ayu", "Jangan ada yang buka pintu."),
            RitualStep.Sign(RitualSign.PhoneBuzz),
            RitualStep.Phone("Warga Kos Km 15",
                "Bu Wati: Ada yang jalan di lorong kos kah? Dari tadi bunyi langkah.\n" +
                "Pak RT: Jangan keluar kamar dulu. Gelap sekali di luar.\n" +
                "Bu Wati: Tinggi sekali orangnya, Pak. Lehernya...\n" +
                "Raka: Bu? (centang satu)"),
            RitualStep.Line("Raka", "Sinyal hilang. Baterai juga tinggal sedikit."),
            RitualStep.Sign(RitualSign.FourthShadow),
            RitualStep.Wait(2.4f),
            RitualStep.Line("Dimas", "Raka... lihat dinding. Bayangan Ayu. Bayanganku. Boneka."),
            RitualStep.Line("Ayu", "Kita bertiga. Kenapa bayangannya empat?"),
            RitualStep.Line("Dimas", "Lehernya... panjang sekali."),
            RitualStep.Grip("Boneka meronta lebih keras! Jangan lepaskan kepalanya.", .62f),
            RitualStep.Sign(RitualSign.DoorOpen),
            RitualStep.Line("Ayu", "Pintunya... siapa yang buka?"),
            RitualStep.Line("Dimas", "Teko badut di rak itu... dari tadi ada yang berderak di dalamnya."),
            RitualStep.Clue(4, "Periksa teko badut di rak.",
                "Buku catatan kecil penghuni lama, terselip di dalam teko:\n\n" +
                "Malam kesembilan pemadaman. Kami bertanya kapan lampu menyala. Ia selalu menjawab YA.\n" +
                "Kami terus bertanya. Ia terus tinggal.\n" +
                "Kutusuk boneka itu dengan jarum supaya ia diam di dalamnya. Jangan cabut jarumnya."),
            RitualStep.Line("Ayu", "Penghuni lama ini juga main Jelangkung waktu pemadaman panjang. Dia tidak pernah dipulangkan."),
            RitualStep.Line("Dimas", "Dan kita mencabut semua jarumnya. Sekarang dia lepas."),
            RitualStep.Line("Ayu", "Kita harus memulangkannya dengan benar. Sebelum lilin terakhir."),

            // Babak 4: Pulang Tak Diantar
            RitualStep.Chapter("04.12", "Babak 4: Pulang Tak Diantar"),
            RitualStep.Line("Ayu", "Ini lilin terakhir kita. Kalau padam sebelum dia pulang..."),
            RitualStep.LightCandles("Nyalakan lilin terakhir."),
            RitualStep.Music(),
            RitualStep.Line("Dimas", "Sebentar lagi Subuh. Kita tahan sampai azan."),
            RitualStep.Sign(RitualSign.ShadowReach),
            RitualStep.Line("Ayu", "Bayangan itu... tangannya ke boneka."),
            RitualStep.Question("Ayu", "Kamu mau pulang sekarang kah?", RitualAnswer.Ya),
            RitualStep.Line("Dimas", "Dia bilang YA dari tadi! Kenapa tidak pulang-pulang?!"),
            RitualStep.Line("Ayu", "Raka, aku tidak hafal kalimat perpisahannya. Pasti ada di rak juga."),
            RitualStep.Clue(1, "Cari kalimat perpisahannya di rak.",
                "Di bawah kereta mainan, kertas terakhir:\n\n" +
                "Ucapkan sambil memegang boneka: Pulanglah. Kami tidak meminta apa-apa lagi darimu."),
            RitualStep.Choice("Dimas", "Sudah! Lempar saja bonekanya ke luar, tiup semua lilinnya!",
                "Tetap pegang, ikuti Ayu", "Lempar bonekanya"),
            RitualStep.Line("Ayu", "Jangan! Kalau diusir kasar, dia tidak akan pulang. Dia akan tinggal."),
            RitualStep.Line("Ayu", "Pulanglah. Kami tidak meminta apa-apa lagi darimu."),
            RitualStep.Grip("Tahan bonekanya sampai kalimat perpisahan selesai!", .58f),
            RitualStep.Sign(RitualSign.Gust),
            RitualStep.Sign(RitualSign.Dawn),
            RitualStep.Wait(3, "Dari kejauhan, azan Subuh terdengar."),
            RitualStep.LampOn(),
            RitualStep.Line("Ayu", "Pulang... tak diantar."),
            RitualStep.Sign(RitualSign.PhoneBuzz),
            RitualStep.Phone("Warga Kos Km 15",
                "Pak RT: Alhamdulillah, listrik sudah kembali, warga.\n" +
                "Pesan diteruskan: Pemberitahuan: pemadaman bergilir akan kembali dilaksanakan malam ini."),
            RitualStep.Line("Dimas", "...Malam ini lagi?"),
            RitualStep.Sign(RitualSign.PencilYa),
            RitualStep.Wait(3.2f, "Pensil bergerak sendiri. YA.")
        };
    }
}

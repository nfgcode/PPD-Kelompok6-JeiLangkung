using System;
using UnityEngine;

namespace JeiLangkung.Ritual
{
    public enum RitualStepKind { Line, LightCandles, Grip, Question, Sign, Music, Needles, Chapter, LampOn, LampOff, Wait, Phone, Write, Notebook, Choice, Clue }
    public enum RitualAnswer { Ya, Tidak }
    public enum RitualSign
    {
        GlassRipple, FlameLean, PhoneBuzz, WindowShadow, DollStare,
        /// <summary>Bayangan keempat berleher panjang muncul di dinding dan tetap ada selama lampu padam.</summary>
        FourthShadow,
        /// <summary>Tiga ketukan di pintu.</summary>
        Knock,
        /// <summary>Celah pintu melebar; sepasang mata merah di gelap celahnya.</summary>
        DoorOpen,
        /// <summary>Angin dingin: semua api condong dan meredup sesaat.</summary>
        Gust,
        /// <summary>Pensil atas berputar sendiri ke YA tanpa ada yang bertanya.</summary>
        PencilYa,
        /// <summary>Lengan bayangan keempat menjulur ke bayangan boneka.</summary>
        ShadowReach,
        /// <summary>Lilin ditiup dan waktu lilin berhenti, misalnya saat lampu kembali menyala.</summary>
        BlowCandles,
        /// <summary>Azan Subuh terdengar dan langit di jendela mulai terang.</summary>
        Dawn
    }

    /// <summary>Satu langkah naskah ritual. Urutan langkah diatur pada RitualConfig.</summary>
    [Serializable]
    public struct RitualStep
    {
        public RitualStepKind kind;
        [Tooltip("Line, Question, dan Choice: nama pembicara. Phone: nama grup chat. Chapter: jam cerita, misalnya 23.47.")]
        public string speaker;
        [Tooltip("Line/Question: dialog. Chapter: judul babak. Phone: satu pesan per baris (Nama: isi). " +
                 "Write: tulisan pensil. Notebook: halaman dipisah baris berisi ---. Wait: teks narasi (boleh kosong). " +
                 "Clue: isi kertas yang ditemukan; petunjuk pencarian ada di speaker.")]
        [TextArea(2, 6)] public string text;
        [Tooltip("Kekuatan rontaan boneka untuk Grip.")]
        [Range(0, 1)] public float agitation;
        public RitualAnswer answer;
        public RitualSign sign;
        [Tooltip("Chapter: lama satu lilin dalam babak ini (0 = nilai tuning). Wait: lama jeda dalam detik.")]
        [Min(0)] public float seconds;
        [Tooltip("Choice: pilihan yang melanjutkan ritual.")]
        public string accept;
        [Tooltip("Choice: pilihan yang mengusir entitas dengan kasar dan memicu akhir TINGGAL.")]
        public string refuse;
        [Tooltip("Clue: mainan di rak yang menyembunyikan kertas (0 gajah, 1 balok, 2 kuda, 3 boneka, 4 teko badut).")]
        [Min(0)] public int slot;

        public static RitualStep Line(string speaker, string text) => new RitualStep { kind = RitualStepKind.Line, speaker = speaker, text = text };
        public static RitualStep LightCandles(string text) => new RitualStep { kind = RitualStepKind.LightCandles, text = text };
        public static RitualStep Grip(string text, float agitation) => new RitualStep { kind = RitualStepKind.Grip, text = text, agitation = agitation };
        /// <summary>Pertanyaan ke Jelangkung; pensil bergerak sendiri di antara YA dan TIDAK lalu berhenti di jawaban.</summary>
        public static RitualStep Question(string speaker, string text, RitualAnswer answer) =>
            new RitualStep { kind = RitualStepKind.Question, speaker = speaker, text = text, answer = answer };
        public static RitualStep Sign(RitualSign sign) => new RitualStep { kind = RitualStepKind.Sign, sign = sign };
        /// <summary>Musik latar ritual (gamelan) mulai di titik ini.</summary>
        public static RitualStep Music() => new RitualStep { kind = RitualStepKind.Music };
        /// <summary>Minigame cabut sepuluh jarum dari boneka.</summary>
        public static RitualStep Needles(string text) => new RitualStep { kind = RitualStepKind.Needles, text = text };
        /// <summary>Layar judul babak. Lilin lama dipadamkan; babak memakai empat lilin baru dengan lama per lilin tersendiri.</summary>
        public static RitualStep Chapter(string clock, string title, float secondsPerCandle = 0) =>
            new RitualStep { kind = RitualStepKind.Chapter, speaker = clock, text = title, seconds = secondsPerCandle };
        /// <summary>Lampu kamar berkedip lalu menyala; waktu lilin berhenti selama listrik ada.</summary>
        public static RitualStep LampOn() => new RitualStep { kind = RitualStepKind.LampOn };
        /// <summary>Lampu kamar berkedip lalu padam lagi.</summary>
        public static RitualStep LampOff() => new RitualStep { kind = RitualStepKind.LampOff };
        /// <summary>Jeda tanpa input, misalnya hening di gelap total.</summary>
        public static RitualStep Wait(float seconds, string text = "") => new RitualStep { kind = RitualStepKind.Wait, seconds = seconds, text = text };
        /// <summary>Layar chat HP Raka (tanpa merek): pesan grup warga dan pesan diteruskan.</summary>
        public static RitualStep Phone(string group, string messages) => new RitualStep { kind = RitualStepKind.Phone, speaker = group, text = messages };
        /// <summary>Pensil menulis sendiri di kertas; tulisan tetap di kertas sampai ada tulisan baru.</summary>
        public static RitualStep Write(string text) => new RitualStep { kind = RitualStepKind.Write, text = text };
        /// <summary>Buku catatan penghuni lama dibaca halaman demi halaman.</summary>
        public static RitualStep Notebook(string pages) => new RitualStep { kind = RitualStepKind.Notebook, text = pages };
        /// <summary>
        /// Ritual menunggu pemain turun ke kamar dan menemukan kertas di balik mainan <paramref name="slot"/>.
        /// <paramref name="hint"/> diucapkan tokoh sebagai petunjuk; <paramref name="paper"/> adalah isi kertasnya.
        /// </summary>
        public static RitualStep Clue(int slot, string hint, string paper) =>
            new RitualStep { kind = RitualStepKind.Clue, slot = slot, speaker = hint, text = paper };
        /// <summary>Pilihan pemain. <paramref name="refuse"/> mengusir entitas dengan kasar dan memicu akhir TINGGAL.</summary>
        public static RitualStep Choice(string speaker, string text, string accept, string refuse) =>
            new RitualStep { kind = RitualStepKind.Choice, speaker = speaker, text = text, accept = accept, refuse = refuse };
    }
}

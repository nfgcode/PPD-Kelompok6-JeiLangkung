using System;
using JeiLangkung.Figma;
using TMPro;
using UnityEngine;

namespace JeiLangkung.Opening
{
    /// <summary>
    /// Teks dan angka menu serta Scene 1. Urutan layar mengikuti Figma tim; dialog, isi kertas, dan pesan HP adalah teks
    /// sementara yang boleh diganti tim. Nama instansi dan grup di HP sengaja fiktif.
    /// </summary>
    [CreateAssetMenu(menuName = "JeiLangkung/Konfigurasi pembuka")]
    public sealed class OpeningConfig : ScriptableObject
    {
        [Serializable]
        public struct DialogueLine
        {
            public string speaker;
            [TextArea(2, 4)] public string text;
            [Tooltip("Ekspresi potret: biasa, senang, bingung, kaget, marah, atau sedih.")]
            public string mood;
            public DialogueLine(string speaker, string text, string mood = "biasa") { this.speaker = speaker; this.text = text; this.mood = mood; }
        }

        [SerializeField] private TMP_FontAsset pixelFont;
        [SerializeField, Min(0.5f)] private float blackoutSeconds = 3;
        [Tooltip("Musik peralihan antar babak; mulai saat naik ke meja ritual dan berlanjut ke Scene 2.")]
        [SerializeField] private AudioClip bridgeMusic;
        [SerializeField, Range(0, 1)] private float bridgeVolume = .8f;
        [Tooltip("Kamar dan rak pukul 20.00, sebelum lampu padam.")]
        [SerializeField] private DialogueLine[] intro = {
            new DialogueLine("RAKA", "Jam delapan. Kalau tugas ini selesai malam ini, besok kita bisa tidur sampai siang."),
            new DialogueLine("DIMAS", "Data di laptop sudah masuk. Tinggal cocokkan dengan catatan Ayu."),
            new DialogueLine("AYU", "Pesanku centang satu terus, ih. Sinyal Km 15 memang begitu kah?", "bingung"),
            new DialogueLine("DIMAS", "Dengar itu? Gardu di ujung gang mendengung dari tadi."),
            new DialogueLine("AYU", "Kata nenekku, kalau gardu sudah bunyi begitu, sebentar lagi gelap.", "sedih"),
            new DialogueLine("RAKA", "Jangan mulai cerita seram dulu, Yu. Tugasnya belum selesai.", "senang")
        };
        [Header("HP Raka (chat tanpa merek; pengirim dan isi fiktif)")]
        [SerializeField] private string noticeSender = "Info Listrik Balikpapan";
        [SerializeField, TextArea(3, 6)] private string noticeText =
            "Info untuk warga Balikpapan Utara: akan ada PEMADAMAN SEMENTARA di sekitar wilayah Kilo 15. Mohon maaf atas ketidaknyamanan yang terjadi.";
        [Tooltip("Raka dan teman-temannya dilihat dari luar jendela, setelah lilin dinyalakan.")]
        [SerializeField] private DialogueLine[] window = {
            new DialogueLine("RAKA", "Ah, mati lampu lagi! Tugasnya dikumpul jam dua belas, ih.", "marah"),
            new DialogueLine("AYU", "Sabar, Raka. Lilinnya cukup buat kita kerjakan sambil menunggu."),
            new DialogueLine("DIMAS", "Satu gang padam semua. Infonya cuma pemadaman sementara. Sampai jam berapa, tidak ada yang tahu.", "bingung")
        };
        [Tooltip("Belajar bersama dengan cahaya lilin pukul 20.45; berakhir dengan mencari kertas di rak.")]
        [SerializeField] private DialogueLine[] aftermath = {
            new DialogueLine("DIMAS", "Baterai laptop tinggal sedikit. Kalau begini terus, tugasnya tidak selesai.", "sedih"),
            new DialogueLine("RAKA", "HP-ku juga tinggal separuh. Sinyal hilang-timbul.", "sedih"),
            new DialogueLine("AYU", "Raka... boneka di rak itu. Tadi menghadap ke jendela, kan?", "kaget"),
            new DialogueLine("DIMAS", "Itu boneka penghuni lama. Pemilik kos tidak pernah membuangnya.", "senang"),
            new DialogueLine("DIMAS", "Kalau cuma mau tahu kapan lampu nyala, tanya Jelangkung saja. Nenekmu tahu caranya kan, Yu?", "senang"),
            new DialogueLine("AYU", "Jangan main-main, Dim. Kata nenek, Jelangkung cuma boleh dipanggil kalau kita sanggup memulangkannya.", "marah"),
            new DialogueLine("RAKA", "Ada kertas terselip di rak tadi. Coba kucari dulu.", "bingung")
        };
        [Tooltip("Mainan yang menyembunyikan kertas tata cara.")]
        [SerializeField] private ShelfItem paperSlot = ShelfItem.Boneka;
        [SerializeField, TextArea(6, 14)] private string paperText =
            "TATA CARA (tulisan tangan, tintanya luntur)\n\n" +
            "1. Nyalakan empat lilin di empat sudut kertas. Lilin harus tetap menyala sampai tamu dipulangkan.\n" +
            "2. Pegang boneka bersama. Jangan lepaskan tangan sebelum ritual ditutup.\n" +
            "3. Ucapkan: Jelangkung, jelangkung, di sini ada pesta kecil-kecilan. Datang tak dijemput, pulang tak diantar.\n" +
            "4. Jangan bertanya hal yang sangat kau harapkan.\n" +
            "5. Jangan meniup lilin sebelum tamu pergi.";
        [SerializeField] private string completeText = "Tiga mahasiswa. Satu boneka. Satu pertanyaan: apakah lampu akan menyala malam ini?";

        public TMP_FontAsset PixelFont => pixelFont;
        public float BlackoutSeconds => Mathf.Max(0.5f, blackoutSeconds);
        public AudioClip BridgeMusic => bridgeMusic;
        public float BridgeVolume => bridgeVolume;
        public DialogueLine[] Intro => intro;
        public DialogueLine[] Window => window;
        public DialogueLine[] Aftermath => aftermath;
        public string NoticeSender => noticeSender;
        public string NoticeText => noticeText;
        public int PaperSlot => (int)paperSlot;
        public string PaperText => paperText;
        public string CompleteText => completeText;
        public bool IsValid => pixelFont != null && intro != null && intro.Length > 0 && window != null && window.Length > 0 &&
                               aftermath != null && aftermath.Length > 0;
    }
}

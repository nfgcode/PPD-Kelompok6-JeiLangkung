namespace JeiLangkung.Ritual
{
    /// <summary>
    /// Urutan kejutan setelah lilin terakhir padam, dalam detik sejak padam.
    /// Dipakai bersama oleh gambar, suara, dan layar akhir supaya ketiganya tidak bergeser satu sama lain.
    /// </summary>
    public static class JumpscareTimeline
    {
        /// <summary>Akhir gelap total; sepasang mata merah menyala di tempat kepala boneka.</summary>
        public const float EyesOpen = .9f;
        /// <summary>Boneka mulai menerjang ke arah layar.</summary>
        public const float LungeStart = 1.35f;
        /// <summary>Wajah boneka memenuhi layar dan teriakan memuncak.</summary>
        public const float Impact = 1.6f;
        /// <summary>Gambar putus menjadi derau statis.</summary>
        public const float StaticStart = 2.75f;
        /// <summary>Layar akhir dengan pilihan Main lagi dan Kembali ke menu.</summary>
        public const float MenuAt = 3.2f;
        /// <summary>Jeda sebelum tombol akhir menerima input, supaya klik panik saat kejutan tidak langsung memilih.</summary>
        public const float MenuInputDelay = .6f;

        /// <summary>Benar tepat pada frame waktu melewati sebuah tanda.</summary>
        public static bool Crossed(float previous, float now, float mark) => previous < mark && now >= mark;
    }
}

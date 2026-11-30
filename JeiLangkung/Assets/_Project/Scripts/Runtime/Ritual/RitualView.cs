namespace JeiLangkung.Ritual
{
    /// <summary>
    /// Keadaan tampilan yang bukan aturan permainan: jeda, sorotan, arah genggaman, dan waktu sejak akhir buruk dimulai.
    /// Lampu kamar dan tanda horor dibaca langsung dari <see cref="RitualFlow"/>.
    /// </summary>
    public struct RitualView
    {
        public bool Paused;
        public int HoveredCandle;
        public int SelectedNeedle;
        public float Steer;
        /// <summary>
        /// Detik sejak akhir buruk dimulai, atau -1. Lilin padam: langsung masuk urutan kejutan. Diusir kasar: pensil menulis
        /// TINGGAL selama <see cref="RitualRenderer.BanishPreroll"/> detik, baru kemudian kejutan.
        /// </summary>
        public float OutSeconds;
        public bool ReducedFlicker;

        public static RitualView Default => new RitualView { HoveredCandle = -1, SelectedNeedle = -1, OutSeconds = -1 };
    }
}

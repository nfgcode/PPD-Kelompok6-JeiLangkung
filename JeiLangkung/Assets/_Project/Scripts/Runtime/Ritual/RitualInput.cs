namespace JeiLangkung.Ritual
{
    /// <summary>Masukan pemain untuk satu frame, sudah diterjemahkan dari keyboard dan mouse oleh controller.</summary>
    public struct RitualInput
    {
        /// <summary>Arah genggaman dari A/D atau panah kiri/kanan, -1 sampai 1.</summary>
        public float Steer;
        /// <summary>Posisi mouse pada bar genggaman, 0 kiri sampai 1 kanan; NaN bila mouse tidak dipakai.</summary>
        public float Pointer;
        /// <summary>Jarum yang sedang dipilih, -1 bila tidak ada.</summary>
        public int Needle;
        /// <summary>Tombol cabut (klik kiri atau Spasi) sedang ditahan.</summary>
        public bool Pulling;

        public static RitualInput None => new RitualInput { Pointer = float.NaN, Needle = -1 };
        public static RitualInput Steering(float steer) => new RitualInput { Steer = steer, Pointer = float.NaN, Needle = -1 };
        public static RitualInput Pointing(float pointer) => new RitualInput { Pointer = pointer, Needle = -1 };
        public static RitualInput Pull(int needle, bool pulling = true) => new RitualInput { Pointer = float.NaN, Needle = needle, Pulling = pulling };
    }
}

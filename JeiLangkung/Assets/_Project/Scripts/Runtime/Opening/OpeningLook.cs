namespace JeiLangkung.Opening
{
    /// <summary>Keadaan tampilan pembuka yang dihitung controller setiap frame.</summary>
    public struct OpeningLook
    {
        /// <summary>Terang lampu kamar, 1 menyala sampai 0 padam.</summary>
        public float Lamp;
        /// <summary>Senter HP Raka menyala.</summary>
        public bool Flashlight;
        public string Speaker;
        /// <summary>Benda tugas yang belum diperiksa: bit 1 laptop, bit 2 catatan.</summary>
        public int Pending;
        /// <summary>HP Raka bergetar karena pesan grup warga belum dibuka.</summary>
        public bool PhoneBuzz;
        /// <summary>HP Raka disorot sebagai benda yang perlu dibuka.</summary>
        public bool PhoneFocus;
        public bool Dim;
        public bool ReducedFlicker;
        /// <summary>Rasa takut Ayu dan Dimas, 0 tenang sampai 1 ketakutan.</summary>
        public float Fear;
    }
}

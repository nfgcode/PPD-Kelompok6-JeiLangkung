using UnityEngine;

namespace JeiLangkung.Figma
{
    /// <summary>Mainan di rak kamar yang bisa diperiksa pemain; urutan sama dengan nomor tempat pada langkah Clue.</summary>
    public enum ShelfItem { GajahSangkar, BalokKereta, Kuda, Boneka, TekoBadut }

    /// <summary>
    /// Letak mainan di gambar kamar belajar Figma (bingkai 478 x 297, satuan desain, y ke bawah), nama, dan keterangan saat
    /// tidak ada apa-apa di baliknya. Keterangan adalah teks sementara yang boleh diganti tim.
    /// </summary>
    public static class Shelf
    {
        public const int Count = 5;

        private static readonly Rect[] Zones =
        {
            new Rect(7, 10, 98, 49),     // rak kiri atas: gajah hias dan sangkar
            new Rect(4, 72, 91, 53),     // rak kiri bawah: balok dan kereta mainan
            new Rect(380, 7, 94, 50),    // rak kanan atas: kuda-kudaan
            new Rect(262, 43, 82, 84),   // rak kanan bawah: boneka bayi
            new Rect(345, 60, 124, 66)   // rak kanan bawah: sarang lebah dan teko badut
        };

        private static readonly string[] Names = { "Gajah hias dan sangkar", "Balok dan kereta mainan", "Kuda-kudaan", "Boneka bayi", "Teko badut" };

        private static readonly string[] Empty =
        {
            "Gajah hias berdebu. Sangkarnya kosong, pintunya terbuka.",
            "Balok kayu dan kereta mainan. Rodanya masih berputar sendiri sedikit.",
            "Kuda-kudaan porselen. Semuanya menghadap ke arah kalian.",
            "Boneka bayi itu tersenyum. Tidak ada apa-apa di baliknya.",
            "Teko badut dingin sekali, padahal semua lilin ada di meja."
        };

        public static Rect Zone(int slot) => Zones[Mathf.Clamp(slot, 0, Count - 1)];
        public static string Name(int slot) => Names[Mathf.Clamp(slot, 0, Count - 1)];
        public static string Nothing(int slot) => Empty[Mathf.Clamp(slot, 0, Count - 1)];

        /// <summary>Mainan di titik gambar kamar (satuan desain), atau -1.</summary>
        public static int At(Vector2 point)
        {
            for (int i = Count - 1; i >= 0; i--) if (Zones[i].Contains(point)) return i;
            return -1;
        }
    }
}

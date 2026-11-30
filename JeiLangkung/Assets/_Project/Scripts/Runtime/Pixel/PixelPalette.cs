using System;
using UnityEngine;

namespace JeiLangkung.Pixel
{
    /// <summary>Empat tingkat abu konsep K-09, ditambah dua warna yang diizinkan cerita: api lilin dan mata entitas.</summary>
    public static class PixelPalette
    {
        public static readonly Color32 Black = new Color32(12, 12, 13, 255);
        public static readonly Color32 Dark = new Color32(70, 70, 70, 255);
        public static readonly Color32 Light = new Color32(150, 150, 148, 255);
        public static readonly Color32 White = new Color32(229, 228, 224, 255);
        public static readonly Color32 FlameOuter = new Color32(240, 166, 44, 255);
        public static readonly Color32 FlameInner = new Color32(255, 236, 166, 255);
        public static readonly Color32 EyeRed = new Color32(214, 34, 40, 255);
        /// <summary>Warna Light untuk rich text TextMeshPro.</summary>
        public const string LightHex = "#969694";
        /// <summary>
        /// Lebar pita dither antar tingkat abu. 1 berarti dither penuh (Bayer biasa) sehingga hampir semua bidang berbintik;
        /// nilai lebih kecil menyisakan bidang rata dengan dither hanya di peralihan, seperti piksel buatan tangan (K-21).
        /// </summary>
        public const float Spread = .62f;
        /// <summary>Kekuatan grain film yang bergeser 12 kali per detik; nol saat Redup halus aktif.</summary>
        public const float GrainAmount = .16f;
        /// <summary>Nilai terang di bawah ambang ini menjadi hitam pekat, supaya di luar cahaya lilin benar-benar gelap.</summary>
        public const float BlackPoint = .035f;
        internal static readonly Color32[] Greys = { Black, Dark, Light, White };
        internal static readonly float[] Bayer = Array.ConvertAll(new[] { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 }, v => (v + .5f) / 16);
        private static int grainTick;
        private static float grain = GrainAmount;

        /// <summary>
        /// Dipanggil sekali per frame sebelum menggambar. Grain berganti pola 12 kali per detik; Redup halus membuatnya diam
        /// dan lebih lemah supaya tidak berkedip.
        /// </summary>
        public static void BeginFrame(float time, bool reducedFlicker)
        {
            grainTick = reducedFlicker ? 0 : Mathf.FloorToInt(time * 12);
            grain = reducedFlicker ? GrainAmount * .5f : GrainAmount;
        }

        /// <summary>Nilai terang menjadi salah satu dari empat abu: kurva gelap, dither berpita Bayer 4 x 4, dan grain.</summary>
        public static Color32 Quantize(float value, int x, int y) => Greys[Level(value, x, y)];

        /// <summary>Indeks tingkat abu 0 (hitam) sampai 3 (putih) untuk satu piksel.</summary>
        public static int Level(float value, int x, int y)
        {
            if (value <= BlackPoint) return 0;
            value = (value - BlackPoint) / (1 - BlackPoint);
            float t = value * 3 + .5f + (Bayer[(y & 3) * 4 + (x & 3)] - .5f) * Spread + (Hash(x, y, grainTick) - .5f) * grain;
            int level = (int)t;
            return level < 0 ? 0 : level > 3 ? 3 : level;
        }

        /// <summary>Angka semu 0 sampai 1 yang tetap untuk setiap piksel dan pola grain.</summary>
        internal static float Hash(int x, int y, int tick)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + tick * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65536f;
            }
        }

        /// <summary>Meredupkan seluruh bidang dengan pola kotak-kotak, dipakai di bawah jendela jeda.</summary>
        public static void Dim(PixelCanvas<Color32> frame)
        {
            Color32[] data = frame.Data;
            for (int y = 0; y < frame.Height; y++)
                for (int x = y & 1; x < frame.Width; x += 2) data[y * frame.Width + x] = Black;
        }
    }
}

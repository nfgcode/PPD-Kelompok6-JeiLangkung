using System;
using UnityEngine;

namespace JeiLangkung.Ritual
{
    /// <summary>Angka aturan ritual. Semua nilai sementara sampai D-07 diputuskan tim.</summary>
    [Serializable]
    public sealed class RitualTuning
    {
        [Tooltip("Lama satu lilin menyala pada babak pertama ritual (Babak 2).")]
        [Min(5)] public float secondsPerCandle = 30;
        [Tooltip("Setiap naik babak, lama satu lilin berkurang sebanyak ini. Langkah Chapter yang mengisi detik sendiri mengabaikan aturan ini.")]
        [Min(0)] public float candleDropPerChapter = 5;
        [Tooltip("Lilin yang sedang terbakar dipercepat sebanyak ini setiap genggaman lepas.")]
        [Min(0)] public float slipPenaltySeconds = 12;
        [Tooltip("Lama pensil bergerak di antara YA dan TIDAK sebelum berhenti di jawaban.")]
        [Min(.5f)] public float answerSeconds = 3.6f;
        [Tooltip("Lama pensil menulis satu huruf saat menulis sendiri.")]
        [Min(.05f)] public float writeSecondsPerLetter = .3f;
        [Tooltip("Baterai HP Raka saat ritual dimulai, dalam persen.")]
        [Range(1, 100)] public int batteryStart = 46;
        [Tooltip("Baterai yang terpakai setiap kali HP dibuka.")]
        [Range(0, 50)] public int batteryPerCheck = 9;
        public GripTuning grip = new GripTuning();
        public NeedleTuning needles = new NeedleTuning();

        /// <summary>Paling cepat satu lilin padam, berapa pun babaknya.</summary>
        public const float MinSecondsPerCandle = 5;

        /// <summary>Lama satu lilin pada babak ritual ke-<paramref name="chapter"/> (1 = Babak 2): berkurang tetap setiap naik babak.</summary>
        public float CandleSeconds(int chapter) =>
            Math.Max(MinSecondsPerCandle, secondsPerCandle - candleDropPerChapter * Math.Max(0, chapter - 1));
    }
}

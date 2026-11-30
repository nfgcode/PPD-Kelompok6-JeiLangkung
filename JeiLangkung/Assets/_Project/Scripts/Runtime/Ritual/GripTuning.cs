using System;
using UnityEngine;

namespace JeiLangkung.Ritual
{
    /// <summary>Nilai sementara bar genggaman mendatar. Satuan posisi adalah lebar bar (0 kiri, 1 kanan).</summary>
    [Serializable]
    public sealed class GripTuning
    {
        [Tooltip("Lebar genggaman pada bar.")]
        [Range(.1f, .6f)] public float zoneSize = .34f;
        [Tooltip("Kecepatan genggaman per detik saat A/D atau panah ditahan. Tidak ada percepatan maupun luncuran.")]
        [Min(.1f)] public float moveSpeed = 1.2f;
        [Tooltip("Kecepatan genggaman mengejar posisi mouse per detik.")]
        [Min(.1f)] public float followSpeed = 3.5f;
        [Range(0, 1)] public float startProgress = .35f;
        [Min(.01f)] public float fillPerSecond = .14f;
        [Tooltip("Kemajuan berkurang secepat ini saat kepala boneka di luar genggaman; pemain yang diam akan kehilangan boneka.")]
        [Min(.01f)] public float drainPerSecond = .16f;
        [Tooltip("Kecepatan rontaan boneka pada agitasi 0; agitasi 1 menambah 50%.")]
        [Min(.05f)] public float markerSpeed = .26f;
        [Tooltip("Lama tanda arah rontaan berikutnya tampil sebelum boneka bergerak.")]
        [Min(0)] public float warnSeconds = .5f;
    }
}

using System;
using UnityEngine;

namespace JeiLangkung.Ritual
{
    /// <summary>Nilai sementara minigame cabut jarum, tugas terakhir menuju akhir baik.</summary>
    [Serializable]
    public sealed class NeedleTuning
    {
        [Tooltip("Lama menahan tombol untuk mencabut satu jarum.")]
        [Min(.1f)] public float pullSeconds = .9f;
        [Tooltip("Jarum yang dilepas di tengah jalan masuk kembali secepat ini per detik.")]
        [Min(0)] public float sinkPerSecond = .5f;
        [Tooltip("Jumpscare ringan muncul saat jarum ke-n tercabut; n diacak di antara dua nilai ini (1 sampai 9).")]
        [Range(1, NeedleBoard.Count - 1)] public int scareEarliest = 3;
        [Range(1, NeedleBoard.Count - 1)] public int scareLatest = 7;
        [Tooltip("Lama jumpscare ringan; selama itu jarum tidak bisa dicabut.")]
        [Min(0)] public float scareSeconds = 1.6f;
    }
}

using UnityEngine;

namespace JeiLangkung.Ritual
{
    /// <summary>
    /// Letak sepuluh jarum pada boneka dalam satuan lokal boneka (lihat <see cref="RitualRenderer.FaceY"/>, y ke bawah).
    /// Komponen z adalah arah keluar jarum dalam radian: 0 ke kanan, positif ke bawah.
    /// </summary>
    internal static class NeedleLayout
    {
        /// <summary>Panjang jarum yang terlihat sebelum ditarik, dan tambahan panjang saat tercabut penuh, dalam piksel gambar.</summary>
        internal const float Visible = 9, Travel = 15;

        /// <summary>Jarum menancap di retakan dan tambalan boneka tahap 2: kepala, pipi, lengan, dada, perut, dan kaki.</summary>
        internal static readonly Vector3[] Points =
        {
            At(205, 60, -2.2f), At(330, 110, -.7f),
            At(165, 185, 3), At(368, 190, .1f),
            At(150, 275, -1.9f), At(390, 270, -1.2f),
            At(225, 300, 2.7f), At(300, 330, .3f),
            At(215, 440, 2.6f), At(310, 440, .5f)
        };

        /// <summary>Titik pada gambar sumber boneka (piksel, y ke bawah) ke satuan lokal boneka.</summary>
        private static Vector3 At(float x, float y, float angle) => new Vector3(
            (x - DollSprite.Face.x) * RitualRenderer.DollPixel,
            RitualRenderer.FaceY + (y - DollSprite.Face.y) * RitualRenderer.DollPixel,
            angle);
    }
}

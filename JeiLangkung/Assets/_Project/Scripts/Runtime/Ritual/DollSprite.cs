using UnityEngine;
using JeiLangkung.Pixel;

namespace JeiLangkung.Ritual
{
    /// <summary>
    /// Gambar boneka bayi buatan tim dalam tiga tahap: utuh, retak bertambal, dan tengkorak. Sumbernya PNG abu-abu
    /// 520 x 520 berlatar transparan di <c>Resources/Boneka</c>. Koordinat gambar memakai piksel sumber dengan y ke bawah.
    /// </summary>
    public sealed class DollSprite
    {
        public const int Size = 520, StageCount = 3;
        /// <summary>Titik acuan wajah di antara mata dan mulut; boneka diletakkan dan diputar terhadap titik ini.</summary>
        public static readonly Vector2 Face = new Vector2(260, 190);
        public static readonly Vector2 LeftHand = new Vector2(75, 272), RightHand = new Vector2(447, 274);
        public static readonly Vector2 Mouth = new Vector2(260, 220);
        /// <summary>Baris tepat di bawah dagu; di atasnya hanya kepala.</summary>
        public const float NeckY = 232;
        /// <summary>Tengah mata kiri dan kanan per tahap. Pada tahap 2 dan 3 mata kanan tertutup tambalan yang lebih tinggi.</summary>
        private static readonly Vector2[] LeftEyes = { new Vector2(213, 172), new Vector2(210, 178), new Vector2(210, 177) };
        private static readonly Vector2[] RightEyes = { new Vector2(307, 172), new Vector2(313, 148), new Vector2(312, 149) };
        private static readonly DollSprite[] Loaded = new DollSprite[StageCount];

        private readonly GraySprite image;

        public int Stage { get; }
        public Vector2 LeftEye => LeftEyes[Stage - 1];
        public Vector2 RightEye => RightEyes[Stage - 1];

        private DollSprite(int stage)
        {
            Stage = stage;
            string path = "Boneka/boneka-" + stage + ".png";
            image = GraySprite.Load(path);
            if (image.Width != Size || image.Height != Size)
                throw new System.IO.InvalidDataException($"Gambar boneka {path} harus PNG {Size} x {Size}.");
        }

        /// <summary>Boneka tahap 1 sampai 3. Gambar dimuat sekali lalu dipakai bersama.</summary>
        public static DollSprite Get(int stage)
        {
            stage = Mathf.Clamp(stage, 1, StageCount);
            return Loaded[stage - 1] ??= new DollSprite(stage);
        }

        /// <summary>Tingkat perkecilan yang paling dekat dengan ukuran gambar di layar.</summary>
        public static int LevelFor(float screenPixelsPerSourcePixel) => GraySprite.LevelFor(screenPixelsPerSourcePixel);

        /// <summary>Terang di titik gambar sumber, atau -1 di luar boneka.</summary>
        public float Sample(float x, float y, int level) => image.Sample(x, y, level);

        /// <summary>
        /// Menggambar boneka ke kanvas terang: titik <see cref="Face"/> jatuh di <paramref name="at"/>, satu piksel sumber
        /// selebar <paramref name="scale"/> piksel kanvas, diputar dengan <paramref name="cos"/> dan <paramref name="sin"/>.
        /// Dengan <paramref name="silhouette"/>, seluruh boneka bernilai 1 untuk membentuk bayangan.
        /// </summary>
        public void Draw(PixelCanvas<float> target, Vector2 at, float scale, float cos, float sin, float gain, bool silhouette) =>
            image.Draw(target, at, Face, scale, cos, sin, gain, silhouette);
    }
}

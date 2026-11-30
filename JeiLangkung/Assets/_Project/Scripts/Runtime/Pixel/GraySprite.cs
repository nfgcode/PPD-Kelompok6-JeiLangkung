using System.Collections.Generic;
using UnityEngine;

namespace JeiLangkung.Pixel
{
    /// <summary>
    /// Gambar abu-abu berlatar transparan buatan tim, dimuat dari PNG di folder <c>Resources</c> yang disimpan berakhiran
    /// .bytes supaya dibaca apa adanya tanpa pengaturan impor. Koordinat memakai piksel sumber dengan y ke bawah.
    /// Gambar digambar ke kanvas terang sehingga ikut terkena cahaya lilin dan dither seperti benda lain.
    /// </summary>
    public sealed class GraySprite
    {
        private const int LevelCount = 4;
        private static readonly Dictionary<string, GraySprite> Loaded = new Dictionary<string, GraySprite>();

        /// <summary>Terang 0 sampai 1 per tingkat perkecilan (setiap tingkat setengah ukuran sebelumnya); -1 untuk piksel transparan.</summary>
        private readonly float[][] levels = new float[LevelCount][];
        private readonly int[] widths = new int[LevelCount], heights = new int[LevelCount];

        public int Width => widths[0];
        public int Height => heights[0];

        private GraySprite(float[] full, int width, int height)
        {
            levels[0] = full;
            widths[0] = width;
            heights[0] = height;
            for (int i = 1; i < LevelCount; i++)
            {
                widths[i] = Mathf.Max(1, widths[i - 1] / 2);
                heights[i] = Mathf.Max(1, heights[i - 1] / 2);
                levels[i] = Halve(levels[i - 1], widths[i - 1], widths[i], heights[i]);
            }
        }

        /// <summary>Memuat gambar sekali lalu memakainya bersama. <paramref name="path"/> tanpa akhiran .bytes, misalnya "Boneka/boneka-1.png".</summary>
        public static GraySprite Load(string path)
        {
            if (Loaded.TryGetValue(path, out GraySprite sprite)) return sprite;
            var file = Resources.Load<TextAsset>(path);
            if (file == null) throw new System.IO.FileNotFoundException("Gambar tidak ditemukan di Resources: " + path);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(file.bytes)) throw new System.IO.InvalidDataException("Gambar bukan PNG yang bisa dibaca: " + path);
                int width = texture.width, height = texture.height;
                Color32[] pixels = texture.GetPixels32();
                var full = new float[width * height];
                // Texture2D menyimpan baris terbawah lebih dulu; di sini baris teratas di indeks 0.
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        Color32 p = pixels[(height - 1 - y) * width + x];
                        full[y * width + x] = p.a < 128 ? -1 : (p.r + p.g + p.b) / 765f;
                    }
                sprite = new GraySprite(full, width, height);
                Loaded[path] = sprite;
                return sprite;
            }
            finally
            {
                if (Application.isPlaying) Object.Destroy(texture);
                else Object.DestroyImmediate(texture);
            }
        }

        /// <summary>Rata-rata empat piksel; piksel hasil transparan bila kurang dari dua sumbernya terisi.</summary>
        private static float[] Halve(float[] source, int sourceWidth, int width, int height)
        {
            var result = new float[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float sum = 0;
                    int filled = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        int sx = x * 2 + (k & 1), sy = y * 2 + (k >> 1);
                        if (sx >= sourceWidth || (sy * sourceWidth + sx) >= source.Length) continue;
                        float v = source[sy * sourceWidth + sx];
                        if (v < 0) continue;
                        sum += v;
                        filled++;
                    }
                    result[y * width + x] = filled < 2 ? -1 : sum / filled;
                }
            return result;
        }

        /// <summary>Tingkat perkecilan yang paling dekat dengan ukuran gambar di layar, supaya garis halus tidak hilang acak.</summary>
        public static int LevelFor(float screenPixelsPerSourcePixel)
        {
            if (screenPixelsPerSourcePixel >= .75f) return 0;
            return Mathf.Clamp(Mathf.RoundToInt(Mathf.Log(1 / screenPixelsPerSourcePixel, 2) - .2f), 0, LevelCount - 1);
        }

        /// <summary>Terang di titik gambar sumber, atau -1 di luar gambar.</summary>
        public float Sample(float x, float y, int level)
        {
            if (x < 0 || y < 0) return -1;
            int px = (int)x >> level, py = (int)y >> level;
            if (px >= widths[level] || py >= heights[level]) return -1;
            return levels[level][py * widths[level] + px];
        }

        /// <summary>
        /// Menggambar ke kanvas terang: titik sumber <paramref name="anchor"/> jatuh di <paramref name="at"/>, satu piksel sumber
        /// selebar <paramref name="scale"/> piksel kanvas, diputar dengan <paramref name="cos"/> dan <paramref name="sin"/>.
        /// Dengan <paramref name="silhouette"/>, seluruh gambar bernilai 1 untuk membentuk bayangan;
        /// <paramref name="mirror"/> membalik kiri-kanan di sekitar <paramref name="anchor"/>.
        /// </summary>
        public void Draw(PixelCanvas<float> target, Vector2 at, Vector2 anchor, float scale, float cos, float sin, float gain,
            bool silhouette, bool mirror = false)
        {
            int level = LevelFor(scale);
            float reach = (Width + Height) * scale, inv = 1 / scale;
            int x0 = Mathf.Max(0, (int)(at.x - reach)), x1 = Mathf.Min(target.Width - 1, (int)(at.x + reach));
            int y0 = Mathf.Max(0, (int)(at.y - reach)), y1 = Mathf.Min(target.Height - 1, (int)(at.y + reach));
            for (int y = y0; y <= y1; y++)
            {
                float dy = y + .5f - at.y;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + .5f - at.x;
                    float sx = (dx * cos + dy * sin) * inv;
                    float v = Sample(anchor.x + (mirror ? -sx : sx), anchor.y + (-dx * sin + dy * cos) * inv, level);
                    if (v >= 0) target.Data[y * target.Width + x] = silhouette ? 1 : v * gain;
                }
            }
        }
    }
}

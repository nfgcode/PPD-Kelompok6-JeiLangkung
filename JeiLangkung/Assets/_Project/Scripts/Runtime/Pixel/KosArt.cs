using System;
using UnityEngine;
using static JeiLangkung.Pixel.PixelPalette;

namespace JeiLangkung.Pixel
{
    /// <summary>
    /// Kamar kos Km 15 yang sama untuk menu, Scene 1, dan meja ritual: dinding lembap, jendela, gorden, pintu, kipas mati,
    /// kalender, jam dinding, bola lampu, Ayu dan Dimas di seberang meja, serta meja dengan perspektif miring.
    /// Raka adalah sudut pandang kamera. Semua nilai adalah albedo 0 sampai 1 sebelum pencahayaan; kaca jendela dibiarkan 0
    /// untuk langit malam, dan nilai negatif tetap hitam di bawah cahaya apa pun.
    /// </summary>
    public static class KosArt
    {
        public const int Width = 480, Height = 270;
        /// <summary>Tepi atas meja; di atasnya dinding.</summary>
        public const int TableTop = 96;
        /// <summary>Strip status di atas gambar; bayangan dinding mulai di bawahnya.</summary>
        public const int StripHeight = 12;
        public static readonly Rect Glass = new Rect(35, 27, 85, 50);
        /// <summary>Bola lampu kamar yang mati sejak pemadaman.</summary>
        public static readonly Vector2 Bulb = new Vector2(298, 22);
        /// <summary>HP Raka tergeletak di meja kiri depan, masih tersambung kabel pengisi daya.</summary>
        public static readonly Vector2 PhoneCenter = new Vector2(70, 204);
        /// <summary>Ayu (rambut ikat, sweter) dan Dimas (headphone di leher, jaket gelap) dari potret tim; titik dahi keduanya.</summary>
        public static readonly Vector2 AyuHead = new Vector2(128, 33), DimasHead = new Vector2(352, 31);
        /// <summary>Jam dinding di antara kalender dan bola lampu; jarumnya mengikuti jam cerita.</summary>
        public static readonly Vector2 Clock = new Vector2(262, 30);
        /// <summary>Celah pintu yang sedikit terbuka; makin lebar saat tanda pintu terbuka.</summary>
        public const int DoorGap = 403;
        /// <summary>Terang badan dan lengan: Ayu lebih terang dan Dimas lebih gelap daripada dinding supaya lengan keduanya terbaca.</summary>
        public const float AyuShirt = .46f, DimasShirt = .2f;
        /// <summary>Titik potret yang diletakkan di posisi kepala, dan piksel layar per piksel potret.</summary>
        private static readonly Vector2 PortraitAnchor = new Vector2(160, 105);
        private const float PortraitScale = .24f;
        private static readonly string[] Expressions = { "biasa", "bingung", "sedih", "kaget" };
        private static readonly Vector2[] scratch = new Vector2[16];
        /// <summary>Peredupan tepi layar, dikalikan ke cahaya setiap piksel.</summary>
        public static readonly float[] Vignette = BuildVignette();

        public static void BuildRoom(PixelCanvas<float> c)
        {
            c.Fill(.07f);
            for (int y = 0; y < TableTop; y++)
                for (int x = 0; x < Width; x++)
                {
                    float wall = .31f + (Mathf.PerlinNoise(x * .035f + 3, y * .07f) - .5f) * .1f - (y < 26 ? (26 - y) * .005f : 0);
                    // Noda lembap mengalir dari plafon: garis tegak pudar yang tidak rata panjangnya.
                    float stain = Mathf.PerlinNoise(x * .21f, 7.3f);
                    float reach = 18 + Mathf.PerlinNoise(x * .05f, 2.1f) * 60;
                    if (stain > .62f && y < reach) wall -= (stain - .62f) * .45f * (1 - y / reach);
                    c.Data[y * Width + x] = wall;
                }
            Crack(c, 214, 13, 21, 3);
            Crack(c, 158, 70, 9, 11);
            Crack(c, 470, 20, 30, 5);
            c.Rect(0, 90, Width, 4, .21f);
            c.Rect(0, 89, Width, 1, .36f);

            // Jendela dengan gorden di kedua sisi; kacanya diisi langit malam setelah pencahayaan.
            c.Rect(26, 82, 102, 3, .6f);
            c.Rect(30, 22, 94, 60, .52f);
            c.Rect(31, 23, 92, 1, .66f);
            c.Rect((int)Glass.x, (int)Glass.y, (int)Glass.width, (int)Glass.height, 0);
            c.Rect(76, 27, 3, 50, .52f);
            c.Rect(35, 51, 85, 2, .52f);
            Curtain(c, 120, 137, 16, 94);
            Curtain(c, 20, 31, 16, 90);
            c.Rect(18, 14, 124, 2, .2f);

            // Kipas berdiri yang mati sejak pemadaman, di pojok kiri.
            c.Ellipse(11, 93, 8, 2, .2f);
            c.Rect(10, 60, 2, 33, .32f);
            c.Ellipse(11, 50, 9.5f, 10.5f, .22f);
            for (int k = -8; k <= 8; k += 3) c.Line(11 + k, 41 + Math.Abs(k) * .5f, 11 + k, 59 - Math.Abs(k) * .5f, .34f);
            c.Ellipse(11, 50, 2.5f, 2.5f, .5f);

            // Kalender dan jam dinding.
            c.Line(208, 14, 208, 18, .2f);
            c.Rect(196, 18, 25, 30, .74f);
            c.Rect(196, 18, 25, 6, .3f);
            for (int r = 0; r < 4; r++)
                for (int k = 0; k < 5; k++) c.Rect(198 + k * 5, 26 + r * 5, 3, 3, .58f);
            c.Line(208, 31, 211, 34, .2f);
            c.Line(211, 31, 208, 34, .2f);
            c.Ellipse(Clock.x + 1, Clock.y + 1, 8, 8, .2f);
            c.Ellipse(Clock.x, Clock.y, 7.5f, 7.5f, .16f);
            c.Ellipse(Clock.x, Clock.y, 6, 6, .72f);

            // Lembar peraturan kos di dekat pintu.
            c.Rect(372, 21, 22, 29, .7f);
            c.Rect(374, 23, 18, 3, .36f);
            for (int r = 0; r < 5; r++) c.Rect(374, 29 + r * 4, 14 - (r % 2) * 4, 1, .46f);

            // Pintu sedikit terbuka; celahnya gelap pekat. Kemeja tergantung di balik pintu.
            c.Rect(398, 18, 60, 78, .46f);
            c.Rect(403, 23, 50, 73, .24f);
            c.Rect(408, 28, 40, 26, .2f);
            c.Rect(410, 30, 36, 22, .25f);
            c.Rect(408, 60, 40, 30, .2f);
            c.Rect(410, 62, 36, 28, .25f);
            c.Rect(DoorGap, 23, 2, 73, -1);
            c.Ellipse(447, 58, 1.6f, 1.6f, .62f);
            c.Rect(430, 24, 2, 3, .55f);
            Fill(c, .15f, 424, 28, 438, 28, 446, 34, 444, 40, 441, 38, 441, 66, 421, 66, 421, 38, 418, 40, 416, 34);
            c.Line(431, 29, 431, 64, .1f);

            c.Line(Bulb.x, 0, Bulb.x, Bulb.y - 4, .2f);
            c.Rect((int)Bulb.x - 2, (int)Bulb.y - 5, 5, 3, .35f);
            c.Ellipse(Bulb.x + .5f, Bulb.y, 3, 3.6f, .62f);
            // Pengisi daya tertancap di stopkontak, kabelnya menjulur ke HP Raka.
            c.Rect(176, 58, 10, 12, .62f);
            c.Rect(178, 64, 7, 9, .78f);
            float[] cable = { 181, 73, 180, 96, 168, 106, 116, 116, 90, 138, 76, 168, 72, 186 };
            for (int i = 0; i + 3 < cable.Length; i += 2) c.Line(cable[i], cable[i + 1], cable[i + 2], cable[i + 3], .17f);

            for (int y = TableTop; y < Height; y++)
            {
                float left = 14 - (y - TableTop) * .5f, right = 466 + (y - TableTop) * .5f;
                for (int x = Math.Max(0, (int)left); x < Math.Min(Width, (int)right); x++)
                {
                    float grain = Mathf.PerlinNoise(x * .03f, y * .9f);
                    c.Data[y * Width + x] = .42f + (grain - .5f) * .14f - (grain > .72f ? .05f : 0);
                }
            }
            for (int k = 1; k < 7; k++)
            {
                float y = TableTop + 174 * Mathf.Pow(k / 7f, 1.25f);
                c.Line(14 - (y - TableTop) * .5f, y, 466 + (y - TableTop) * .5f, y, .3f);
            }
            // Mata kayu dan goresan lama di permukaan meja.
            c.Ellipse(418, 120, 7, 2, .32f);
            c.Ellipse(418, 120, 3.5f, 1, .4f);
            c.Ellipse(58, 150, 6, 1.6f, .32f);
            c.Line(380, 238, 420, 232, .34f);
            c.Rect(14, TableTop, 452, 1, .52f);
            c.Rect(14, TableTop + 1, 452, 1, .3f);
        }

        private static void Curtain(PixelCanvas<float> c, int left, int right, int top, int bottom)
        {
            for (int x = left; x < right; x++)
                for (int y = top; y < bottom + (x % 3); y++)
                    c.Set(x, y, x % 3 == 0 ? .3f : .42f + (Mathf.PerlinNoise(x * .3f, y * .05f) - .5f) * .08f);
        }

        /// <summary>Retakan dinding: garis gelap yang berbelok acak dan bercabang sekali.</summary>
        private static void Crack(PixelCanvas<float> c, float x, float y, int length, int seed)
        {
            float bx = 0, by = 0;
            for (int i = 0; i < length; i++)
            {
                float nx = x + (Mathf.PerlinNoise(seed, i * .4f) - .5f) * 3, ny = y + 1;
                c.Line(x, y, nx, ny, .19f);
                if (i == length / 2) { bx = nx; by = ny; }
                x = nx;
                y = ny;
            }
            for (int i = 0; i < length / 3; i++) c.Set((int)bx + i, (int)by + i / 2, .21f);
        }

        /// <summary>
        /// Ayu dan Dimas digambar setiap frame supaya ekspresinya bisa berubah sepanjang malam. Siluet keduanya juga ditulis
        /// ke <paramref name="occluder"/> (boleh null) sebagai benda yang membentuk bayangan di dinding.
        /// </summary>
        public static void DrawPeople(PixelCanvas<float> c, PixelCanvas<float> occluder, float fear)
        {
            Person(c, occluder, AyuHead, "ayu", AyuShirt, false, fear);
            // Potret tim menghadap ke kanan; Dimas duduk di kanan, jadi dibalik supaya menghadap boneka di tengah.
            Person(c, occluder, DimasHead, "dimas", DimasShirt, true, fear);
        }

        /// <summary>Nama ekspresi potret untuk rasa takut 0 (tenang) sampai 1 (ketakutan): biasa, bingung, sedih, lalu kaget.</summary>
        public static string Expression(float fear) =>
            Expressions[fear < .2f ? 0 : fear < .5f ? 1 : fear < .8f ? 2 : 3];

        /// <summary>
        /// Teman di seberang meja: potret buatan tim di atas badan datar, tepi meja menutupi badan bagian bawah.
        /// <paramref name="who"/> adalah nama file potret ("ayu" atau "dimas"); <paramref name="fear"/> memilih ekspresinya.
        /// </summary>
        public static void Person(PixelCanvas<float> c, PixelCanvas<float> occluder, Vector2 head, string who, float shirt, bool mirror, float fear)
        {
            float x = head.x, y = head.y;
            GraySprite portrait = GraySprite.Load("Tokoh/" + who + "-" + Expression(fear) + ".png");
            if (occluder != null)
            {
                Torso(occluder, head, 1);
                portrait.Draw(occluder, head, PortraitAnchor, PortraitScale, 1, 0, 1, true, mirror);
            }
            Torso(c, head, shirt);
            // Lipatan baju di kedua sisi badan.
            c.Line(x - 22, y + 40, x - 18, TableTop, shirt * .7f);
            c.Line(x + 22, y + 40, x + 18, TableTop, shirt * .7f);
            portrait.Draw(c, head, PortraitAnchor, PortraitScale, 1, 0, 1, false, mirror);
        }

        private static void Torso(PixelCanvas<float> c, Vector2 head, float shirt)
        {
            float x = head.x, y = head.y;
            Fill(c, shirt, x - 33, y + 29, x + 33, y + 29, x + 40, TableTop, x - 40, TableTop);
            c.Ellipse(x - 28, y + 33, 7, 6, shirt);
            c.Ellipse(x + 28, y + 33, 7, 6, shirt);
        }

        /// <summary>Jarum jam dinding untuk jam cerita (misalnya 21,1 untuk 21.06); digambar ke albedo setiap frame.</summary>
        public static void DrawClock(PixelCanvas<float> c, float hours)
        {
            float hourAngle = (hours % 12) / 12 * Mathf.PI * 2, minuteAngle = (hours % 1) * Mathf.PI * 2;
            c.Line(Clock.x, Clock.y, Clock.x + Mathf.Sin(hourAngle) * 3.2f, Clock.y - Mathf.Cos(hourAngle) * 3.2f, .1f);
            c.Line(Clock.x, Clock.y, Clock.x + Mathf.Sin(minuteAngle) * 5, Clock.y - Mathf.Cos(minuteAngle) * 5, .1f);
        }

        public static void Fill<T>(PixelCanvas<T> canvas, T value, params float[] xy) where T : struct
        {
            int count = xy.Length / 2;
            for (int i = 0; i < count; i++) scratch[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            canvas.Polygon(scratch, count, value);
        }

        /// <summary>
        /// Pengaruh satu sumber cahaya per piksel: terang di dekat sumber, lalu jatuh sampai nol tepat di <paramref name="reach"/>
        /// (bawaan 3,2 kali radius). Di luar jangkauan itu tidak ada sisa cahaya, jadi kamar benar-benar gelap.
        /// </summary>
        public static float[] LightMap(Vector2 origin, float radius, float reach = 0)
        {
            if (reach <= 0) reach = radius * 3.2f;
            var map = new float[Width * Height];
            float r2 = radius * radius, reach2 = reach * reach;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float dx = x + .5f - origin.x, dy = (y + .5f - origin.y) * 1.15f, d2 = dx * dx + dy * dy;
                    float window = 1 - d2 * d2 / (reach2 * reach2);
                    map[y * Width + x] = window <= 0 ? 0 : 1.15f * r2 / (r2 + d2) * window * window;
                }
            return map;
        }

        private static float[] BuildVignette()
        {
            var map = new float[Width * Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float dx = (x + .5f) / Width * 2 - 1, dy = (y + .5f) / Height * 2 - 1;
                    float d = dx * dx * .85f + dy * dy;
                    map[y * Width + x] = Mathf.Clamp01(1.08f - .62f * d * d);
                }
            return map;
        }

        /// <summary>
        /// Bayangan di dinding dari satu titik cahaya: titik dinding X gelap bila O + (X − O) / scale tertutup benda di
        /// <paramref name="occluder"/>. Dua sampel bersebelahan memberi tepi setengah gelap yang didither menjadi penumbra.
        /// <paramref name="phantom"/> (boleh null) adalah bayangan tanpa pemilik yang langsung digambar di dinding.
        /// Hasil 1 berarti terang penuh; hanya dinding yang terkena, benda di depannya tidak.
        /// </summary>
        public static void CastShadows(float[] occluder, float[] phantom, float[] shadow, Vector2 origin, float scale, float depth)
        {
            Array.Fill(shadow, 1f);
            float inverse = 1 / scale;
            for (int y = StripHeight; y < TableTop; y++)
            {
                float sy = origin.y + (y + .5f - origin.y) * inverse;
                int row = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    int i = row + x;
                    if (occluder[i] > 0) continue;
                    float sx = origin.x + (x + .5f - origin.x) * inverse;
                    float cover = (Sample(occluder, sx - .7f, sy) + Sample(occluder, sx + .7f, sy)) * .5f;
                    if (phantom != null && phantom[i] > cover) cover = phantom[i];
                    if (cover > 0) shadow[i] = 1 - depth * cover;
                }
            }
        }

        private static float Sample(float[] map, float x, float y)
        {
            int ix = (int)x, iy = (int)y;
            if (x < 0 || y < 0 || ix >= Width || iy >= Height) return 0;
            return map[iy * Width + ix];
        }

        /// <summary>
        /// Bayangan keempat di dinding: sosok berleher panjang yang tidak punya pemilik. <paramref name="grow"/> 0 sampai 1
        /// memanjangkan lehernya; <paramref name="reach"/> 0 sampai 1 menjulurkan lengannya ke bayangan boneka.
        /// </summary>
        /// <returns>Tengah kepala bayangan, untuk mata merah yang sesekali menyala.</returns>
        public static Vector2 DrawPhantom(PixelCanvas<float> mask, Vector2 foot, float time, float grow, float reach, float alpha)
        {
            float sway = Mathf.Sin(time * .7f) * 1.5f, neck = 20 + 22 * grow;
            float shoulderY = foot.y - 44, x = foot.x + sway * .3f;
            Fill(mask, alpha, x - 17, shoulderY, x + 16, shoulderY + 1, x + 13, foot.y, x - 14, foot.y);
            mask.Ellipse(x - 15, shoulderY + 3, 5, 4, alpha);
            mask.Ellipse(x + 14, shoulderY + 3, 5, 4, alpha);
            // Leher melengkung ke samping; kepala kecil miring menjauh dari tubuh, nyaris menyentuh plafon.
            Vector2 bend = new Vector2(x - 3 + sway * .5f, shoulderY - neck * .5f);
            Vector2 neckTop = new Vector2(x + 7 + grow * 10 + sway, shoulderY - neck * .82f);
            mask.Quad(x, shoulderY + 2, bend.x, bend.y, 6, 4.5f, alpha);
            mask.Quad(bend.x, bend.y, neckTop.x, neckTop.y, 4.5f, 4, alpha);
            Vector2 head = new Vector2(neckTop.x + 3, neckTop.y - 4);
            mask.Ellipse(head.x, head.y, 6, 7, alpha);
            mask.Ellipse(neckTop.x + 6, neckTop.y - 1, 4, 4, alpha);
            // Lengan panjang menggantung; satu menjulur ke bayangan boneka saat reach naik.
            mask.Quad(x - 17, shoulderY + 4, x - 21, foot.y + 6, 4, 3, alpha);
            Vector2 hand = Vector2.Lerp(new Vector2(x + 19, foot.y + 8), new Vector2(x - 52, shoulderY - 4), reach);
            mask.Quad(x + 16, shoulderY + 4, hand.x, hand.y, 4, 3, alpha);
            for (int k = -1; k <= 1; k++) mask.Line(hand.x, hand.y, hand.x - 5 + k * 3, hand.y + 5 - reach * 10, alpha, 1);
            return head;
        }

        /// <summary>Kontur hitam satu piksel di tepi siluet tokoh dan boneka, seperti garis tinta.</summary>
        public static void Outline(PixelCanvas<Color32> frame, float[] occluder, int top, int bottom)
        {
            Color32[] f = frame.Data;
            for (int y = Math.Max(1, top); y < Math.Min(Height - 1, bottom); y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int i = y * Width + x;
                    if (occluder[i] <= 0) continue;
                    if (occluder[i - 1] <= 0 || occluder[i + 1] <= 0 || occluder[i - Width] <= 0 || (y + 1 < TableTop && occluder[i + Width] <= 0))
                        f[i] = Black;
                }
        }

        /// <summary>
        /// Langit malam di kaca jendela, digambar setelah pencahayaan: cahaya kilang di cakrawala tetap terang
        /// (kota minyak), Km 15 gelap. <paramref name="shadowAge"/> 0 sampai 2,2 detik menggambar sosok yang lewat.
        /// <paramref name="dawn"/> 0 sampai 1 menerangi langit dari cakrawala menjelang Subuh.
        /// </summary>
        public static void DrawWindow(PixelCanvas<Color32> frame, PixelCanvas<float> albedo, float time, bool dark, float shadowAge = -1, float dawn = 0)
        {
            for (int y = (int)Glass.yMin; y < (int)Glass.yMax; y++)
                for (int x = (int)Glass.xMin; x < (int)Glass.xMax; x++)
                {
                    if (albedo.Data[y * Width + x] != 0) continue;
                    bool glow = y >= 69 || (y >= 64 && ((x + y) & 1) == 0) || (y >= 59 && ((x + y) & 3) == 0);
                    Color32 sky = glow && !dark ? Dark : Black;
                    if (dawn > 0 && !dark) sky = Quantize(dawn * (.22f + .5f * (y - Glass.yMin) / Glass.height), x, y);
                    frame.Data[y * Width + x] = sky;
                }
            if (dark) return;
            Fill(frame, Black, 35, 77, 35, 70, 44, 65, 53, 70, 58, 70, 58, 67, 70, 67, 70, 71, 76, 77);
            Fill(frame, Black, 79, 77, 79, 69, 88, 63, 97, 69, 97, 77);
            frame.Rect(108, 53, 2, 24, Black);
            frame.Rect(113, 62, 2, 15, Black);
            frame.Set(101, 67, PixelPalette.Light);
            frame.Set(116, 65, PixelPalette.Light);
            frame.Set(104, 72, PixelPalette.Light);
            int flare = Mathf.FloorToInt(Mathf.PerlinNoise(time * 5, 8) * 3);
            frame.Rect(108, 51 - flare, 2, flare + 2, White);
            frame.Set(108 + (flare & 1), 50 - flare, PixelPalette.Light);
            if (shadowAge < 0 || shadowAge >= 2.2f) return;
            // Lewat di bagian jendela yang tidak tertutup Ayu.
            float sx = Mathf.Lerp(84, 22, shadowAge / 2.2f);
            frame.Ellipse(sx, 55, 5, 6, Black);
            frame.Rect((int)sx - 2, 60, 4, 7, Black);
            Fill(frame, Black, sx - 11, 77, sx - 8, 67, sx + 8, 67, sx + 11, 77);
        }

        /// <summary>Bola lampu menyala; pendar dither di sekelilingnya saat terang penuh.</summary>
        public static void DrawBulb(PixelCanvas<Color32> frame, float lamp, int stripHeight)
        {
            if (lamp <= 0) return;
            frame.Ellipse(Bulb.x + .5f, Bulb.y, 3, 3.6f, White);
            if (lamp < 1) return;
            for (int y = (int)Bulb.y - 9; y <= Bulb.y + 9; y++)
                for (int x = (int)Bulb.x - 10; x <= Bulb.x + 10; x++)
                {
                    float dx = x + .5f - Bulb.x, dy = y + .5f - Bulb.y, d = dx * dx + dy * dy;
                    if (d > 16 && d < 90 && ((x + y) & 1) == 0 && y >= stripHeight) frame.Set(x, y, White);
                }
        }

        /// <summary>Sudut putih berkontur hitam di sekitar benda yang bisa dipilih, sama di semua layar.</summary>
        public static void Brackets(PixelCanvas<Color32> frame, RectInt area)
        {
            int left = area.x - 2, right = area.xMax + 1, top = area.y - 2, bottom = area.yMax + 1;
            for (int pass = 0; pass < 2; pass++)
            {
                int grow = pass == 0 ? 1 : 0;
                Color32 colour = pass == 0 ? Black : White;
                frame.Rect(left - grow, top - grow, 5 + grow * 2 - 1, 1 + grow * 2, colour);
                frame.Rect(left - grow, top - grow, 1 + grow * 2, 5 + grow * 2 - 1, colour);
                frame.Rect(right - 3 - grow, top - grow, 4 + grow * 2, 1 + grow * 2, colour);
                frame.Rect(right - grow, top - grow, 1 + grow * 2, 4 + grow * 2, colour);
                frame.Rect(left - grow, bottom - grow, 4 + grow * 2, 1 + grow * 2, colour);
                frame.Rect(left - grow, bottom - 3 - grow, 1 + grow * 2, 4 + grow * 2, colour);
                frame.Rect(right - 3 - grow, bottom - grow, 4 + grow * 2, 1 + grow * 2, colour);
                frame.Rect(right - grow, bottom - 3 - grow, 1 + grow * 2, 4 + grow * 2, colour);
            }
        }

        /// <summary>Segitiga kecil menunjuk ke bawah di atas kepala tokoh yang sedang bicara.</summary>
        public static void SpeakerMarker(PixelCanvas<Color32> frame, Vector2 head)
        {
            // Tepat di bawah strip status supaya tidak tertutup teks di atasnya.
            int x = (int)head.x, y = Math.Max(13, (int)head.y - 19);
            for (int r = 0; r < 5; r++) frame.Rect(x - 5 + r, y + r, 11 - r * 2, 1, Black);
            for (int r = 0; r < 4; r++) frame.Rect(x - 4 + r, y + r, 9 - r * 2, 1, White);
        }
    }
}

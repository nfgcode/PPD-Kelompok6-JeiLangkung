using System;
using JeiLangkung.Pixel;
using JeiLangkung.Ritual;
using UnityEngine;
using static JeiLangkung.Pixel.PixelPalette;

namespace JeiLangkung.Opening
{
    /// <summary>
    /// Menu dan Scene 1 dalam gaya yang sama dengan meja ritual: gambar 480 x 270 digambar dari kode, cahaya per piksel
    /// dengan bayangan di dinding, lalu didither ke empat abu. Kamar, Ayu, dan Dimas memakai <see cref="KosArt"/>.
    /// Hanya api lilin dan mata entitas yang berwarna.
    /// </summary>
    public sealed class OpeningRenderer : IDisposable
    {
        public const int Width = 480, Height = 270, StripHeight = KosArt.StripHeight, PanelTop = 234;
        /// <summary>Laptop Dimas, catatan Ayu, dan HP Raka di meja; dipakai juga untuk klik.</summary>
        public static readonly RectInt Laptop = new RectInt(204, 102, 72, 58), Notes = new RectInt(122, 128, 68, 30), Phone = new RectInt(58, 186, 26, 36);
        private static readonly RectInt Screen = new RectInt(211, 107, 58, 35);
        /// <summary>Senter HP Raka diarahkan ke meja dan wajah teman di seberang.</summary>
        private static readonly Vector2 Torch = new Vector2(240, 118);
        /// <summary>Senter dan layar laptop sama-sama di tengah meja; bayangan Ayu dan Dimas jatuh ke dinding di belakangnya.</summary>
        private static readonly Vector2 ShadowOrigin = new Vector2(240, 124);
        private const float ShadowScale = 1.35f, ShadowDepth = .9f;
        /// <summary>Menu: boneka berdiri di kanan (titik acuan wajahnya), lilin di depan kirinya, tepi meja di bawah.</summary>
        private static readonly Vector2 MenuHead = new Vector2(352, 105), MenuFlame = new Vector2(282, 196);
        /// <summary>Bayangan boneka menu di dinding: membesar dari nyala lilin, menjulang ke kanan atas.</summary>
        private const float MenuShadowScale = 1.5f;
        private const float MenuScale = .126f;
        private const int MenuTable = 212, MenuLeft = 236;

        private readonly PixelCanvas<float> albedo = new PixelCanvas<float>(Width, Height);
        private readonly PixelCanvas<float> work = new PixelCanvas<float>(Width, Height);
        private readonly PixelCanvas<float> occluder = new PixelCanvas<float>(Width, Height);
        private readonly PixelCanvas<Color32> frame = new PixelCanvas<Color32>(Width, Height);
        private readonly float[] shadow = new float[Width * Height];
        private readonly float[] dollMask = new float[Width * Height];
        private readonly float[] lampLight = KosArt.LightMap(KosArt.Bulb, 190);
        private readonly float[] torchLight = KosArt.LightMap(Torch, 110, 340);
        private readonly float[] screenLight = KosArt.LightMap(new Vector2(240, 128), 40);
        private readonly float[] phoneLight = KosArt.LightMap(KosArt.PhoneCenter, 26);
        private readonly float[] menuLight = KosArt.LightMap(MenuFlame, 120, 330);
        private readonly JumpscareRenderer doll = new JumpscareRenderer();
        private readonly Vector2[] scratch = new Vector2[4];

        public Texture2D Texture { get; }
        /// <summary>Piksel akhir dengan baris teratas di indeks 0.</summary>
        public Color32[] Pixels => frame.Data;

        public OpeningRenderer()
        {
            Texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { name = "Pembuka", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            KosArt.BuildRoom(albedo);
            DrawTableItems(albedo);
        }

        /// <summary>Benda di meja sebelum ritual: laptop Dimas, catatan Ayu, gelas, dan camilan.</summary>
        private static void DrawTableItems(PixelCanvas<float> c)
        {
            // Laptop menghadap Raka: layar disisakan gelap, isinya digambar setelah pencahayaan.
            KosArt.Fill(c, .2f, 198, 150, 282, 150, 290, 162, 190, 162);
            KosArt.Fill(c, .38f, 200, 148, 280, 148, 286, 159, 194, 159);
            for (int row = 0; row < 3; row++)
                for (int x = 202 + row * 2; x < 278 - row * 2; x += 4) c.Rect(x, 150 + row * 3, 2, 1, .26f);
            c.Rect(206, 102, 68, 46, .14f);
            c.Rect(208, 104, 64, 42, .1f);
            // Catatan Ayu terbuka, penuh angka yang dicocokkan dengan laptop.
            KosArt.Fill(c, .25f, 124, 134, 190, 131, 194, 158, 120, 161);
            KosArt.Fill(c, .86f, 123, 132, 188, 129, 192, 156, 119, 159);
            c.Line(155, 130, 156, 157, .55f);
            for (int k = 0; k < 5; k++)
            {
                c.Line(127, 137 + k * 4, 151, 136 + k * 4, .5f);
                c.Line(160, 136 + k * 4, 186 - k, 135 + k * 4, .5f);
            }
            c.Line(175, 162, 196, 150, .2f);
            // Gelas air dan bungkus camilan.
            c.Ellipse(103, 181, 8, 2.5f, .26f);
            c.Rect(96, 160, 13, 21, .5f);
            c.Rect(96, 166, 13, 15, .36f);
            c.Rect(96, 160, 1, 21, .72f);
            c.Ellipse(102, 160, 6, 2, .7f);
            KosArt.Fill(c, .3f, 330, 168, 362, 162, 370, 182, 336, 188);
            KosArt.Fill(c, .62f, 333, 168, 360, 163, 366, 180, 338, 185);
            c.Line(340, 172, 358, 169, .3f);
        }

        /// <summary>
        /// Menu: dinding kos di kanan diterangi satu lilin, bayangan boneka membesar di dinding di belakangnya,
        /// kertas YA/TIDAK di meja. Sisi kiri gelap untuk judul.
        /// </summary>
        public void RenderMenu(float time, OpeningLook look)
        {
            BeginFrame(time, look.ReducedFlicker);
            float amplitude = look.ReducedFlicker ? .05f : .2f;
            float flicker = 1 - amplitude * Mathf.PerlinNoise(time * 6.5f, 2.3f);
            // Mata boneka sesekali menyala sebentar, lalu padam lagi.
            bool eyes = Mathf.Repeat(time, 6.5f) > 5.7f;
            frame.Fill(Black);
            float sway = (Mathf.PerlinNoise(time * 4, 3.3f) - .5f) * (look.ReducedFlicker ? .6f : 2.4f);
            Vector2 origin = MenuFlame + new Vector2(sway, -6);
            for (int y = StripHeight; y < MenuTable; y++)
            {
                float sy = origin.y + (y + .5f - origin.y) / MenuShadowScale;
                for (int x = MenuLeft; x < Width; x++)
                {
                    int i = y * Width + x;
                    float sx = origin.x + (x + .5f - origin.x) / MenuShadowScale;
                    int si = (int)sy * Width + (int)sx;
                    bool shaded = sx >= 0 && sy >= 0 && sx < Width && sy < Height && dollMask[si] > 0;
                    float edge = Mathf.Clamp01((x - MenuLeft) / 50f);
                    float wall = .34f + (Mathf.PerlinNoise(x * .035f + 3, y * .07f) - .5f) * .1f;
                    float light = 1.25f * menuLight[i] * flicker * (shaded ? .1f : 1);
                    frame.Data[i] = Quantize(wall * light * edge * KosArt.Vignette[i], x, y);
                }
            }
            for (int y = MenuTable; y < PanelTop + 36 && y < Height; y++)
                for (int x = MenuLeft; x < Width; x++)
                {
                    int i = y * Width + x;
                    float edge = Mathf.Clamp01((x - MenuLeft) / 40f);
                    float value = (.42f + (Mathf.PerlinNoise(x * .035f, y * .55f) - .5f) * .12f) * edge;
                    if (y == MenuTable || y == MenuTable + 1) value = .3f * edge;
                    // Kertas YA/TIDAK di bawah boneka, dengan garis silang yang sama seperti di meja ritual.
                    float paperLeft = 300 - (y - MenuTable) * .4f, paperRight = 392 + (y - MenuTable) * .4f;
                    if (y > MenuTable + 3 && x > paperLeft && x < paperRight)
                        value = y == MenuTable + 12 || Mathf.Abs(x - (346 + (y - MenuTable) * .05f)) < .6f ? .36f : .88f;
                    // Vignette dilunakkan di meja supaya kertas YA/TIDAK di bawah boneka tetap terbaca.
                    frame.Data[i] = Quantize(value * (.02f + 1.2f * menuLight[i] * flicker) * (.5f + .5f * KosArt.Vignette[i]), x, y);
                }
            doll.RenderStanding(frame, MenuHead, MenuScale, time, .85f * flicker, eyes, true);
            for (int i = 0; i < dollMask.Length; i++) dollMask[i] = doll.Covers(i) ? 1 : 0;
            // Dua pensil bersilang di tengah kertas.
            frame.Line(326, MenuTable + 12, 366, MenuTable + 12, Black, 2);
            frame.Line(332, MenuTable + 6, 360, MenuTable + 18, Dark, 2);
            DrawCandle(time, look.ReducedFlicker);
            frame.Rect(0, 0, Width, StripHeight, Black);
            Finish(look.Dim);
        }

        private void DrawCandle(float time, bool reducedFlicker)
        {
            int x = (int)MenuFlame.x, top = (int)MenuFlame.y + 3;
            frame.Ellipse(x, MenuTable + 2, 9, 3, Quantize(.5f, x, MenuTable + 2));
            for (int y = top; y < MenuTable + 1; y++)
            {
                frame.Rect(x - 3, y, 7, 1, PixelPalette.Light);
                frame.Set(x - 3, y, White);
            }
            frame.Rect(x - 3, top, 7, 1, White);
            frame.Rect(x, top - 2, 1, 2, Black);
            int height = 7 + (Mathf.PerlinNoise(time * 9, 1) > .6f ? 1 : 0) - (reducedFlicker ? 0 : (Mathf.PerlinNoise(time * 7, 5) < .25f ? 1 : 0));
            float sway = (Mathf.PerlinNoise(time * 4, 3.3f) - .5f) * (reducedFlicker ? 1 : 2.4f);
            for (int r = 0; r < height; r++)
            {
                float t = r / (float)height;
                int half = r > 0 && t < .7f ? 1 : 0, cx = x + Mathf.RoundToInt(sway * t * t);
                frame.Rect(cx - half, top - 3 - r, half * 2 + 1, 1, FlameOuter);
            }
            frame.Rect(x, top - 5, 1, 2, FlameInner);
        }

        public void RenderKos(float time, OpeningLook look)
        {
            BeginFrame(time, look.ReducedFlicker);
            Array.Copy(albedo.Data, work.Data, albedo.Data.Length);
            occluder.Fill(0);
            KosArt.DrawClock(work, 21.1f + time / 3600f * 15);
            KosArt.DrawPeople(work, occluder, look.Fear);
            float buzz = look.PhoneBuzz ? (Mathf.Repeat(time, .6f) < .4f ? 1 : .35f) : 0;
            float shake = buzz >= 1 ? (Mathf.Repeat(time * 30, 1) < .5f ? -1 : 1) : 0;
            DrawPhone(work, shake);
            bool laptopOn = look.Lamp > .02f;
            float torch = look.Flashlight ? 1 - (look.ReducedFlicker ? .02f : .06f) * Mathf.PerlinNoise(time * 9, 4.1f) : 0;
            KosArt.CastShadows(occluder.Data, null, shadow, ShadowOrigin, ShadowScale, ShadowDepth);
            float[] a = work.Data, v = KosArt.Vignette;
            for (int y = StripHeight; y < PanelTop; y++)
            {
                int row = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    int i = row + x;
                    // Lampu dari atas tidak membentuk bayangan di dinding; senter dan layar laptop dari tengah meja membentuknya.
                    float cast = (laptopOn ? .35f * screenLight[i] : 0) + torch * 1.6f * torchLight[i];
                    float light = look.Lamp * (.3f + .95f * lampLight[i]) + cast * shadow[i] + (buzz > 0 ? .7f * phoneLight[i] : 0);
                    frame.Data[i] = Quantize(a[i] * light * v[i], x, y);
                }
            }
            KosArt.Outline(frame, occluder.Data, StripHeight, KosArt.TableTop);
            KosArt.DrawWindow(frame, albedo, time, false);
            KosArt.DrawBulb(frame, look.Lamp >= 1 ? 1 : look.Lamp > .5f ? .5f : 0, StripHeight);
            if (laptopOn) DrawScreen(time, look.Lamp);
            if (buzz > 0) DrawPhoneScreen(shake);
            if ((look.Pending & 1) != 0) KosArt.Brackets(frame, Laptop);
            if ((look.Pending & 2) != 0) KosArt.Brackets(frame, Notes);
            if (look.PhoneFocus) KosArt.Brackets(frame, Phone);
            string speaker = look.Speaker?.ToUpperInvariant();
            if (speaker == "AYU") KosArt.SpeakerMarker(frame, KosArt.AyuHead);
            else if (speaker == "DIMAS") KosArt.SpeakerMarker(frame, KosArt.DimasHead);
            frame.Rect(0, 0, Width, StripHeight, Black);
            frame.Rect(0, PanelTop, Width, Height - PanelTop, Black);
            Finish(look.Dim);
        }

        /// <summary>Lembar data di layar laptop; ikut meredup saat lampu turun.</summary>
        private void DrawScreen(float time, float lamp)
        {
            Color32 paper = lamp > .5f ? PixelPalette.Light : Dark, ink = lamp > .5f ? Dark : Black;
            frame.Rect(Screen.x, Screen.y, Screen.width, Screen.height, paper);
            frame.Rect(Screen.x, Screen.y, Screen.width, 4, ink);
            for (int y = Screen.y + 8; y < Screen.yMax - 2; y += 5) frame.Rect(Screen.x + 3, y, Screen.width - 6, 1, ink);
            frame.Rect(Screen.x + 20, Screen.y + 6, 1, Screen.height - 8, ink);
            if (lamp > .5f && Mathf.Repeat(time * 2, 1) < .5f) frame.Rect(Screen.x + 24, Screen.y + 18, 4, 2, White);
        }

        private void DrawPhone(PixelCanvas<float> canvas, float shake)
        {
            PhoneAxes(shake, out Vector2 c, out Vector2 up, out Vector2 side);
            Box(canvas, c + new Vector2(1.5f, 1.5f), up, side, 10.5f, 17.5f, .2f);
            Box(canvas, c, up, side, 10, 17, .13f);
            Box(canvas, c, up, side, 8, 14.5f, .07f);
        }

        /// <summary>Layar HP Raka menyala saat pesan grup warga masuk.</summary>
        private void DrawPhoneScreen(float shake)
        {
            PhoneAxes(shake, out Vector2 c, out Vector2 up, out Vector2 side);
            Box(frame, c, up, side, 8, 14.5f, PixelPalette.Light);
            Box(frame, c + up * 9, up, side, 6, 2.5f, White);
        }

        private static void PhoneAxes(float shake, out Vector2 center, out Vector2 up, out Vector2 side)
        {
            const float tilt = -.26f;
            center = KosArt.PhoneCenter + new Vector2(shake, 0);
            up = new Vector2(Mathf.Sin(tilt), -Mathf.Cos(tilt));
            side = new Vector2(Mathf.Cos(tilt), Mathf.Sin(tilt));
        }

        private void Box<T>(PixelCanvas<T> canvas, Vector2 c, Vector2 up, Vector2 side, float halfWidth, float halfHeight, T value) where T : struct
        {
            scratch[0] = c - side * halfWidth + up * halfHeight;
            scratch[1] = c + side * halfWidth + up * halfHeight;
            scratch[2] = c + side * halfWidth - up * halfHeight;
            scratch[3] = c - side * halfWidth - up * halfHeight;
            canvas.Polygon(scratch, 4, value);
        }

        private void Finish(bool dim)
        {
            if (dim) Dim(frame);
            Texture.SetPixelData(frame.Data, 0);
            Texture.Apply(false);
        }

        public void Dispose()
        {
            if (Texture == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(Texture);
            else UnityEngine.Object.DestroyImmediate(Texture);
        }
    }
}

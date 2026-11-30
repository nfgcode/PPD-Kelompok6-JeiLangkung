using System;
using UnityEngine;
using JeiLangkung.Pixel;
using static JeiLangkung.Pixel.PixelPalette;

namespace JeiLangkung.Ritual
{
    /// <summary>
    /// Kejutan saat lilin terakhir padam: mata menyala di gelap, wajah boneka Jelangkung menerjang sampai memenuhi layar,
    /// gambar putus menjadi derau, lalu layar akhir dengan kepala boneka yang masih mengawasi.
    /// Setiap frame hanya ditentukan oleh detik sejak padam, sehingga pratinjau dan test menghasilkan gambar yang sama.
    /// Warna mengikuti aturan game: empat abu ditambah merah mata entitas.
    /// </summary>
    internal sealed class JumpscareRenderer
    {
        private const int Width = RitualRenderer.Width, Height = RitualRenderer.Height;
        /// <summary>
        /// Satuan wajah per piksel gambar sumber boneka. Titik (0, 0) adalah <see cref="DollSprite.Face"/>, y ke bawah;
        /// pada skala 1 kepala boneka lebih lebar dari layar.
        /// </summary>
        private const float Unit = 2.6f;
        /// <summary>Satuan lokal boneka di meja ritual ke satuan wajah.</summary>
        private const float Doll = Unit / RitualRenderer.DollPixel;
        private const float SocketRx = 50, SocketRy = 40;
        private const float MouthHalf = 150, MouthY = 78, MinGape = .12f, PupilRadius = 13;
        /// <summary>Ukuran boneka di meja ritual dibanding wajah penuh.</summary>
        private const float TableScale = RitualRenderer.DollScale / Doll;
        /// <summary>Batas bawah gambar pada layar akhir; di bawahnya ada teks dan tombol.</summary>
        private const float AfterClip = 162;
        private static readonly Vector2 TableHead = RitualRenderer.FaceAtRest, FullHead = new Vector2(240, 150), AfterHead = new Vector2(240, 118);
        /// <summary>Boneka dari dekat saat jarum dicabut: letak titik wajah dan skala (satu piksel sumber sekitar 0,44 piksel layar).</summary>
        private static readonly Vector2 CloseHead = new Vector2(240, 100);
        private const float CloseScale = .17f;
        /// <summary>Skala saat wajah memenuhi layar: kepala selebar hampir seluruh layar, mata dan mulut tetap terlihat utuh.</summary>
        private const float FullScale = .73f;

        private struct Pose
        {
            public Vector2 Center;
            /// <summary>Tahap boneka: 1 utuh, 2 retak bertambal, 3 tengkorak.</summary>
            public int Stage;
            public float Scale, Tilt, Lit, Gape, Eyes, Glow, Jitter;
            public bool Flash, Glitch, Hands;
            /// <summary>Hanya kepala yang digambar, misalnya di layar akhir.</summary>
            public bool HeadOnly;
            /// <summary>Latar tidak ditimpa: boneka digambar di atas gambar yang sudah ada.</summary>
            public bool Transparent;
        }

        private readonly PixelCanvas<float> value = new PixelCanvas<float>(Width, Height);
        private readonly bool[] red = new bool[Width * Height];
        private Vector2 center;
        private float scale = 1, cos = 1, sin;

        /// <summary>Menggambar frame untuk detik sejak lilin terakhir padam, mulai dari <see cref="JumpscareTimeline.EyesOpen"/>.</summary>
        public void Render(PixelCanvas<Color32> frame, float seconds, bool reduced)
        {
            if (seconds >= JumpscareTimeline.MenuAt) Aftermath(frame, seconds - JumpscareTimeline.MenuAt, reduced);
            else if (seconds >= JumpscareTimeline.StaticStart) Static(frame, seconds - JumpscareTimeline.StaticStart, reduced);
            else Compose(frame, Attack(seconds, reduced), seconds, Height);
        }

        /// <summary>
        /// Boneka dari dekat di atas gelap saat Raka mencabut jarum; tangan Ayu dan Dimas tetap memegang kedua tangannya.
        /// <paramref name="scareAge"/> bernilai 0 atau lebih selama jumpscare ringan: mata menyala, kepala menyentak mendekat, rahang membuka.
        /// </summary>
        public void RenderCloseUp(PixelCanvas<Color32> frame, float time, float scareAge, bool awake, float light, bool reduced)
        {
            var pose = new Pose
            {
                Center = CloseHead + new Vector2(0, Mathf.Sin(time * 1.1f) * .8f),
                Scale = CloseScale,
                Tilt = .012f * Mathf.Sin(time * .7f),
                Stage = 2,
                Lit = light,
                // Setelah jumpscare ringan, mata tetap menyala redup: Si Penunggu masih terjaga.
                Eyes = awake ? 1 : 0,
                Glow = awake ? .5f + .1f * Mathf.Sin(time * 2.3f) : 0,
                Hands = true
            };
            if (scareAge >= 0)
            {
                float punch = Mathf.Clamp01(scareAge / .07f) * Mathf.Exp(-scareAge * 3.4f);
                int tick = Mathf.FloorToInt(time * 60);
                pose.Scale = CloseScale * (1 + .6f * punch);
                pose.Center += new Vector2(0, 46 * punch);
                pose.Tilt += (reduced ? .03f : .13f) * Mathf.Sin(scareAge * 31) * Mathf.Exp(-scareAge * 2.6f);
                pose.Eyes = 1;
                pose.Glow = Mathf.Lerp(.6f, 1.45f, punch);
                pose.Gape = .85f * punch;
                pose.Lit = Mathf.Max(pose.Lit, punch);
                if (!reduced && scareAge < .45f)
                {
                    pose.Glitch = Hash(tick, 5, 2) < .45f;
                    pose.Flash = scareAge < .04f;
                }
            }
            Compose(frame, pose, time, Height + 16);
        }

        /// <summary>
        /// Boneka berdiri tenang, misalnya di menu judul; mata merah hanya saat <paramref name="eyes"/>. Dengan
        /// <paramref name="transparent"/>, latar yang sudah digambar tetap terlihat dan <see cref="Covers"/> menandai siluet boneka.
        /// </summary>
        public void RenderStanding(PixelCanvas<Color32> frame, Vector2 head, float scale, float time, float light, bool eyes, bool transparent = false)
        {
            var pose = new Pose
            {
                Center = head + new Vector2(0, Mathf.Sin(time * .9f) * .8f),
                Scale = scale,
                Tilt = .02f * Mathf.Sin(time * .6f),
                Stage = 1,
                Lit = light,
                Eyes = eyes ? 1 : 0,
                Glow = .7f,
                Transparent = transparent
            };
            Compose(frame, pose, time, Height + 16);
        }

        /// <summary>Benar bila piksel tertutup boneka pada gambar transparan terakhir.</summary>
        internal bool Covers(int index) => value.Data[index] >= 0 || red[index];

        /// <summary>Titik lokal boneka ke layar memakai pose frame terakhir, misalnya untuk jarum yang ikut menyentak.</summary>
        internal Vector2 DollScreen(float x, float y) => DollPoint(x, y);
        /// <summary>Kemiringan pose frame terakhir, dalam radian.</summary>
        internal float Tilt => Mathf.Atan2(sin, cos);
        /// <summary>Titik lokal boneka ke layar pada pose dekat yang diam; dipakai untuk memilih jarum dengan mouse.</summary>
        internal static Vector2 CloseUpRest(float x, float y) => CloseHead + new Vector2(x * Doll, (y - RitualRenderer.FaceY) * Doll) * CloseScale;

        private static Pose Attack(float seconds, bool reduced)
        {
            var pose = new Pose { Stage = 3, Eyes = 1, Glow = 1 };
            Vector2 near = TableHead + new Vector2(0, 8);
            float creep = TableScale * 1.45f;
            if (seconds < JumpscareTimeline.LungeStart)
            {
                // Mata menyala di tempat kepala boneka, berkedip sekali, lalu boneka sedikit mendekat.
                float since = seconds - JumpscareTimeline.EyesOpen;
                float a = Mathf.Clamp01(since / (JumpscareTimeline.LungeStart - JumpscareTimeline.EyesOpen));
                pose.Scale = Mathf.Lerp(TableScale, creep, a * a);
                pose.Center = Vector2.Lerp(TableHead, near, a);
                pose.Lit = Mathf.Lerp(.22f, .45f, a);
                pose.Eyes = since > .24f && since < .31f ? 0 : 1;
                pose.Glow = .8f;
                return pose;
            }
            if (seconds < JumpscareTimeline.Impact)
            {
                // Terjangan: skala naik eksponensial dan makin cepat, seperti benda yang melesat ke wajah pemain.
                float a = (seconds - JumpscareTimeline.LungeStart) / (JumpscareTimeline.Impact - JumpscareTimeline.LungeStart);
                float rush = Mathf.Pow(a, 2.2f);
                pose.Scale = Mathf.Exp(Mathf.Lerp(Mathf.Log(creep), Mathf.Log(FullScale * 1.1f), rush));
                pose.Center = Vector2.Lerp(near, FullHead, rush);
                pose.Tilt = Mathf.Sin(a * Mathf.PI) * (reduced ? .04f : .14f);
                pose.Lit = Mathf.Lerp(.45f, 1, a);
                pose.Gape = Mathf.Lerp(.08f, 1, a);
                pose.Glow = Mathf.Lerp(.9f, 1.5f, a);
                return pose;
            }
            // Wajah memenuhi layar: rahang bergetar membuka-menutup, mata membesar, layar berguncang.
            float hold = seconds - JumpscareTimeline.Impact;
            int tick = Mathf.FloorToInt(seconds * 60);
            pose.Scale = FullScale + .09f * Mathf.Exp(-hold * 9) * Mathf.Cos(hold * 32) + .01f * Mathf.Sin(hold * 47);
            pose.Center = FullHead;
            pose.Tilt = (.05f * Mathf.Sin(hold * 23) + .02f * Mathf.Sin(hold * 61)) * (reduced ? .3f : 1);
            pose.Lit = 1;
            pose.Gape = .62f + .38f * Mathf.Abs(Mathf.Sin(hold * 15));
            pose.Glow = 1.25f + .3f * Mathf.Abs(Mathf.Sin(hold * 9));
            pose.Jitter = 1;
            // Redup halus: tanpa guncangan, kedip terang, maupun glitch.
            if (reduced) return pose;
            float shake = Mathf.Lerp(3, 8, Mathf.Exp(-hold * 4));
            pose.Center += new Vector2((Hash(tick, 1, 4) - .5f) * 2 * shake, (Hash(tick, 2, 4) - .5f) * 1.4f * shake);
            pose.Lit = Hash(tick, 3, 9) < .18f ? .62f : 1;
            pose.Flash = hold < .05f || (hold > .42f && hold < .46f);
            pose.Glitch = Hash(tick, 5, 2) < .4f;
            return pose;
        }

        /// <summary>Gambar putus: derau abu dengan pita bergulir dan bekas mata merah. Redup halus: gelap tanpa derau.</summary>
        private void Static(PixelCanvas<Color32> frame, float seconds, bool reduced)
        {
            int tick = Mathf.FloorToInt(seconds * 60);
            float roll = Mathf.Repeat(seconds * 340, Height + 60) - 30;
            Color32[] f = frame.Data;
            for (int y = 0; y < Height; y++)
            {
                float band = Mathf.Abs(y - roll) < 9 ? .3f : 0;
                for (int x = 0; x < Width; x++)
                    f[y * Width + x] = reduced ? Black : Quantize(Hash(x, y, tick * 7 + 1) * .8f - .12f + band, x, y);
            }
            float left = 1 - seconds / (JumpscareTimeline.MenuAt - JumpscareTimeline.StaticStart);
            if (reduced ? left < .35f : tick % 3 == 1) return;
            DollSprite skull = DollSprite.Get(3);
            Vector2 eyeA = FullHead + FaceUnits(skull.LeftEye) * FullScale, eyeB = FullHead + FaceUnits(skull.RightEye) * FullScale;
            frame.Ellipse(eyeA.x, eyeA.y, 10, 8, EyeRed);
            frame.Ellipse(eyeB.x, eyeB.y, 10, 8, EyeRed);
        }

        /// <summary>Layar akhir: kepala boneka melayang di gelap, mata berdenyut dan sesekali berkedip.</summary>
        private void Aftermath(PixelCanvas<Color32> frame, float seconds, bool reduced)
        {
            var pose = new Pose
            {
                Center = AfterHead + new Vector2(0, Mathf.Sin(seconds * .9f) * 2),
                Stage = 3,
                HeadOnly = true,
                Scale = .2f + .006f * Mathf.Sin(seconds * 1.1f),
                Tilt = .045f * Mathf.Sin(seconds * .55f),
                Lit = .55f * Mathf.Clamp01(seconds / .6f),
                Gape = .22f + .07f * Mathf.Sin(seconds * 1.4f),
                Eyes = Mathf.Repeat(seconds, 3.7f) > 3.55f ? 0 : 1,
                Glow = .95f + .25f * Mathf.Sin(seconds * 2.2f)
            };
            // Sesekali gambar tersentak, tanda Si Penunggu belum pergi.
            if (!reduced && seconds > 1.5f && Mathf.Repeat(seconds, 4.3f) < .12f)
            {
                pose.Center.x += (Hash(Mathf.FloorToInt(seconds * 60), 3, 3) - .5f) * 8;
                pose.Glitch = true;
            }
            Compose(frame, pose, seconds, AfterClip);
        }

        private void Compose(PixelCanvas<Color32> frame, Pose pose, float time, float clip)
        {
            value.Fill(pose.Transparent ? -1 : 0);
            Array.Clear(red, 0, red.Length);
            center = pose.Center;
            scale = pose.Scale;
            cos = Mathf.Cos(pose.Tilt);
            sin = Mathf.Sin(pose.Tilt);
            DrawDoll(pose, time);
            Output(frame, pose, time, clip);
        }

        private Vector2 ToScreen(float fx, float fy) => new Vector2(center.x + (fx * cos - fy * sin) * scale, center.y + (fx * sin + fy * cos) * scale);
        private Vector2 DollPoint(float x, float y) => ToScreen(x * Doll, (y - RitualRenderer.FaceY) * Doll);
        /// <summary>Titik gambar sumber boneka ke satuan wajah.</summary>
        private static Vector2 FaceUnits(Vector2 source) => (source - DollSprite.Face) * Unit;

        /// <summary>
        /// Boneka tahap pose ini pada pose frame: gambar sumber diperbesar tanpa penghalusan, mulut sobek digambar di atasnya
        /// saat menganga, dan pupil merah menyala di kedua mata.
        /// </summary>
        private void DrawDoll(Pose pose, float time)
        {
            DollSprite sprite = DollSprite.Get(pose.Stage);
            float pixel = Unit * scale, inv = 1 / scale, reach = DollSprite.Size * pixel;
            int level = DollSprite.LevelFor(pixel);
            int x0 = Mathf.Max(0, (int)(center.x - reach)), x1 = Mathf.Min(Width - 1, (int)(center.x + reach));
            int y0 = Mathf.Max(0, (int)(center.y - reach)), y1 = Mathf.Min(Height - 1, (int)(center.y + reach));
            Vector2 leftEye = FaceUnits(sprite.LeftEye), rightEye = FaceUnits(sprite.RightEye);
            // Pupil minimal dua piksel layar supaya mata tetap terlihat saat boneka masih jauh.
            float pupil = Mathf.Max(PupilRadius * pose.Glow, 1.8f * inv);
            Vector2 drift = PupilDrift(pose, time);
            float glow = pose.Eyes * pose.Glow * .22f;
            bool eyes = pose.Eyes > .5f, gaping = pose.Gape >= MinGape;
            float bottom = pose.HeadOnly ? DollSprite.NeckY : DollSprite.Size;
            for (int y = y0; y <= y1; y++)
            {
                float dy = y + .5f - center.y;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + .5f - center.x;
                    float fx = (dx * cos + dy * sin) * inv, fy = (-dx * sin + dy * cos) * inv;
                    float sy = DollSprite.Face.y + fy / Unit;
                    if (sy > bottom) continue;
                    float v = sprite.Sample(DollSprite.Face.x + fx / Unit, sy, level);
                    if (v < 0) continue;
                    float lx = fx - leftEye.x, ly = fy - leftEye.y, rx = fx - rightEye.x, ry = fy - rightEye.y;
                    // Cahaya mata menerangi wajah di sekitarnya, tetap dalam abu-abu; bagian yang hitam tetap hitam.
                    if (glow > 0 && v > 0) v += glow * Mathf.Exp(-Mathf.Min(lx * lx + ly * ly, rx * rx + ry * ry) / 11000);
                    if (gaping && Mouth(fx, fy, pose.Gape, out float mouth)) v = mouth;
                    int i = y * Width + x;
                    value.Data[i] = v * pose.Lit;
                    if (!eyes) continue;
                    EyePixel(lx, ly, pupil, drift, x, y, i);
                    EyePixel(rx, ry, pupil, drift, x, y, i);
                }
            }
            if (!pose.Hands) return;
            // Kepalan tangan Ayu dan Dimas menggenggam kedua tangan boneka; lengan mereka berada di luar cahaya.
            float s = scale / CloseScale;
            Vector2 left = FaceUnits(DollSprite.LeftHand), right = FaceUnits(DollSprite.RightHand);
            Fist(ToScreen(left.x, left.y), pose.Lit, s, -1);
            Fist(ToScreen(right.x, right.y), pose.Lit, s, 1);
        }

        /// <summary>Kepalan yang menggenggam tangan boneka: empat ruas jari menghadap kamera, pergelangan memudar ke gelap.</summary>
        private void Fist(Vector2 hand, float lit, float s, int side)
        {
            value.Quad(hand.x + side * 8 * s, hand.y - 4 * s, hand.x + side * 22 * s, hand.y - 16 * s, 12 * s, 9 * s, .2f * lit);
            value.Ellipse(hand.x, hand.y, 10 * s, 8.5f * s, .44f * lit);
            value.Ellipse(hand.x - side * 1.5f * s, hand.y - 2 * s, 8 * s, 5.5f * s, .6f * lit);
            for (int k = -1; k <= 2; k++)
            {
                float x = hand.x + (k * 4.2f - 2) * s;
                value.Line(x, hand.y - 4 * s, x, hand.y + 5 * s, .3f * lit, Mathf.Max(1, s));
            }
        }

        /// <summary>Pupil merah di dalam rongga mata; <paramref name="dx"/> dan <paramref name="dy"/> dihitung dari tengah mata.</summary>
        private void EyePixel(float dx, float dy, float pupil, Vector2 drift, int x, int y, int i)
        {
            if (dx * dx / (SocketRx * SocketRx) + dy * dy / (SocketRy * SocketRy) >= 1) return;
            float px = dx - drift.x, py = dy - drift.y;
            // Kilau kecil di kiri atas pupil membuat mata terlihat basah dan hidup.
            float gx = px + pupil * .35f, gy = py + pupil * .35f;
            if (gx * gx + gy * gy < pupil * pupil * .05f) { value.Data[i] = 1; return; }
            float q = px * px / (pupil * pupil) + py * py / (pupil * pupil * .72f);
            if (q < 1 || (q < 3.4f && ((x + y) & 1) == 0)) red[i] = true;
        }

        private static Vector2 PupilDrift(Pose pose, float time)
        {
            if (pose.Jitter <= 0) return new Vector2(Mathf.Sin(time * .7f) * 6, 0);
            int tick = Mathf.FloorToInt(time * 60);
            return new Vector2((Hash(tick, 11, 7) - .5f) * 8, (Hash(tick, 12, 7) - .5f) * 6);
        }

        /// <summary>Mulut yang sobek melebar saat boneka menganga: rongga hitam dengan gigi runcing di atas senyum gambar aslinya.</summary>
        private static bool Mouth(float fx, float fy, float gape, out float shade)
        {
            shade = 0;
            if (fx <= -MouthHalf || fx >= MouthHalf || fy < MouthY - 80 || fy > MouthY + 160) return false;
            float across = fx / MouthHalf, width = Mathf.Pow(1 - across * across, .7f);
            float middle = MouthY + .0011f * fx * fx + Tri(fx / 18) * 5 * (1 - Mathf.Clamp01(gape * 3));
            float tear = Tri(fx / 15) * 5 * gape;
            float upper = middle - gape * 54 * width - 1.5f + tear, lower = middle + gape * 76 * width + 1.5f - tear;
            if (fy < upper - 4 || fy > lower + 4) return false;
            // Pinggir sobekan yang tertimpa cahaya.
            if (fy < upper || fy > lower) { shade = .84f; return true; }
            float cell = (fx + MouthHalf) / 26;
            int n = (int)cell;
            float f = cell - n, length = (24 + 18 * Hash(n, 17, 3)) * gape * width, depth = fy - upper;
            if (f > .07f && depth < length * (1 - Mathf.Abs(2 * f - 1))) { shade = Mathf.Lerp(.96f, .6f, depth / Mathf.Max(1, length)); return true; }
            cell += .5f;
            n = (int)cell;
            f = cell - n;
            length = (18 + 14 * Hash(n, 29, 3)) * gape * width;
            depth = lower - fy;
            if (f > .07f && depth < length * (1 - Mathf.Abs(2 * f - 1))) { shade = Mathf.Lerp(.92f, .55f, depth / Mathf.Max(1, length)); return true; }
            return true;
        }

        private void Output(PixelCanvas<Color32> frame, Pose pose, float time, float clip)
        {
            int tick = Mathf.FloorToInt(time * 60);
            Color32[] f = frame.Data;
            float[] v = value.Data;
            Color32 empty = pose.Flash ? White : Black;
            for (int y = 0; y < Height; y++)
            {
                int shift = pose.Glitch ? RowShift(tick, y) : 0, row = y * Width;
                // Hanya layar akhir yang memudar ke bawah, memberi tempat untuk teks dan tombol.
                float fade = clip >= Height ? 1 : Mathf.Clamp01((clip - y) / 16);
                for (int x = 0; x < Width; x++)
                {
                    int sx = x - shift, i = row + x;
                    if ((uint)sx >= Width || fade <= 0) { f[i] = empty; continue; }
                    int source = row + sx;
                    if (red[source] && fade > .5f) { f[i] = EyeRed; continue; }
                    if (pose.Transparent && v[source] < 0) continue;
                    float shade = v[source] * fade;
                    // Kilatan: seluruh gambar terdorong ke terang seperti foto yang terlalu terang, bukan dibalik, supaya tengkorak putih tetap menyilaukan.
                    f[i] = Quantize(pose.Flash ? .5f + .5f * shade : shade, x, y);
                }
            }
        }

        /// <summary>Tiga pita mendatar yang bergeser, berganti setiap frame.</summary>
        private static int RowShift(int tick, int y)
        {
            for (int band = 0; band < 3; band++)
            {
                int top = (int)(Hash(tick, band, 31) * Height), size = 3 + (int)(Hash(tick, band, 37) * 16);
                if (y >= top && y < top + size) return Mathf.RoundToInt((Hash(tick, band, 41) - .5f) * 44);
            }
            return 0;
        }

        /// <summary>Gelombang segitiga -1 sampai 1 dengan periode 1.</summary>
        private static float Tri(float x) => Mathf.Abs((x - Mathf.Floor(x)) * 2 - 1) * 2 - 1;

        /// <summary>Angka semu-acak 0 sampai 1 yang selalu sama untuk masukan yang sama.</summary>
        private static float Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)a * 374761393u + (uint)b * 668265263u + (uint)c * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }
    }
}

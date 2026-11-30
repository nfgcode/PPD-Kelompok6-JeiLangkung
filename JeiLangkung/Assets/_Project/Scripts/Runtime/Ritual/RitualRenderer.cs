using System;
using UnityEngine;
using JeiLangkung.Pixel;
using static JeiLangkung.Pixel.PixelPalette;

namespace JeiLangkung.Ritual
{
    /// <summary>
    /// Meja ritual 480 x 270. Cahaya lilin dihitung per piksel, membentuk bayangan Ayu, Dimas, dan boneka di dinding,
    /// lalu didither ke empat tingkat abu (K-09, K-21). Hanya api lilin dan mata entitas yang berwarna.
    /// </summary>
    public sealed class RitualRenderer : IDisposable
    {
        public const int Width = 480, Height = 270, StripHeight = KosArt.StripHeight, PanelTop = 234;
        /// <summary>Alas lilin: dua di belakang kertas, dua di depan.</summary>
        public static readonly Vector2Int[] CandleBases = { new Vector2Int(138, 126), new Vector2Int(342, 126), new Vector2Int(132, 226), new Vector2Int(348, 226) };
        /// <summary>Titik silang garis kertas tempat dua pensil Charlie Charlie bertumpu, seperti sketsa storyboard Scene 2.</summary>
        private static readonly Vector2 Cross = new Vector2(240, 158);
        /// <summary>
        /// Sudut pensil atas pada bidang kertas: 0 searah garis tegak. YA berada di kiri atas dan kanan bawah,
        /// TIDAK di kanan atas dan kiri bawah, sehingga kedua ujung pensil selalu menunjuk jawaban yang sama.
        /// </summary>
        private const float YaAngle = -Mathf.PI / 4, TidakAngle = Mathf.PI / 4;
        /// <summary>Kedalaman kertas tampak lebih pendek karena meja dilihat miring; panjang setengah pensil di bidang kertas.</summary>
        private const float Foreshorten = .62f, PencilHalf = 42;
        /// <summary>Baju Ayu terang dan baju Dimas gelap supaya keduanya terpisah dari dinding.</summary>
        private const float AyuShirt = KosArt.AyuShirt, DimasShirt = KosArt.DimasShirt;
        private static readonly Vector2 PhoneCenter = KosArt.PhoneCenter;
        /// <summary>Ayu dan Dimas duduk di seberang meja; posisi kepala mereka.</summary>
        private static readonly Vector2 AyuHead = KosArt.AyuHead, DimasHead = KosArt.DimasHead;
        /// <summary>Lilin belakang menerangi dinding dan wajah dari bawah; lilin depan menerangi kertas.</summary>
        private const float BackRadius = 100, FrontRadius = 60, PhoneRadius = 26;
        /// <summary>Penguat cahaya lilin; wajah dan dinding dekat lilin terang, sisanya tetap jatuh ke hitam.</summary>
        private const float CandleExposure = 1.25f;
        /// <summary>Bayangan dinding: titik asal di antara nyala lilin belakang, pembesaran, dan kegelapan bayangan.</summary>
        private static readonly Vector2 ShadowOrigin = new Vector2(240, 112);
        private const float ShadowScale = 1.55f, ShadowDepth = .9f;
        /// <summary>Kaki bayangan keempat di dinding: berdiri di balik bahu Dimas, lehernya menjulur di samping kepalanya.</summary>
        private static readonly Vector2 PhantomFoot = new Vector2(318, 98);
        /// <summary>Bar genggaman mendatar di tepi depan meja, di bawah kertas; satuan piksel gambar.</summary>
        internal const int BarLeft = 160, BarRight = 320, BarTop = 219, BarBottom = 227;
        /// <summary>Bola lampu kamar yang mati sejak pemadaman; menyala lagi saat listrik kembali.</summary>
        private static readonly Vector2 Bulb = KosArt.Bulb;
        /// <summary>Detik sejak lampu berubah sampai mulai berkedip, dan lama kedipan sebelum menyala atau padam tetap.</summary>
        public const float LampDelay = .7f, LampFlicker = 1.1f;
        /// <summary>Akhir diusir kasar: lama pensil menulis TINGGAL sebelum lilin padam dan kejutan dimulai.</summary>
        public const float BanishPreroll = 3.4f;
        /// <summary>Baris tulisan pensil di bawah kotak YA/TIDAK.</summary>
        private const int WriteTop = 195;
        /// <summary>
        /// Pegas pensil atas: kekakuan saat ragu dan merayap, kekakuan saat berayun ke jawaban, dan rasio redaman.
        /// Redaman di bawah 1 membuat pensil sedikit melewati jawaban lalu kembali, seperti benda yang bertumpu di satu titik.
        /// </summary>
        private const float CreepStiffness = 12, SwingStiffness = 70, Damping = .42f;
        /// <summary>Skala boneka dan jarak titik acuan lokal (0, 0) di bawah garis tangan yang dipegang Ayu dan Dimas.</summary>
        internal const float DollScale = 1, Reach = 56 * DollScale;
        /// <summary>Tengah garis kedua tangan boneka di belakang kertas; boneka berayun di sekitar titik ini.</summary>
        internal static readonly Vector2 Pivot = new Vector2(240, 66);
        /// <summary>Satuan lokal boneka per piksel gambar sumber, dan tinggi titik acuan wajah dalam satuan lokal (y negatif ke atas).</summary>
        internal const float DollPixel = .17f, FaceY = -69;
        /// <summary>Titik acuan wajah boneka di layar saat diam.</summary>
        public static Vector2 FaceAtRest => Pivot + new Vector2(0, Reach + FaceY * DollScale);

        private readonly PixelCanvas<float> albedo = new PixelCanvas<float>(Width, Height);
        private readonly PixelCanvas<float> work = new PixelCanvas<float>(Width, Height);
        private readonly PixelCanvas<float> occluder = new PixelCanvas<float>(Width, Height);
        private readonly PixelCanvas<float> phantom = new PixelCanvas<float>(Width, Height);
        private readonly PixelCanvas<Color32> frame = new PixelCanvas<Color32>(Width, Height);
        private readonly float[] shadow = new float[Width * Height];
        private readonly JumpscareRenderer scare = new JumpscareRenderer();
        private readonly float[][] candleLight = new float[RitualFlow.CandleCount][];
        private readonly float[] phoneLight, lampLight;
        private readonly float[] intensity = new float[RitualFlow.CandleCount];
        private readonly float[] smokeStart = new float[RitualFlow.CandleCount];
        private readonly Vector2[] scratch = new Vector2[16];
        /// <summary>Kanvas tujuan gambar boneka dan lengan: albedo, atau siluet penghalang cahaya untuk bayangan.</summary>
        private PixelCanvas<float> target;
        private bool silhouette;
        private Vector2 tip;
        private DollSprite doll = DollSprite.Get(1);
        private float angle, eyesUntil, cos = 1, sin;
        private float charlieAngle, charlieVelocity, charlieRest, charlieFrom, charlieTurn;
        private int answeredCount, charlieQuestion;
        private bool pencilYaStarted;
        /// <summary>Tengah kepala bayangan keempat pada frame ini, atau NaN bila tidak tampak.</summary>
        private Vector2 phantomHead;

        public Texture2D Texture { get; }
        /// <summary>Piksel akhir dengan baris teratas di indeks 0.</summary>
        public Color32[] Pixels => frame.Data;

        public RitualRenderer()
        {
            Texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { name = "Meja ritual", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < candleLight.Length; i++) candleLight[i] = KosArt.LightMap(FlameOrigin(i), IsFront(i) ? FrontRadius : BackRadius);
            phoneLight = KosArt.LightMap(PhoneCenter, PhoneRadius);
            lampLight = KosArt.LightMap(Bulb, 190);
            target = work;
            BuildRoom();
            Reset();
        }

        public void Reset()
        {
            tip = Pivot + new Vector2(0, Reach);
            angle = 0;
            eyesUntil = -10;
            answeredCount = 0;
            charlieAngle = charlieVelocity = charlieRest = charlieFrom = charlieTurn = 0;
            charlieQuestion = -1;
            pencilYaStarted = false;
            for (int i = 0; i < smokeStart.Length; i++) smokeStart[i] = -1;
        }

        public void Render(RitualFlow flow, float time, float deltaTime, RitualView view)
        {
            BeginFrame(time, view.ReducedFlicker);
            if (flow.Stage == RitualStage.Warning)
            {
                frame.Fill(Black);
                Upload();
                return;
            }
            float scareSeconds = ScareSeconds(flow, view);
            bool dark = scareSeconds >= 0;
            // Setelah sesaat gelap total, kejutan mengambil alih seluruh layar termasuk strip dan panel.
            if (scareSeconds >= JumpscareTimeline.EyesOpen)
            {
                scare.Render(frame, scareSeconds, view.ReducedFlicker);
                Upload();
                return;
            }
            if (flow.Needles != null)
            {
                RenderCloseUp(flow, time, view);
                return;
            }
            // Layar judul babak: gelap total, judul ditulis oleh UI di atasnya.
            if (flow.Stage == RitualStage.Playing && flow.Step.kind == RitualStepKind.Chapter)
            {
                frame.Fill(Black);
                Upload();
                return;
            }
            bool banishing = flow.Stage == RitualStage.Banished && !dark;
            UpdateDoll(flow, time, deltaTime, banishing);
            float lamp = LampLevel(flow, view.ReducedFlicker);
            Array.Copy(albedo.Data, work.Data, albedo.Data.Length);
            occluder.Fill(0);
            phantom.Fill(0);
            KosArt.DrawClock(work, ClockHours(flow));
            KosArt.DrawPeople(work, occluder, Fear(flow, lamp));
            float door = DoorOpening(flow);
            if (door > 0) work.Rect(KosArt.DoorGap, 23, 2 + Mathf.RoundToInt(door * 9), 73, -1);
            DrawCandles(flow);
            DrawGlass(flow, time);
            float buzz = Buzz(flow);
            DrawPhone(buzz, time);
            DrawPaperText(flow, view, banishing);
            DrawCharliePencils();
            DrawDoll();
            UpdateIntensity(flow, time, view.ReducedFlicker, dark, banishing);
            DrawPhantom(flow, time, lamp);
            Vector2 origin = ShadowOrigin + new Vector2((intensity[1] - intensity[0]) * 8, 0);
            KosArt.CastShadows(occluder.Data, phantom.Data, shadow, origin, ShadowScale, ShadowDepth);
            // Saat semua lilin padam, ambien nol: gelap total.
            Shade(dark ? 0 : lamp * .3f, buzz > 0 ? .7f : 0, lamp * .95f);
            KosArt.Outline(frame, occluder.Data, StripHeight, KosArt.TableTop);
            // Kilang di cakrawala tetap menyala walaupun kamar gelap; hanya hilang saat kejutan.
            float dawnAge = flow.SignAge(RitualSign.Dawn);
            KosArt.DrawWindow(frame, albedo, time, dark, flow.SignAge(RitualSign.WindowShadow), dawnAge < 0 ? 0 : Mathf.Clamp01(dawnAge / 6));
            if (lamp > 0) KosArt.DrawBulb(frame, lamp, StripHeight);
            if (buzz > 0) DrawPhoneScreen(buzz, time);
            if (!dark) DrawFlames(flow, time, banishing);
            DrawSmoke(flow, time);
            float stare = flow.SignAge(RitualSign.DollStare);
            bool eyes = (time < eyesUntil && Mathf.Repeat(time * 5, 1) < .7f) || (stare >= 0 && stare < .85f) || banishing;
            if (eyes && !dark && lamp <= 0) DrawDollEyes();
            if (door >= 1 && lamp <= 0 && !dark && Mathf.Repeat(time, 6.5f) < 2.6f && AnyCandle()) DrawDoorEyes();
            if (!dark) DrawPhantomEyes(flow, time);
            DrawStrip(flow);
            frame.Rect(0, PanelTop, Width, Height - PanelTop, Black);
            if (flow.Grip != null) DrawBar(flow.Grip, time, view.Steer);
            if (flow.Stage == RitualStage.Playing && flow.Step.kind == RitualStepKind.LightCandles) DrawCandleFocus(flow, view.HoveredCandle);
            if (view.Paused) Dim(frame);
            Upload();
        }

        /// <summary>Detik dalam urutan kejutan, atau negatif bila belum gelap.</summary>
        private static float ScareSeconds(RitualFlow flow, RitualView view)
        {
            if (view.OutSeconds < 0) return flow.Stage == RitualStage.CandlesOut ? 0 : -1;
            if (flow.Stage == RitualStage.CandlesOut) return view.OutSeconds;
            if (flow.Stage == RitualStage.Banished) return view.OutSeconds - BanishPreroll;
            return -1;
        }

        public static Vector2 CandleTop(int candle, float wax)
        {
            Vector2Int b = CandleBases[candle];
            return new Vector2(b.x, b.y - BodyHeight(candle, wax));
        }

        private static bool IsFront(int candle) => candle >= 2;
        private static int BodyHeight(int candle, float wax) => wax <= 0 ? 2 : Math.Max(3, Mathf.RoundToInt((IsFront(candle) ? 21 : 15) * wax));
        private static Vector2 FlameOrigin(int candle) => CandleTop(candle, .8f) + new Vector2(0, IsFront(candle) ? -4 : -3);
        private bool AnyCandle() => intensity[0] + intensity[1] + intensity[2] + intensity[3] > 0;

        private void Upload()
        {
            Texture.SetPixelData(frame.Data, 0);
            Texture.Apply(false);
        }

        /// <summary>
        /// Jam di dinding dan di strip status: jam babak ditambah waktu lilin yang berjalan, 15 kali lebih cepat supaya
        /// malam terasa berlalu (Babak 4 berakhir menjelang Subuh).
        /// </summary>
        public static float ClockHours(RitualFlow flow)
        {
            float hours = 21.4f;
            string clock = flow.Clock;
            int dot = string.IsNullOrEmpty(clock) ? -1 : clock.IndexOf('.');
            if (dot > 0 && int.TryParse(clock.Substring(0, dot), out int h) && int.TryParse(clock.Substring(dot + 1), out int m)) hours = h + m / 60f;
            return (hours + flow.Candles.Elapsed * 15 / 3600f) % 24;
        }

        /// <summary>Jam cerita sebagai teks, misalnya "23.52".</summary>
        public static string ClockText(RitualFlow flow)
        {
            int minutes = Mathf.RoundToInt(ClockHours(flow) * 60);
            return $"{minutes / 60 % 24:00}.{minutes % 60:00}";
        }

        /// <summary>Rasa takut Ayu dan Dimas: naik tiap babak dan saat bayangan keempat terlihat, turun sesaat ketika lampu menyala.</summary>
        internal static float Fear(RitualFlow flow, float lamp)
        {
            float fear = flow.ChapterNumber <= 1 ? Mathf.Min(.4f, flow.Answers.Count * .2f) : flow.ChapterNumber == 2 ? .55f : .7f;
            float shadowAge = flow.SignAge(RitualSign.FourthShadow);
            if (shadowAge >= 0 && lamp < .5f) fear = Mathf.Max(fear, .9f);
            if (flow.Stage == RitualStage.Banished) fear = 1;
            if (lamp >= 1 && flow.Stage != RitualStage.Complete && flow.LampAge < 6) fear = 0;
            return fear;
        }

        private static float DoorOpening(RitualFlow flow)
        {
            float age = flow.SignAge(RitualSign.DoorOpen);
            return age < 0 ? 0 : Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / 3));
        }

        /// <summary>
        /// Tahap boneka di meja: utuh sampai ia tersentak di Babak 2, retak bertambal sampai akhir Babak 3, tengkorak di
        /// Babak 4, lalu utuh lagi setelah Subuh dan lampu menyala. Pergantian jatuh pada saat cahaya berkedip.
        /// </summary>
        public static int DollStage(RitualFlow flow)
        {
            if (flow.ChapterNumber >= 3) return flow.SignAge(RitualSign.Dawn) >= 0 && flow.Lamp ? 1 : 3;
            if (flow.ChapterNumber == 2) return 2;
            return flow.SignAge(RitualSign.DollStare) >= .3f ? 2 : 1;
        }

        private void BuildRoom()
        {
            PixelCanvas<float> c = albedo;
            KosArt.BuildRoom(c);

            // Kertas Charlie Charlie: garis silang membagi empat kotak, YA dan TIDAK berseberangan secara diagonal.
            Fill(c, .27f, 174, 118, 310, 118, 326, 216, 158, 216);
            Fill(c, .9f, 172, 116, 308, 116, 324, 214, 156, 214);
            for (int y = 116; y < 215; y++)
                for (int x = 156; x < 325; x++)
                    if (c.Data[y * Width + x] > .85f) c.Data[y * Width + x] = .9f + (Mathf.PerlinNoise(x * .21f, y * .21f) - .5f) * .05f;
            for (int x = 172; x < 309; x++) c.Set(x, (int)Cross.y + Mathf.RoundToInt((Mathf.PerlinNoise(x * .08f, 4) - .5f) * 1.6f), .34f);
            for (int y = 120; y < 211; y++) c.Set((int)Cross.x + Mathf.RoundToInt((Mathf.PerlinNoise(9, y * .08f) - .5f) * 1.6f), y, .34f);
            PixelFont.Draw(c, "YA", 194, 131, .16f, 2);
            PixelFont.Draw(c, "TIDAK", 247, 131, .16f, 2);
            PixelFont.Draw(c, "TIDAK", 173, 175, .16f, 2);
            PixelFont.Draw(c, "YA", 270, 175, .16f, 2);

            for (int i = 0; i < CandleBases.Length; i++)
            {
                Vector2Int b = CandleBases[i];
                float rx = IsFront(i) ? 11 : 8, ry = IsFront(i) ? 4 : 3;
                c.Ellipse(b.x + 1, b.y + 1.5f, rx + 1, ry + 1, .26f);
                c.Ellipse(b.x, b.y, rx, ry, .6f);
                c.Ellipse(b.x, b.y - .5f, rx * .6f, ry * .55f, .7f);
            }
            // Korek api dan batang bekas di dekat lilin kiri belakang.
            c.Rect(84, 134, 15, 8, .58f);
            c.Rect(84, 134, 15, 2, .3f);
            c.Line(103, 141, 116, 144, .62f);
            c.Rect(101, 140, 2, 2, .1f);
        }

        private void Fill<T>(PixelCanvas<T> canvas, T value, params float[] xy) where T : struct
        {
            int count = xy.Length / 2;
            for (int i = 0; i < count; i++) scratch[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            canvas.Polygon(scratch, count, value);
        }

        /// <summary>Ayu dan Dimas memegang kedua tangan boneka, jadi boneka berayun di sekitar garis tangan itu; rontaan entitas memiringkannya.</summary>
        private void UpdateDoll(RitualFlow flow, float time, float deltaTime, bool banishing)
        {
            doll = DollSprite.Get(DollStage(flow));
            if (flow.Answers.Count > answeredCount)
            {
                answeredCount = flow.Answers.Count;
                eyesUntil = time + .9f;
            }
            float angleTarget = Mathf.Sin(time * 1.3f) * .03f;
            float stare = flow.SignAge(RitualSign.DollStare);
            // Tanda kecil: boneka tersentak dan matanya menyala sesaat.
            if (stare >= 0 && stare < .85f) angleTarget = Mathf.Sin(stare * 38) * .16f * (1 - stare / .85f);
            if (flow.Grip != null)
            {
                angleTarget = flow.Grip.Strain * .38f;
                if (!flow.Grip.Inside) angleTarget += (Mathf.PerlinNoise(time * 9, 1.7f) - .5f) * .16f;
            }
            // Saat pensil menulis sendiri, boneka bergetar seolah ikut menggerakkannya.
            bool writing = flow.Stage == RitualStage.Playing && flow.Step.kind == RitualStepKind.Write && flow.Phase == QuestionPhase.Answering;
            if (writing || banishing) angleTarget += (Mathf.PerlinNoise(time * 14, 3.3f) - .5f) * (banishing ? .5f : .18f);
            angle += (angleTarget - angle) * (1 - Mathf.Exp(-deltaTime * 10));
            cos = Mathf.Cos(angle);
            sin = Mathf.Sin(angle);
            tip = Pivot + new Vector2(-Reach * sin, Reach * cos);
            UpdateCharlie(flow, time, deltaTime, writing);
        }

        /// <summary>
        /// Pensil atas bertumpu di atas pensil bawah dan digerakkan pegas menuju sudut sasaran, sehingga geraknya punya
        /// kelembaman: ragu dan bergetar, merayap pelan ke jawaban yang salah, berhenti, lalu berayun ke jawaban, sedikit
        /// melewatinya, dan diam. Tanda PencilYa memutarnya ke YA tanpa pertanyaan.
        /// </summary>
        private void UpdateCharlie(RitualFlow flow, float time, float deltaTime, bool writing)
        {
            RitualStep step = flow.Step;
            bool asked = flow.Stage == RitualStage.Playing && step.kind == RitualStepKind.Question && flow.Phase != QuestionPhase.Waiting;
            float pencilYa = flow.SignAge(RitualSign.PencilYa);
            float target, stiffness = CreepStiffness;
            if (pencilYa >= 0 && !asked)
            {
                if (!pencilYaStarted)
                {
                    pencilYaStarted = true;
                    PlanTurn(YaAngle);
                }
                target = TravelTarget(Mathf.Clamp01(pencilYa / 2.2f), time, out stiffness);
                if (pencilYa >= 2.2f) charlieRest = charlieFrom + charlieTurn;
            }
            else if (asked)
            {
                if (charlieQuestion != flow.StepIndex)
                {
                    charlieQuestion = flow.StepIndex;
                    PlanTurn(step.answer == RitualAnswer.Ya ? YaAngle : TidakAngle);
                }
                target = TravelTarget(flow.PencilTravel, time, out stiffness);
                if (flow.Phase == QuestionPhase.Answered) charlieRest = charlieFrom + charlieTurn;
            }
            else
            {
                // Diam di jawaban terakhir dengan getar sangat halus; bergetar kuat saat pensil di kertas menulis sendiri.
                target = charlieRest + (Mathf.PerlinNoise(time * 1.3f, 2) - .5f) * .02f
                         + (writing ? (Mathf.PerlinNoise(time * 18, 8) - .5f) * .12f : 0);
            }
            Spring(target, stiffness, deltaTime);
        }

        /// <summary>Rencana putaran pensil atas dari posisinya sekarang ke jawaban.</summary>
        private void PlanTurn(float target)
        {
            charlieFrom = charlieRest;
            // Pensil simetris, jadi putaran setengah lingkaran menunjuk kotak yang sama; ambil putaran terpendek.
            charlieTurn = Mathf.Repeat(target - charlieFrom + Mathf.PI / 2, Mathf.PI) - Mathf.PI / 2;
            // Jawaban sama dengan posisi pensil sekarang: pensil tetap berputar setengah lingkaran supaya terlihat menjawab.
            if (Mathf.Abs(charlieTurn) < .1f) charlieTurn = Mathf.PI;
        }

        /// <summary>
        /// Sudut sasaran sepanjang perjalanan jawaban (0 sampai 1). Jawaban yang salah berada seperempat putaran dari jawaban;
        /// pensil hanya merayap sebagian ke sana, seolah ada yang menahan, lalu berbalik.
        /// </summary>
        private float TravelTarget(float travel, float time, out float stiffness)
        {
            float answer = charlieFrom + charlieTurn;
            float wrong = answer + (charlieTurn < 0 ? 1 : -1) * Mathf.PI / 2;
            float creepEnd = Mathf.Lerp(charlieFrom, wrong, .55f);
            float tremble = (Mathf.PerlinNoise(time * 9, 4) - .5f) * .09f;
            stiffness = CreepStiffness;
            if (travel < .18f) return charlieFrom + tremble;
            if (travel < .5f) return Mathf.Lerp(charlieFrom, creepEnd, Mathf.SmoothStep(0, 1, (travel - .18f) / .32f)) + tremble * .6f;
            if (travel < .6f) return creepEnd + tremble;
            stiffness = SwingStiffness;
            return Mathf.Lerp(creepEnd, answer, Mathf.SmoothStep(0, 1, Mathf.Clamp01((travel - .6f) / .14f)));
        }

        /// <summary>
        /// Pegas teredam menuju sudut sasaran, dihitung dalam langkah kecil supaya stabil pada frame yang tersendat.
        /// Tanpa waktu berjalan (pratinjau satu frame), pensil langsung berada di sasaran.
        /// </summary>
        private void Spring(float target, float stiffness, float deltaTime)
        {
            if (deltaTime <= 0)
            {
                charlieAngle = target;
                charlieVelocity = 0;
                return;
            }
            float damping = 2 * Damping * Mathf.Sqrt(stiffness);
            int steps = Mathf.CeilToInt(Mathf.Min(deltaTime, .1f) / (1 / 240f));
            float h = Mathf.Min(deltaTime, .1f) / steps;
            for (int i = 0; i < steps; i++)
            {
                charlieVelocity += (stiffness * (target - charlieAngle) - damping * charlieVelocity) * h;
                charlieAngle += charlieVelocity * h;
            }
        }

        /// <summary>
        /// Tulisan pensil di bawah kotak YA/TIDAK, huruf demi huruf, dengan garis tidak rata seperti ditulis tangan yang gemetar.
        /// Saat diusir kasar, TINGGAL tertulis cepat selama pembukaan akhir.
        /// </summary>
        private void DrawPaperText(RitualFlow flow, RitualView view, bool banishing)
        {
            string text = flow.PaperText;
            if (string.IsNullOrEmpty(text)) return;
            int shown = flow.PaperShown;
            if (flow.Stage == RitualStage.Banished)
                shown = banishing ? Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0, view.OutSeconds) / (BanishPreroll * .7f) * text.Length), 0, text.Length) : text.Length;
            int scale = text.Length <= 8 ? 2 : 1;
            int width = PixelFont.Measure(text, scale), x = 240 - width / 2;
            for (int i = 0; i < shown && i < text.Length; i++)
            {
                int y = WriteTop + Mathf.RoundToInt((Mathf.PerlinNoise(i * .9f, 2.4f) - .5f) * 3) - (scale - 1) * 3;
                string letter = text[i].ToString();
                PixelFont.Draw(work, letter, x + i * PixelFont.Advance * scale, y, .1f, scale);
                if (scale == 1) PixelFont.Draw(work, letter, x + i * PixelFont.Advance + 1, y, .1f, 1);
            }
        }

        /// <summary>Dua pensil bersilang di titik tengah kertas: pensil bawah diam di garis mendatar, pensil atas bertumpu di atasnya.</summary>
        private void DrawCharliePencils()
        {
            Pencil(Cross + new Vector2(1, 1), Mathf.PI / 2, .22f, true);
            Pencil(Cross, Mathf.PI / 2, 0, false);
            // Pensil atas sedikit terangkat saat berputar cepat: bayangannya menjauh dari pensil.
            float lift = Mathf.Min(2.5f, Mathf.Abs(charlieVelocity) * .8f);
            Pencil(Cross + new Vector2(1 + lift * .5f, 2 + lift), charlieAngle, .22f, true);
            Pencil(Cross + new Vector2(0, -1 - lift * .4f), charlieAngle, 0, false);
        }

        /// <summary>Pensil di bidang kertas; dengan shadow, hanya bayangan gelapnya yang digambar.</summary>
        private void Pencil(Vector2 center, float angle, float shade, bool shadow)
        {
            var along = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle) * Foreshorten);
            float half = PencilHalf * along.magnitude;
            along.Normalize();
            Vector2 tipEnd = center + along * half, tail = center - along * half;
            if (shadow)
            {
                work.Line(tail.x, tail.y, tipEnd.x, tipEnd.y, shade, 5);
                return;
            }
            Vector2 side = new Vector2(-along.y, along.x);
            Vector2 cone = tipEnd - along * 9, eraser = tail + along * 5, ferrule = tail + along * 8;
            // Garis tepi gelap supaya pensil terbaca di atas kertas putih, termasuk saat cahaya lilin redup.
            work.Line(tail.x - along.x, tail.y - along.y, cone.x, cone.y, .1f, 6);
            Triangle(cone + side * 3.2f, cone - side * 3.2f, tipEnd + along * 1.5f, .1f);
            work.Line(ferrule.x, ferrule.y, cone.x, cone.y, .66f, 4);
            work.Line(ferrule.x + side.x, ferrule.y + side.y, cone.x + side.x, cone.y + side.y, .9f);
            work.Line(tail.x, tail.y, eraser.x, eraser.y, .42f, 4);
            work.Line(eraser.x, eraser.y, ferrule.x, ferrule.y, .94f, 4);
            Triangle(cone + side * 2, cone - side * 2, tipEnd, .86f);
            Vector2 lead = tipEnd - along * 3;
            work.Line(lead.x, lead.y, tipEnd.x, tipEnd.y, .08f, 2);
        }

        private void Triangle(Vector2 a, Vector2 b, Vector2 c, float value)
        {
            scratch[0] = a;
            scratch[1] = b;
            scratch[2] = c;
            work.Polygon(scratch, 3, value);
        }

        private Vector2 Local(float x, float y)
        {
            x *= DollScale;
            y *= DollScale;
            return new Vector2(tip.x + x * cos - y * sin, tip.y + x * sin + y * cos);
        }

        /// <summary>Nilai gambar boneka; saat menulis siluet, semua bagian bernilai 1.</summary>
        private float V(float value) => silhouette ? 1 : value;

        /// <summary>Titik pada gambar sumber boneka ke layar, mengikuti ayunan boneka.</summary>
        private Vector2 SpritePoint(Vector2 source) =>
            Local((source.x - DollSprite.Face.x) * DollPixel, FaceY + (source.y - DollSprite.Face.y) * DollPixel);

        /// <summary>
        /// Boneka dan lengan Ayu serta Dimas yang memegang kedua tangannya. Digambar dua kali: sebagai siluet penghalang cahaya
        /// (untuk bayangan di dinding) lalu sebagai gambar biasa. Raka adalah sudut pandang kamera.
        /// </summary>
        private void DrawDoll()
        {
            target = occluder;
            silhouette = true;
            DrawDollParts();
            target = work;
            silhouette = false;
            DrawDollParts();
        }

        private void DrawDollParts()
        {
            Vector2 ayu = SpritePoint(DollSprite.LeftHand), dimas = SpritePoint(DollSprite.RightHand);
            // Lengan tidak ikut membentuk bayangan dinding: bayangannya akan menutup seluruh dinding tengah
            // sehingga bayangan boneka dan bayangan keempat tidak terbaca.
            if (!silhouette)
            {
                Arm(AyuHead + new Vector2(28, 33), ayu, 9, 10, 8, AyuShirt);
                Arm(DimasHead + new Vector2(-28, 35), dimas, 9, 10, 8, DimasShirt);
            }
            doll.Draw(target, Local(0, FaceY), DollPixel * DollScale, cos, sin, 1, silhouette);
            if (silhouette) return;
            Hand(ayu, .58f);
            Hand(dimas, .56f);
        }

        /// <summary>Lengan dua ruas; siku jatuh ke bawah layar supaya terbaca sebagai lengan, bukan papan.</summary>
        private void Arm(Vector2 shoulder, Vector2 hand, float bend, float startWidth, float endWidth, float value)
        {
            Vector2 along = hand - shoulder, normal = new Vector2(-along.y, along.x).normalized;
            if (normal.y < 0) normal = -normal;
            Vector2 elbow = Vector2.Lerp(shoulder, hand, .5f) + normal * bend;
            float middle = (startWidth + endWidth) / 2;
            Vector2 toElbow = (elbow - hand).normalized;
            Vector2 wrist = hand + toElbow * 4, cuff = hand + toElbow * 6;
            // Kontur gelap di bawah lengan supaya tetap terbaca di depan dinding yang sama gelapnya.
            target.Quad(shoulder.x, shoulder.y, elbow.x, elbow.y, startWidth + 2, middle + 2, V(.03f));
            target.Quad(elbow.x, elbow.y, wrist.x, wrist.y, middle + 2, endWidth + 2, V(.03f));
            target.Quad(shoulder.x, shoulder.y, elbow.x, elbow.y, startWidth, middle, V(value));
            target.Ellipse(elbow.x, elbow.y, middle / 2, middle / 2, V(value));
            target.Quad(elbow.x, elbow.y, wrist.x, wrist.y, middle, endWidth, V(value));
            target.Quad(cuff.x, cuff.y, wrist.x, wrist.y, endWidth + 1, endWidth + 1, V(value * .75f));
        }

        private void Hand(Vector2 at, float value)
        {
            target.Ellipse(at.x, at.y, 5.5f, 4.5f, V(value));
            if (silhouette) return;
            Vector2 across = new Vector2(cos, sin), down = new Vector2(-sin, cos);
            for (int i = -1; i <= 2; i++)
            {
                Vector2 a = at + across * (i * 2.4f - 1) - down * 3, b = a + down * 6;
                work.Line(a.x, a.y, b.x, b.y, value * .74f);
            }
        }

        private void DrawCandles(RitualFlow flow)
        {
            for (int i = 0; i < CandleBases.Length; i++)
            {
                int order = flow.OrderOf(i);
                float wax = order < 0 ? 1 : flow.Candles.Wax(order);
                Vector2Int b = CandleBases[i];
                int half = IsFront(i) ? 3 : 2, height = BodyHeight(i, wax);
                int top = b.y - height;
                work.Rect(b.x - half, top, half * 2 + 1, height, .84f);
                work.Rect(b.x - half, top, 1, height, .95f);
                work.Rect(b.x + half, top, 1, height, .66f);
                work.Rect(b.x - half, top, half * 2 + 1, 1, .92f);
                if (wax > 0) work.Rect(b.x - half + 1, top + 2, 1, Math.Min(height - 2, 4), .97f);
                work.Rect(b.x, top - 2, 1, 2, .08f);
            }
        }

        private void DrawGlass(RitualFlow flow, float time)
        {
            const float x = 102, top = 160;
            work.Ellipse(x + 1, top + 21, 8, 2.5f, .26f);
            work.Rect((int)x - 6, (int)top, 13, 21, .5f);
            work.Rect((int)x - 6, (int)top + 6, 13, 15, .36f);
            work.Rect((int)x - 6, (int)top, 1, 21, .72f);
            float age = flow.SignAge(RitualSign.GlassRipple);
            work.Ellipse(x, top + 6, 6, 2, .58f);
            if (age >= 0 && age < 3.5f)
            {
                float phase = Mathf.Repeat(time * 6, 1);
                work.Ellipse(x, top + 6, 6 * phase, 2 * phase, .3f);
                work.Ellipse(x, top + 6, 4 * phase, 1.2f * phase, .72f);
            }
            work.Ellipse(x, top, 6, 2, .7f);
            work.Ellipse(x, top, 4.5f, 1.2f, .45f);
        }

        /// <summary>HP bergetar sesaat saat tanda PhoneBuzz, dan layarnya tetap menyala selama Raka membaca chat.</summary>
        private static float Buzz(RitualFlow flow)
        {
            if (flow.Stage == RitualStage.Playing && flow.Step.kind == RitualStepKind.Phone) return .6f;
            float age = flow.SignAge(RitualSign.PhoneBuzz);
            if (age < 0 || age > 2.4f) return 0;
            return Mathf.Repeat(age, .6f) < .4f ? 1 : .35f;
        }

        private static void PhoneAxes(float shake, out Vector2 center, out Vector2 up, out Vector2 side)
        {
            const float tilt = -.26f;
            center = PhoneCenter + new Vector2(shake, 0);
            up = new Vector2(Mathf.Sin(tilt), -Mathf.Cos(tilt));
            side = new Vector2(Mathf.Cos(tilt), Mathf.Sin(tilt));
        }

        private static float PhoneShake(float buzz, float time) => buzz >= 1 ? (Mathf.Repeat(time * 30, 1) < .5f ? -1 : 1) : 0;

        private void DrawPhone(float buzz, float time)
        {
            PhoneAxes(PhoneShake(buzz, time), out Vector2 c, out Vector2 up, out Vector2 side);
            Box(work, c + new Vector2(1.5f, 1.5f), up, side, 10.5f, 17.5f, .2f);
            Box(work, c, up, side, 10, 17, .13f);
            Box(work, c, up, side, 8, 14.5f, .07f);
        }

        /// <summary>HP menyala tanpa notifikasi apa pun: layar kosong yang dingin.</summary>
        private void DrawPhoneScreen(float buzz, float time)
        {
            PhoneAxes(PhoneShake(buzz, time), out Vector2 c, out Vector2 up, out Vector2 side);
            Box(frame, c, up, side, 8, 14.5f, PixelPalette.Light);
            Box(frame, c + up * 12, up, side, 8, 1.5f, White);
        }

        private void Box<T>(PixelCanvas<T> canvas, Vector2 c, Vector2 up, Vector2 side, float halfWidth, float halfHeight, T value) where T : struct
        {
            scratch[0] = c - side * halfWidth + up * halfHeight;
            scratch[1] = c + side * halfWidth + up * halfHeight;
            scratch[2] = c + side * halfWidth - up * halfHeight;
            scratch[3] = c - side * halfWidth - up * halfHeight;
            canvas.Polygon(scratch, 4, value);
        }

        private void UpdateIntensity(RitualFlow flow, float time, bool reducedFlicker, bool dark, bool banishing)
        {
            float gustAge = flow.SignAge(RitualSign.Gust);
            float gust = gustAge >= 0 && gustAge < 2.6f ? 1 - .6f * Mathf.Sin(gustAge / 2.6f * Mathf.PI) : 1;
            if (banishing) gust = .55f + .3f * Mathf.PerlinNoise(time * 11, 2);
            for (int i = 0; i < intensity.Length; i++)
            {
                int order = flow.OrderOf(i);
                float wax = order < 0 ? 0 : flow.Candles.Wax(order);
                if (dark || flow.CandlesBlown || order < 0 || wax <= 0) { intensity[i] = 0; continue; }
                float amplitude = reducedFlicker ? .05f : .2f, level = 1;
                // Lilin yang hampir habis meredup dan berkedip lebih keras sebagai peringatan.
                if (wax < .2f) { level = .45f + .55f * wax / .2f; amplitude *= 2; }
                intensity[i] = level * gust * (1 - amplitude * Mathf.PerlinNoise(time * 6.5f + i * 7.3f, i * 3.1f));
            }
        }

        /// <summary>
        /// Bayangan keempat: muncul perlahan, lehernya makin panjang selama malam, dan lengannya menjulur ke bayangan boneka.
        /// Hanya ada saat lampu padam; listrik yang kembali menghapusnya.
        /// </summary>
        private void DrawPhantom(RitualFlow flow, float time, float lamp)
        {
            phantomHead = new Vector2(float.NaN, float.NaN);
            float age = flow.SignAge(RitualSign.FourthShadow);
            if (age < 0 || lamp >= .5f || flow.Stage == RitualStage.Complete) return;
            float reachAge = flow.SignAge(RitualSign.ShadowReach);
            float reach = reachAge < 0 ? 0 : Mathf.SmoothStep(0, 1, Mathf.Clamp01(reachAge / 5));
            float grow = Mathf.Clamp01(age / 50) + (flow.ChapterNumber >= 3 ? .5f : 0);
            phantomHead = KosArt.DrawPhantom(phantom, PhantomFoot, time, Mathf.Clamp01(grow), reach, Mathf.Clamp01(age / 3));
        }

        /// <summary>Bayangan keempat sesekali membuka mata: dua titik merah di kepala bayangan, makin sering saat lengannya menjulur.</summary>
        private void DrawPhantomEyes(RitualFlow flow, float time)
        {
            float age = flow.SignAge(RitualSign.FourthShadow);
            if (float.IsNaN(phantomHead.x) || age < 6 || !AnyCandle()) return;
            bool reaching = flow.SignAge(RitualSign.ShadowReach) >= 0;
            if (Mathf.Repeat(time, reaching ? 3.5f : 7) > (reaching ? 1.6f : 1.2f)) return;
            int x = Mathf.RoundToInt(phantomHead.x), y = Mathf.RoundToInt(phantomHead.y);
            frame.Set(x - 2, y, EyeRed);
            frame.Set(x + 2, y, EyeRed);
        }

        private void Shade(float ambient, float phone, float lamp = 0)
        {
            float[] a = work.Data, l0 = candleLight[0], l1 = candleLight[1], l2 = candleLight[2], l3 = candleLight[3], lb = lampLight, s = shadow, v = KosArt.Vignette;
            Color32[] f = frame.Data;
            float i0 = intensity[0], i1 = intensity[1], i2 = intensity[2], i3 = intensity[3];
            for (int y = StripHeight; y < PanelTop; y++)
            {
                int row = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    int i = row + x;
                    float candles = (i0 * l0[i] + i1 * l1[i] + i2 * l2[i] + i3 * l3[i]) * s[i] * CandleExposure;
                    float light = ambient + candles + phone * phoneLight[i] + lamp * lb[i];
                    f[i] = Greys[Level(a[i] * light * v[i], x, y)];
                }
            }
        }

        private void DrawFlames(RitualFlow flow, float time, bool banishing)
        {
            float leanAge = flow.SignAge(RitualSign.FlameLean), gustAge = flow.SignAge(RitualSign.Gust);
            float lean = leanAge >= 0 && leanAge < 4 ? Mathf.Sin(Mathf.Clamp01(leanAge / 4) * Mathf.PI) * 3 : 0;
            if (gustAge >= 0 && gustAge < 2.6f) lean += Mathf.Sin(gustAge / 2.6f * Mathf.PI) * 5;
            if (banishing) lean += 4 + Mathf.Sin(time * 9) * 2;
            for (int i = 0; i < CandleBases.Length; i++)
            {
                if (intensity[i] <= 0) continue;
                float wax = flow.Candles.Wax(flow.OrderOf(i));
                Vector2 top = CandleTop(i, wax);
                bool weak = wax < .2f || intensity[i] < .5f;
                int x = (int)top.x, y = (int)top.y - 2;
                int height = (IsFront(i) ? 6 : 5) - (weak ? 2 : 0) + (Mathf.PerlinNoise(time * 9, i) > .62f ? 1 : 0);
                float sway = (Mathf.PerlinNoise(time * 4, i * 5.1f) - .5f) * 2;
                for (int r = 0; r < height; r++)
                {
                    float t = r / (float)height;
                    int cx = x + Mathf.RoundToInt((sway - lean) * t * t);
                    int half = r > 0 && r < height - 2 && IsFront(i) ? 1 : 0;
                    frame.Rect(cx - half, y - r, half * 2 + 1, 1, FlameOuter);
                }
                if (!weak) frame.Rect(x, y - 2, 1, 2, FlameInner);
            }
        }

        private void DrawSmoke(RitualFlow flow, float time)
        {
            for (int i = 0; i < CandleBases.Length; i++)
            {
                int order = flow.OrderOf(i);
                bool burned = order >= 0 && (flow.Candles.Wax(order) <= 0 || flow.CandlesBlown || flow.Stage == RitualStage.CandlesOut);
                if (!burned) { smokeStart[i] = -1; continue; }
                if (smokeStart[i] < 0) smokeStart[i] = time;
                Vector2 top = CandleTop(i, flow.CandlesBlown ? flow.Candles.Wax(order) : 0);
                for (int p = 0; p < 6; p++)
                {
                    float age = time - smokeStart[i] - p * .45f;
                    if (age < 0 || age > 3) continue;
                    int x = (int)(top.x + Mathf.Sin(age * 3 + p) * 2), y = (int)(top.y - 4 - age * 9);
                    frame.Set(x, y, age < 1.5f ? PixelPalette.Light : Dark);
                }
            }
        }

        private void DrawDollEyes()
        {
            Vector2 left = SpritePoint(doll.LeftEye), right = SpritePoint(doll.RightEye);
            frame.Rect((int)left.x - 1, (int)left.y, 3, 2, EyeRed);
            frame.Rect((int)right.x - 1, (int)right.y, 3, 2, EyeRed);
        }

        /// <summary>Sepasang mata merah di gelap celah pintu yang terbuka.</summary>
        private void DrawDoorEyes()
        {
            int x = KosArt.DoorGap + 2;
            frame.Rect(x, 44, 2, 1, EyeRed);
            frame.Rect(x + 5, 44, 2, 1, EyeRed);
        }

        private void DrawStrip(RitualFlow flow)
        {
            frame.Rect(0, 0, Width, StripHeight, Black);
            if (flow.LitCount == 0 && flow.Stage == RitualStage.Playing) return;
            for (int order = 0; order < RitualFlow.CandleCount; order++)
            {
                int x = 418 + order * 15;
                frame.Rect(x, 4, 12, 4, Dark);
                float wax = order < flow.LitCount ? flow.Candles.Wax(order) : 0;
                if (order < flow.LitCount && flow.Stage != RitualStage.CandlesOut && !flow.CandlesBlown)
                    frame.Rect(x, 4, Mathf.CeilToInt(12 * wax), 4, wax < .2f ? PixelPalette.Light : White);
            }
        }

        /// <summary>
        /// Bar mendatar: genggaman (kurung putih) digeser kiri-kanan mengikuti kepala boneka. Panah di atas bar berkedip
        /// menandai arah rontaan berikutnya. Panah di kedua ujung menyala sesuai arah yang ditekan; garis bawah adalah kemajuan.
        /// </summary>
        private void DrawBar(GripBar grip, float time, float steer)
        {
            const int w = BarRight - BarLeft, h = BarBottom - BarTop;
            frame.Rect(BarLeft - 15, BarTop - 2, w + 30, h + 4, PixelPalette.Light);
            frame.Rect(BarLeft - 13, BarTop, w + 26, h, Black);
            frame.Rect(BarLeft - 1, BarTop, 1, h, Dark);
            frame.Rect(BarRight, BarTop, 1, h, Dark);
            int zoneX = BarLeft + Mathf.RoundToInt(grip.ZoneLeft * w), zoneW = Mathf.RoundToInt(grip.ZoneSize * w);
            if (grip.Inside) frame.Rect(zoneX, BarTop + 1, zoneW, h - 2, PixelPalette.Light);
            else frame.Checker(zoneX, BarTop + 1, zoneW, h - 2, Dark, Black);
            frame.Rect(zoneX - 1, BarTop - 1, 2, h + 2, White);
            frame.Rect(zoneX + zoneW - 1, BarTop - 1, 2, h + 2, White);
            if (grip.Warning && Mathf.Repeat(time * 7, 1) < .65f)
            {
                int tx = BarLeft + Mathf.RoundToInt(grip.Target * w);
                frame.Rect(tx - 3, BarTop - 7, 7, 1, White);
                frame.Rect(tx - 2, BarTop - 6, 5, 1, White);
                frame.Rect(tx - 1, BarTop - 5, 3, 1, White);
                frame.Rect(tx, BarTop - 4, 1, 1, White);
            }
            int jitter = grip.Inside ? 0 : (Mathf.Repeat(time * 24, 1) < .5f ? -1 : 1);
            float mx = BarLeft + grip.Marker * w + jitter, my = BarTop + h / 2f;
            frame.Ellipse(mx, my, 4.5f, 3.6f, White);
            frame.Rect((int)mx - 2, (int)my - 1, 1, 1, Black);
            frame.Rect((int)mx + 1, (int)my - 1, 1, 1, Black);
            Arrow(BarLeft - 8, -1, steer < -.1f);
            Arrow(BarRight + 7, 1, steer > .1f);
            frame.Rect(BarLeft, BarBottom + 3, w, 3, Dark);
            frame.Rect(BarLeft, BarBottom + 3, Mathf.RoundToInt(grip.Progress * w), 3, White);
        }

        private void Arrow(int x, int direction, bool active)
        {
            Color32 value = active ? White : Dark;
            int mid = BarTop + (BarBottom - BarTop) / 2;
            for (int r = -3; r <= 3; r++)
            {
                int length = 4 - Math.Abs(r);
                // Ujung runcing menghadap arah panah: kiri untuk panah kiri, kanan untuk panah kanan.
                frame.Rect(direction < 0 ? x + 2 - length : x - 1, mid + r, length, 1, value);
            }
        }

        /// <summary>Terang lampu kamar saat listrik kembali: gelap sesaat, berkedip seperti listrik yang baru kembali, lalu menyala tetap.</summary>
        public static float LampLevel(float seconds, bool reducedFlicker)
        {
            if (seconds < LampDelay) return 0;
            float t = seconds - LampDelay;
            if (t >= LampFlicker) return 1;
            if (reducedFlicker) return Mathf.SmoothStep(0, 1, t / LampFlicker);
            return t < .1f || (t > .32f && t < .4f) || t > .62f ? 1 : 0;
        }

        /// <summary>Terang lampu dari keadaan alur: menyala berkedip saat listrik kembali, padam berkedip saat listrik putus lagi.</summary>
        public static float LampLevel(RitualFlow flow, bool reducedFlicker)
        {
            if (flow.LampAge < 0) return flow.Lamp ? 1 : 0;
            float on = LampLevel(flow.LampAge, reducedFlicker);
            return flow.Lamp ? on : 1 - on;
        }

        /// <summary>
        /// Boneka dari dekat saat Raka mencabut jarum. Terang boneka mengikuti nyala lilin yang tersisa.
        /// Jarum ikut bergerak bersama pose, termasuk saat jumpscare ringan.
        /// </summary>
        private void RenderCloseUp(RitualFlow flow, float time, RitualView view)
        {
            NeedleBoard board = flow.Needles;
            UpdateIntensity(flow, time, view.ReducedFlicker, false, false);
            float sum = 0;
            int lit = 0;
            for (int i = 0; i < intensity.Length; i++) if (intensity[i] > 0) { sum += intensity[i]; lit++; }
            float light = lit == 0 ? .3f : .45f + .55f * sum / lit;
            scare.RenderCloseUp(frame, time, board.ScareAge, board.Scared, light, view.ReducedFlicker);
            DrawNeedles(board, view.SelectedNeedle, time);
            DrawStrip(flow);
            frame.Rect(0, PanelTop, Width, Height - PanelTop, Black);
            DrawNeedleCount(board);
            if (view.Paused) Dim(frame);
            Upload();
        }

        /// <summary>Titik ujung jarum pada pose dekat yang diam, untuk memilih jarum dengan mouse.</summary>
        internal static Vector2 NeedleHeadAtRest(int needle, out Vector2 entry)
        {
            Vector3 n = NeedleLayout.Points[needle];
            entry = JumpscareRenderer.CloseUpRest(n.x, n.y);
            return entry + new Vector2(Mathf.Cos(n.z), Mathf.Sin(n.z)) * NeedleLayout.Visible;
        }

        private void DrawNeedles(NeedleBoard board, int selected, float time)
        {
            float tilt = scare.Tilt;
            for (int i = 0; i < NeedleBoard.Count; i++)
            {
                Vector3 n = NeedleLayout.Points[i];
                Vector2 entry = scare.DollScreen(n.x, n.y);
                if (board.IsRemoved(i))
                {
                    frame.Rect((int)entry.x, (int)entry.y, 2, 2, Black);
                    continue;
                }
                var along = new Vector2(Mathf.Cos(n.z + tilt), Mathf.Sin(n.z + tilt));
                var side = new Vector2(-along.y, along.x);
                float pull = board.Pull(i);
                // Jarum yang sedang ditarik bergetar sedikit, seperti tertahan badan boneka.
                float shake = board.Active == i ? (Mathf.Repeat(time * 36, 1) < .5f ? .7f : -.7f) : 0;
                Vector2 head = entry + along * (NeedleLayout.Visible + pull * NeedleLayout.Travel) + side * shake;
                frame.Line(entry.x + 1, entry.y + 1, head.x + 1, head.y + 1, Black);
                frame.Line(entry.x, entry.y, head.x, head.y, White);
                frame.Rect((int)head.x - 2, (int)head.y - 2, 4, 4, Black);
                frame.Rect((int)head.x - 1, (int)head.y - 1, 2, 2, White);
                if (i != selected || Mathf.Repeat(time * 3, 1) > .75f) continue;
                int x = (int)head.x, y = (int)head.y;
                Corner(x - 5, y - 5, 1, 1);
                Corner(x + 5, y - 5, -1, 1);
                Corner(x - 5, y + 5, 1, -1);
                Corner(x + 5, y + 5, -1, -1);
            }
        }

        /// <summary>Sepuluh tanda kecil di strip atas: terisi untuk jarum yang sudah tercabut.</summary>
        private void DrawNeedleCount(NeedleBoard board)
        {
            for (int i = 0; i < NeedleBoard.Count; i++)
            {
                int x = 8 + i * 6;
                frame.Rect(x, 4, 3, 5, i < board.Removed ? White : Dark);
            }
        }

        private void DrawCandleFocus(RitualFlow flow, int hovered)
        {
            int candle = hovered >= 0 && !flow.IsLit(hovered) ? hovered : -1;
            for (int i = 0; candle < 0 && i < RitualFlow.CandleCount; i++) if (!flow.IsLit(i)) candle = i;
            if (candle < 0) return;
            Vector2Int b = CandleBases[candle];
            int height = BodyHeight(candle, 1), left = b.x - 8, right = b.x + 8, top = b.y - height - 9, bottom = b.y + 5;
            Corner(left, top, 1, 1);
            Corner(right, top, -1, 1);
            Corner(left, bottom, 1, -1);
            Corner(right, bottom, -1, -1);
        }

        private void Corner(int x, int y, int dx, int dy)
        {
            frame.Rect(dx > 0 ? x : x - 3, y, 4, 1, White);
            frame.Rect(x, dy > 0 ? y : y - 3, 1, 4, White);
        }

        public void Dispose()
        {
            if (Texture == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(Texture);
            else UnityEngine.Object.DestroyImmediate(Texture);
        }
    }
}

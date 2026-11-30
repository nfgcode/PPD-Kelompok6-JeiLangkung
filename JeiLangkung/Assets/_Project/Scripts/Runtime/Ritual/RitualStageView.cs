using JeiLangkung.Figma;
using JeiLangkung.Pixel;
using UnityEngine;
using UnityEngine.UI;

namespace JeiLangkung.Ritual
{
    /// <summary>
    /// Gambar ritual dari Figma tim: meja Charlie Charlie dilihat dari atas (papan, kertas YA/TIDAK, dua pensil, empat lilin di
    /// sudut, lilin besar sebagai sisa waktu) dan kamar belajar dengan rak mainan untuk mencari kertas petunjuk. Semua posisi dalam
    /// satuan desain Figma 640 x 360.
    /// </summary>
    internal sealed class RitualStageView
    {
        /// <summary>Kotak empat lilin kecil: kiri atas, kanan atas, kiri bawah, kanan bawah (sama dengan urutan lilin di aturan).</summary>
        public static readonly Rect[] Candles = { new Rect(38, 24, 35, 43), new Rect(362, 24, 35, 43), new Rect(38, 189, 35, 43), new Rect(362, 189, 35, 43) };
        private static readonly Vector2[] Glows = { new Vector2(19, 5), new Vector2(344, 5), new Vector2(20, 166), new Vector2(344, 170) };
        /// <summary>Titik silang dua pensil di tengah kertas.</summary>
        private static readonly Vector2 Cross = new Vector2(217.5f, 141.5f);
        /// <summary>Bar genggaman mendatar di bawah papan.</summary>
        public const float BarX = 90, BarY = 244, BarW = 260, BarH = 14;
        /// <summary>Lilin besar di kanan papan: sisa seluruh waktu lilin babak ini.</summary>
        private const float BigX = 427, BigBottom = 287, BigW = 38, BigBody = 126;
        /// <summary>Boneka di rak kanan bawah gambar kamar.</summary>
        private static readonly Rect ShelfDoll = new Rect(261, 43, 84, 84);

        private readonly RectTransform table, room, barGroup, dollGroup, highlight, clock;
        private readonly RawImage[] candleImages = new RawImage[4], glows = new RawImage[4];
        private readonly RawImage pencil, pencilShadow, bigFlame, tableDoll, shelfDoll, phantom;
        private readonly RectTransform bigMask;
        private readonly Image tableDark, roomDark, zone, marker, progress, warnArrow, leftArrow, rightArrow;
        private readonly Image[] phantomEyes = new Image[2];
        private readonly TMPro.TMP_Text clockText;
        private readonly CharliePencil charlie = new CharliePencil();
        private int shownHighlight = -2, shownTableStage, shownShelfStage;

        public Button Down { get; }
        public Button Up { get; }
        public Button Speak { get; }
        public Button Press { get; }

        public RitualStageView(FigmaHud hud, RectTransform root, System.Action toRoom, System.Action toTable, System.Action primary)
        {
            table = PixelUi.Group("Meja Charlie", root);
            // Latar hitam penuh menutup gambar piksel di belakang panel kanan dan kotak dialog.
            PixelUi.Box(table, 0, 0, 1920, 1080, Color.black);
            FigmaHud.Picture(table, "meja-latar", 0, 0, 478, 297);
            FigmaHud.Picture(table, "meja-papan", 26, 41, 383, 208);
            FigmaHud.Picture(table, "meja-kertas", 85, 51, 265, 187);
            // Pensil bawah mendatar, pensil atas berputar di atasnya; bayangannya menjauh saat pensil berputar cepat.
            RawImage under = Centered(table, "pensil", Cross, 13, 155, 90);
            under.color = Color.white;
            pencilShadow = Centered(table, "pensil", Cross + new Vector2(1.5f, 2), 13, 155, 0);
            pencilShadow.color = new Color(0, 0, 0, .35f);
            pencil = Centered(table, "pensil", Cross, 13, 155, 0);
            for (int i = 0; i < 4; i++)
            {
                glows[i] = FigmaHud.Picture(table, "cahaya-lilin", Glows[i].x, Glows[i].y, 72, 72);
                Rect c = Candles[i];
                candleImages[i] = FigmaHud.Picture(table, "lilin-kecil", c.x, c.y, c.width, c.height);
            }
            // Lilin besar: badan dipotong dari atas sesuai sisa waktu, api mengikuti puncaknya.
            bigMask = FigmaHud.Group(table, "Lilin besar", BigX, BigBottom - BigBody, BigW, BigBody);
            bigMask.gameObject.AddComponent<RectMask2D>();
            RawImage body = PixelUi.Group("Badan", bigMask, 0, 0, BigW * FigmaHud.Scale, BigBody * FigmaHud.Scale).gameObject.AddComponent<RawImage>();
            body.texture = FigmaArt.Load("lilin-besar-badan");
            body.raycastTarget = false;
            bigFlame = FigmaHud.Picture(table, "lilin-kecil-api", BigX + 1.5f, 0, 35, 43);
            dollGroup = PixelUi.Group("Boneka meronta", table);
            tableDoll = Centered(dollGroup, "", new Vector2(217.5f, 120), 120, 120, 0);
            tableDark = FigmaHud.Box(table, 0, 0, FigmaHud.SceneWidth, FigmaHud.SceneHeight, Color.clear);

            barGroup = PixelUi.Group("Genggaman", table);
            FigmaHud.Box(barGroup, BarX - 12, BarY - 2, BarW + 24, BarH + 10, PixelPalette.Light);
            FigmaHud.Box(barGroup, BarX - 11, BarY - 1, BarW + 22, BarH + 8, PixelPalette.Black);
            zone = FigmaHud.Box(barGroup, BarX, BarY, 10, BarH, PixelPalette.Light);
            marker = FigmaHud.Box(barGroup, BarX, BarY + 3, 4, BarH - 6, Color.white);
            warnArrow = FigmaHud.Box(barGroup, BarX, BarY - 6, 4, 4, Color.white);
            leftArrow = FigmaHud.Box(barGroup, BarX - 9, BarY + 4, 5, BarH - 8, PixelPalette.Dark);
            rightArrow = FigmaHud.Box(barGroup, BarX + BarW + 4, BarY + 4, 5, BarH - 8, PixelPalette.Dark);
            FigmaHud.Box(barGroup, BarX, BarY + BarH + 3, BarW, 3, PixelPalette.Dark);
            progress = FigmaHud.Box(barGroup, BarX, BarY + BarH + 3, BarW, 3, Color.white);

            Speak = FigmaHud.ImageButton(table, "Speak", "tombol-bicara", 163, 251, 108, 41, primary);
            Press = FigmaHud.ImageButton(table, "Tekan", "tombol-tekan", 163, 251, 108, 41, primary);
            Down = FigmaHud.ImageButton(table, "Room", "tombol-panah", 430, 8, 40, 40, toRoom, 180);

            room = PixelUi.Group("Kamar", root);
            PixelUi.Box(room, 0, 0, 1920, 1080, Color.black);
            FigmaHud.Picture(room, "kamar-belajar", 0, 0, 478, 297);
            shelfDoll = FigmaHud.Group(room, "Boneka di rak", ShelfDoll.x, ShelfDoll.y, ShelfDoll.width, ShelfDoll.height).gameObject.AddComponent<RawImage>();
            shelfDoll.raycastTarget = false;
            // Bayangan keempat di dinding antara Ayu dan Dimas, tempat cahaya lilin jatuh, supaya siluetnya terbaca.
            phantom = FigmaHud.Picture(room, "bayangan-keempat", 272, 64, 56, 155);
            for (int i = 0; i < 2; i++) phantomEyes[i] = FigmaHud.Box(room, 295 + i * 7, 74, 3, 2, (Color)PixelPalette.EyeRed);
            clock = FigmaHud.Group(room, "Jam", 240, 42, 46, 17);
            PixelUi.Box(clock, 0, 0, 46 * FigmaHud.Scale, 17 * FigmaHud.Scale, new Color32(58, 58, 58, 255));
            clockText = hud.Text(clock, "", 0, 0, 46, 17, 30, Color.white, TMPro.TextAlignmentOptions.Center);
            clockText.rectTransform.anchoredPosition = Vector2.zero;
            highlight = PixelUi.Group("Sorotan rak", room);
            roomDark = FigmaHud.Box(room, 0, 0, FigmaHud.SceneWidth, FigmaHud.SceneHeight, Color.clear);
            Up = FigmaHud.ImageButton(room, "Table", "tombol-panah", 427, 247, 47, 46, toTable);
        }

        /// <summary>Gambar Figma diputar terhadap titik tengahnya.</summary>
        private static RawImage Centered(Transform parent, string art, Vector2 center, float w, float h, float degrees)
        {
            RectTransform rect = FigmaHud.Group(parent, art, center.x - w / 2, center.y - h / 2, w, h);
            rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition += rect.sizeDelta * .5f;
            rect.localRotation = Quaternion.Euler(0, 0, -degrees);
            RawImage image = rect.gameObject.AddComponent<RawImage>();
            if (!string.IsNullOrEmpty(art)) image.texture = FigmaArt.Load(art);
            image.raycastTarget = false;
            return image;
        }

        public void SetVisible(bool tableShown, bool roomShown)
        {
            if (table.gameObject.activeSelf != tableShown) table.gameObject.SetActive(tableShown);
            if (room.gameObject.activeSelf != roomShown) room.gameObject.SetActive(roomShown);
        }

        public void Reset() => charlie.Reset();

        /// <summary>Lilin kecil di titik desain, atau -1.</summary>
        public static int CandleAt(Vector2 point)
        {
            for (int i = 0; i < Candles.Length; i++)
            {
                Rect r = Candles[i];
                if (new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12).Contains(point)) return i;
            }
            return -1;
        }

        public void Update(RitualFlow flow, float time, float deltaTime, int hoveredSlot, int hoveredCandle, float steer, bool reduced, float lamp)
        {
            charlie.Update(flow, time, deltaTime);
            bool playing = flow.Stage == RitualStage.Playing;
            RitualStepKind kind = flow.Step.kind;
            float lift = Mathf.Min(2.5f, Mathf.Abs(charlie.Velocity) * .8f);
            float degrees = charlie.Angle * Mathf.Rad2Deg;
            pencil.rectTransform.localRotation = Quaternion.Euler(0, 0, -degrees);
            pencilShadow.rectTransform.localRotation = Quaternion.Euler(0, 0, -degrees);
            pencilShadow.rectTransform.anchoredPosition = pencil.rectTransform.anchoredPosition + new Vector2(1.5f + lift, -(2 + lift)) * FigmaHud.Scale;

            // Lilin kecil: menyala sesuai urutan, meredup saat hampir habis, padam berasap setelah habis atau ditiup.
            bool blown = flow.CandlesBlown || flow.Stage == RitualStage.CandlesOut || flow.Stage == RitualStage.Banished;
            float lit = 0;
            for (int i = 0; i < 4; i++)
            {
                int order = flow.OrderOf(i);
                float wax = order >= 0 ? flow.Candles.Wax(order) : 1;
                bool burning = order >= 0 && wax > 0 && !blown && lamp < 1;
                float flicker = reduced ? .9f : .75f + .25f * Mathf.PerlinNoise(time * 7 + i * 3.1f, i);
                if (burning && wax < .2f) flicker *= .55f + .45f * Mathf.PerlinNoise(time * 14, i + 7);
                candleImages[i].texture = FigmaArt.Load(burning ? "lilin-kecil" : "lilin-kecil-mati");
                candleImages[i].color = order >= 0 && wax <= 0 ? new Color(.45f, .45f, .45f) : hoveredCandle == i ? new Color(1, 1, .8f) : Color.white;
                glows[i].color = new Color(1, 1, 1, burning ? flicker : 0);
                if (burning) lit += flicker;
            }
            // Lilin besar: sisa seluruh waktu babak.
            float remaining = flow.Candles.Total > 0 ? flow.Candles.Remaining / flow.Candles.Total : 1;
            if (flow.LitCount == 0 && playing) remaining = 1;
            float visible = Mathf.Max(.04f, remaining) * BigBody;
            bigMask.sizeDelta = new Vector2(BigW * FigmaHud.Scale, visible * FigmaHud.Scale);
            bool bigBurning = flow.LitCount > 0 && remaining > 0 && !blown && lamp < 1;
            bigFlame.gameObject.SetActive(bigBurning);
            bigFlame.rectTransform.anchoredPosition = new Vector2(bigFlame.rectTransform.anchoredPosition.x, (1080 - BigBottom * FigmaHud.Scale) + visible * FigmaHud.Scale - 14);
            bigFlame.color = new Color(1, 1, 1, reduced ? 1 : .8f + .2f * Mathf.PerlinNoise(time * 6, 9));

            // Gelap di luar cahaya lilin; lampu kamar yang menyala menghapusnya.
            float gust = flow.SignAge(RitualSign.Gust);
            float dim = gust >= 0 && gust < 1.2f ? .35f : 0;
            float dark = Mathf.Clamp01(.72f - lit * .12f + dim) * (1 - lamp);
            tableDark.color = new Color(0, 0, 0, dark);
            roomDark.color = new Color(0, 0, 0, Mathf.Clamp01(.55f - lit * .08f + dim) * (1 - lamp));

            // Boneka di meja hanya saat meronta: miring mengikuti rontaan.
            int stage = RitualRenderer.DollStage(flow);
            bool gripping = playing && flow.Grip != null;
            dollGroup.gameObject.SetActive(gripping);
            if (gripping)
            {
                if (shownTableStage != stage) { tableDoll.texture = FigmaArt.LoadResource("Boneka/boneka-" + stage + ".png"); shownTableStage = stage; }
                float tilt = flow.Grip.Strain * 22 + (flow.Grip.Inside ? 0 : (Mathf.PerlinNoise(time * 9, 1.7f) - .5f) * 10);
                tableDoll.rectTransform.localRotation = Quaternion.Euler(0, 0, -tilt);
                UpdateBar(flow.Grip, time, steer);
            }
            barGroup.gameObject.SetActive(gripping);
            Speak.gameObject.SetActive(playing && kind == RitualStepKind.Question && flow.Phase == QuestionPhase.Waiting);
            Press.gameObject.SetActive(playing && kind == RitualStepKind.LightCandles);
            Down.gameObject.SetActive(playing && flow.CanSearch);

            // Kamar: boneka di rak berganti tahap, bayangan keempat di dinding, jam mengikuti cerita.
            shelfDoll.gameObject.SetActive(stage > 1);
            if (stage > 1 && shownShelfStage != stage) { shelfDoll.texture = FigmaArt.LoadResource("Boneka/boneka-" + stage + ".png"); shownShelfStage = stage; }
            bool haunted = flow.SignAge(RitualSign.FourthShadow) >= 0 && lamp < .5f;
            phantom.gameObject.SetActive(haunted);
            // Lengan bayangan menjulur: siluet mendekat dan membesar ke arah boneka di rak.
            float reach = flow.SignAge(RitualSign.ShadowReach);
            float lean = reach < 0 ? 0 : Mathf.SmoothStep(0, 1, Mathf.Clamp01(reach / 2.5f));
            phantom.rectTransform.localScale = new Vector3(1 + lean * .35f, 1 + lean * .2f, 1);
            bool eyes = haunted && Mathf.Repeat(time, 5.5f) < 1.4f;
            foreach (Image eye in phantomEyes) eye.gameObject.SetActive(eyes);
            float hours = RitualRenderer.ClockHours(flow);
            int minutes = Mathf.RoundToInt(hours * 60) % (24 * 60);
            int h24 = minutes / 60, h12 = h24 % 12 == 0 ? 12 : h24 % 12;
            clockText.text = $"{h12:00}:{minutes % 60:00} {(h24 < 12 ? "AM" : "PM")}";
            Up.gameObject.SetActive(playing);
            DrawHighlight(hoveredSlot);
        }

        private void UpdateBar(GripBar grip, float time, float steer)
        {
            float s = FigmaHud.Scale, baseX = BarX * s;
            SetX(zone, baseX + grip.ZoneLeft * BarW * s, grip.ZoneSize * BarW * s);
            zone.color = grip.Inside ? (Color)PixelPalette.Light : (Color)PixelPalette.Dark;
            int jitter = grip.Inside ? 0 : (Mathf.Repeat(time * 24, 1) < .5f ? -1 : 1);
            SetX(marker, baseX + grip.Marker * BarW * s - 6 + jitter * 3, 12);
            warnArrow.gameObject.SetActive(grip.Warning && Mathf.Repeat(time * 7, 1) < .65f);
            SetX(warnArrow, baseX + grip.Target * BarW * s - 6, 12);
            SetX(progress, baseX, grip.Progress * BarW * s);
            leftArrow.color = steer < -.1f ? Color.white : (Color)PixelPalette.Dark;
            rightArrow.color = steer > .1f ? Color.white : (Color)PixelPalette.Dark;
        }

        private static void SetX(Image image, float x, float width)
        {
            RectTransform r = image.rectTransform;
            r.anchoredPosition = new Vector2(x, r.anchoredPosition.y);
            r.sizeDelta = new Vector2(Mathf.Max(0, width), r.sizeDelta.y);
        }

        /// <summary>Sudut putih di sekeliling mainan yang ditunjuk.</summary>
        private void DrawHighlight(int slot)
        {
            if (slot == shownHighlight) return;
            shownHighlight = slot;
            foreach (Transform child in highlight) Object.Destroy(child.gameObject);
            if (slot < 0) return;
            Rect z = Shelf.Zone(slot);
            const float t = 1.5f, l = 9;
            foreach (Vector2 c in new[] { new Vector2(z.xMin, z.yMin), new Vector2(z.xMax - l, z.yMin), new Vector2(z.xMin, z.yMax - t), new Vector2(z.xMax - l, z.yMax - t) })
                FigmaHud.Box(highlight, c.x, c.y, l, t, Color.white);
            foreach (Vector2 c in new[] { new Vector2(z.xMin, z.yMin), new Vector2(z.xMax - t, z.yMin), new Vector2(z.xMin, z.yMax - l), new Vector2(z.xMax - t, z.yMax - l) })
                FigmaHud.Box(highlight, c.x, c.y, t, l, Color.white);
        }
    }
}

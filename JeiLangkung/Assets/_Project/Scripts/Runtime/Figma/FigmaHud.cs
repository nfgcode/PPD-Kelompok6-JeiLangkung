using System;
using JeiLangkung.Pixel;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JeiLangkung.Figma
{
    /// <summary>
    /// Tata letak UI dari Figma tim, dipakai Scene 1 dan ritual: gambar adegan di kiri atas, kotak dialog dengan nametag di
    /// bawah, potret pembicara di kanan atas, dan panel pilihan tiga tombol di kanan bawah. Semua posisi ditulis dalam satuan
    /// desain Figma 640 x 360 (y ke bawah) lalu diubah ke kanvas 1920 x 1080.
    /// </summary>
    internal sealed class FigmaHud
    {
        public const float Scale = 3;
        /// <summary>Lebar dan tinggi bidang adegan di kiri atas, di luar panel kanan dan kotak dialog.</summary>
        public const float SceneWidth = 478, SceneHeight = 297;
        public static readonly Color Panel = new Color32(20, 20, 20, 255);
        public static readonly Color Bubble = new Color32(38, 38, 38, 255);
        public static readonly Color FaceBack = new Color32(86, 88, 92, 255);
        private const int OptionCount = 3;

        private readonly PixelUi ui;
        private readonly TMP_Text nametag, bubble, hint;
        private readonly RectTransform nametagBox;
        private readonly RawImage face;
        private readonly PixelButton[] options = new PixelButton[OptionCount];
        private readonly Action[] actions = new Action[OptionCount];
        private string faceKey;

        public RectTransform Root => ui.Root;

        public FigmaHud(PixelUi ui, RectTransform parent)
        {
            this.ui = ui;
            Box(parent, 0, 297, 640, 63, new Color32(14, 14, 14, 255));
            nametagBox = Group(parent, "Nametag", 6, 268, 104, 23);
            PixelUi.Box(nametagBox, 0, 0, 104 * Scale, 23 * Scale, PixelPalette.Black);
            PixelUi.Box(nametagBox, 3, 3, 104 * Scale - 6, 23 * Scale - 6, Color.white);
            nametag = ui.Text(nametagBox, "", 6, 0, 104 * Scale - 12, 23 * Scale, 32, PixelPalette.Black, TextAlignmentOptions.Center);
            Box(parent, 6, 292, 466, 36, Color.white);
            Box(parent, 7, 293, 464, 34, Bubble);
            bubble = Text(parent, "", 14, 293, 450, 34, 32, Color.white, TextAlignmentOptions.Center);
            hint = Text(parent, "", 8, 330, 464, 26, 26, PixelPalette.Light, TextAlignmentOptions.MidlineLeft);

            Box(parent, 478, 8, 156, 156, Color.white);
            Box(parent, 479, 9, 154, 154, FaceBack);
            RectTransform faceBox = Group(parent, "Potret", 479, 9, 154, 154);
            face = PixelUi.Group("Wajah", faceBox, 0, 0, 154 * Scale, 154 * Scale).gameObject.AddComponent<RawImage>();
            face.raycastTarget = false;

            Box(parent, 478, 168, 156, 184, Color.white);
            Box(parent, 479, 169, 154, 182, Panel);
            for (int i = 0; i < OptionCount; i++)
            {
                int index = i;
                Rect r = D(489, 196 + i * 44, 134, 32);
                options[i] = ui.Button(parent, "Pilihan" + (i + 1), "", r.x, r.y, r.width, r.height, () => actions[index]?.Invoke(), 34);
                options[i].gameObject.SetActive(false);
            }
        }

        /// <summary>Kotak satuan desain Figma (x, y dari kiri atas) dalam koordinat kanvas UI (x, y dari kiri bawah).</summary>
        public static Rect D(float x, float y, float w, float h) => new Rect(x * Scale, 1080 - (y + h) * Scale, w * Scale, h * Scale);

        public static RectTransform Group(Transform parent, string name, float x, float y, float w, float h)
        {
            Rect r = D(x, y, w, h);
            return PixelUi.Group(name, parent, r.x, r.y, r.width, r.height);
        }

        public static Image Box(Transform parent, float x, float y, float w, float h, Color color)
        {
            Rect r = D(x, y, w, h);
            return PixelUi.Box(parent, r.x, r.y, r.width, r.height, color);
        }

        public TMP_Text Text(Transform parent, string value, float x, float y, float w, float h, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            Rect r = D(x, y, w, h);
            return ui.Text(parent, value, r.x, r.y, r.width, r.height, size, color, align);
        }

        /// <summary>Gambar Figma pada kotak satuan desain.</summary>
        public static RawImage Picture(Transform parent, string art, float x, float y, float w, float h)
        {
            RawImage image = Group(parent, art, x, y, w, h).gameObject.AddComponent<RawImage>();
            image.texture = FigmaArt.Load(art);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Gambar yang bisa diklik, misalnya tombol panah atau tombol Bicara.</summary>
        public static Button ImageButton(Transform parent, string id, string art, float x, float y, float w, float h, Action action, float rotation = 0)
        {
            RawImage image = Picture(parent, art, x, y, w, h);
            image.name = id;
            image.raycastTarget = true;
            if (rotation != 0)
            {
                image.rectTransform.pivot = Vector2.one * .5f;
                image.rectTransform.anchoredPosition += image.rectTransform.sizeDelta * .5f;
                image.rectTransform.localRotation = Quaternion.Euler(0, 0, rotation);
            }
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(.85f, .85f, .85f);
            colors.pressedColor = new Color(.6f, .6f, .6f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(() => action());
            return button;
        }

        /// <summary>Dialog di kotak bawah: nama pembicara di nametag, teks di gelembung, petunjuk tombol di bawahnya.</summary>
        public void Say(string speaker, string text, string how = "")
        {
            nametagBox.gameObject.SetActive(!string.IsNullOrEmpty(speaker));
            nametag.text = speaker ?? "";
            bubble.text = text ?? "";
            hint.text = how ?? "";
        }

        /// <summary>
        /// Potret pembicara. Bukan Raka, Ayu, atau Dimas (misalnya kertas, HP, atau narasi): wajah Raka yang bereaksi.
        /// Ekspresi: biasa, senang, bingung, kaget, marah, sedih.
        /// </summary>
        public void Face(string who, string expression = "biasa")
        {
            string name = (who ?? "").Trim().ToLowerInvariant();
            if (name != "ayu" && name != "dimas") name = "raka";
            string mood = string.IsNullOrEmpty(expression) ? "biasa" : expression.ToLowerInvariant();
            string key = $"wajah-{name}-{mood}";
            if (!FigmaArt.Exists(key)) key = $"wajah-{name}-biasa";
            if (key == faceKey) return;
            faceKey = key;
            Texture2D texture = FigmaArt.Load(key);
            face.texture = texture;
            // Potret menempel di dasar panel dan selebar mungkin tanpa terpotong.
            float box = 154 * Scale, height = box, width = height * texture.width / texture.height;
            if (width > box) { width = box; height = width * texture.height / texture.width; }
            face.rectTransform.sizeDelta = new Vector2(width, height);
            face.rectTransform.anchoredPosition = new Vector2((box - width) / 2, 0);
        }

        /// <summary>Isi panel pilihan dari atas; tombol yang tidak dipakai disembunyikan.</summary>
        public void Options(params (string id, string caption, Action action)[] items)
        {
            for (int i = 0; i < OptionCount; i++)
            {
                bool used = items != null && i < items.Length && items[i].action != null;
                options[i].gameObject.SetActive(used);
                actions[i] = used ? items[i].action : null;
                if (!used) continue;
                options[i].name = items[i].id;
                options[i].SetCaption(items[i].caption);
            }
        }

        /// <summary>Tombol pilihan pertama yang tampil, untuk diberi fokus keyboard.</summary>
        public GameObject FirstOption => options[0].gameObject.activeSelf ? options[0].gameObject : null;
    }
}

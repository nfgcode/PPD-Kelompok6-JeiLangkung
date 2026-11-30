using System.Collections.Generic;
using UnityEngine;

namespace JeiLangkung.Figma
{
    /// <summary>
    /// Gambar dari Figma tim (Final UI Game Dev), disimpan sebagai PNG berakhiran .bytes di <c>Resources/Figma</c> supaya dibaca
    /// apa adanya tanpa pengaturan impor. Gambar layar penuh diekspor pada skala 3, jadi satu satuan desain 640 x 360 sama dengan
    /// tiga satuan UI 1920 x 1080.
    /// </summary>
    public static class FigmaArt
    {
        private static readonly Dictionary<string, Texture2D> Loaded = new Dictionary<string, Texture2D>();

        /// <summary>Tekstur gambar, dimuat sekali lalu dipakai bersama. <paramref name="name"/> tanpa akhiran, misalnya "meja-papan".</summary>
        public static Texture2D Load(string name)
        {
            if (Loaded.TryGetValue(name, out Texture2D texture) && texture != null) return texture;
            var file = Resources.Load<TextAsset>("Figma/" + name + ".png");
            if (file == null) throw new System.IO.FileNotFoundException("Gambar Figma tidak ditemukan di Resources/Figma: " + name);
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            if (!texture.LoadImage(file.bytes)) throw new System.IO.InvalidDataException("Gambar Figma bukan PNG: " + name);
            Loaded[name] = texture;
            return texture;
        }

        /// <summary>Gambar PNG .bytes lain di Resources, misalnya "Boneka/boneka-2.png".</summary>
        public static Texture2D LoadResource(string path)
        {
            string key = "@" + path;
            if (Loaded.TryGetValue(key, out Texture2D texture) && texture != null) return texture;
            var file = Resources.Load<TextAsset>(path);
            if (file == null) throw new System.IO.FileNotFoundException("Gambar tidak ditemukan di Resources: " + path);
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = path, wrapMode = TextureWrapMode.Clamp };
            texture.LoadImage(file.bytes);
            Loaded[key] = texture;
            return texture;
        }

        /// <summary>Ada atau tidaknya gambar, tanpa memuatnya.</summary>
        public static bool Exists(string name) => Resources.Load<TextAsset>("Figma/" + name + ".png") != null;
    }
}

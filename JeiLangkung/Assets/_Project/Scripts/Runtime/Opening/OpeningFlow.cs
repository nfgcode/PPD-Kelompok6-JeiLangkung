using System;

namespace JeiLangkung.Opening
{
    /// <summary>
    /// Urutan Scene 1 mengikuti layar Figma tim: kamar dan rak pukul 20.00 (Intro), pesan pemadaman di HP (Notification),
    /// lampu padam (Blackout), pemain menyalakan lilin (FindLight), Raka dari luar jendela (Window), belajar bersama dengan
    /// cahaya lilin (Aftermath), mencari kertas di rak (Search), membaca kertas itu (Paper), lalu naik ke meja ritual (Complete).
    /// </summary>
    public enum OpeningStage { Intro, Notification, Blackout, FindLight, Window, Aftermath, Search, Paper, Complete }

    /// <summary>Aturan pembuka; tidak bergantung pada UI, scene, atau waktu Unity.</summary>
    public sealed class OpeningFlow
    {
        private readonly int introCount, windowCount, aftermathCount, clueSlot;
        public OpeningStage Stage { get; private set; }
        public int LineIndex { get; private set; }
        public bool MessageOpened { get; private set; }
        /// <summary>Mainan yang sudah diperiksa saat mencari kertas, sebagai bit per tempat rak.</summary>
        public int Searched { get; private set; }

        /// <param name="clueSlot">Tempat rak yang menyembunyikan kertas tata cara (lihat <c>Shelf</c>).</param>
        public OpeningFlow(int introCount, int windowCount, int aftermathCount, int clueSlot)
        {
            if (introCount < 1 || windowCount < 1 || aftermathCount < 1) throw new ArgumentOutOfRangeException(nameof(introCount));
            this.introCount = introCount;
            this.windowCount = windowCount;
            this.aftermathCount = aftermathCount;
            this.clueSlot = clueSlot;
            Reset();
        }

        public void Reset()
        {
            Stage = OpeningStage.Intro;
            LineIndex = 0;
            MessageOpened = false;
            Searched = 0;
        }

        /// <summary>Lanjut dialog, atau menutup kertas yang sedang dibaca.</summary>
        public bool Advance()
        {
            int count;
            switch (Stage)
            {
                case OpeningStage.Intro: count = introCount; break;
                case OpeningStage.Window: count = windowCount; break;
                case OpeningStage.Aftermath: count = aftermathCount; break;
                case OpeningStage.Paper:
                    Stage = OpeningStage.Complete;
                    return true;
                default: return false;
            }
            if (++LineIndex < count) return true;
            LineIndex = 0;
            Stage = Stage == OpeningStage.Intro ? OpeningStage.Notification : Stage == OpeningStage.Window ? OpeningStage.Aftermath : OpeningStage.Search;
            return true;
        }

        public bool OpenMessage()
        {
            if (Stage != OpeningStage.Notification || MessageOpened) return false;
            MessageOpened = true;
            return true;
        }

        public bool ReadMessage()
        {
            if (Stage != OpeningStage.Notification || !MessageOpened) return false;
            Stage = OpeningStage.Blackout;
            return true;
        }

        public bool FinishBlackout()
        {
            if (Stage != OpeningStage.Blackout) return false;
            Stage = OpeningStage.FindLight;
            return true;
        }

        /// <summary>Pemain menyalakan lilin di tengah meja; adegan berpindah ke luar jendela.</summary>
        public bool LightCandle()
        {
            if (Stage != OpeningStage.FindLight) return false;
            Stage = OpeningStage.Window;
            LineIndex = 0;
            return true;
        }

        /// <summary>Memeriksa satu mainan di rak. True bila kertas tata cara ditemukan di sana.</summary>
        public bool Search(int slot)
        {
            if (Stage != OpeningStage.Search || slot < 0) return false;
            Searched |= 1 << slot;
            if (slot != clueSlot) return false;
            Stage = OpeningStage.Paper;
            return true;
        }
    }
}

using System;

namespace JeiLangkung.Ritual
{
    public enum NeedleResult { None, Pulled, Scare, Cleared }

    /// <summary>
    /// Sepuluh jarum tertancap di boneka. Jarum tercabut setelah tombol ditahan cukup lama; jarum yang dilepas
    /// di tengah jalan masuk kembali perlahan. Satu cabutan memicu jumpscare ringan; semua tercabut berarti selesai.
    /// </summary>
    public sealed class NeedleBoard
    {
        public const int Count = 10;
        private readonly NeedleTuning tuning;
        private readonly float[] pull = new float[Count];
        private readonly bool[] removed = new bool[Count];
        private float scareLeft;

        /// <summary>Urutan cabutan (1 sampai 9) yang memicu jumpscare ringan.</summary>
        public int ScareTurn { get; }
        public int Removed { get; private set; }
        public int LastRemoved { get; private set; } = -1;
        /// <summary>Jarum yang sedang ditarik pada frame terakhir, atau -1.</summary>
        public int Active { get; private set; } = -1;
        public bool Cleared => Removed == Count;
        /// <summary>Jumpscare ringan sudah terjadi; mata boneka tetap menyala redup sesudahnya.</summary>
        public bool Scared => Removed >= ScareTurn;
        /// <summary>Detik sejak jumpscare ringan, atau -1 bila tidak sedang berlangsung.</summary>
        public float ScareAge => scareLeft > 0 ? tuning.scareSeconds - scareLeft : -1;

        public NeedleBoard(NeedleTuning tuning, Random random)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            if (random == null) throw new ArgumentNullException(nameof(random));
            int earliest = Math.Max(1, Math.Min(Count - 1, tuning.scareEarliest));
            int latest = Math.Max(earliest, Math.Min(Count - 1, tuning.scareLatest));
            ScareTurn = random.Next(earliest, latest + 1);
        }

        public float Pull(int needle) => pull[needle];
        public bool IsRemoved(int needle) => removed[needle];

        /// <summary>Jarum tersisa berikutnya dari arah tertentu, berputar; -1 bila semua tercabut.</summary>
        public int Next(int from, int direction)
        {
            if (Cleared) return -1;
            int step = direction < 0 ? -1 : 1, index = from < 0 ? (step > 0 ? -1 : 0) : from;
            for (int i = 0; i < Count; i++)
            {
                index = (index + step + Count) % Count;
                if (!removed[index]) return index;
            }
            return -1;
        }

        public NeedleResult Tick(float seconds, int needle, bool pulling)
        {
            if (Cleared || seconds <= 0) return NeedleResult.None;
            if (scareLeft > 0)
            {
                scareLeft = Math.Max(0, scareLeft - seconds);
                pulling = false;
            }
            Active = pulling && needle >= 0 && needle < Count && !removed[needle] ? needle : -1;
            for (int i = 0; i < Count; i++)
            {
                if (removed[i]) continue;
                if (i == Active) pull[i] += seconds / tuning.pullSeconds;
                else pull[i] = Math.Max(0, pull[i] - tuning.sinkPerSecond * seconds);
            }
            if (Active < 0 || pull[Active] < 1) return NeedleResult.None;
            pull[Active] = 1;
            removed[Active] = true;
            LastRemoved = Active;
            Active = -1;
            Removed++;
            if (Cleared) return NeedleResult.Cleared;
            if (Removed != ScareTurn) return NeedleResult.Pulled;
            scareLeft = tuning.scareSeconds;
            return NeedleResult.Scare;
        }
    }
}

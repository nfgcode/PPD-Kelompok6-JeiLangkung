using System;

namespace JeiLangkung.Ritual
{
    public enum GripResult { None, Held, Slipped }

    /// <summary>
    /// Keseimbangan boneka pada bar mendatar. Pemain menggeser genggaman ke kiri atau kanan; boneka meronta ke satu titik.
    /// Sebelum berpindah, titik tujuan ditandai sesaat supaya pemain sempat mengikuti. Rontaan di dalam genggaman mengisi kemajuan.
    /// </summary>
    public sealed class GripBar
    {
        private enum MarkerState { Resting, Warning, Moving }
        private readonly GripTuning tuning;
        private readonly Random random;
        private MarkerState state;
        private float timer;
        public float Agitation { get; }
        /// <summary>Tengah genggaman, 0 sampai 1.</summary>
        public float Center { get; private set; } = .5f;
        /// <summary>Posisi rontaan boneka, 0 sampai 1.</summary>
        public float Marker { get; private set; } = .5f;
        /// <summary>Tujuan rontaan berikutnya; ditampilkan selama <see cref="Warning"/>.</summary>
        public float Target { get; private set; } = .5f;
        public bool Warning => state == MarkerState.Warning;
        public float Progress { get; private set; }
        public bool Finished { get; private set; }
        public float ZoneSize => tuning.zoneSize;
        public float ZoneLeft => Center - tuning.zoneSize / 2;
        public bool Inside => Math.Abs(Marker - Center) <= tuning.zoneSize / 2;
        /// <summary>Arah boneka miring, -1 kiri sampai 1 kanan: rontaan dibanding tengah genggaman.</summary>
        public float Strain => Math.Max(-1, Math.Min(1, (Marker - Center) / (tuning.zoneSize / 2 + .25f)));

        public GripBar(GripTuning tuning, float agitation, Random random)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            Agitation = Math.Max(0, Math.Min(1, agitation));
            Progress = tuning.startProgress;
            // Jeda singkat di awal supaya pemain sempat melihat bar sebelum boneka mulai meronta.
            state = MarkerState.Resting;
            timer = .6f;
        }

        /// <param name="steer">Arah dari keyboard, -1 sampai 1.</param>
        /// <param name="pointer">Posisi mouse pada bar; NaN bila mouse tidak dipakai.</param>
        public GripResult Tick(float seconds, float steer, float pointer = float.NaN)
        {
            if (Finished || seconds <= 0) return GripResult.None;
            MoveGrip(seconds, steer, pointer);
            MoveMarker(seconds);
            Progress += (Inside ? tuning.fillPerSecond : -tuning.drainPerSecond) * seconds;
            if (Progress >= 1) { Progress = 1; Finished = true; return GripResult.Held; }
            if (Progress <= 0) { Progress = 0; Finished = true; return GripResult.Slipped; }
            return GripResult.None;
        }

        private void MoveGrip(float seconds, float steer, float pointer)
        {
            float half = tuning.zoneSize / 2;
            if (!float.IsNaN(pointer))
            {
                float goal = Math.Max(half, Math.Min(1 - half, pointer)), step = tuning.followSpeed * seconds;
                Center += Math.Abs(goal - Center) <= step ? goal - Center : Math.Sign(goal - Center) * step;
            }
            else Center += Math.Max(-1, Math.Min(1, steer)) * tuning.moveSpeed * seconds;
            Center = Math.Max(half, Math.Min(1 - half, Center));
        }

        private void MoveMarker(float seconds)
        {
            timer -= seconds;
            switch (state)
            {
                case MarkerState.Resting:
                    if (timer > 0) return;
                    Target = PickTarget();
                    state = MarkerState.Warning;
                    timer = tuning.warnSeconds;
                    if (timer > 0) return;
                    state = MarkerState.Moving;
                    break;
                case MarkerState.Warning:
                    if (timer > 0) return;
                    state = MarkerState.Moving;
                    break;
            }
            float step = tuning.markerSpeed * (1 + .5f * Agitation) * seconds, delta = Target - Marker;
            if (Math.Abs(delta) > step) { Marker += Math.Sign(delta) * step; return; }
            Marker = Target;
            state = MarkerState.Resting;
            timer = (.5f + (float)random.NextDouble() * .8f) / (.8f + .6f * Agitation);
        }

        /// <summary>Tujuan rontaan selalu di luar genggaman sekarang, jadi pemain yang diam akan kehilangan boneka.</summary>
        private float PickTarget()
        {
            float half = tuning.zoneSize / 2, candidate = Marker;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                candidate = .06f + (float)random.NextDouble() * .88f;
                if (Math.Abs(candidate - Center) >= half + .06f && Math.Abs(candidate - Marker) >= .18f) return candidate;
            }
            // Bar terlalu sempit untuk syarat di atas: pilih sisi terjauh dari genggaman.
            return Center < .5f ? .94f : .06f;
        }
    }
}

using System;
using System.Collections.Generic;
using JeiLangkung.Audio;
using UnityEngine;

namespace JeiLangkung.Ritual
{
    /// <summary>
    /// Suara ritual Babak 2 sampai Subuh. Musik latar gamelan, musik peralihan, teriakan jumpscare, dan azan Subuh berasal
    /// dari file tim (lewat RitualConfig). Efek lain dibuat prosedural.
    /// </summary>
    internal sealed class RitualAudio : IDisposable
    {
        /// <summary>Satu lapis musik yang memudar masuk dan keluar sendiri-sendiri.</summary>
        private sealed class MusicLayer
        {
            public AudioSource Source;
            public float Gain, Level, Target, Rate = 1;

            public void Start(float fadeSeconds)
            {
                if (Source.clip == null) return;
                Target = 1;
                Rate = 1 / Mathf.Max(.01f, fadeSeconds);
                if (Source.isPlaying) return;
                Level = 0;
                Source.volume = 0;
                Source.Play();
            }

            public void Stop(float fadeSeconds)
            {
                Target = 0;
                Rate = 1 / Mathf.Max(.01f, fadeSeconds);
            }

            public void Update(float deltaTime, float volume)
            {
                if (Source.clip == null) return;
                Level = Mathf.MoveTowards(Level, Target, Rate * deltaTime);
                Source.volume = Level * Gain * volume;
                if (Level <= 0 && Target <= 0 && Source.isPlaying) Source.Stop();
            }
        }

        private const int Rate = 22050;
        private readonly AudioSource ambience, strain, scratch, effects, pulling, hum, presence;
        private readonly MusicLayer ritualMusic, needleMusic;
        private readonly AudioClip crickets, strainClip, scratchClip, strike, slip, thud, buzz, puff, whoosh, creak, ripple, scream, softScream, click, breath, noise;
        private readonly AudioClip pullClip, needleOut, humClip, lampClick;
        private readonly AudioClip knock, gust, powerDown, drone, page;
        private readonly AudioClip jumpscare, dawn;
        private float volume, strainLevel, scratchLevel, pullLevel, presenceLevel;

        public RitualAudio(GameObject owner, float volume, RitualConfig config)
        {
            ambience = Source(owner, true);
            strain = Source(owner, true);
            scratch = Source(owner, true);
            effects = Source(owner, false);
            pulling = Source(owner, true);
            hum = Source(owner, true);
            presence = Source(owner, true);
            ritualMusic = new MusicLayer { Source = Source(owner, true), Gain = config.MusicVolume };
            ritualMusic.Source.clip = config.Music;
            needleMusic = new MusicLayer { Source = Source(owner, true), Gain = config.NeedleMusicVolume };
            needleMusic.Source.clip = config.NeedleMusic;
            jumpscare = config.JumpscareSound;
            dawn = config.DawnSound;
            var random = new System.Random(15);
            crickets = Clip("Jangkrik", 3.2f, t => Chirp(t, 4400, .2f, .32f, .44f, 1.5f, 1.62f, 1.74f) + Chirp(t, 3900, .9f, 1f, 2.45f, 2.55f) * .7f, random, .012f);
            strainClip = Clip("Boneka berat", 1, t => (float)(Math.Sin(t * 52 * Math.PI * 2) + .4 * Math.Sin(t * 104 * Math.PI * 2)) * .16f, random, .05f);
            scratchClip = Clip("Goresan pensil", .8f, t => 0, random, .1f, t => Math.Abs((float)Math.Sin(t * 7 * Math.PI * 2)), true);
            strike = Clip("Korek api", .5f, t => 0, random, .3f, t => Math.Min(1, t * 200) * (float)Math.Exp(-t * 8), true);
            slip = Clip("Genggaman lepas", .6f, t => (float)(Math.Sin(t * 90 * Math.PI * 2) * Math.Exp(-t * 7)) * .4f, random, .25f, t => (float)Math.Exp(-t * 12));
            thud = Clip("Jawaban", .35f, t => (float)(Math.Sin(t * 70 * Math.PI * 2) * Math.Exp(-t * 10)) * .35f, random, .05f, t => (float)Math.Exp(-t * 40));
            buzz = Clip("HP bergetar", 2.4f, t => t % .6f < .4f ? Math.Sign(Math.Sin(t * 165 * Math.PI * 2)) * .09f : 0, random, 0);
            puff = Clip("Lilin padam", .4f, t => 0, random, .14f, t => (float)Math.Exp(-t * 9), false, .08f);
            whoosh = Clip("Api condong", 1.6f, t => 0, random, .08f, t => (float)Math.Sin(Math.PI * t / 1.6f), false, .03f);
            creak = Clip("Bayangan", .9f, t => (float)(Math.Sin(t * (300 - t * 130) * Math.PI * 2) * (1 + Math.Sin(t * 40)) * .5) * .05f * (float)Math.Sin(Math.PI * t / .9f), random, 0);
            ripple = Clip("Air bergetar", .7f, t => (float)(Math.Sin(t * 1240 * Math.PI * 2) * Math.Exp(-t * 9) + Math.Sin(t * 1240 * Math.PI * 2) * Math.Exp(-(t - .3) * 9) * (t > .3 ? 1 : 0)) * .05f, random, 0);
            scream = Clip("Kejutan", 1.45f, Screech, random, .55f, t => Math.Min(1, t * 80) * (float)Math.Exp(-t * 1.2), false, .5f);
            softScream = Clip("Kejutan halus", 1.3f, t => (float)(Math.Sin(t * Math.PI * 2 * 110) * Math.Exp(-t * 2)) * .2f, random, .08f, t => (float)Math.Exp(-t * 3), false, .1f);
            breath = Clip("Napas", .7f, t => (float)(Math.Sin(t * Math.PI * 2 * 70) * Math.Sin(Math.PI * t / .7)) * .04f, random, .3f, t => (float)Math.Sin(Math.PI * t / .7), false, .05f);
            noise = Clip("Derau statis", .5f, t => 0, random, .5f, t => t < .42f ? 1 : Math.Max(0, (.5f - t) / .08f), true);
            click = Clip("Klik", .06f, t => (float)Math.Sin(t * 480 * Math.PI * 2) * .1f * Math.Min(1, (.06f - t) * 40), random, 0);
            // Jarum bergesekan dengan badan boneka: derau kasar yang bergelombang cepat.
            pullClip = Clip("Jarum ditarik", .5f, t => 0, random, .09f, t => .6f + .4f * Math.Abs((float)Math.Sin(t * 23 * Math.PI * 2)), true);
            needleOut = Clip("Jarum tercabut", .45f, t => (float)(Math.Sin(t * 2350 * Math.PI * 2) + .5 * Math.Sin(t * 3710 * Math.PI * 2)) * .07f * (float)Math.Exp(-t * 9), random, .05f, t => (float)Math.Exp(-t * 60), true);
            // Dengung lampu dan kulkas yang kembali saat listrik menyala.
            humClip = Clip("Dengung listrik", 2, t => (float)(Math.Sin(t * 100 * Math.PI * 2) * .05 + Math.Sin(t * 200 * Math.PI * 2) * .025), random, .006f);
            lampClick = Clip("Saklar lampu", .12f, t => 0, random, .5f, t => (float)Math.Exp(-t * 70), true);
            // Tiga ketukan kayu yang berat di pintu.
            knock = Clip("Ketukan", 1.5f, Knock, random, .06f, KnockEnvelope);
            gust = Clip("Angin dingin", 2.6f, t => 0, random, .16f, t => (float)Math.Sin(Math.PI * t / 2.6f), false, .02f);
            // Listrik putus: dengung yang turun nadanya lalu hilang.
            powerDown = Clip("Listrik putus", 1.6f, t => (float)(Math.Sin(2 * Math.PI * (100 * t - 28 * t * t)) * .08 * Math.Max(0, 1 - t / 1.6)), random, .01f);
            // Dengung rendah yang berdenyut pelan saat bayangan keempat ada di dinding.
            drone = Clip("Dengung bayangan", 4, t => (float)((Math.Sin(t * 41 * Math.PI * 2) + .6 * Math.Sin(t * 61.5 * Math.PI * 2)) * .05 * (.6 + .4 * Math.Sin(t * Math.PI * 2 * .5))), random, .015f, null, false, .05f);
            page = Clip("Halaman", .35f, t => 0, random, .2f, t => (float)Math.Sin(Math.PI * t / .35), false, .3f);
            ambience.clip = crickets;
            strain.clip = strainClip;
            scratch.clip = scratchClip;
            pulling.clip = pullClip;
            hum.clip = humClip;
            presence.clip = drone;
            SetVolume(volume);
        }

        public void Start()
        {
            ambience.Play();
            strain.volume = scratch.volume = pulling.volume = presence.volume = 0;
            strain.Play();
            scratch.Play();
            pulling.Play();
            presence.Play();
        }

        public void SetVolume(float value)
        {
            volume = Mathf.Clamp01(value);
            effects.volume = volume;
            ambience.volume = volume * .8f;
            hum.volume = volume * .5f;
            ritualMusic.Update(0, volume);
            needleMusic.Update(0, volume);
        }

        public void Pause(bool paused)
        {
            foreach (AudioSource source in new[] { ambience, strain, scratch, effects, pulling, hum, presence, ritualMusic.Source, needleMusic.Source })
                if (paused) source.Pause(); else source.UnPause();
        }

        public bool RitualMusicPlaying => ritualMusic.Source.isPlaying;

        public void Play(RitualEvent value, RitualFlow flow)
        {
            switch (value)
            {
                case RitualEvent.Advanced:
                case RitualEvent.Asked: effects.PlayOneShot(click); break;
                case RitualEvent.CandleLit: effects.PlayOneShot(strike); break;
                case RitualEvent.CandleBurnedOut: effects.PlayOneShot(puff); break;
                case RitualEvent.Held: effects.PlayOneShot(thud, .5f); break;
                case RitualEvent.Slipped: effects.PlayOneShot(slip); break;
                case RitualEvent.Answered: effects.PlayOneShot(thud); break;
                // Jelangkung sudah hadir: gamelan masuk perlahan.
                case RitualEvent.MusicCue: ritualMusic.Start(3); break;
                case RitualEvent.NeedlePulled: effects.PlayOneShot(needleOut); break;
                case RitualEvent.NeedleScare:
                    // Jumpscare ringan: teriakan pelan dan derau singkat, lalu musik pilihan tim menggantikan gamelan.
                    if (jumpscare != null) effects.PlayOneShot(jumpscare, .45f);
                    else effects.PlayOneShot(softScream);
                    effects.PlayOneShot(noise, .12f);
                    ritualMusic.Stop(1.2f);
                    needleMusic.Start(1);
                    break;
                case RitualEvent.CandlesOut:
                    // Musik dan jangkrik terputus bersama lilin terakhir: hening sebelum kejutan.
                    effects.PlayOneShot(puff);
                    ambience.Stop();
                    ritualMusic.Stop(.15f);
                    needleMusic.Stop(.15f);
                    break;
                case RitualEvent.Completed:
                    ritualMusic.Stop(1.5f);
                    needleMusic.Stop(1.5f);
                    break;
                case RitualEvent.ChapterStarted:
                    // Layar babak diiringi musik peralihan; gamelan kembali setelah lilin baru menyala.
                    ritualMusic.Stop(1.5f);
                    if (!BridgeMusic.IsPlaying) needleMusic.Start(1.5f);
                    break;
                case RitualEvent.LampOn:
                    ritualMusic.Stop(2);
                    needleMusic.Stop(2);
                    break;
                case RitualEvent.LampOff:
                    // Listrik putus lagi: musik dan dengung lampu terputus, tinggal jangkrik.
                    effects.PlayOneShot(powerDown);
                    hum.Stop();
                    ritualMusic.Stop(.2f);
                    needleMusic.Stop(.2f);
                    break;
                case RitualEvent.PhoneOpened: effects.PlayOneShot(click); break;
                case RitualEvent.PageTurned:
                case RitualEvent.ClueFound: effects.PlayOneShot(page); break;
                case RitualEvent.Written: effects.PlayOneShot(thud, .4f); break;
                case RitualEvent.Banished:
                    effects.PlayOneShot(gust);
                    effects.PlayOneShot(softScream);
                    ritualMusic.Stop(.4f);
                    needleMusic.Stop(.4f);
                    break;
            }
        }

        /// <summary>Suara untuk tanda horor yang baru muncul; dipanggil sekali per frame.</summary>
        public void Signs(IReadOnlyList<RitualSign> signs)
        {
            foreach (RitualSign sign in signs)
                switch (sign)
                {
                    case RitualSign.GlassRipple: effects.PlayOneShot(ripple); break;
                    case RitualSign.FlameLean: effects.PlayOneShot(whoosh); break;
                    case RitualSign.PhoneBuzz: effects.PlayOneShot(buzz); break;
                    case RitualSign.WindowShadow: effects.PlayOneShot(creak); break;
                    case RitualSign.DollStare:
                        effects.PlayOneShot(softScream);
                        effects.PlayOneShot(breath);
                        break;
                    case RitualSign.Knock: effects.PlayOneShot(knock); break;
                    case RitualSign.DoorOpen: effects.PlayOneShot(creak, 1.6f); break;
                    case RitualSign.Gust: effects.PlayOneShot(gust); break;
                    case RitualSign.FourthShadow: effects.PlayOneShot(breath); break;
                    case RitualSign.ShadowReach: effects.PlayOneShot(creak); break;
                    case RitualSign.PencilYa: effects.PlayOneShot(thud); break;
                    case RitualSign.BlowCandles: effects.PlayOneShot(puff); break;
                    case RitualSign.Dawn: Dawn(); break;
                }
        }

        public void Scream(bool soft)
        {
            if (jumpscare != null) effects.PlayOneShot(jumpscare, soft ? .3f : 1);
            else effects.PlayOneShot(soft ? softScream : scream);
        }
        public void Breath() => effects.PlayOneShot(breath);
        /// <summary>Derau saat gambar putus; dibuat pelan supaya akhir teriakan tetap terdengar jelas.</summary>
        public void Static(bool soft) => effects.PlayOneShot(noise, soft ? .15f : .4f);
        /// <summary>Klik setiap kali lampu berkedip menyala.</summary>
        public void LampFlick() => effects.PlayOneShot(lampClick, .5f);

        /// <summary>Listrik kembali: dengung lampu terdengar, jangkrik tetap di luar.</summary>
        public void LightsOn()
        {
            if (!hum.isPlaying) hum.Play();
        }

        /// <summary>Musik peralihan layar babak memudar saat babak dimulai.</summary>
        public void FadeChapterMusic(float seconds) => needleMusic.Stop(seconds);

        /// <summary>Azan Subuh dari file tim, bila ada.</summary>
        public void Dawn()
        {
            if (dawn != null) effects.PlayOneShot(dawn, .8f);
        }

        /// <summary>Goresan pensil cepat saat TINGGAL tertulis sendiri.</summary>
        public void Scratch() => effects.PlayOneShot(scratchClip, .9f);

        private static readonly float[] KnockTimes = { .05f, .5f, .95f };

        private static float Knock(float t)
        {
            double value = 0;
            foreach (float start in KnockTimes)
            {
                double local = t - start;
                if (local >= 0) value += Math.Sin(local * 2 * Math.PI * 95) * Math.Exp(-local * 26) * .55 + Math.Sin(local * 2 * Math.PI * 190) * Math.Exp(-local * 40) * .2;
            }
            return (float)value;
        }

        private static float KnockEnvelope(float t)
        {
            float value = 0;
            foreach (float start in KnockTimes)
            {
                float local = t - start;
                if (local >= 0) value += (float)Math.Exp(-local * 60);
            }
            return value;
        }

        /// <summary>
        /// Teriakan kejutan: nada tinggi yang turun dan bergetar cepat, dengan harmonik sumbang dan hentakan rendah di awal,
        /// lalu dijenuhkan supaya terdengar pecah seperti teriakan dari speaker murah.
        /// </summary>
        private static float Screech(float t)
        {
            double envelope = Math.Min(1, t * 80) * (t < .95 ? 1 : Math.Exp(-(t - .95) * 5));
            // Frekuensi 640 Hz turun perlahan dengan getaran 11 Hz; fase dihitung dari integral frekuensi.
            double phase = 2 * Math.PI * (640 * t - 95 * t * t) - 70.0 / 11 * Math.Cos(2 * Math.PI * 11 * t);
            double body = Math.Sin(phase) + .55 * Math.Sin(2 * phase + 1) + .35 * Math.Sin(3 * phase + 2) + .4 * Math.Sin(phase * 1.49);
            double thump = Math.Sin(2 * Math.PI * 52 * t) * Math.Exp(-t * 7) * 1.4;
            return (float)(Math.Tanh(body * 1.8 + thump) * .62 * envelope);
        }

        public void UpdateLoops(RitualFlow flow, float deltaTime)
        {
            GripBar grip = flow.Grip;
            float strainTarget = grip == null ? 0 : grip.Inside ? .2f : 1;
            bool moving = flow.Stage == RitualStage.Playing && flow.Phase == QuestionPhase.Answering &&
                (flow.Step.kind == RitualStepKind.Question || flow.Step.kind == RitualStepKind.Write);
            float scratchTarget = moving ? .8f : 0;
            // Bayangan keempat terdengar sebagai dengung rendah selama ada di dinding dan lampu padam.
            bool haunted = flow.SignAge(RitualSign.FourthShadow) >= 0 && !flow.Lamp && flow.Stage == RitualStage.Playing && flow.LitCount > 0;
            presenceLevel += ((haunted ? .9f : 0) - presenceLevel) * (1 - Mathf.Exp(-deltaTime * 1.5f));
            presence.volume = presenceLevel * volume;
            float pullTarget = flow.Needles != null && flow.Needles.Active >= 0 ? .7f : 0;
            float follow = 1 - Mathf.Exp(-deltaTime * 8), fast = 1 - Mathf.Exp(-deltaTime * 20);
            strainLevel += (strainTarget - strainLevel) * follow;
            scratchLevel += (scratchTarget - scratchLevel) * follow;
            pullLevel += (pullTarget - pullLevel) * fast;
            strain.volume = strainLevel * volume;
            scratch.volume = scratchLevel * volume;
            pulling.volume = pullLevel * volume;
            ritualMusic.Update(deltaTime, volume);
            needleMusic.Update(deltaTime, volume);
        }

        private static AudioSource Source(GameObject owner, bool loop)
        {
            AudioSource source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            return source;
        }

        private static float Chirp(float t, float frequency, params float[] starts)
        {
            float value = 0;
            foreach (float start in starts)
            {
                float local = t - start;
                if (local >= 0 && local < .06f) value += (float)Math.Sin(local * frequency * Math.PI * 2) * (float)Math.Sin(local / .06f * Math.PI) * .05f;
            }
            return value;
        }

        /// <summary>Gelombang ditambah derau. Derau diberi selubung, opsional dibuat tajam (high-pass) atau lembut (low-pass).</summary>
        private static AudioClip Clip(string name, float duration, Func<float, float> wave, System.Random random, float noise,
            Func<float, float> noiseEnvelope = null, bool sharp = false, float smooth = 1)
        {
            var samples = new float[Mathf.CeilToInt(Rate * duration)];
            float low = 0, previous = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate;
                float raw = (float)random.NextDouble() * 2 - 1;
                low += (raw - low) * smooth;
                float shaped = sharp ? raw - previous : low;
                previous = raw;
                samples[i] = Mathf.Clamp(wave(t) + shaped * noise * (noiseEnvelope?.Invoke(t) ?? 1), -1, 1);
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Dispose()
        {
            foreach (AudioClip clip in new[] { crickets, strainClip, scratchClip, strike, slip, thud, buzz, puff, whoosh, creak, ripple, scream, softScream, click, breath, noise, pullClip, needleOut, humClip, lampClick, knock, gust, powerDown, drone, page })
                if (clip != null) UnityEngine.Object.Destroy(clip);
        }
    }
}

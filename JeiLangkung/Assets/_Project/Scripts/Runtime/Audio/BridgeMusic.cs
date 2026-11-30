using UnityEngine;

namespace JeiLangkung.Audio
{
    /// <summary>
    /// Musik peralihan antar babak. Mulai di layar Bersambung, tetap terdengar saat scene berganti ke babak berikutnya,
    /// lalu memudar saat ritual dimulai atau saat pemain kembali ke menu/main ulang.
    /// </summary>
    public sealed class BridgeMusic : MonoBehaviour
    {
        private static BridgeMusic current;
        private AudioSource source;
        private float fadeFrom, fadeSeconds, fadeTime;
        private bool fading;

        /// <summary>Musik yang sedang terdengar dan belum memudar.</summary>
        public static bool IsPlaying => current != null && !current.fading;
        public static AudioClip Clip => current != null ? current.source.clip : null;

        /// <summary>Memutar musik peralihan; bila klip yang sama sudah terdengar, musik dilanjutkan tanpa mulai ulang.</summary>
        public static void Play(AudioClip clip, float volume)
        {
            if (clip == null) return;
            if (current != null && current.source.clip == clip)
            {
                current.fading = false;
                current.source.volume = volume;
                return;
            }
            if (current != null) Destroy(current.gameObject);
            var owner = new GameObject("Musik peralihan");
            DontDestroyOnLoad(owner);
            current = owner.AddComponent<BridgeMusic>();
            current.source = owner.AddComponent<AudioSource>();
            current.source.playOnAwake = false;
            current.source.loop = true;
            current.source.clip = clip;
            current.source.volume = volume;
            current.source.Play();
        }

        public static void SetVolume(float volume)
        {
            if (IsPlaying) current.source.volume = volume;
        }

        public static void FadeOut(float seconds)
        {
            if (!IsPlaying) return;
            current.fading = true;
            current.fadeFrom = current.source.volume;
            current.fadeSeconds = Mathf.Max(.01f, seconds);
            current.fadeTime = 0;
        }

        private void Update()
        {
            if (!fading) return;
            // Waktu nyata, supaya pudar tetap berjalan meskipun permainan sedang dijeda.
            fadeTime += Time.unscaledDeltaTime;
            source.volume = fadeFrom * (1 - Mathf.Clamp01(fadeTime / fadeSeconds));
            if (fadeTime >= fadeSeconds) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (current == this) current = null;
        }
    }
}

using JeiLangkung.Opening;
using JeiLangkung.Ritual;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace JeiLangkung.Tests
{
    /// <summary>Audio tim terpasang pada konfigurasi dan diimpor dengan pengaturan yang sesuai.</summary>
    public sealed class AudioWiringTests
    {
        [Test]
        public void ConfigsUseTheTeamAudio()
        {
            var ritual = AssetDatabase.LoadAssetAtPath<RitualConfig>("Assets/_Project/Data/RitualConfig.asset");
            var opening = AssetDatabase.LoadAssetAtPath<OpeningConfig>("Assets/_Project/Data/OpeningConfig.asset");
            Assert.That(ritual.Music, Is.Not.Null, "Musik latar ritual terpasang.");
            Assert.That(ritual.JumpscareSound, Is.Not.Null, "Teriakan jumpscare terpasang.");
            Assert.That(ritual.NeedleMusic, Is.Not.Null, "Musik penyambut jumpscare jarum terpasang di Scene 2.");
            Assert.That(opening.BridgeMusic, Is.Not.Null, "Musik peralihan Scene 1 ke Scene 2 terpasang.");
            Assert.That(ritual.Music, Is.Not.SameAs(ritual.NeedleMusic), "Jumpscare jarum disambut musik yang berbeda dari gamelan.");
            Assert.That(ritual.JumpscareSound.length, Is.LessThan(JumpscareTimeline.MenuAt - JumpscareTimeline.LungeStart),
                "Teriakan yang mulai saat boneka menerjang selesai sebelum layar akhir muncul.");
        }

        [Test]
        public void MusicStreamsAndEffectsAreReadyToPlay()
        {
            foreach (string path in new[] { "Assets/_Project/Audio/Musik/Latar-ritual.ogg", "Assets/_Project/Audio/Musik/Peralihan-babak.mp3" })
                Assert.That(((AudioImporter)AssetImporter.GetAtPath(path)).defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.Streaming), path);
            var effect = (AudioImporter)AssetImporter.GetAtPath("Assets/_Project/Audio/Efek/Jumpscare.mp3");
            Assert.That(effect.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad), "Teriakan langsung berbunyi tanpa jeda memuat.");
        }
    }
}

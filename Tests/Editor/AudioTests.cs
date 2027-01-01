using NUnit.Framework;
using UnityCoreKit.Runtime.Core.DefaultServices;
using UnityCoreKit.Runtime.Core.DefaultServices.Audio;
using UnityEngine;

namespace UnityCoreKit.Tests.Editor
{
    public class AudioLibraryTests
    {
        private AudioLibrary _library;
        private AudioClip _clipA;
        private AudioClip _clipB;

        [SetUp]
        public void SetUp()
        {
            _library = ScriptableObject.CreateInstance<AudioLibrary>();
            _clipA = AudioClip.Create("A", 441, 1, 44100, false);
            _clipB = AudioClip.Create("B", 441, 1, 44100, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_library);
            Object.DestroyImmediate(_clipA);
            Object.DestroyImmediate(_clipB);
        }

        [Test]
        public void TryGet_FindsEntriesByKey()
        {
            _library.SetEntries(new[] { new AudioEntry { key = "click", clip = _clipA } });

            Assert.IsTrue(_library.TryGet("click", out var entry));
            Assert.AreSame(_clipA, entry.clip);
        }

        [Test]
        public void TryGet_IsCaseSensitiveAndRejectsEmptyKeys()
        {
            _library.SetEntries(new[] { new AudioEntry { key = "click", clip = _clipA } });

            Assert.IsFalse(_library.TryGet("Click", out _));
            Assert.IsFalse(_library.TryGet("", out _));
            Assert.IsFalse(_library.TryGet(null, out _));
        }

        [Test]
        public void TryGet_SkipsEntriesWithoutAKeyOrClip()
        {
            _library.SetEntries(new[]
            {
                null,
                new AudioEntry { key = "", clip = _clipA },
                new AudioEntry { key = "silent" },
            });

            Assert.IsFalse(_library.TryGet("silent", out _));
        }

        [Test]
        public void TryGet_UsesTheLastEntryForDuplicateKeys()
        {
            _library.SetEntries(new[]
            {
                new AudioEntry { key = "click", clip = _clipA },
                new AudioEntry { key = "click", clip = _clipB },
            });

            Assert.IsTrue(_library.TryGet("click", out var entry));
            Assert.AreSame(_clipB, entry.clip);
        }

        [Test]
        public void SetEntries_ReplacesPreviousEntries()
        {
            _library.SetEntries(new[] { new AudioEntry { key = "old", clip = _clipA } });
            Assert.IsTrue(_library.TryGet("old", out _));

            _library.SetEntries(new[] { new AudioEntry { key = "new", clip = _clipB } });

            Assert.IsFalse(_library.TryGet("old", out _));
            Assert.IsTrue(_library.TryGet("new", out _));
        }
    }

    public class AudioManagerTests
    {
        private AudioManager _manager;
        private AudioLibrary _library;

        [SetUp]
        public void SetUp() => _library = ScriptableObject.CreateInstance<AudioLibrary>();

        [TearDown]
        public void TearDown()
        {
            if (_manager != null)
                Object.DestroyImmediate(_manager.gameObject);
            Object.DestroyImmediate(_library);
        }

        [TestCase(1f, 0f)]
        [TestCase(0.5f, -6.0206f)]
        [TestCase(0.1f, -20f)]
        [TestCase(0f, AudioManager.MinDecibels)]
        [TestCase(-1f, AudioManager.MinDecibels)]
        [TestCase(2f, 0f)]
        public void ToDecibels_ConvertsLinearVolume(float volume, float expected)
        {
            Assert.AreEqual(expected, AudioManager.ToDecibels(volume), 0.001f);
        }

        [Test]
        public void ToDecibels_TreatsNaNAsSilence()
        {
            Assert.AreEqual(AudioManager.MinDecibels, AudioManager.ToDecibels(float.NaN));
        }

        [Test]
        public void Create_UsesTheVolumesFromSettings()
        {
            var settings = new DefaultSettingsService(new InMemorySaveSystem(),
                new SettingsData { MusicVolume = 0.3f, SfxVolume = 0.6f }, saveWhenAppLosesFocus: false);

            _manager = AudioManager.Create(_library, settings);

            Assert.AreEqual(0.3f, _manager.MusicVolume);
            Assert.AreEqual(0.6f, _manager.SfxVolume);
        }

        [Test]
        public void ChangingSettings_UpdatesTheVolumes()
        {
            var settings = new DefaultSettingsService(new InMemorySaveSystem(), saveWhenAppLosesFocus: false);
            _manager = AudioManager.Create(_library, settings);

            settings.MusicVolume = 0.2f;
            settings.SfxVolume = 0.4f;

            Assert.AreEqual(0.2f, _manager.MusicVolume);
            Assert.AreEqual(0.4f, _manager.SfxVolume);
        }

        [Test]
        public void MusicSourceVolume_FollowsTheMusicVolumeWithoutAMixer()
        {
            var settings = new DefaultSettingsService(new InMemorySaveSystem(), saveWhenAppLosesFocus: false);
            _manager = AudioManager.Create(_library, settings);
            var musicSource = _manager.GetComponentInChildren<AudioSource>();

            settings.MusicVolume = 0.5f;

            Assert.AreEqual(0.5f, musicSource.volume, 0.0001f);
        }

        [Test]
        public void SetVolume_ClampsAndDoesNotChangeSettings()
        {
            var settings = new DefaultSettingsService(new InMemorySaveSystem(), saveWhenAppLosesFocus: false);
            _manager = AudioManager.Create(_library, settings);

            _manager.SetMusicVolume(2f);
            _manager.SetSfxVolume(-1f);

            Assert.AreEqual(1f, _manager.MusicVolume);
            Assert.AreEqual(0f, _manager.SfxVolume);
            Assert.AreEqual(1f, settings.SfxVolume);
        }

        [Test]
        public void UnknownKeys_AreIgnored()
        {
            _manager = AudioManager.Create(_library);

            Assert.DoesNotThrow(() =>
            {
                _manager.PlaySfx("missing");
                _manager.PlayMusic("missing");
                _manager.StopSfx("missing");
            });
            Assert.IsFalse(_manager.IsSfxPlaying("missing"));
            Assert.IsNull(_manager.CurrentMusicKey);
        }

        [Test]
        public void WithoutALibrary_PlayRequestsAreIgnored()
        {
            _manager = AudioManager.Create(null);

            Assert.DoesNotThrow(() => _manager.PlaySfx("click"));
            Assert.IsFalse(_manager.IsMusicPlaying());
        }

        [Test]
        public void ControlMethods_WorkWhenNothingIsPlaying()
        {
            _manager = AudioManager.Create(_library);

            Assert.DoesNotThrow(() =>
            {
                _manager.PauseMusic();
                _manager.ResumeMusic();
                _manager.StopMusic();
                _manager.PauseAllSounds();
                _manager.ResumeAllSounds();
                _manager.MuteAll(true);
                _manager.MuteAll(false);
            });
            Assert.IsFalse(_manager.IsMusicPlaying());
        }

        [Test]
        public void PlayMusic_RemembersTheCurrentTrack()
        {
            var clip = AudioClip.Create("Theme", 44100, 1, 44100, false);
            _library.SetEntries(new[] { new AudioEntry { key = "theme", clip = clip } });
            _manager = AudioManager.Create(_library);

            _manager.PlayMusic("theme");
            Assert.AreEqual("theme", _manager.CurrentMusicKey);

            _manager.StopMusic();
            Assert.IsNull(_manager.CurrentMusicKey);
            Object.DestroyImmediate(clip);
        }

        [Test]
        public void MuteAll_MutesTheMusicSource()
        {
            _manager = AudioManager.Create(_library);
            var musicSource = _manager.GetComponentInChildren<AudioSource>();

            _manager.MuteAll(true);

            Assert.IsTrue(musicSource.mute);
        }
    }
}

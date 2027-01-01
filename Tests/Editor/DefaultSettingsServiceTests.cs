using System.Collections.Generic;
using NUnit.Framework;
using UnityCoreKit.Runtime.Core.DefaultServices;
using UnityCoreKit.Runtime.Core.Interfaces;

namespace UnityCoreKit.Tests.Editor
{
    public class DefaultSettingsServiceTests
    {
        private InMemorySaveSystem _saveSystem;

        [SetUp]
        public void SetUp() => _saveSystem = new InMemorySaveSystem();

        private DefaultSettingsService CreateService(SettingsData defaults = null) =>
            new(_saveSystem, defaults, saveWhenAppLosesFocus: false);

        [Test]
        public void FirstRun_UsesGivenDefaults()
        {
            var service = CreateService(new SettingsData { MusicVolume = 0.6f, SfxVolume = 0.4f, HapticsEnabled = false });

            Assert.AreEqual(0.6f, service.MusicVolume);
            Assert.AreEqual(0.4f, service.SfxVolume);
            Assert.IsFalse(service.HapticsEnabled);
            Assert.AreEqual(string.Empty, service.Language);
            Assert.IsFalse(service.HasUnsavedChanges);
        }

        [Test]
        public void FirstRun_WithoutDefaults_UsesFullVolumeAndHapticsOn()
        {
            var service = CreateService();

            Assert.AreEqual(1f, service.MusicVolume);
            Assert.AreEqual(1f, service.SfxVolume);
            Assert.IsTrue(service.HapticsEnabled);
        }

        [Test]
        public void SavedValues_AreLoadedByANewInstance()
        {
            var first = CreateService();
            first.MusicVolume = 0.25f;
            first.SfxVolume = 0.75f;
            first.HapticsEnabled = false;
            first.Language = "fr";
            first.SetBool("leftHanded", true);
            first.SetInt("difficulty", 2);
            first.SetFloat("sensitivity", 1.5f);
            first.SetString("controlScheme", "swipe");
            first.Save();

            var second = CreateService();

            Assert.AreEqual(0.25f, second.MusicVolume);
            Assert.AreEqual(0.75f, second.SfxVolume);
            Assert.IsFalse(second.HapticsEnabled);
            Assert.AreEqual("fr", second.Language);
            Assert.IsTrue(second.GetBool("leftHanded"));
            Assert.AreEqual(2, second.GetInt("difficulty"));
            Assert.AreEqual(1.5f, second.GetFloat("sensitivity"));
            Assert.AreEqual("swipe", second.GetString("controlScheme"));
        }

        [Test]
        public void UnsavedChanges_AreNotLoadedByANewInstance()
        {
            var first = CreateService();
            first.MusicVolume = 0.25f;

            var second = CreateService();

            Assert.AreEqual(1f, second.MusicVolume);
        }

        [Test]
        public void SavedValues_WinOverDefaults()
        {
            var first = CreateService();
            first.MusicVolume = 0.1f;
            first.Save();

            var second = CreateService(new SettingsData { MusicVolume = 0.9f });

            Assert.AreEqual(0.1f, second.MusicVolume);
        }

        [Test]
        public void Set_RaisesChangedWithTheKey()
        {
            var service = CreateService();
            var changed = new List<string>();
            service.Changed += changed.Add;

            service.MusicVolume = 0.5f;
            service.SfxVolume = 0.5f;
            service.HapticsEnabled = false;
            service.Language = "de";
            service.SetBool("custom", true);

            CollectionAssert.AreEqual(
                new[] { SettingsKeys.MusicVolume, SettingsKeys.SfxVolume, SettingsKeys.HapticsEnabled, SettingsKeys.Language, "custom" },
                changed);
        }

        [Test]
        public void SettingTheSameValue_DoesNotRaiseChangedOrNeedSaving()
        {
            var service = CreateService();
            service.SetInt("difficulty", 1);
            service.Save();
            var changed = new List<string>();
            service.Changed += changed.Add;

            service.MusicVolume = 1f;
            service.SetInt("difficulty", 1);

            CollectionAssert.IsEmpty(changed);
            Assert.IsFalse(service.HasUnsavedChanges);
        }

        [TestCase(-0.5f, 0f)]
        [TestCase(1.5f, 1f)]
        [TestCase(float.NaN, 0f)]
        [TestCase(0.3f, 0.3f)]
        public void Volumes_AreClampedBetweenZeroAndOne(float input, float expected)
        {
            var service = CreateService();

            service.MusicVolume = input;
            service.SfxVolume = input;

            Assert.AreEqual(expected, service.MusicVolume);
            Assert.AreEqual(expected, service.SfxVolume);
        }

        [Test]
        public void Save_WritesOnlyWhenSomethingChanged()
        {
            var service = CreateService();

            service.Save();
            Assert.AreEqual(0, _saveSystem.SaveCount);

            service.SfxVolume = 0.2f;
            Assert.IsTrue(service.HasUnsavedChanges);
            service.Save();
            service.Save();

            Assert.AreEqual(1, _saveSystem.SaveCount);
            Assert.IsFalse(service.HasUnsavedChanges);
        }

        [Test]
        public void Save_UsesTheSettingsSlot()
        {
            var service = CreateService();
            service.MusicVolume = 0.5f;
            service.Save();

            Assert.IsTrue(_saveSystem.HasSave(DefaultSettingsService.SaveSlot));
            Assert.AreEqual("settings", DefaultSettingsService.SaveSlot);
        }

        [Test]
        public void CustomGetters_ReturnTheDefaultForUnknownOrEmptyKeys()
        {
            var service = CreateService();

            Assert.IsTrue(service.GetBool("missing", true));
            Assert.AreEqual(7, service.GetInt("missing", 7));
            Assert.AreEqual(0.5f, service.GetFloat("missing", 0.5f));
            Assert.AreEqual("fallback", service.GetString("missing", "fallback"));
            Assert.AreEqual(3, service.GetInt(null, 3));
        }

        [Test]
        public void CustomSetters_RejectEmptyKeys()
        {
            var service = CreateService();

            Assert.Throws<System.ArgumentException>(() => service.SetBool("", true));
            Assert.Throws<System.ArgumentException>(() => service.SetInt(null, 1));
        }

        [Test]
        public void NullStrings_AreStoredAsEmpty()
        {
            var service = CreateService();
            service.Language = "en";

            service.Language = null;
            service.SetString("name", null);

            Assert.AreEqual(string.Empty, service.Language);
            Assert.AreEqual(string.Empty, service.GetString("name", "fallback"));
        }

        [Test]
        public void ResetToDefaults_RestoresValuesAndRaisesChangedForEachChange()
        {
            var service = CreateService(new SettingsData { MusicVolume = 0.8f });
            service.MusicVolume = 0.1f;
            service.SetBool("custom", true);
            service.Save();
            var changed = new List<string>();
            service.Changed += changed.Add;

            service.ResetToDefaults();

            Assert.AreEqual(0.8f, service.MusicVolume);
            Assert.IsFalse(service.GetBool("custom"));
            CollectionAssert.AreEquivalent(new[] { SettingsKeys.MusicVolume, "custom" }, changed);
            Assert.IsTrue(service.HasUnsavedChanges);
        }

        [Test]
        public void ResetToDefaults_WithNothingChanged_DoesNothing()
        {
            var service = CreateService();
            var changed = new List<string>();
            service.Changed += changed.Add;

            service.ResetToDefaults();

            CollectionAssert.IsEmpty(changed);
            Assert.IsFalse(service.HasUnsavedChanges);
        }

        [Test]
        public void ChangingTheDefaultsObjectLater_HasNoEffect()
        {
            var defaults = new SettingsData { MusicVolume = 0.5f };
            var service = CreateService(defaults);

            defaults.MusicVolume = 0.9f;
            service.MusicVolume = 0.1f;
            service.ResetToDefaults();

            Assert.AreEqual(0.5f, service.MusicVolume);
        }

        [Test]
        public void OlderOrDamagedData_IsRepairedOnLoad()
        {
            _saveSystem.SetRaw(DefaultSettingsService.SaveSlot,
                "{\"version\":0,\"musicVolume\":3.0,\"sfxVolume\":-1.0,\"language\":null,\"bools\":null}");

            var service = CreateService();

            Assert.AreEqual(1f, service.MusicVolume);
            Assert.AreEqual(0f, service.SfxVolume);
            Assert.AreEqual(string.Empty, service.Language);
            Assert.IsFalse(service.GetBool("anything"));
            Assert.DoesNotThrow(() => service.SetBool("anything", true));
        }

        [Test]
        public void MissingFields_UseSettingsDataDefaults()
        {
            _saveSystem.SetRaw(DefaultSettingsService.SaveSlot, "{\"version\":1,\"sfxVolume\":0.3}");

            var service = CreateService();

            Assert.AreEqual(1f, service.MusicVolume);
            Assert.AreEqual(0.3f, service.SfxVolume);
            Assert.IsTrue(service.HapticsEnabled);
        }
    }
}

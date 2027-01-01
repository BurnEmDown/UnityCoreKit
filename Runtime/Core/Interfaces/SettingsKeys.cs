namespace UnityCoreKit.Runtime.Core.Interfaces
{
    /// <summary>
    /// Keys that <see cref="ISettingsService.Changed"/> reports for the built-in settings.
    /// Don't reuse these names for per-game settings.
    /// </summary>
    public static class SettingsKeys
    {
        /// <summary>Key for <see cref="ISettingsService.MusicVolume"/>.</summary>
        public const string MusicVolume = "musicVolume";

        /// <summary>Key for <see cref="ISettingsService.SfxVolume"/>.</summary>
        public const string SfxVolume = "sfxVolume";

        /// <summary>Key for <see cref="ISettingsService.HapticsEnabled"/>.</summary>
        public const string HapticsEnabled = "hapticsEnabled";

        /// <summary>Key for <see cref="ISettingsService.Language"/>.</summary>
        public const string Language = "language";
    }
}

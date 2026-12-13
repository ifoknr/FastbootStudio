using FastbootEnhance.Core;
using System;
using System.IO;

namespace FastbootEnhance
{
    /// <summary>
    /// The user's choices, kept in %APPDATA%\Fastboot Studio\settings.json as a flat object of
    /// strings ("language", "theme"). Read once and kept in memory (see <see cref="SettingsFile"/>):
    /// a missing file reads as no choices made, a damaged one from its backup.
    /// </summary>
    static class Settings
    {
        /// <summary>The app's folder under %APPDATA%: the settings and the flash logs.</summary>
        public static readonly string Folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Fastboot Studio");

        static readonly SettingsFile file = new SettingsFile(Path.Combine(Folder, "settings.json"));

        /// <summary>True once anything was ever saved: the app was used before.</summary>
        public static bool Any()
        {
            return file.Any();
        }

        public static string Get(string key)
        {
            return file.Get(key);
        }

        /// <summary>Saves one choice and keeps the others. Returns false when it could not be written.</summary>
        public static bool Set(string key, string value)
        {
            return file.Set(key, value);
        }
    }
}

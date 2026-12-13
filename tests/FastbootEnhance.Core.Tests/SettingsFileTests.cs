using System;
using System.IO;
using FastbootEnhance.Core;

namespace FastbootEnhance.Core.Tests
{
    public class SettingsFileTests
    {
        static string NewFolder()
        {
            string folder = Path.Combine(Path.GetTempPath(), "fbe-settings-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            return folder;
        }

        [Fact]
        public void Values_are_saved_kept_and_read_back()
        {
            string folder = NewFolder();
            try
            {
                string path = Path.Combine(folder, "settings.json");
                SettingsFile settings = new SettingsFile(path);
                Assert.False(settings.Any());
                Assert.Null(settings.Get("theme"));

                Assert.True(settings.Set("theme", "dark"));
                Assert.True(settings.Set("language", "ar"));
                Assert.Equal("dark", settings.Get("theme"));

                SettingsFile again = new SettingsFile(path);
                Assert.True(again.Any());
                Assert.Equal("dark", again.Get("theme"));
                Assert.Equal("ar", again.Get("language"));
                // The file before the last save is kept beside it.
                Assert.Equal("dark", new SettingsFile(path + SettingsFile.BackupSuffix).Get("theme"));
                Assert.False(File.Exists(path + ".tmp"));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Fact]
        public void Values_are_read_once_and_kept_in_memory()
        {
            string folder = NewFolder();
            try
            {
                string path = Path.Combine(folder, "settings.json");
                SettingsFile settings = new SettingsFile(path);
                settings.Set("theme", "light");
                File.WriteAllText(path, "{\"theme\":\"changed outside\"}");
                Assert.Equal("light", settings.Get("theme"));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Fact]
        public void A_damaged_file_is_read_from_its_backup()
        {
            string folder = NewFolder();
            try
            {
                string path = Path.Combine(folder, "settings.json");
                SettingsFile first = new SettingsFile(path);
                first.Set("theme", "dark");
                first.Set("language", "ar");
                File.WriteAllText(path, "{ torn");

                SettingsFile settings = new SettingsFile(path);
                Assert.Equal("dark", settings.Get("theme"));
                Assert.True(settings.Set("density", "compact"));

                SettingsFile again = new SettingsFile(path);
                Assert.Equal("dark", again.Get("theme"));
                Assert.Equal("compact", again.Get("density"));
                Assert.Equal("{ torn", File.ReadAllText(path + SettingsFile.DamagedSuffix));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Fact]
        public void A_damaged_file_without_a_backup_is_kept_aside_not_overwritten()
        {
            string folder = NewFolder();
            try
            {
                string path = Path.Combine(folder, "settings.json");
                File.WriteAllText(path, "not json");

                SettingsFile settings = new SettingsFile(path);
                Assert.False(settings.Any());
                Assert.True(settings.Set("theme", "light"));

                Assert.Equal("not json", File.ReadAllText(path + SettingsFile.DamagedSuffix));
                Assert.Equal("light", new SettingsFile(path).Get("theme"));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Fact]
        public void A_save_cut_between_the_backup_and_the_move_is_read_from_the_backup()
        {
            string folder = NewFolder();
            try
            {
                string path = Path.Combine(folder, "settings.json");
                File.WriteAllText(path + SettingsFile.BackupSuffix, "{\"theme\":\"dark\"}");
                Assert.Equal("dark", new SettingsFile(path).Get("theme"));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }
    }
}

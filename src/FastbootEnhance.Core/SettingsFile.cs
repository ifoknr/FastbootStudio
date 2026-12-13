using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace FastbootEnhance.Core
{
    /// <summary>
    /// A flat JSON object of strings ("language", "theme"), read once and kept in memory.
    /// Each save is written beside the file and moved over it, and the file it replaces is
    /// kept as ".bak". A damaged file is read from its ".bak" instead; when there is none, the
    /// damaged file is kept as ".damaged" before the next save, never silently overwritten.
    /// Safe from any thread.
    /// </summary>
    public sealed class SettingsFile
    {
        public const string BackupSuffix = ".bak";
        public const string DamagedSuffix = ".damaged";

        readonly string path;
        readonly object gate = new object();

        /// <summary>What is on disk, once read; null before the first read.</summary>
        Dictionary<string, string> values;

        /// <summary>The file is there but could not be read: it must not be replaced as if it were good.</summary>
        bool damaged;

        public SettingsFile(string path)
        {
            if (string.IsNullOrEmpty(path))
                throw new ArgumentException("a file name is needed", nameof(path));
            this.path = path;
        }

        public string Path => path;

        /// <summary>True once anything was ever saved.</summary>
        public bool Any()
        {
            lock (gate)
                return Loaded().Count > 0;
        }

        public string Get(string key)
        {
            lock (gate)
            {
                string value;
                return key != null && Loaded().TryGetValue(key, out value) ? value : null;
            }
        }

        /// <summary>Saves one value and keeps the others. False when it could not be written.</summary>
        public bool Set(string key, string value)
        {
            if (key == null)
                throw new ArgumentNullException(nameof(key));
            lock (gate)
            {
                Dictionary<string, string> next = new Dictionary<string, string>(Loaded(), StringComparer.Ordinal);
                next[key] = value;
                string temp = path + ".tmp";
                try
                {
                    string folder = System.IO.Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(folder))
                        Directory.CreateDirectory(folder);
                    // Written beside, then moved over: a crash mid-write leaves the old file, not a torn one.
                    File.WriteAllText(temp, JsonSerializer.Serialize(next));
                    if (File.Exists(path) && !damaged)
                    {
                        ReplaceKeepingBackup(temp);
                    }
                    else
                    {
                        if (File.Exists(path))
                        {
                            // Damaged and unread: kept aside for whoever wants to look at it.
                            File.Copy(path, path + DamagedSuffix, true);
                            File.Delete(path);
                        }
                        File.Move(temp, path);
                    }
                    values = next;
                    damaged = false;
                    return true;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is NotSupportedException)
                {
                    AtomicFile.TryDelete(temp);
                    return false;
                }
            }
        }

        void ReplaceKeepingBackup(string temp)
        {
            string backup = path + BackupSuffix;
            try
            {
                File.Replace(temp, path, backup);
            }
            catch (Exception e) when (e is IOException || e is PlatformNotSupportedException || e is UnauthorizedAccessException)
            {
                // Some file systems cannot replace in one step: copy, then move.
                File.Copy(path, backup, true);
                File.Delete(path);
                File.Move(temp, path);
            }
        }

        Dictionary<string, string> Loaded()
        {
            if (values != null)
                return values;

            Dictionary<string, string> read;
            if (!File.Exists(path))
            {
                // A save that stopped between moving the file to ".bak" and the new one into place.
                values = TryRead(path + BackupSuffix) ?? Empty();
                return values;
            }

            read = TryRead(path);
            if (read == null)
            {
                damaged = true;
                read = TryRead(path + BackupSuffix);
            }
            values = read ?? Empty();
            return values;
        }

        static Dictionary<string, string> Empty()
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        /// <summary>The values in the file; null when it is missing, unreadable or not a JSON object.</summary>
        static Dictionary<string, string> TryRead(string file)
        {
            try
            {
                if (!File.Exists(file))
                    return null;
                using (JsonDocument json = JsonDocument.Parse(File.ReadAllText(file)))
                {
                    if (json.RootElement.ValueKind != JsonValueKind.Object)
                        return null;
                    Dictionary<string, string> found = Empty();
                    foreach (JsonProperty property in json.RootElement.EnumerateObject())
                    {
                        if (property.Value.ValueKind == JsonValueKind.String)
                            found[property.Name] = property.Value.GetString();
                    }
                    return found;
                }
            }
            catch (Exception)
            {
                // A damaged settings file must not stop the app from starting.
                return null;
            }
        }
    }
}

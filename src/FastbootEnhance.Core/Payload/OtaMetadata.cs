using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using FastbootEnhance.Core.Fastboot;

namespace FastbootEnhance.Core.Payload
{
    /// <summary>
    /// What an OTA zip says about itself in META-INF/com/android/metadata ("key=value" lines):
    /// the phones it is for (pre-device), the build it installs (post-build) and that build's
    /// security patch. A payload.bin on its own has none of this.
    /// </summary>
    public sealed class OtaMetadata
    {
        public const string EntryName = "META-INF/com/android/metadata";

        OtaMetadata(Dictionary<string, string> values)
        {
            Values = values;
        }

        public IReadOnlyDictionary<string, string> Values { get; }

        string Value(string key)
        {
            string value;
            return Values.TryGetValue(key, out value) && value.Length > 0 ? value : null;
        }

        /// <summary>"google/husky/husky:14/AP1A.240305.019/…": the build the package installs.</summary>
        public string PostBuild => Value("post-build");

        /// <summary>"2024-03-05", the installed build's security patch.</summary>
        public string PostSecurityPatchLevel => Value("post-security-patch-level");

        /// <summary>AB or BLOCK.</summary>
        public string OtaType => Value("ota-type");

        /// <summary>
        /// The phones the package is for: pre-device ("husky", or "a|b" for several), else the
        /// device in post-build. Empty when the package says neither.
        /// </summary>
        public IReadOnlyList<string> Devices
        {
            get
            {
                string pre = Value("pre-device");
                if (pre != null)
                    return pre.Split('|').Select(d => d.Trim()).Where(d => d.Length > 0).ToList();
                string device = DeviceOfBuild(PostBuild);
                return device != null ? new[] { device } : new string[0];
            }
        }

        /// <summary>The device in a build fingerprint ("brand/product/device:release/…"); null when it has none.</summary>
        public static string DeviceOfBuild(string fingerprint)
        {
            if (string.IsNullOrEmpty(fingerprint))
                return null;
            int colon = fingerprint.IndexOf(':');
            string head = colon >= 0 ? fingerprint.Substring(0, colon) : fingerprint;
            string[] parts = head.Split('/');
            return parts.Length >= 3 && parts[2].Trim().Length > 0 ? parts[2].Trim() : null;
        }

        public static OtaMetadata Parse(string text)
        {
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string raw in (text ?? "").Split('\n'))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0)
                    continue;
                values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
            return new OtaMetadata(values);
        }

        /// <summary>
        /// The metadata of the OTA zip at <paramref name="path"/>; null when the file is not a zip
        /// (a payload.bin) or the zip has no metadata. Throws when the zip cannot be read.
        /// </summary>
        public static OtaMetadata Read(string path)
        {
            using (FileStream file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                byte[] magic = new byte[4];
                if (file.Read(magic, 0, 4) != 4 || magic[0] != 'P' || magic[1] != 'K' || magic[2] != 3 || magic[3] != 4)
                    return null;
                file.Position = 0;
                using (ZipArchive zip = new ZipArchive(file, ZipArchiveMode.Read))
                {
                    ZipArchiveEntry entry = zip.GetEntry(EntryName);
                    // A metadata file is a few hundred bytes; anything huge is not one.
                    if (entry == null || entry.Length > 1 << 20)
                        return null;
                    using (StreamReader reader = new StreamReader(entry.Open()))
                        return Parse(reader.ReadToEnd());
                }
            }
        }
    }

    public enum OtaCheckCode
    {
        /// <summary>The package does not say which phone it is for (a payload.bin, or no metadata). {0}: the phone's product.</summary>
        DeviceNotSaid,

        /// <summary>The phone did not report its product. {0}: the package's devices.</summary>
        PhoneUnknown,

        /// <summary>The package is for another phone. {0}: the package's devices, {1}: the phone's product.</summary>
        OtherDevice,

        /// <summary>The package's security patch is older than the phone's. {0}: the package's, {1}: the phone's.</summary>
        OlderPatchLevel,

        /// <summary>The package writes boot-chain or radio partitions. {0}: their names.</summary>
        CriticalPartitions,
    }

    public sealed class OtaCheckFinding
    {
        public OtaCheckFinding(OtaCheckCode code, bool destructive, params string[] values)
        {
            Code = code;
            Destructive = destructive;
            Values = values;
        }

        public OtaCheckCode Code { get; }

        /// <summary>Worth an "I have read this" before the flash.</summary>
        public bool Destructive { get; }

        public IReadOnlyList<string> Values { get; }
    }

    /// <summary>
    /// Before a payload or OTA is flashed: is it for this phone, does it go back to an older
    /// security patch, and which boot-chain and radio partitions does it write.
    /// </summary>
    public static class OtaPackageCheck
    {
        /// <param name="metadata">The OTA zip's metadata; null for a payload.bin or a zip without it.</param>
        /// <param name="phoneProduct">"getvar product"; null when the phone did not say.</param>
        /// <param name="packagePatch">The package's security patch (metadata, else the payload manifest); null when unknown.</param>
        /// <param name="phonePatch">The phone's security patch as adb last saw it; null when unknown.</param>
        public static List<OtaCheckFinding> Check(OtaMetadata metadata, string phoneProduct, string packagePatch,
            string phonePatch, IEnumerable<string> partitions)
        {
            List<OtaCheckFinding> findings = new List<OtaCheckFinding>();
            IReadOnlyList<string> devices = metadata?.Devices ?? new string[0];
            string product = string.IsNullOrWhiteSpace(phoneProduct) ? null : phoneProduct.Trim();

            if (devices.Count == 0)
                findings.Add(new OtaCheckFinding(OtaCheckCode.DeviceNotSaid, false, product ?? "?"));
            else if (product == null)
                findings.Add(new OtaCheckFinding(OtaCheckCode.PhoneUnknown, false, string.Join(", ", devices)));
            else if (!devices.Any(d => string.Equals(d, product, StringComparison.OrdinalIgnoreCase)))
                findings.Add(new OtaCheckFinding(OtaCheckCode.OtherDevice, true, string.Join(", ", devices), product));

            if (IsOlder(packagePatch, phonePatch))
                findings.Add(new OtaCheckFinding(OtaCheckCode.OlderPatchLevel, true, packagePatch.Trim(), phonePatch.Trim()));

            List<string> critical = (partitions ?? Enumerable.Empty<string>())
                .Where(PartitionSafety.IsBrickRisk).Distinct(StringComparer.Ordinal).ToList();
            if (critical.Count > 0)
                findings.Add(new OtaCheckFinding(OtaCheckCode.CriticalPartitions, true, string.Join(", ", critical)));
            return findings;
        }

        /// <summary>
        /// True when <paramref name="package"/> is an earlier patch than <paramref name="phone"/>.
        /// Both are "YYYY-MM-DD" (or "YYYY-MM"); compared by day when both have one, else by month.
        /// </summary>
        public static bool IsOlder(string package, string phone)
        {
            string a = Patch(package), b = Patch(phone);
            if (a == null || b == null)
                return false;
            if (a.Length != b.Length)
            {
                a = a.Substring(0, 7);
                b = b.Substring(0, 7);
            }
            return string.CompareOrdinal(a, b) < 0;
        }

        static string Patch(string value)
        {
            value = value?.Trim();
            if (value == null || value.Length < 7 || value[4] != '-')
                return null;
            for (int i = 0; i < value.Length; i++)
            {
                if (i == 4 || i == 7)
                {
                    if (value[i] != '-')
                        return null;
                }
                else if (!char.IsDigit(value[i]))
                {
                    return null;
                }
            }
            return value.Length >= 10 ? value.Substring(0, 10) : value.Substring(0, 7);
        }
    }
}

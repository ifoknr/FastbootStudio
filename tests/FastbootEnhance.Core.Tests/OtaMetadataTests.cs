using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using FastbootEnhance.Core.Payload;

namespace FastbootEnhance.Core.Tests
{
    public class OtaMetadataTests
    {
        const string Pixel =
            "ota-property-files=payload.bin:123:456\n" +
            "ota-required-cache=0\n" +
            "ota-type=AB\n" +
            "post-build=google/husky/husky:14/AP1A.240305.019.A1/11445699:user/release-keys\n" +
            "post-security-patch-level=2024-03-05\n" +
            "pre-device=husky\n";

        [Fact]
        public void The_metadata_names_the_phone_the_build_and_its_patch()
        {
            OtaMetadata meta = OtaMetadata.Parse(Pixel);
            Assert.Equal(new[] { "husky" }, meta.Devices);
            Assert.Equal("2024-03-05", meta.PostSecurityPatchLevel);
            Assert.Equal("AB", meta.OtaType);
            Assert.StartsWith("google/husky", meta.PostBuild);
        }

        [Fact]
        public void Several_devices_and_a_build_without_pre_device_are_understood()
        {
            Assert.Equal(new[] { "alioth", "aliothin" }, OtaMetadata.Parse("pre-device=alioth|aliothin\n").Devices);
            Assert.Equal(new[] { "OnePlus8Pro" },
                OtaMetadata.Parse("post-build=OnePlus/OnePlus8Pro_EEA/OnePlus8Pro:13/RKQ1/1:user/release-keys\n").Devices);
            Assert.Empty(OtaMetadata.Parse("ota-type=AB\n").Devices);
            Assert.Null(OtaMetadata.DeviceOfBuild("garbage"));
        }

        [Fact]
        public void The_metadata_is_read_from_an_ota_zip_and_a_payload_bin_has_none()
        {
            string folder = Path.Combine(Path.GetTempPath(), "fbe-ota-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                string zip = Path.Combine(folder, "ota.zip");
                using (FileStream file = File.Create(zip))
                using (ZipArchive archive = new ZipArchive(file, ZipArchiveMode.Create))
                {
                    using (StreamWriter writer = new StreamWriter(archive.CreateEntry(OtaMetadata.EntryName).Open(), new UTF8Encoding(false)))
                        writer.Write(Pixel);
                    archive.CreateEntry("payload.bin").Open().Dispose();
                }
                Assert.Equal(new[] { "husky" }, OtaMetadata.Read(zip).Devices);

                string bare = Path.Combine(folder, "bare.zip");
                using (FileStream file = File.Create(bare))
                using (ZipArchive archive = new ZipArchive(file, ZipArchiveMode.Create))
                    archive.CreateEntry("payload.bin").Open().Dispose();
                Assert.Null(OtaMetadata.Read(bare));

                string payload = Path.Combine(folder, "payload.bin");
                File.WriteAllBytes(payload, Encoding.ASCII.GetBytes("CrAU\0\0\0\0"));
                Assert.Null(OtaMetadata.Read(payload));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Fact]
        public void A_package_for_this_phone_with_no_boot_chain_raises_nothing()
        {
            Assert.Empty(OtaPackageCheck.Check(OtaMetadata.Parse(Pixel), "husky", "2024-03-05", "2024-02-05",
                new[] { "boot", "system", "vendor" }));
            // The product is compared without regard to case.
            Assert.Empty(OtaPackageCheck.Check(OtaMetadata.Parse(Pixel), "HUSKY", null, null, new[] { "boot" }));
        }

        [Fact]
        public void A_package_for_another_phone_is_destructive()
        {
            OtaCheckFinding finding = OtaPackageCheck.Check(OtaMetadata.Parse(Pixel), "shiba", null, null, new[] { "boot" }).Single();
            Assert.Equal(OtaCheckCode.OtherDevice, finding.Code);
            Assert.True(finding.Destructive);
            Assert.Equal(new[] { "husky", "shiba" }, finding.Values);
        }

        [Fact]
        public void A_package_or_phone_that_says_nothing_is_a_warning()
        {
            OtaCheckFinding none = OtaPackageCheck.Check(null, "husky", null, null, new[] { "boot" }).Single();
            Assert.Equal(OtaCheckCode.DeviceNotSaid, none.Code);
            Assert.False(none.Destructive);

            OtaCheckFinding phone = OtaPackageCheck.Check(OtaMetadata.Parse(Pixel), null, null, null, new[] { "boot" }).Single();
            Assert.Equal(OtaCheckCode.PhoneUnknown, phone.Code);
            Assert.False(phone.Destructive);
        }

        [Fact]
        public void An_older_patch_and_the_boot_chain_are_named()
        {
            var findings = OtaPackageCheck.Check(OtaMetadata.Parse(Pixel), "husky", "2024-03-05", "2024-04-05",
                new[] { "abl", "xbl", "modem", "boot", "system" });
            Assert.Equal(new[] { OtaCheckCode.OlderPatchLevel, OtaCheckCode.CriticalPartitions }, findings.Select(f => f.Code));
            Assert.All(findings, f => Assert.True(f.Destructive));
            Assert.Equal("abl, xbl, modem", findings[1].Values[0]);
        }

        [Theory]
        [InlineData("2024-03-05", "2024-04-05", true)]
        [InlineData("2024-03-05", "2024-03-01", false)]
        [InlineData("2024-03-05", "2024-03-05", false)]
        [InlineData("2024-03", "2024-03-05", false)]
        [InlineData("2024-02", "2024-03-05", true)]
        [InlineData(null, "2024-03-05", false)]
        [InlineData("soon", "2024-03-05", false)]
        public void Patch_levels_are_compared_by_day_or_by_month(string package, string phone, bool older)
        {
            Assert.Equal(older, OtaPackageCheck.IsOlder(package, phone));
        }
    }
}

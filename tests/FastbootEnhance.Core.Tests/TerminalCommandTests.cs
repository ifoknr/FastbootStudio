using FastbootEnhance.Core.Terminal;
using Xunit;

namespace FastbootEnhance.Core.Tests
{
    public class TerminalCommandTests
    {
        [Theory]
        [InlineData("fastboot devices", TerminalTool.Fastboot, "devices")]
        [InlineData("  ADB.exe   devices -l ", TerminalTool.Adb, "devices -l")]
        [InlineData("fastboot -s ABC getvar all", TerminalTool.Fastboot, "-s ABC getvar all")]
        public void The_tool_and_its_arguments_are_kept_as_typed(string line, TerminalTool tool, string arguments)
        {
            TerminalCommand command = TerminalCommand.Parse(line);
            Assert.Equal(TerminalProblem.None, command.Problem);
            Assert.Equal(tool, command.Tool);
            Assert.Equal(arguments, command.Arguments);
            Assert.Equal(TerminalRisk.None, command.Risk);
        }

        [Theory]
        [InlineData("", TerminalProblem.Empty)]
        [InlineData("cmd /c del *", TerminalProblem.NotAdbOrFastboot)]
        [InlineData("adb shell", TerminalProblem.InteractiveShell)]
        [InlineData("adb -s X shell -t", TerminalProblem.InteractiveShell)]
        [InlineData("fastboot flash boot \"C:\\my files\\boot.img", TerminalProblem.UnclosedQuote)]
        public void Lines_that_cannot_run_say_why(string line, TerminalProblem problem)
        {
            Assert.Equal(problem, TerminalCommand.Parse(line).Problem);
        }

        [Theory]
        [InlineData("fastboot flash abl_a abl.img", TerminalRisk.CriticalPartition, "abl_a")]
        [InlineData("fastboot -s X --slot all flash modem NON-HLOS.bin", TerminalRisk.CriticalPartition, "modem")]
        [InlineData("fastboot erase persist", TerminalRisk.CriticalPartition, "persist")]
        [InlineData("fastboot erase userdata", TerminalRisk.WipesData, null)]
        [InlineData("fastboot format:ext4 metadata", TerminalRisk.WipesData, null)]
        [InlineData("fastboot -w", TerminalRisk.WipesData, null)]
        [InlineData("fastboot erase:userdata", TerminalRisk.WipesData, null)]
        [InlineData("fastboot erase:persist", TerminalRisk.CriticalPartition, "persist")]
        [InlineData("fastboot flash:raw boot kernel", TerminalRisk.None, null)]
        [InlineData("fastboot wipe-super super_empty.img", TerminalRisk.CriticalPartition, "super_empty.img")]
        [InlineData("fastboot update-super super super_empty.img --wipe", TerminalRisk.CriticalPartition, "super")]
        [InlineData("fastboot wipe-super", TerminalRisk.CriticalPartition, "super")]
        [InlineData("fastboot flashing unlock", TerminalRisk.WipesData, null)]
        [InlineData("fastboot flashing lock", TerminalRisk.LocksBootloader, null)]
        [InlineData("fastboot oem lock", TerminalRisk.LocksBootloader, null)]
        [InlineData("adb shell su -c \"dd if=/sdcard/boot.img of=/dev/block/by-name/boot_a\"", TerminalRisk.RawBlockWrite, null)]
        [InlineData("fastboot flashall", TerminalRisk.CriticalPartition, "flashall")]
        [InlineData("fastboot -w update image.zip", TerminalRisk.CriticalPartition, "update")]
        [InlineData("fastboot set_active b", TerminalRisk.ChangesSlot, null)]
        [InlineData("fastboot --set-active=b", TerminalRisk.ChangesSlot, null)]
        [InlineData("fastboot --set-active b reboot", TerminalRisk.ChangesSlot, null)]
        [InlineData("fastboot delete-logical-partition system_a", TerminalRisk.CriticalPartition, "system_a")]
        [InlineData("fastboot snapshot-update cancel", TerminalRisk.CriticalPartition, "cancel")]
        [InlineData("fastboot reboot bootloader", TerminalRisk.None, null)]
        [InlineData("fastboot flash boot boot.img", TerminalRisk.None, null)]
        [InlineData("fastboot flash userdata userdata.img", TerminalRisk.None, null)]
        [InlineData("adb shell dd if=/dev/block/by-name/boot_a of=/sdcard/boot.img", TerminalRisk.None, null)]
        // Options between the verb and the partition are skipped.
        [InlineData("fastboot erase --slot=all modem", TerminalRisk.CriticalPartition, "modem")]
        [InlineData("fastboot flash --slot all abl abl.img", TerminalRisk.CriticalPartition, "abl")]
        [InlineData("fastboot flash --disable-verity --disable-verification vbmeta vbmeta.img", TerminalRisk.None, null)]
        // Any other erase or format still asks.
        [InlineData("fastboot erase boot", TerminalRisk.ErasesPartition, "boot")]
        [InlineData("fastboot erase super", TerminalRisk.ErasesPartition, "super")]
        [InlineData("fastboot format:ext4 system_a", TerminalRisk.ErasesPartition, "system_a")]
        [InlineData("fastboot erase --slot=all userdata", TerminalRisk.WipesData, null)]
        // adb: other ways to write, discard or wipe.
        [InlineData("adb shell su -c \"cat /sdcard/boot.img > /dev/block/by-name/boot_a\"", TerminalRisk.RawBlockWrite, null)]
        [InlineData("adb shell su -c \"blkdiscard /dev/block/sda\"", TerminalRisk.RawBlockWrite, null)]
        [InlineData("adb shell mkfs.ext4 /dev/block/by-name/userdata", TerminalRisk.RawBlockWrite, null)]
        [InlineData("adb shell rm -rf /sdcard", TerminalRisk.WipesData, null)]
        [InlineData("adb shell rm -r -f /storage/emulated/0", TerminalRisk.WipesData, null)]
        [InlineData("adb shell recovery --wipe_data", TerminalRisk.WipesData, null)]
        [InlineData("adb reboot edl", TerminalRisk.EmergencyDownload, null)]
        [InlineData("adb -s X reboot EDL", TerminalRisk.EmergencyDownload, null)]
        [InlineData("adb shell rm -rf /data/local/tmp/magisk", TerminalRisk.None, null)]
        [InlineData("adb shell rm -f /sdcard/old.img", TerminalRisk.None, null)]
        [InlineData("adb shell ls /dev/block 2>/dev/null", TerminalRisk.None, null)]
        [InlineData("adb reboot bootloader", TerminalRisk.None, null)]
        public void Risky_commands_are_recognised(string line, TerminalRisk risk, string target)
        {
            TerminalCommand command = TerminalCommand.Parse(line);
            Assert.Equal(TerminalProblem.None, command.Problem);
            Assert.Equal(risk, command.Risk);
            Assert.Equal(target, command.RiskTarget);
        }

        [Fact]
        public void Quotes_group_words_and_are_removed()
        {
            TerminalCommand command = TerminalCommand.Parse("fastboot flash boot \"C:\\my files\\boot.img\"");
            Assert.Equal(new[] { "flash", "boot", "C:\\my files\\boot.img" }, command.Words);
            Assert.Equal("flash boot \"C:\\my files\\boot.img\"", command.Arguments);
        }
    }
}

using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace FastbootEnhance
{
    static class Palette
    {
        public static Brush Get(string key)
        {
            return (Brush)Application.Current.FindResource(key);
        }
    }

    /// <summary>One line in the pre-flash checks list.</summary>
    sealed class CheckRow
    {
        public enum Level { Ok, Warn, Danger }

        public string Text { get; }
        public Brush Brush { get; }

        public CheckRow(Level level, string text)
        {
            Text = text;
            Brush = Palette.Get(level == Level.Ok ? "Ok" : level == Level.Warn ? "Warn" : "Danger");
        }
    }

    /// <summary>A list row with a tick box: Space toggles it (see <see cref="Helper.toggleOnSpace"/>).</summary>
    interface ICheckRow
    {
        bool Selected { get; set; }
    }

    /// <summary>One partition in the flash queue. Updated from worker threads via the dispatcher.</summary>
    sealed class FlashRow : INotifyPropertyChanged
    {
        public enum Stage { Queued, Extracting, Verified, Flashing, Flashed, Failed, NotWritten, Later }

        double progress;
        Stage stage = Stage.Queued;

        public FlashRow(string name, string size)
        {
            Name = name;
            Size = size;
        }

        public string Name { get; }
        public string Size { get; }

        /// <summary>0 to 100. Extraction fills the first half, writing to the device the second.</summary>
        public double Progress
        {
            get { return progress; }
            set
            {
                if (progress == value)
                    return;
                progress = value;
                Raise(nameof(Progress));
            }
        }

        public Stage Current
        {
            get { return stage; }
            set
            {
                if (stage == value)
                    return;
                stage = value;
                Raise(nameof(Current));
                Raise(nameof(State));
                Raise(nameof(StateBrush));
            }
        }

        public string State
        {
            get
            {
                switch (stage)
                {
                    case Stage.Extracting: return Properties.Resources.flash_state_extracting;
                    case Stage.Verified: return Properties.Resources.flash_state_verified;
                    case Stage.Flashing: return Properties.Resources.flash_state_flashing;
                    case Stage.Flashed: return Properties.Resources.flash_state_flashed;
                    case Stage.Failed: return Properties.Resources.flash_state_failed;
                    case Stage.NotWritten: return Properties.Resources.flash_state_not_written;
                    case Stage.Later: return Properties.Resources.flash_state_later;
                    default: return Properties.Resources.flash_state_queued;
                }
            }
        }

        public Brush StateBrush
        {
            get
            {
                switch (stage)
                {
                    case Stage.Flashed: return Palette.Get("Ok");
                    case Stage.Failed: return Palette.Get("Danger");
                    case Stage.NotWritten: return Palette.Get("Warn");
                    case Stage.Later: return Palette.Get("Warn");
                    case Stage.Queued: return Palette.Get("Faint");
                    default: return Palette.Get("Accent");
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        void Raise(string property)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
                handler(this, new PropertyChangedEventArgs(property));
        }
    }

    /// <summary>One partition on the Backup page.</summary>
    sealed class BackupRow : INotifyPropertyChanged, ICheckRow
    {
        public enum Stage { Idle, Queued, Reading, Saved, Failed, Skipped }

        bool selected;
        double progress;
        Stage stage = Stage.Idle;

        public BackupRow(FastbootEnhance.Core.Adb.DevicePartition partition)
        {
            Partition = partition;
        }

        public FastbootEnhance.Core.Adb.DevicePartition Partition { get; }
        public string Name => Partition.Name;
        public string Size => Partition.Size >= 0 ? Helper.byte2AUnit(Partition.Size) : "?";

        public bool Selected
        {
            get { return selected; }
            set
            {
                if (selected == value)
                    return;
                selected = value;
                Raise(nameof(Selected));
            }
        }

        public double Progress
        {
            get { return progress; }
            set
            {
                if (progress == value)
                    return;
                progress = value;
                Raise(nameof(Progress));
            }
        }

        public Stage Current
        {
            get { return stage; }
            set
            {
                if (stage == value)
                    return;
                stage = value;
                Raise(nameof(Current));
                Raise(nameof(State));
                Raise(nameof(StateBrush));
            }
        }

        public string State
        {
            get
            {
                switch (stage)
                {
                    case Stage.Queued: return Properties.Resources.flash_state_queued;
                    case Stage.Reading: return Properties.Resources.backup_state_reading;
                    case Stage.Saved: return Properties.Resources.backup_state_saved;
                    case Stage.Failed: return Properties.Resources.flash_state_failed;
                    case Stage.Skipped: return Properties.Resources.backup_state_skipped;
                    default: return Partition.IsCritical ? Properties.Resources.backup_state_critical : "";
                }
            }
        }

        public Brush StateBrush
        {
            get
            {
                switch (stage)
                {
                    case Stage.Saved: return Palette.Get("Ok");
                    case Stage.Failed: return Palette.Get("Danger");
                    case Stage.Skipped: return Palette.Get("Warn");
                    case Stage.Idle: return Palette.Get("Faint");
                    case Stage.Queued: return Palette.Get("Faint");
                    default: return Palette.Get("Accent");
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        void Raise(string property)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
                handler(this, new PropertyChangedEventArgs(property));
        }
    }

    /// <summary>One file or folder in the Files list.</summary>
    sealed class FileRow
    {
        public FileRow(FastbootEnhance.Core.Adb.DeviceEntry entry)
        {
            Entry = entry;
        }

        public FastbootEnhance.Core.Adb.DeviceEntry Entry { get; }
        /// <summary>
        /// A name in Latin letters is kept in reading order: right to left, the dot of ".config"
        /// or the bracket of "photo (1).jpg" would be drawn at the wrong end. A name with Arabic
        /// or Hebrew letters is left to read its own way.
        /// </summary>
        public string Name => Helper.ltrLatin(Entry.Name);
        public string Size => Entry.IsFolder ? "" : Helper.byte2AUnit(Entry.Size);
        public string Kind => Entry.IsFolder ? Properties.Resources.files_kind_folder
            : Entry.IsLink ? Properties.Resources.files_kind_link
            : Properties.Resources.files_kind_file;

        /// <summary>A folder glyph or a page glyph, from the theme's icon set.</summary>
        public Geometry Icon => (Geometry)Application.Current.FindResource(Entry.IsFolder ? "IconFolder" : "IconFile");
        public Brush IconBrush => Palette.Get(Entry.IsFolder ? "Accent" : "Dim");
    }

    /// <summary>A name and a value, for the details lists.</summary>
    sealed class InfoRow
    {
        public InfoRow(string name, string value)
        {
            Name = name;
            Value = Helper.ltr(value);
        }

        public string Name { get; }
        public string Value { get; }
    }

    /// <summary>One chunk of a sparse image, for the Chunks list.</summary>
    sealed class ChunkRow
    {
        public ChunkRow(int index, FastbootEnhance.Core.Images.SparseChunk chunk, int blockSize)
        {
            Index = index.ToString();
            Type = chunk.Type == FastbootEnhance.Core.Images.SparseChunkType.Raw ? "RAW"
                : chunk.Type == FastbootEnhance.Core.Images.SparseChunkType.Fill ? "FILL 0x" + chunk.Value.ToString("x8")
                : chunk.Type == FastbootEnhance.Core.Images.SparseChunkType.DontCare ? "DONT CARE" : "CRC32";
            Start = chunk.OutputBlock.ToString();
            Blocks = chunk.Blocks.ToString();
            Size = Helper.byte2AUnit(chunk.Blocks * blockSize);
        }

        public string Index { get; }
        public string Type { get; }
        public string Start { get; }
        public string Blocks { get; }
        public string Size { get; }
    }

    /// <summary>One logical partition of a super image.</summary>
    sealed class SuperRow : INotifyPropertyChanged, ICheckRow
    {
        public enum Stage { Idle, Queued, Extracting, Saved, Failed, Skipped }

        bool selected;
        double progress;
        Stage stage = Stage.Idle;

        public SuperRow(FastbootEnhance.Core.Images.SuperPartition partition)
        {
            Partition = partition;
            selected = CanExtract;
        }

        public FastbootEnhance.Core.Images.SuperPartition Partition { get; }
        public string Name => Partition.Name;
        public string Size => Partition.IsEmpty ? "—" : Helper.byte2AUnit(Partition.Size);

        /// <summary>Empty slots and partitions on other devices cannot be extracted from this image.</summary>
        public bool CanExtract => !Partition.IsEmpty && Partition.OnSuperOnly;

        public string Detail
        {
            get
            {
                switch (stage)
                {
                    case Stage.Queued: return Properties.Resources.flash_state_queued;
                    case Stage.Extracting: return Properties.Resources.flash_state_extracting;
                    case Stage.Saved: return Properties.Resources.backup_state_saved;
                    case Stage.Failed: return Properties.Resources.flash_state_failed;
                    case Stage.Skipped: return Properties.Resources.backup_state_skipped;
                    default:
                        return Partition.IsEmpty ? Properties.Resources.images_empty_slot : Partition.Group;
                }
            }
        }

        public bool Selected
        {
            get { return selected; }
            set
            {
                if (selected == value)
                    return;
                selected = value && CanExtract;
                Raise(nameof(Selected));
            }
        }

        public double Progress
        {
            get { return progress; }
            set
            {
                if (progress == value)
                    return;
                progress = value;
                Raise(nameof(Progress));
            }
        }

        public Stage Current
        {
            get { return stage; }
            set
            {
                if (stage == value)
                    return;
                stage = value;
                Raise(nameof(Current));
                Raise(nameof(Detail));
                Raise(nameof(StateBrush));
            }
        }

        public Brush StateBrush
        {
            get
            {
                switch (stage)
                {
                    case Stage.Saved: return Palette.Get("Ok");
                    case Stage.Failed: return Palette.Get("Danger");
                    case Stage.Skipped: return Palette.Get("Warn");
                    case Stage.Extracting: return Palette.Get("Accent");
                    default: return Palette.Get(Partition.IsEmpty ? "Faint" : "Dim");
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        void Raise(string property)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
                handler(this, new PropertyChangedEventArgs(property));
        }
    }

    /// <summary>One partition of the super image being built.</summary>
    sealed class SuperBuildRow
    {
        public SuperBuildRow(FastbootEnhance.Core.Images.SuperPlanPartition partition)
        {
            Partition = partition;
        }

        public FastbootEnhance.Core.Images.SuperPlanPartition Partition { get; }
        public string Name => Partition.Name;
        public string Group => Partition.Group;
        public string Size => Partition.HasImage ? Helper.byte2AUnit(Partition.Allocated) : "—";

        public string Image => Partition.HasImage
            ? System.IO.Path.GetFileName(Partition.ImagePath) + (Partition.ImageIsSparse ? "  · sparse" : "")
            : Properties.Resources.super_empty_partition;

        public string ImagePath => Partition.ImagePath;
        public Brush NameBrush => Palette.Get(Partition.HasImage ? "Text" : "Faint");
        public Brush ImageBrush => Palette.Get(Partition.HasImage ? "Dim" : "Faint");

        /// <summary>File names read left to right; the "empty" label follows the page.</summary>
        public FlowDirection ImageFlow => Partition.HasImage ? FlowDirection.LeftToRight : Languages.Flow;
    }

    /// <summary>
    /// A name and a value on the Phone page. Codes and versions are drawn left to right in the
    /// mono font; a value with Arabic words in it (a battery or slot line) keeps the page's
    /// direction and font, so it does not come out backwards.
    /// </summary>
    sealed class PhoneRow
    {
        public PhoneRow(string name, string value)
        {
            bool words = false;
            foreach (char c in value)
                words |= c >= '\u0600' && c <= '\u06FF';
            Name = name;
            Value = value;
            Flow = words ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            Font = (FontFamily)Application.Current.FindResource(words ? "UiFont" : "Mono");
        }

        public string Name { get; }
        public string Value { get; }
        public FlowDirection Flow { get; }
        public FontFamily Font { get; }
    }

    /// <summary>A conflict between root modules, on the Phone page.</summary>
    sealed class ConflictRow
    {
        public ConflictRow(string title, string detail, bool serious)
        {
            Title = title;
            Detail = detail;
            Brush = Palette.Get(serious ? "Danger" : "Warn");
        }

        public string Title { get; }
        public string Detail { get; }
        public Brush Brush { get; }
    }

    /// <summary>A backup on the phone, and whether it is on this PC. Updated while it is copied.</summary>
    sealed class PhoneBackupRow : INotifyPropertyChanged
    {
        string onPc;
        Brush onPcBrush;
        bool copied;
        bool idle = true;

        public PhoneBackupRow(Core.Adb.PhoneBackup backup, string type, Brush typeBrush, string size, string date)
        {
            Backup = backup;
            Type = type;
            TypeBrush = typeBrush;
            Size = size;
            Date = date;
        }

        public Core.Adb.PhoneBackup Backup { get; }
        public string Name => Backup.Name;
        public string Type { get; }
        public Brush TypeBrush { get; }
        public int Files => Backup.Files;
        public string Size { get; }
        public string Date { get; }

        public string OnPc => onPc;
        public Brush OnPcBrush => onPcBrush;

        /// <summary>The PC copy exists, so the row offers to open it instead of copying.</summary>
        public bool Copied
        {
            get { return copied; }
            set
            {
                copied = value;
                Raise(nameof(CopyVisibility));
                Raise(nameof(OpenVisibility));
            }
        }

        public bool Idle
        {
            get { return idle; }
            set
            {
                idle = value;
                Raise(nameof(Idle));
            }
        }

        public Visibility CopyVisibility => copied ? Visibility.Collapsed : Visibility.Visible;
        public Visibility OpenVisibility => copied ? Visibility.Visible : Visibility.Collapsed;

        public void SetState(string text, string brushKey)
        {
            onPc = text;
            onPcBrush = Palette.Get(brushKey);
            Raise(nameof(OnPc));
            Raise(nameof(OnPcBrush));
        }

        public event PropertyChangedEventHandler PropertyChanged;

        void Raise(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    /// <summary>One Samsung firmware file (AP, BL…) and the state of its MD5 check.</summary>
    sealed class SamsungFileRow : INotifyPropertyChanged
    {
        public enum Check { Waiting, Checking, Ok, NoMd5, Bad, Unreadable }

        Check check = Check.Waiting;
        int percent;

        public SamsungFileRow(FastbootEnhance.Core.Samsung.FirmwareFile file, long size)
        {
            File = file;
            Size = Helper.byte2AUnit(size);
        }

        public FastbootEnhance.Core.Samsung.FirmwareFile File { get; }
        public string Part => File.Part == FastbootEnhance.Core.Samsung.FirmwarePart.HomeCsc ? "HOME_CSC" : File.Part.ToString().ToUpperInvariant();
        public string Name => File.FileName;
        public string Size { get; }
        public string Problem { get; set; }

        public Check Current
        {
            get { return check; }
            set
            {
                check = value;
                Raise(nameof(State));
                Raise(nameof(StateBrush));
            }
        }

        public int Percent
        {
            get { return percent; }
            set
            {
                percent = value;
                Raise(nameof(State));
            }
        }

        public string State
        {
            get
            {
                switch (check)
                {
                    case Check.Checking: return string.Format(Properties.Resources.samsung_md5_checking, percent);
                    case Check.Ok: return Properties.Resources.samsung_md5_ok;
                    case Check.NoMd5: return Properties.Resources.samsung_md5_none;
                    case Check.Bad: return Properties.Resources.samsung_md5_bad;
                    case Check.Unreadable: return Properties.Resources.samsung_unreadable;
                    default: return "…";
                }
            }
        }

        public Brush StateBrush => Palette.Get(check == Check.Ok ? "Ok" : check == Check.Bad || check == Check.Unreadable ? "Danger"
            : check == Check.NoMd5 ? "Warn" : "Faint");

        public event PropertyChangedEventHandler PropertyChanged;

        void Raise(string name)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
                handler(this, new PropertyChangedEventArgs(name));
        }
    }

    /// <summary>One file inside a Samsung firmware tar.</summary>
    sealed class SamsungEntryRow : INotifyPropertyChanged, ICheckRow
    {
        public enum Stage { Idle, Queued, Working, Saved, Failed }

        bool selected;
        Stage stage = Stage.Idle;
        int percent;

        public SamsungEntryRow(SamsungFileRow file, FastbootEnhance.Core.Samsung.TarEntry entry)
        {
            File = file;
            Entry = entry;
        }

        public SamsungFileRow File { get; }
        public FastbootEnhance.Core.Samsung.TarEntry Entry { get; }
        public string Part => File.Part;
        public string Name => Entry.Name;
        public string Size => Helper.byte2AUnit(Entry.Size);

        public bool Selected
        {
            get { return selected; }
            set
            {
                if (selected == value)
                    return;
                selected = value;
                Raise(nameof(Selected));
                SelectionChanged?.Invoke();
            }
        }

        public static event System.Action SelectionChanged;

        public Stage Current
        {
            get { return stage; }
            set
            {
                stage = value;
                Raise(nameof(State));
                Raise(nameof(StateBrush));
            }
        }

        public int Percent
        {
            get { return percent; }
            set
            {
                percent = value;
                Raise(nameof(State));
            }
        }

        public string State
        {
            get
            {
                switch (stage)
                {
                    case Stage.Queued: return Properties.Resources.flash_state_queued;
                    case Stage.Working: return percent + "%";
                    case Stage.Saved: return Properties.Resources.backup_state_saved;
                    case Stage.Failed: return Properties.Resources.flash_state_failed;
                    default: return "";
                }
            }
        }

        public Brush StateBrush => Palette.Get(stage == Stage.Saved ? "Ok" : stage == Stage.Failed ? "Danger"
            : stage == Stage.Working ? "Accent" : "Faint");

        public event PropertyChangedEventHandler PropertyChanged;

        void Raise(string name)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
                handler(this, new PropertyChangedEventArgs(name));
        }
    }

    /// <summary>One check of firmware against the phone.</summary>
    sealed class FindingRow
    {
        public FindingRow(string glyph, string brushKey, string title, string detail)
        {
            Glyph = glyph;
            Brush = Palette.Get(brushKey);
            Title = title;
            Detail = detail;
        }

        public string Glyph { get; }
        public Brush Brush { get; }
        public string Title { get; }
        public string Detail { get; }
    }
}

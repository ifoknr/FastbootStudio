using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FastbootEnhance.Core.Payload
{
    public sealed class PartitionResult
    {
        public string Partition { get; internal set; }
        public string OutputPath { get; internal set; }
        public long Size { get; internal set; }
        public TimeSpan Elapsed { get; internal set; }

        /// <summary>Null when the partition extracted cleanly.</summary>
        public string Error { get; internal set; }

        /// <summary>
        /// Operations left out because they could not be applied. Non-zero means the image is
        /// incomplete (those blocks are zero) and was not checked against the manifest hash.
        /// </summary>
        public int SkippedOperations { get; internal set; }

        public bool Succeeded => Error == null;

        public bool Complete => Succeeded && SkippedOperations == 0;
    }

    public sealed class ExtractionReport
    {
        public IReadOnlyList<PartitionResult> Results { get; internal set; }
        public TimeSpan Elapsed { get; internal set; }

        public int SucceededCount => Results.Count(r => r.Succeeded);
        public int FailedCount => Results.Count(r => !r.Succeeded);
        public long TotalBytes => Results.Where(r => r.Succeeded).Sum(r => r.Size);
        public bool AllSucceeded => FailedCount == 0;
        public int IncompleteCount => Results.Count(r => r.Succeeded && r.SkippedOperations > 0);
    }

    /// <summary>
    /// Extracts several partitions at once. Each worker opens its own reader over the payload,
    /// so decoding scales with the number of cores instead of running one partition at a time.
    /// </summary>
    public static class PayloadExtractor
    {
        const int WriteBufferSize = 1 << 20;

        /// <summary>
        /// How many partitions to extract at once. xz, bzip2 and zstd use one worker per core.
        /// REPLACE, zero and discard are limited by the disk and stay at four.
        /// </summary>
        public static int WorkersFor(IEnumerable<PayloadPartitionInfo> partitions, int? processorCount = null)
        {
            int cores = Math.Max(1, processorCount ?? Environment.ProcessorCount);
            if (partitions != null)
            {
                foreach (PayloadPartitionInfo part in partitions)
                {
                    IReadOnlyList<string> codecs = part == null ? null : part.Codecs;
                    if (codecs == null)
                        continue;
                    for (int i = 0; i < codecs.Count; i++)
                    {
                        string codec = codecs[i];
                        if (codec == "xz" || codec == "bzip2" || codec == "zstd")
                            return cores;
                    }
                }
            }
            return Math.Min(4, cores);
        }

        public static ExtractionReport ExtractAll(
            PayloadFile payload,
            string outputDirectory,
            IEnumerable<string> partitionNames = null,
            ExtractionOptions options = null,
            IProgress<ExtractionProgress> progress = null,
            CancellationToken cancellationToken = default)
        {
            if (payload == null) throw new ArgumentNullException(nameof(payload));
            if (string.IsNullOrEmpty(outputDirectory)) throw new ArgumentNullException(nameof(outputDirectory));

            options = options ?? new ExtractionOptions();
            options.Validate();

            List<string> names = (partitionNames ?? payload.Partitions.Select(p => p.Name))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            Directory.CreateDirectory(outputDirectory);

            ConcurrentDictionary<string, PartitionResult> collected =
                new ConcurrentDictionary<string, PartitionResult>(StringComparer.Ordinal);

            // "Boot" and "boot" are two partitions to the manifest and one file to Windows: two
            // workers would write the same "boot.img.part". The first keeps the file name; the
            // others are reported, not extracted over it.
            HashSet<string> fileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> extract = new List<string>(names.Count);
            foreach (string name in names)
            {
                if (name == null || fileNames.Add(name))
                {
                    extract.Add(name);
                    continue;
                }
                collected[name] = new PartitionResult
                {
                    Partition = name,
                    OutputPath = null,
                    Size = 0,
                    Elapsed = TimeSpan.Zero,
                    Error = "partition name \"" + name + "\" differs from another only in upper and lower case; both would be the same file"
                };
            }

            Stopwatch overall = Stopwatch.StartNew();

            ParallelOptions parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = options.MaxDegreeOfParallelism,
                CancellationToken = cancellationToken
            };

            try
            {
                Parallel.ForEach(extract, parallelOptions, name =>
                {
                    collected[name] = ExtractOne(payload, name, outputDirectory, options, progress, cancellationToken);
                });
            }
            catch (OperationCanceledException)
            {
                overall.Stop();
                throw;
            }

            overall.Stop();

            // Keep the manifest's order so the report lines up with what the user sees.
            List<PartitionResult> ordered = new List<PartitionResult>(names.Count);
            foreach (string name in names)
            {
                PartitionResult result;
                if (collected.TryGetValue(name, out result))
                    ordered.Add(result);
            }

            return new ExtractionReport { Results = ordered, Elapsed = overall.Elapsed };
        }

        /// <summary>
        /// Builds the output path for a partition. Partition names come out of the payload's
        /// manifest, which is untrusted input, so a name must be a plain file name and the
        /// result must stay inside the chosen directory.
        /// </summary>
        /// <summary>Windows device names: "NUL.img" opens the device, not a file.</summary>
        static readonly System.Text.RegularExpressions.Regex ReservedName = new System.Text.RegularExpressions.Regex(
            @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\..*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        internal static string ResolveOutputPath(string outputDirectory, string name)
        {
            if (string.IsNullOrEmpty(name))
                throw new PayloadExtractionException(name, "the payload names a partition with no name");

            if (name == "." || name == ".."
                || name.IndexOf('/') >= 0 || name.IndexOf('\\') >= 0
                || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || ReservedName.IsMatch(name))
            {
                throw new PayloadExtractionException(
                    name, "partition name \"" + name + "\" is not a plain file name");
            }

            string root = Path.GetFullPath(outputDirectory);
            if (root[root.Length - 1] != Path.DirectorySeparatorChar)
                root += Path.DirectorySeparatorChar;

            string full = Path.GetFullPath(Path.Combine(root, name + ".img"));
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                throw new PayloadExtractionException(
                    name, "partition name \"" + name + "\" would write outside the chosen folder");
            }

            return full;
        }

        static PartitionResult ExtractOne(
            PayloadFile payload,
            string name,
            string outputDirectory,
            ExtractionOptions options,
            IProgress<ExtractionProgress> progress,
            CancellationToken cancellationToken)
        {
            Stopwatch watch = Stopwatch.StartNew();
            string path;

            try
            {
                path = ResolveOutputPath(outputDirectory, name);
            }
            catch (Exception e)
            {
                watch.Stop();
                return new PartitionResult
                {
                    Partition = name,
                    OutputPath = null,
                    Size = 0,
                    Elapsed = watch.Elapsed,
                    Error = e.Message
                };
            }

            // Written as "<name>.img.part" and renamed once complete, so a stopped run never
            // leaves an image that looks whole.
            AtomicFile output;
            try
            {
                output = AtomicFile.Create(path, FileAccess.ReadWrite, WriteBufferSize);
            }
            catch (Exception e)
            {
                // Nothing was created, so there is nothing of ours to delete.
                watch.Stop();
                return new PartitionResult
                {
                    Partition = name,
                    OutputPath = path,
                    Size = 0,
                    Elapsed = watch.Elapsed,
                    Error = e.Message
                };
            }

            try
            {
                using (output)
                {
                    int skipped;
                    long size = PartitionExtractor.Extract(
                        payload, name, output.Stream, options, progress, cancellationToken, out skipped);
                    output.Commit();

                    watch.Stop();
                    return new PartitionResult
                    {
                        Partition = name,
                        OutputPath = path,
                        Size = size,
                        Elapsed = watch.Elapsed,
                        SkippedOperations = skipped
                    };
                }
            }
            catch (OperationCanceledException)
            {
                watch.Stop();
                throw;
            }
            catch (Exception e)
            {
                watch.Stop();
                return new PartitionResult
                {
                    Partition = name,
                    OutputPath = path,
                    Size = 0,
                    Elapsed = watch.Elapsed,
                    Error = e.Message
                };
            }
        }
    }
}

using System;
using System.Buffers;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using ChromeosUpdateEngine;
using Microsoft.Win32.SafeHandles;

namespace FastbootEnhance.Core.Payload
{
    /// <summary>
    /// Rebuilds one partition image from a payload's install operations.
    /// </summary>
    public static class PartitionExtractor
    {
        const int CopyBufferSize = 1 << 20;

        /// <summary>
        /// Writes the image for <paramref name="partitionName"/> into <paramref name="output"/>,
        /// which must be writable and seekable. Returns the number of bytes the image occupies.
        /// </summary>
        public static long Extract(
            PayloadFile payload,
            string partitionName,
            Stream output,
            ExtractionOptions options = null,
            IProgress<ExtractionProgress> progress = null,
            CancellationToken cancellationToken = default)
        {
            int skipped;
            return Extract(payload, partitionName, output, options, progress, cancellationToken, out skipped);
        }

        /// <summary>
        /// As <see cref="Extract(PayloadFile, string, Stream, ExtractionOptions, IProgress{ExtractionProgress}, CancellationToken)"/>,
        /// also reporting how many operations were skipped. A non-zero count means the image is
        /// incomplete and was not checked against the manifest's hash.
        /// </summary>
        public static long Extract(
            PayloadFile payload,
            string partitionName,
            Stream output,
            ExtractionOptions options,
            IProgress<ExtractionProgress> progress,
            CancellationToken cancellationToken,
            out int skippedOperations)
        {
            if (payload == null) throw new ArgumentNullException(nameof(payload));
            if (partitionName == null) throw new ArgumentNullException(nameof(partitionName));
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (!output.CanWrite) throw new ArgumentException("output must be writable", nameof(output));
            if (!output.CanSeek) throw new ArgumentException("output must be seekable", nameof(output));

            options = options ?? new ExtractionOptions();
            options.Validate();
            skippedOperations = 0;

            PartitionUpdate update = payload.FindUpdate(partitionName);
            if (update == null)
                throw new PayloadExtractionException(partitionName, "no such partition in this payload");

            PayloadPartitionInfo info = payload.FindPartition(partitionName);
            if (!info.CanExtract && !options.IgnoreUnsupportedOperations)
            {
                throw new PayloadExtractionException(
                    partitionName,
                    info.UnsupportedReason ?? "this partition uses operations that cannot be applied");
            }

            long expectedSize = info.UnpackedSize;
            // NTFS SetLength writes a zero for every byte. A sparse file keeps a hole, which
            // still reads back as zeros, so ZERO, DISCARD and the manifest hash stay valid.
            TryMarkSparse(output);
            output.SetLength(expectedSize);

            long bytesWritten = 0;
            int operationsDone = 0;
            int operationsTotal = update.Operations.Count;

            byte[] copyBuffer = ArrayPool<byte>.Shared.Rent(CopyBufferSize);
            MemoryStream decoded = new MemoryStream();
            ImageHasher image = options.VerifyImageHash ? new ImageHasher() : null;

            try
            {
                using (Stream source = payload.Source.OpenStream())
                using (SHA256 sha = SHA256.Create())
                {
                    foreach (InstallOperation operation in update.Operations)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        OperationSupportInfo support = OperationSupport.Describe(operation.Type);

                        if (support.Kind != OperationSupportKind.Supported)
                        {
                            if (!options.IgnoreUnsupportedOperations)
                            {
                                throw new PayloadExtractionException(
                                    partitionName,
                                    support.Reason ?? ("operation " + operation.Type + " cannot be applied"));
                            }
                            skippedOperations++;
                            operationsDone++;
                            image?.Abandon();
                            continue;
                        }

                        long destination;
                        try
                        {
                            // Extents come from the manifest; never let one reach past the partition.
                            ExtentWriter.CheckWithin(operation.DstExtents, payload.BlockSize, expectedSize);
                            destination = ExtentWriter.TotalBytes(operation.DstExtents, payload.BlockSize);
                        }
                        catch (PayloadFormatException e)
                        {
                            throw new PayloadExtractionException(partitionName, "operation " + operationsDone + ": " + e.Message, e);
                        }

                        // ZERO and DISCARD need no write: the file reads back as zeros there.
                        // Those bytes still belong in the image hash.
                        if (operation.Type == InstallOperation.Types.Type.Zero ||
                            operation.Type == InstallOperation.Types.Type.Discard)
                        {
                            ExtentWriter.HashZeros(image, operation.DstExtents, payload.BlockSize);
                            bytesWritten += destination;
                            operationsDone++;
                            Report(progress, partitionName, bytesWritten, expectedSize, operationsDone, operationsTotal);
                            continue;
                        }

                        byte[] raw = ReadOperationData(payload, source, operation, partitionName);
                        try
                        {
                            if (options.VerifyOperationHashes && operation.HasDataSha256Hash)
                            {
                                byte[] actual = sha.ComputeHash(raw, 0, (int)operation.DataLength);
                                if (!BytesEqual(actual, operation.DataSha256Hash.ToByteArray()))
                                {
                                    throw new PayloadExtractionException(
                                        partitionName,
                                        "operation " + operationsDone + " failed its data hash check");
                                }
                            }

                            try
                            {
                                OperationCodec.DecodeInto(
                                    operation.Type, raw, (int)operation.DataLength, decoded, destination);
                            }
                            catch (Exception e)
                            {
                                throw new PayloadExtractionException(
                                    partitionName,
                                    "operation " + operationsDone + " (" + support.Codec + ") could not be decoded: " + e.Message,
                                    e);
                            }

                            long produced = decoded.Length;

                            // An operation's data must fill its extents exactly. A short stream would
                            // otherwise leave zeroed blocks that only the final hash could catch.
                            if (produced != destination && options.VerifyImageHash)
                            {
                                throw new PayloadExtractionException(
                                    partitionName,
                                    "operation " + operationsDone + " (" + support.Codec + ") produced " + produced
                                    + " bytes for " + destination + " bytes of destination blocks");
                            }

                            try
                            {
                                ExtentWriter.Write(output, operation.DstExtents, payload.BlockSize, decoded, copyBuffer, image);
                            }
                            catch (PayloadFormatException e)
                            {
                                throw new PayloadExtractionException(partitionName, "operation " + operationsDone + ": " + e.Message, e);
                            }
                            bytesWritten += produced;
                        }
                        finally
                        {
                            ArrayPool<byte>.Shared.Return(raw);
                        }

                        operationsDone++;
                        Report(progress, partitionName, bytesWritten, expectedSize, operationsDone, operationsTotal);
                    }
                }

                output.Flush();

                if (options.VerifyImageHash && skippedOperations == 0)
                {
                    byte[] actual;
                    if (image != null && image.TryFinish(expectedSize, out actual))
                        CheckFinishedImage(update, partitionName, output, actual);
                    else
                        VerifyImage(update, partitionName, output, expectedSize, copyBuffer, cancellationToken);
                }

                return expectedSize;
            }
            finally
            {
                if (image != null)
                    image.Dispose();
                decoded.Dispose();
                ArrayPool<byte>.Shared.Return(copyBuffer);
            }
        }

        /// <summary>FSCTL_SET_SPARSE. Marks a file so extending it does not write zeros.</summary>
        const uint FsctlSetSparse = 0x000900C4;

        [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
        static extern bool DeviceIoControl(
            SafeFileHandle hDevice,
            uint dwIoControlCode,
            IntPtr lpInBuffer,
            uint nInBufferSize,
            IntPtr lpOutBuffer,
            uint nOutBufferSize,
            out uint lpBytesReturned,
            IntPtr lpOverlapped);

        static void TryMarkSparse(Stream output)
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                return;
            FileStream file = output as FileStream;
            if (file == null)
                return;
            try
            {
                uint returned;
                DeviceIoControl(file.SafeFileHandle, FsctlSetSparse, IntPtr.Zero, 0, IntPtr.Zero, 0, out returned, IntPtr.Zero);
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        static byte[] ReadOperationData(
            PayloadFile payload, Stream source, InstallOperation operation, string partitionName)
        {
            long length = (long)operation.DataLength;
            if (length < 0 || length > int.MaxValue)
            {
                throw new PayloadExtractionException(
                    partitionName, "an operation declares an unusable data length of " + length);
            }

            long offset = payload.DataStart + (long)operation.DataOffset;
            if (offset < payload.DataStart || offset + length > source.Length)
            {
                throw new PayloadExtractionException(
                    partitionName, "an operation points outside the payload; the file looks truncated");
            }

            byte[] buffer = ArrayPool<byte>.Shared.Rent((int)Math.Max(length, 1));
            try
            {
                source.Position = offset;
                StreamUtil.ReadExactly(source, buffer, 0, (int)length, "the payload ended while reading an operation");
                return buffer;
            }
            catch (PayloadFormatException e)
            {
                ArrayPool<byte>.Shared.Return(buffer);
                throw new PayloadExtractionException(partitionName, e.Message, e);
            }
            catch
            {
                ArrayPool<byte>.Shared.Return(buffer);
                throw;
            }
        }

        static void VerifyImage(
            PartitionUpdate update,
            string partitionName,
            Stream output,
            long expectedSize,
            byte[] buffer,
            CancellationToken cancellationToken)
        {
            CheckSize(update, partitionName, output);
            PartitionInfo expected = update.NewPartitionInfo;
            if (expected == null || !expected.HasHash || !output.CanRead)
                return;

            output.Position = 0;
            using (SHA256 sha = SHA256.Create())
            {
                long left = expectedSize;
                while (left > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    int want = (int)Math.Min(buffer.Length, left);
                    int got = output.Read(buffer, 0, want);
                    if (got <= 0)
                        throw new PayloadExtractionException(partitionName, "could not read the image back to verify it");
                    sha.TransformBlock(buffer, 0, got, null, 0);
                    left -= got;
                }
                sha.TransformFinalBlock(buffer, 0, 0);

                CheckHash(update, partitionName, sha.Hash);
            }
        }

        /// <summary>
        /// Size check, then the manifest hash, for an image whose SHA-256 was kept while it
        /// was written. The mismatch text is the one <see cref="VerifyImage"/> uses.
        /// </summary>
        static void CheckFinishedImage(PartitionUpdate update, string partitionName, Stream output, byte[] actual)
        {
            CheckSize(update, partitionName, output);
            CheckHash(update, partitionName, actual);
        }

        static void CheckSize(PartitionUpdate update, string partitionName, Stream output)
        {
            PartitionInfo expected = update.NewPartitionInfo;
            if (expected == null || !expected.HasSize)
                return;
            if (output.Length != (long)expected.Size)
            {
                throw new PayloadExtractionException(
                    partitionName,
                    "image is " + output.Length + " bytes but the manifest says " + expected.Size);
            }
        }

        static void CheckHash(PartitionUpdate update, string partitionName, byte[] actual)
        {
            PartitionInfo expected = update.NewPartitionInfo;
            if (expected == null || !expected.HasHash)
                return;
            if (!BytesEqual(actual, expected.Hash.ToByteArray()))
            {
                throw new PayloadExtractionException(
                    partitionName,
                    "the finished image does not match the SHA-256 in the manifest");
            }
        }

        static void Report(
            IProgress<ExtractionProgress> progress,
            string partition,
            long bytesWritten,
            long totalBytes,
            int operationsDone,
            int operationsTotal)
        {
            if (progress == null)
                return;

            progress.Report(new ExtractionProgress
            {
                Partition = partition,
                BytesWritten = bytesWritten,
                TotalBytes = totalBytes,
                OperationsDone = operationsDone,
                OperationsTotal = operationsTotal
            });
        }

        static bool BytesEqual(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
                return false;

            int diff = 0;
            for (int i = 0; i < left.Length; i++)
                diff |= left[i] ^ right[i];
            return diff == 0;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using ChromeosUpdateEngine;

namespace FastbootEnhance.Core.Payload
{
    /// <summary>
    /// Places an operation's decoded bytes into its destination extents.
    /// An operation may name several extents; its data fills them in order, which is
    /// why a single-extent-only reader rejects modern payloads.
    /// </summary>
    internal static class ExtentWriter
    {
        /// <summary>update_engine marks an absent block run with an all-ones start block.</summary>
        const ulong SparseHole = ulong.MaxValue;

        /// <summary>
        /// Byte offset just past <paramref name="extent"/>. Extents come from the manifest, which
        /// is untrusted, so a run that overflows a 64-bit offset is a format error.
        /// </summary>
        static long EndOf(Extent extent, uint blockSize)
        {
            try
            {
                checked
                {
                    ulong endBlock = extent.StartBlock + extent.NumBlocks;
                    return (long)(endBlock * blockSize);
                }
            }
            catch (OverflowException)
            {
                throw new PayloadFormatException(
                    "an extent at block " + extent.StartBlock + " with " + extent.NumBlocks + " blocks is out of range");
            }
        }

        internal static long TotalBytes(IList<Extent> extents, uint blockSize)
        {
            long total = 0;
            for (int i = 0; i < extents.Count; i++)
            {
                if (extents[i].StartBlock == SparseHole)
                    continue;
                try
                {
                    total = checked(total + (long)(extents[i].NumBlocks * blockSize));
                }
                catch (OverflowException)
                {
                    throw new PayloadFormatException("an operation's extents add up to more than 2^63 bytes");
                }
            }
            return total;
        }

        internal static long HighestByteOffset(IList<Extent> extents, uint blockSize)
        {
            long end = 0;
            for (int i = 0; i < extents.Count; i++)
            {
                if (extents[i].StartBlock == SparseHole)
                    continue;
                end = Math.Max(end, EndOf(extents[i], blockSize));
            }
            return end;
        }

        /// <summary>
        /// Throws unless every extent lies inside the first <paramref name="limit"/> bytes, so
        /// a damaged or hostile manifest cannot grow the output file without bound.
        /// </summary>
        internal static void CheckWithin(IList<Extent> extents, uint blockSize, long limit)
        {
            long end = HighestByteOffset(extents, blockSize);
            if (end > limit)
            {
                throw new PayloadFormatException(
                    "an operation writes up to byte " + end + " of a partition that is only " + limit + " bytes");
            }
        }

        /// <summary>
        /// Copies every remaining byte of <paramref name="data"/> into <paramref name="dst"/>
        /// across <paramref name="extents"/>. The caller has already checked that the extents fit
        /// the partition and that the data fills them. <paramref name="hash"/>, when set, is
        /// updated with the same bytes at each extent's destination offset.
        /// </summary>
        internal static void Write(
            Stream dst, IList<Extent> extents, uint blockSize, MemoryStream data, byte[] copyBuffer,
            ImageHasher hash)
        {
            long remaining = data.Length - data.Position;

            for (int i = 0; i < extents.Count && remaining > 0; i++)
            {
                Extent extent = extents[i];
                if (extent.StartBlock == SparseHole)
                    continue;

                long capacity = (long)extent.NumBlocks * blockSize;
                long take = Math.Min(capacity, remaining);

                long at = (long)extent.StartBlock * blockSize;
                dst.Seek(at, SeekOrigin.Begin);

                long left = take;
                while (left > 0)
                {
                    int want = (int)Math.Min(copyBuffer.Length, left);
                    int got = data.Read(copyBuffer, 0, want);
                    if (got <= 0)
                        throw new PayloadFormatException("decoded operation data ended early");
                    dst.Write(copyBuffer, 0, got);
                    hash?.Add(at, copyBuffer, 0, got);
                    at += got;
                    left -= got;
                }

                remaining -= take;
            }

            if (remaining > 0)
            {
                throw new PayloadFormatException(
                    "operation produced " + remaining + " bytes more than its destination extents hold");
            }
        }

        /// <summary>
        /// ZERO and DISCARD leave each extent's bytes as zeros. Count them in
        /// <paramref name="hash"/> at the extent's own offset, holes between extents included.
        /// </summary>
        internal static void HashZeros(ImageHasher hash, IList<Extent> extents, uint blockSize)
        {
            if (hash == null)
                return;
            for (int i = 0; i < extents.Count; i++)
            {
                Extent extent = extents[i];
                if (extent.StartBlock == SparseHole)
                    continue;
                hash.AddZeros((long)extent.StartBlock * blockSize, (long)extent.NumBlocks * blockSize);
            }
        }
    }

    /// <summary>
    /// SHA-256 of the logical image, updated as extents are written. Gaps, ZERO and DISCARD
    /// are zeros. A write that starts before the byte already hashed (overlap or out of order)
    /// gives up, and the caller re-reads the file.
    /// </summary>
    internal sealed class ImageHasher : IDisposable
    {
        const int ZeroBufferSize = 1 << 20;

        readonly SHA256 sha = SHA256.Create();
        readonly byte[] zeros = new byte[ZeroBufferSize];
        long covered;
        bool abandoned;

        public void Abandon() => abandoned = true;

        /// <summary>Hash <paramref name="count"/> bytes of <paramref name="data"/> that were just written at <paramref name="offset"/>.</summary>
        public void Add(long offset, byte[] data, int index, int count)
        {
            if (abandoned || count <= 0)
                return;
            if (offset < covered)
            {
                abandoned = true;
                return;
            }
            if (offset > covered)
                AddZeros(covered, offset - covered);
            if (abandoned)
                return;
            sha.TransformBlock(data, index, count, null, 0);
            covered += count;
        }

        /// <summary>Hash <paramref name="count"/> zero bytes that belong at <paramref name="offset"/>.</summary>
        public void AddZeros(long offset, long count)
        {
            if (abandoned || count <= 0)
                return;
            if (offset < covered)
            {
                abandoned = true;
                return;
            }
            long gap = offset - covered;
            long total = gap + count;
            while (total > 0)
            {
                int n = (int)Math.Min(zeros.Length, total);
                sha.TransformBlock(zeros, 0, n, null, 0);
                covered += n;
                total -= n;
            }
        }

        /// <summary>
        /// Finishes the hash when every byte up to <paramref name="size"/> was covered in order.
        /// The tail, if any, is zeros. Returns false when the running hash was abandoned.
        /// </summary>
        public bool TryFinish(long size, out byte[] hash)
        {
            hash = null;
            if (abandoned || covered > size)
            {
                abandoned = true;
                return false;
            }
            if (covered < size)
                AddZeros(covered, size - covered);
            if (abandoned)
                return false;
            sha.TransformFinalBlock(zeros, 0, 0);
            hash = (byte[])sha.Hash.Clone();
            return true;
        }

        public void Dispose() => sha.Dispose();
    }
}

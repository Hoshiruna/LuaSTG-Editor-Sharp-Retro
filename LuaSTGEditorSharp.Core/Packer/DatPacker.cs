using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ICSharpCode.SharpZipLib.Checksum;
using ICSharpCode.SharpZipLib.Zip.Compression;
using ICSharpCode.SharpZipLib.Zip.Compression.Streams;

namespace LuaSTGEditorSharp.Packer
{
    public class DatPacker : PackerBase
    {
        public const string name = "dat";

        private const int MagicLength = 8;
        private const int HeaderSize = MagicLength + 4 + 4 + 4 + 4;
        private const int CompressionThreshold = 0x100;
        private const int IoChunkSize = 16 * 1024;

        public DatPacker(string targetArchivePath) : base(targetArchivePath)
        {
        }

        protected override string GetTargetWithExtension(string targetPath)
        {
            return targetPath + ".dat";
        }

        public override bool TargetExists()
        {
            return File.Exists(TargetArchivePath);
        }

        public override IEnumerable<string> PackByDictReporting(Dictionary<string, string> path, bool removeIfExists)
        {
            if (path == null)
            {
                yield break;
            }

            if (TargetExists())
            {
                File.Delete(TargetArchivePath);
            }

            string tmpPath = TargetArchivePath + ".tmp";
            var entries = new List<DatArchiveEntry>();
            foreach (KeyValuePair<string, string> kvp in path)
            {
                string sourcePath = Path.GetFullPath(kvp.Value);
                entries.Add(new DatArchiveEntry(kvp.Key, sourcePath));
            }

            try
            {
                using (var tmpStream = new FileStream(tmpPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                {
                    var header = new DatArchiveHeader
                    {
                        Version = DatArchiveEncryption.ArchiveVersion,
                        EntryCount = checked((uint)entries.Count),
                        HeaderOffset = 0,
                        HeaderSize = 0
                    };

                    WriteHeader(tmpStream, header);

                    var headerKey = DatArchiveEncryption.GetHeaderKey();
                    byte headerKeyBase = headerKey.keyBase;
                    byte headerKeyStep = headerKey.keyStep;

                    foreach (DatArchiveEntry entry in entries)
                    {
                        yield return $"Adding file \"{entry.SourcePath}\" to dat archive.";

                        entry.OffsetPos = checked((uint)tmpStream.Position);

                        long sizeFullLong = new FileInfo(entry.SourcePath).Length;
                        if (sizeFullLong > uint.MaxValue)
                        {
                            throw new InvalidDataException($"File too large for dat archive: {entry.SourcePath}");
                        }

                        entry.SizeFull = (uint)sizeFullLong;
                        entry.CompressionType = (entry.SizeFull > 0 && entry.SizeFull < CompressionThreshold)
                            ? DatCompressionType.None
                            : DatCompressionType.Zlib;

                        string keyPath = NormalizePathForKey(entry.SourcePath);
                        var fileKey = DatArchiveEncryption.GetFileKey(keyPath, headerKeyBase, headerKeyStep);
                        entry.KeyBase = fileKey.keyBase;
                        entry.KeyStep = fileKey.keyStep;

                        entry.Crc32 = WriteEntryData(tmpStream, entry);

                        yield return $"Added file \"{entry.SourcePath}\" to dat archive.";
                    }

                    header.HeaderOffset = checked((uint)tmpStream.Position);
                    header.HeaderSize = WriteHeaderInfo(tmpStream, entries);

                    UpdateHeaderOffsets(tmpStream, header);

                    EncryptArchive(tmpPath, TargetArchivePath, header, entries, headerKeyBase, headerKeyStep);
                }
            }
            finally
            {
                if (File.Exists(tmpPath))
                {
                    File.Delete(tmpPath);
                }
            }
        }

        private static void WriteHeader(Stream stream, DatArchiveHeader header)
        {
            using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
            byte[] magic = DatArchiveEncryption.GetMagicBytes(MagicLength);
            writer.Write(magic);
            writer.Write(header.Version);
            writer.Write(header.EntryCount);
            writer.Write(header.HeaderOffset);
            writer.Write(header.HeaderSize);
        }

        private static void UpdateHeaderOffsets(Stream stream, DatArchiveHeader header)
        {
            using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
            stream.Seek(MagicLength + 4 + 4, SeekOrigin.Begin);
            writer.Write(header.HeaderOffset);
            writer.Write(header.HeaderSize);
        }

        private static uint WriteEntryData(Stream tmpStream, DatArchiveEntry entry)
        {
            if (entry.SizeFull == 0)
            {
                entry.SizeStored = 0;
                return 0;
            }

            long startPos = tmpStream.Position;
            var crc = new Crc32();
            byte[] buffer = new byte[IoChunkSize];

            using (var fileStream = new FileStream(entry.SourcePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (entry.CompressionType == DatCompressionType.Zlib)
                {
                    var deflater = new Deflater(Deflater.DEFAULT_COMPRESSION, false);
                    using var deflaterStream = new DeflaterOutputStream(tmpStream, deflater) { IsStreamOwner = false };
                    int read;
                    while ((read = fileStream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        crc.Update(new ArraySegment<byte>(buffer, 0, read));
                        deflaterStream.Write(buffer, 0, read);
                    }
                    deflaterStream.Finish();
                }
                else
                {
                    int read;
                    while ((read = fileStream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        crc.Update(new ArraySegment<byte>(buffer, 0, read));
                        tmpStream.Write(buffer, 0, read);
                    }
                }
            }

            entry.SizeStored = checked((uint)(tmpStream.Position - startPos));
            return (uint)crc.Value;
        }

        private static uint WriteHeaderInfo(Stream tmpStream, List<DatArchiveEntry> entries)
        {
            if (entries.Count == 0)
            {
                return 0;
            }

            using var infoStream = new MemoryStream();
            using (var writer = new BinaryWriter(infoStream, Encoding.Unicode, true))
            {
                foreach (DatArchiveEntry entry in entries)
                {
                    writer.Write(entry.RecordSize);
                    entry.WriteRecord(writer);
                }
            }

            infoStream.Position = 0;

            long startPos = tmpStream.Position;
            var deflater = new Deflater(Deflater.DEFAULT_COMPRESSION, false);
            using (var deflaterStream = new DeflaterOutputStream(tmpStream, deflater) { IsStreamOwner = false })
            {
                infoStream.CopyTo(deflaterStream);
                deflaterStream.Finish();
            }

            return checked((uint)(tmpStream.Position - startPos));
        }

        private static void EncryptArchive(
            string srcPath,
            string destPath,
            DatArchiveHeader header,
            List<DatArchiveEntry> entries,
            byte headerKeyBase,
            byte headerKeyStep)
        {
            using var src = new FileStream(srcPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var dest = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None);

            byte[] buffer = new byte[IoChunkSize];
            byte headerBase = headerKeyBase;

            src.Position = 0;
            int readHeader = src.Read(buffer, 0, HeaderSize);
            if (readHeader != HeaderSize)
            {
                throw new InvalidDataException("Failed to read dat header.");
            }

            DatArchiveEncryption.ShiftBlock(buffer, readHeader, ref headerBase, headerKeyStep);
            dest.Write(buffer, 0, readHeader);

            foreach (DatArchiveEntry entry in entries)
            {
                uint remaining = entry.SizeStored;
                if (remaining == 0)
                {
                    continue;
                }

                byte localBase = entry.KeyBase;
                src.Position = entry.OffsetPos;
                dest.Position = entry.OffsetPos;

                while (remaining > 0)
                {
                    int toRead = remaining > buffer.Length ? buffer.Length : (int)remaining;
                    int read = src.Read(buffer, 0, toRead);
                    if (read <= 0)
                    {
                        break;
                    }

                    DatArchiveEncryption.ShiftBlock(buffer, read, ref localBase, entry.KeyStep);
                    dest.Write(buffer, 0, read);
                    remaining -= (uint)read;
                }
            }

            if (header.HeaderSize > 0)
            {
                uint remaining = header.HeaderSize;
                src.Position = header.HeaderOffset;
                dest.Position = header.HeaderOffset;

                while (remaining > 0)
                {
                    int toRead = remaining > buffer.Length ? buffer.Length : (int)remaining;
                    int read = src.Read(buffer, 0, toRead);
                    if (read <= 0)
                    {
                        break;
                    }

                    // Note: headerBase was already advanced by the header encryption above.
                    DatArchiveEncryption.ShiftBlock(buffer, read, ref headerBase, headerKeyStep);
                    dest.Write(buffer, 0, read);
                    remaining -= (uint)read;
                }
            }
        }

        private static string NormalizePathForKey(string path)
        {
            return Path.GetFullPath(path).Replace('\\', '/');
        }
    }

    internal enum DatCompressionType : byte
    {
        None = 0,
        Zlib = 1
    }

    internal struct DatArchiveHeader
    {
        public uint Version;
        public uint EntryCount;
        public uint HeaderOffset;
        public uint HeaderSize;
    }

    internal sealed class DatArchiveEntry
    {
        public DatArchiveEntry(string archivePath, string sourcePath)
        {
            if (archivePath == null) throw new ArgumentNullException(nameof(archivePath));
            if (sourcePath == null) throw new ArgumentNullException(nameof(sourcePath));
            ArchivePath = archivePath;
            SourcePath = sourcePath;
        }

        public string ArchivePath { get; }
        public string SourcePath { get; }

        public DatCompressionType CompressionType { get; set; } = DatCompressionType.Zlib;
        public uint SizeFull { get; set; }
        public uint SizeStored { get; set; }
        public uint OffsetPos { get; set; }
        public byte KeyBase { get; set; }
        public byte KeyStep { get; set; }
        public uint Crc32 { get; set; }

        public uint RecordSize => checked((uint)(ArchivePath.Length * 2 + 23));

        public void WriteRecord(BinaryWriter writer)
        {
            writer.Write((uint)ArchivePath.Length);
            byte[] pathBytes = Encoding.Unicode.GetBytes(ArchivePath);
            writer.Write(pathBytes);
            writer.Write((byte)CompressionType);
            writer.Write(SizeFull);
            writer.Write(SizeStored);
            writer.Write(OffsetPos);
            writer.Write(KeyBase);
            writer.Write(KeyStep);
            writer.Write(Crc32);
        }
    }

    internal static class DatArchiveEncryption
    {
        internal const string HeaderArchiveFile = "LSTGRETROARC\0\0";
        internal const uint ArchiveVersion = 2;

        private const string EncryptionKey = "Sonic The Hedgehog";

        internal static byte[] GetMagicBytes(int length)
        {
            byte[] src = Encoding.ASCII.GetBytes(HeaderArchiveFile);
            if (src.Length < length)
            {
                throw new InvalidDataException("Archive magic length is invalid.");
            }

            var magic = new byte[length];
            Array.Copy(src, magic, length);
            return magic;
        }

        internal static (byte keyBase, byte keyStep) GetHeaderKey()
        {
            uint hash = Fnv1a(Encoding.ASCII.GetBytes(EncryptionKey));
            byte keyBase = (byte)((hash & 0x000000FF) ^ 0x55);
            byte keyStep = (byte)(((hash & 0x0000FF00) >> 8) ^ 0xC8);
            return (keyBase, keyStep);
        }

        internal static (byte keyBase, byte keyStep) GetFileKey(string path, byte headerBase, byte headerStep)
        {
            uint hash = Fnv1a(Encoding.UTF8.GetBytes(path));
            byte keyBase = (byte)((((hash & 0xFF000000) >> 24) ^ headerBase) ^ 0x4A);
            byte keyStep = (byte)((((hash & 0x00FF0000) >> 16) ^ headerStep) ^ 0xEB);
            return (keyBase, keyStep);
        }

        internal static void ShiftBlock(byte[] data, int count, ref byte baseValue, byte step)
        {
            unchecked
            {
                for (int i = 0; i < count; i++)
                {
                    data[i] ^= baseValue;
                    baseValue = (byte)((baseValue * 0xBD) + step);
                }
            }
        }

        private static uint Fnv1a(byte[] data)
        {
            const uint offsetBasis = 2166136261u;
            const uint fnvPrime = 16777619u;
            uint hash = offsetBasis;
            for (int i = 0; i < data.Length; i++)
            {
                hash ^= data[i];
                hash *= fnvPrime;
            }
            return hash;
        }
    }
}

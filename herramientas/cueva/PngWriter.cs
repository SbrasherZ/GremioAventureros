using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace CavePreview
{
    /// <summary>
    /// Minimal 24-bit RGB PNG encoder using ZLibStream and an inline CRC32 table.
    /// </summary>
    internal static class PngWriter
    {
        static readonly byte[] Signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
        static readonly uint[] CrcTable = BuildCrcTable();

        public static void WriteRgb(string path, int width, int height, byte[] rgb)
        {
            using (var fs = File.Create(path))
            {
                fs.Write(Signature, 0, Signature.Length);

                var ihdr = new byte[13];
                WriteBE32(ihdr, 0, (uint)width);
                WriteBE32(ihdr, 4, (uint)height);
                ihdr[8] = 8; // bit depth
                ihdr[9] = 2; // RGB
                WriteChunk(fs, "IHDR", ihdr);

                byte[] compressed;
                using (var ms = new MemoryStream())
                {
                    using (var zlib = new ZLibStream(ms, CompressionLevel.Optimal, leaveOpen: true))
                    {
                        int stride = width * 3;
                        var row = new byte[stride + 1];
                        for (int y = 0; y < height; y++)
                        {
                            row[0] = 0; // filter type 0 (None)
                            Buffer.BlockCopy(rgb, y * stride, row, 1, stride);
                            zlib.Write(row, 0, row.Length);
                        }
                    }
                    compressed = ms.ToArray();
                }

                WriteChunk(fs, "IDAT", compressed);
                WriteChunk(fs, "IEND", Array.Empty<byte>());
            }
        }

        static void WriteChunk(Stream dst, string type, byte[] data)
        {
            var typeBytes = Encoding.ASCII.GetBytes(type);
            WriteBE32(dst, (uint)data.Length);
            dst.Write(typeBytes, 0, 4);
            if (data.Length > 0) dst.Write(data, 0, data.Length);
            uint crc = UpdateCrc(UpdateCrc(0xFFFFFFFFu, typeBytes), data) ^ 0xFFFFFFFFu;
            WriteBE32(dst, crc);
        }

        static void WriteBE32(Stream dst, uint v)
        {
            dst.WriteByte((byte)(v >> 24));
            dst.WriteByte((byte)(v >> 16));
            dst.WriteByte((byte)(v >> 8));
            dst.WriteByte((byte)v);
        }

        static void WriteBE32(byte[] buf, int offset, uint v)
        {
            buf[offset] = (byte)(v >> 24);
            buf[offset + 1] = (byte)(v >> 16);
            buf[offset + 2] = (byte)(v >> 8);
            buf[offset + 3] = (byte)v;
        }

        static uint[] BuildCrcTable()
        {
            var t = new uint[256];
            for (uint n = 0; n < 256; n++)
            {
                uint c = n;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                t[n] = c;
            }
            return t;
        }

        static uint UpdateCrc(uint crc, byte[] buf)
        {
            for (int i = 0; i < buf.Length; i++)
                crc = CrcTable[(crc ^ buf[i]) & 0xFF] ^ (crc >> 8);
            return crc;
        }
    }
}

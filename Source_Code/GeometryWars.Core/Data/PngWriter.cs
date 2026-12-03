using System;
using System.IO;
using System.IO.Compression;

namespace GeometryWars.Data
{
    /// <summary>Minimal PNG encoder (used for headless frame snapshots and Graphics Lab export).</summary>
    public static class PngWriter
    {
        public static void Save(string path, uint[] argb, int w, int h)
        {
            using (var fs = File.Create(path)) Write(fs, argb, w, h);
        }
        public static void Write(Stream s, uint[] argb, int w, int h)
        {
            s.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            var ihdr = new byte[13];
            WriteBE(ihdr, 0, w); WriteBE(ihdr, 4, h); ihdr[8] = 8; ihdr[9] = 2;
            Chunk(s, "IHDR", ihdr);
            var raw = new byte[(w * 3 + 1) * h];
            int o = 0;
            for (int y = 0; y < h; y++)
            {
                raw[o++] = 0;
                for (int x = 0; x < w; x++) { uint c = argb[y * w + x]; raw[o++] = (byte)(c >> 16); raw[o++] = (byte)(c >> 8); raw[o++] = (byte)c; }
            }
            using (var ms = new MemoryStream())
            {
                using (var z = new ZLibStream(ms, CompressionLevel.Fastest, true)) z.Write(raw, 0, raw.Length);
                Chunk(s, "IDAT", ms.ToArray());
            }
            Chunk(s, "IEND", new byte[0]);
        }
        static void WriteBE(byte[] b, int o, int v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }
        static void Chunk(Stream s, string type, byte[] data)
        {
            var len = new byte[4]; WriteBE(len, 0, data.Length); s.Write(len, 0, 4);
            var td = new byte[4 + data.Length];
            for (int i = 0; i < 4; i++) td[i] = (byte)type[i];
            Array.Copy(data, 0, td, 4, data.Length);
            s.Write(td, 0, td.Length);
            var crc = new byte[4]; WriteBE(crc, 0, (int)Crc32(td)); s.Write(crc, 0, 4);
        }
        static uint[] table;
        static uint Crc32(byte[] d)
        {
            if (table == null) { table = new uint[256]; for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; table[n] = c; } }
            uint crc = 0xFFFFFFFFu;
            foreach (byte b in d) crc = table[(crc ^ b) & 0xFF] ^ (crc >> 8);
            return crc ^ 0xFFFFFFFFu;
        }
    }
}

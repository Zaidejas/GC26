using System.Collections.Generic;
using System.IO;

namespace GC26.Minesweeper
{
    // A small animated-GIF writer (GIF89a), so the game can save its own short clips without extra tools.
    // Frames are 32-bit RGBA pixels, bottom row first (as Unity's Texture2D gives them).
    // One shared 256-colour palette is built from the most common colours of all frames (the UI uses
    // few flat colours, so this looks clean); every pixel gets the nearest palette colour. Loops forever.
    public static class MinesweeperGifEncoder
    {
        public static void Write(string path, int width, int height, IList<byte[]> framesRgba, int delayCentiseconds)
        {
            using var stream = File.Create(path);
            Write(stream, width, height, framesRgba, delayCentiseconds);
        }

        public static void Write(Stream s, int width, int height, IList<byte[]> framesRgba, int delayCentiseconds)
        {
            byte[] palette = BuildPalette(framesRgba, out byte[] lookup);
            var w = new BinaryWriter(s);

            w.Write(new[] { (byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a' });
            w.Write((ushort)width);
            w.Write((ushort)height);
            w.Write((byte)0xF7);                 // global colour table, 8 bits per colour, 256 entries
            w.Write((byte)0);                    // background colour index
            w.Write((byte)0);                    // pixel aspect ratio
            w.Write(palette);

            // Loop forever (NETSCAPE2.0 extension).
            w.Write(new byte[] { 0x21, 0xFF, 0x0B });
            w.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));
            w.Write(new byte[] { 0x03, 0x01, 0x00, 0x00, 0x00 });

            var indices = new byte[width * height];
            foreach (byte[] rgba in framesRgba)
            {
                // Graphic control extension: the frame's delay.
                w.Write(new byte[] { 0x21, 0xF9, 0x04, 0x00 });
                w.Write((ushort)delayCentiseconds);
                w.Write(new byte[] { 0x00, 0x00 });

                // Image descriptor: the whole canvas, no local palette.
                w.Write((byte)0x2C);
                w.Write((ushort)0); w.Write((ushort)0);
                w.Write((ushort)width); w.Write((ushort)height);
                w.Write((byte)0);

                // Pixels, top row first.
                for (int y = 0; y < height; y++)
                {
                    int src = (height - 1 - y) * width * 4, dst = y * width;
                    for (int x = 0; x < width; x++, src += 4)
                        indices[dst + x] = lookup[Key(rgba[src], rgba[src + 1], rgba[src + 2])];
                }
                WriteLzw(w, indices);
            }
            w.Write((byte)0x3B);                 // end of file
            w.Flush();
        }

        // Colours are grouped by 5 bits per channel (32768 groups). The 256 most common groups become the
        // palette (their average colour); every group then maps to its nearest palette colour.
        static byte[] BuildPalette(IList<byte[]> frames, out byte[] lookup)
        {
            var count = new long[32768];
            var sumR = new long[32768]; var sumG = new long[32768]; var sumB = new long[32768];
            int step = frames.Count > 12 ? frames.Count / 12 : 1;              // sample about 12 frames
            for (int f = 0; f < frames.Count; f += step)
            {
                byte[] p = frames[f];
                for (int i = 0; i < p.Length; i += 4)
                {
                    int k = Key(p[i], p[i + 1], p[i + 2]);
                    count[k]++; sumR[k] += p[i]; sumG[k] += p[i + 1]; sumB[k] += p[i + 2];
                }
            }
            var order = new List<int>();
            for (int k = 0; k < 32768; k++) if (count[k] > 0) order.Add(k);
            order.Sort((a, b) => count[b].CompareTo(count[a]));

            var palette = new byte[256 * 3];
            int used = System.Math.Min(256, order.Count);
            for (int i = 0; i < used; i++)
            {
                int k = order[i];
                palette[i * 3] = (byte)(sumR[k] / count[k]);
                palette[i * 3 + 1] = (byte)(sumG[k] / count[k]);
                palette[i * 3 + 2] = (byte)(sumB[k] / count[k]);
            }

            lookup = new byte[32768];
            for (int k = 0; k < 32768; k++)
            {
                int r = ((k >> 10) & 31) * 8 + 4, g = ((k >> 5) & 31) * 8 + 4, b = (k & 31) * 8 + 4;
                int best = 0, bestDist = int.MaxValue;
                for (int i = 0; i < used; i++)
                {
                    int dr = r - palette[i * 3], dg = g - palette[i * 3 + 1], db = b - palette[i * 3 + 2];
                    int d = dr * dr * 2 + dg * dg * 4 + db * db * 3;                 // eyes are most sensitive to green
                    if (d < bestDist) { bestDist = d; best = i; }
                }
                lookup[k] = (byte)best;
            }
            return palette;
        }

        static int Key(byte r, byte g, byte b) => ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3);

        // GIF's LZW compression with 8-bit pixels, written in sub-blocks of up to 255 bytes.
        static void WriteLzw(BinaryWriter w, byte[] pixels)
        {
            const int minCodeSize = 8, clear = 256, end = 257;
            w.Write((byte)minCodeSize);
            var output = new List<byte>(pixels.Length / 4);
            int bitBuffer = 0, bitCount = 0;
            void Emit(int code, int size)
            {
                bitBuffer |= code << bitCount;
                bitCount += size;
                while (bitCount >= 8) { output.Add((byte)bitBuffer); bitBuffer >>= 8; bitCount -= 8; }
            }

            var table = new Dictionary<int, int>(4096);
            int codeSize = minCodeSize + 1, next = end + 1;
            Emit(clear, codeSize);
            int prefix = pixels[0];
            for (int i = 1; i < pixels.Length; i++)
            {
                int c = pixels[i];
                int key = (prefix << 8) | c;
                if (table.TryGetValue(key, out int code)) { prefix = code; continue; }
                Emit(prefix, codeSize);
                if (next < 4096)
                {
                    table[key] = next++;
                    if (next > (1 << codeSize) && codeSize < 12) codeSize++;
                }
                else
                {
                    Emit(clear, codeSize);                 // table full: start again
                    table.Clear();
                    codeSize = minCodeSize + 1;
                    next = end + 1;
                }
                prefix = c;
            }
            Emit(prefix, codeSize);
            if (next >= (1 << codeSize) && codeSize < 12) codeSize++;   // the reader widens here too
            Emit(end, codeSize);
            if (bitCount > 0) output.Add((byte)bitBuffer);

            for (int i = 0; i < output.Count; i += 255)
            {
                int n = System.Math.Min(255, output.Count - i);
                w.Write((byte)n);
                for (int j = 0; j < n; j++) w.Write(output[i + j]);
            }
            w.Write((byte)0);                              // end of the image data
        }
    }
}

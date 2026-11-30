using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace GC26.Minesweeper.Tests
{
    // The GIF writer must produce a file a normal GIF reader understands. A tiny reader here decodes it
    // again and checks every pixel.
    public class MinesweeperGifEncoderTests
    {
        [Test]
        public void FlatColours_DecodeToTheSamePixels()
        {
            // 3 colours in a pattern, 2 frames.
            byte[][] colours = { new byte[] { 31, 36, 48 }, new byte[] { 224, 48, 43 }, new byte[] { 242, 196, 24 } };
            var frames = new List<byte[]> { MakeFrame(40, 30, (x, y) => colours[(x / 5 + y / 3) % 3]), MakeFrame(40, 30, (x, y) => colours[(x + y) % 2]) };
            AssertRoundTrip(40, 30, frames, exact: true);
        }

        [Test]
        public void ManyColours_LongData_StillDecodes()
        {
            // About 4000 colours and enough pixels to fill the LZW table several times (12-bit codes, resets).
            var frames = new List<byte[]> { MakeFrame(300, 200, (x, y) => new[] { (byte)(x * 7), (byte)(y * 13), (byte)((x * y) & 255) }) };
            AssertRoundTrip(300, 200, frames, exact: false);
        }

        static byte[] MakeFrame(int w, int h, System.Func<int, int, byte[]> colour)
        {
            var p = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    byte[] c = colour(x, h - 1 - y);                 // frames are stored bottom row first
                    int i = (y * w + x) * 4;
                    p[i] = c[0]; p[i + 1] = c[1]; p[i + 2] = c[2]; p[i + 3] = 255;
                }
            return p;
        }

        static void AssertRoundTrip(int w, int h, List<byte[]> frames, bool exact)
        {
            var ms = new MemoryStream();
            MinesweeperGifEncoder.Write(ms, w, h, frames, 10);
            List<byte[]> decoded = Decode(ms.ToArray(), out int dw, out int dh);
            Assert.AreEqual(w, dw);
            Assert.AreEqual(h, dh);
            Assert.AreEqual(frames.Count, decoded.Count);
            if (!exact) return;            // many colours: decoding the right number of pixels is the test
            for (int f = 0; f < frames.Count; f++)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int src = ((h - 1 - y) * w + x) * 4, dst = (y * w + x) * 3;
                        for (int c = 0; c < 3; c++)
                            Assert.AreEqual(frames[f][src + c], decoded[f][dst + c], $"frame {f} pixel {x},{y}");
                    }
        }

        // A minimal GIF reader: global palette, extensions skipped, full-size frames, LZW.
        static List<byte[]> Decode(byte[] d, out int w, out int h)
        {
            Assert.AreEqual("GIF89a", System.Text.Encoding.ASCII.GetString(d, 0, 6));
            w = d[6] | d[7] << 8; h = d[8] | d[9] << 8;
            int pos = 13;
            var palette = new byte[768];
            System.Array.Copy(d, pos, palette, 0, 768);
            pos += 768;
            var frames = new List<byte[]>();
            while (d[pos] != 0x3B)
            {
                if (d[pos] == 0x21)                                  // extension: skip its sub-blocks
                {
                    pos += 2;
                    while (d[pos] != 0) pos += d[pos] + 1;
                    pos++;
                    continue;
                }
                Assert.AreEqual(0x2C, d[pos]);
                pos += 10;
                int minCode = d[pos++];
                var data = new List<byte>();
                while (d[pos] != 0) { int n = d[pos]; data.AddRange(new System.ArraySegment<byte>(d, pos + 1, n)); pos += n + 1; }
                pos++;
                byte[] idx = Lzw(data.ToArray(), minCode, w * h);
                var rgb = new byte[w * h * 3];
                for (int i = 0; i < idx.Length; i++) { rgb[i * 3] = palette[idx[i] * 3]; rgb[i * 3 + 1] = palette[idx[i] * 3 + 1]; rgb[i * 3 + 2] = palette[idx[i] * 3 + 2]; }
                frames.Add(rgb);
            }
            return frames;
        }

        static byte[] Lzw(byte[] data, int minCode, int count)
        {
            int clear = 1 << minCode, end = clear + 1;
            var dict = new List<byte[]>();
            void Reset() { dict.Clear(); for (int i = 0; i < clear; i++) dict.Add(new[] { (byte)i }); dict.Add(null); dict.Add(null); }
            Reset();
            int size = minCode + 1, bitPos = 0;
            var output = new List<byte>(count);
            byte[] prev = null;
            while (true)
            {
                int code = 0;
                for (int b = 0; b < size; b++, bitPos++) code |= ((data[bitPos >> 3] >> (bitPos & 7)) & 1) << b;
                if (code == clear) { Reset(); size = minCode + 1; prev = null; continue; }
                if (code == end) break;
                byte[] entry;
                if (code < dict.Count) entry = dict[code];
                else { Assert.AreEqual(dict.Count, code, "bad LZW code"); entry = new byte[prev.Length + 1]; prev.CopyTo(entry, 0); entry[prev.Length] = prev[0]; }
                output.AddRange(entry);
                if (prev != null && dict.Count < 4096)
                {
                    var add = new byte[prev.Length + 1]; prev.CopyTo(add, 0); add[prev.Length] = entry[0];
                    dict.Add(add);
                    if (dict.Count == (1 << size) && size < 12) size++;
                }
                prev = entry;
            }
            Assert.AreEqual(count, output.Count, "pixel count");
            return output.ToArray();
        }
    }
}

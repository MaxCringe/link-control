using System;
using System.Collections.Generic;
using System.Text;

namespace LinkControl.Core
{
    /// <summary>
    /// Minimal QR encoder: byte mode, ECC level M, versions 1..6, mask 0.
    /// Enough for https://link-control.vercel.app/?id=NNNNNNNNN.
    /// </summary>
    internal static class QrCode
    {
        private static readonly byte[] Exp = new byte[512];
        private static readonly byte[] Log = new byte[256];
        private static readonly int[] DataCodewords = { 0, 16, 28, 44, 64, 86, 108 };
        private static readonly int[] EccCodewords = { 0, 10, 16, 26, 18, 24, 16 };
        private static readonly int[] BlockCount = { 0, 1, 1, 1, 2, 2, 4 };
        private static readonly int[][] AlignCenters =
        {
            null, null,
            new[] { 6, 18 }, new[] { 6, 22 }, new[] { 6, 26 }, new[] { 6, 30 }, new[] { 6, 34 }
        };

        static QrCode()
        {
            int x = 1;
            for (int i = 0; i < 255; i++)
            {
                Exp[i] = (byte)x;
                Log[x] = (byte)i;
                x <<= 1;
                if ((x & 0x100) != 0) x ^= 0x11D;
            }
            for (int i = 255; i < 512; i++) Exp[i] = Exp[i - 255];
        }

        public static bool[,] Encode(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text ?? string.Empty);

            int version = 0;
            for (int v = 1; v <= 6; v++)
            {
                int capacity = (DataCodewords[v] * 8 - 12) / 8;
                if (bytes.Length <= capacity) { version = v; break; }
            }
            if (version == 0) throw new ArgumentException("QR payload is too large");

            List<bool> bits = new List<bool>();
            Append(bits, 4, 4);
            Append(bits, bytes.Length, 8);
            for (int i = 0; i < bytes.Length; i++) Append(bits, bytes[i], 8);

            int capacityBits = DataCodewords[version] * 8;
            int terminator = Math.Min(4, capacityBits - bits.Count);
            for (int i = 0; i < terminator; i++) bits.Add(false);
            while (bits.Count % 8 != 0) bits.Add(false);

            List<byte> data = new List<byte>();
            for (int i = 0; i < bits.Count; i += 8)
            {
                int value = 0;
                for (int j = 0; j < 8; j++) value = (value << 1) | (bits[i + j] ? 1 : 0);
                data.Add((byte)value);
            }

            byte[] pad = { 0xEC, 0x11 };
            int padIndex = 0;
            while (data.Count < DataCodewords[version]) data.Add(pad[padIndex++ % 2]);

            int blocks = BlockCount[version];
            int dataPerBlock = DataCodewords[version] / blocks;
            int eccLength = EccCodewords[version];
            byte[] generator = Generator(eccLength);
            byte[] dataArray = data.ToArray();

            byte[][] dataBlocks = new byte[blocks][];
            byte[][] eccBlocks = new byte[blocks][];
            for (int b = 0; b < blocks; b++)
            {
                dataBlocks[b] = new byte[dataPerBlock];
                Array.Copy(dataArray, b * dataPerBlock, dataBlocks[b], 0, dataPerBlock);
                eccBlocks[b] = ReedSolomon(dataBlocks[b], generator, eccLength);
            }

            List<byte> stream = new List<byte>();
            for (int i = 0; i < dataPerBlock; i++)
                for (int b = 0; b < blocks; b++) stream.Add(dataBlocks[b][i]);
            for (int i = 0; i < eccLength; i++)
                for (int b = 0; b < blocks; b++) stream.Add(eccBlocks[b][i]);

            return BuildMatrix(stream.ToArray(), version);
        }

        private static bool[,] BuildMatrix(byte[] stream, int version)
        {
            int size = 17 + 4 * version;
            bool[,] m = new bool[size, size];
            bool[,] reserved = new bool[size, size];

            Finder(m, reserved, 0, 0, size);
            Finder(m, reserved, size - 7, 0, size);
            Finder(m, reserved, 0, size - 7, size);

            for (int i = 8; i < size - 8; i++)
            {
                m[i, 6] = i % 2 == 0; reserved[i, 6] = true;
                m[6, i] = i % 2 == 0; reserved[6, i] = true;
            }

            if (version >= 2)
            {
                int[] centers = AlignCenters[version];
                for (int a = 0; a < centers.Length; a++)
                {
                    for (int b = 0; b < centers.Length; b++)
                    {
                        int cx = centers[a];
                        int cy = centers[b];
                        bool overlapsFinder = (cx <= 8 && cy <= 8) ||
                                              (cx <= 8 && cy >= size - 9) ||
                                              (cx >= size - 9 && cy <= 8);
                        if (!overlapsFinder) Alignment(m, reserved, cx, cy);
                    }
                }
            }

            for (int i = 0; i <= 8; i++)
            {
                reserved[8, i] = true;
                reserved[i, 8] = true;
            }
            for (int i = 0; i < 8; i++)
            {
                reserved[8, size - 1 - i] = true;
                reserved[size - 1 - i, 8] = true;
            }
            m[8, size - 8] = true;

            int totalBits = stream.Length * 8;
            int bitIndex = 0;
            bool upward = true;
            for (int right = size - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5;
                for (int vert = 0; vert < size; vert++)
                {
                    int y = upward ? size - 1 - vert : vert;
                    for (int j = 0; j < 2; j++)
                    {
                        int x = right - j;
                        if (reserved[x, y]) continue;
                        bool bit = false;
                        if (bitIndex < totalBits)
                        {
                            int byteIndex = bitIndex >> 3;
                            bit = ((stream[byteIndex] >> (7 - (bitIndex & 7))) & 1) == 1;
                        }
                        if (((x + y) & 1) == 0) bit = !bit;
                        m[x, y] = bit;
                        bitIndex++;
                    }
                }
                upward = !upward;
            }

            int format = 0x5412;
            for (int i = 0; i < 15; i++)
            {
                bool bit = ((format >> i) & 1) == 1;
                if (i < 6) m[8, i] = bit;
                else if (i == 6) m[8, 7] = bit;
                else if (i == 7) m[8, 8] = bit;
                else if (i == 8) m[7, 8] = bit;
                else m[14 - i, 8] = bit;

                if (i < 8) m[size - 1 - i, 8] = bit;
                else m[8, size - 15 + i] = bit;
            }

            return m;
        }

        private static void Finder(bool[,] m, bool[,] reserved, int ox, int oy, int size)
        {
            for (int y = -1; y <= 7; y++)
            {
                for (int x = -1; x <= 7; x++)
                {
                    int px = ox + x;
                    int py = oy + y;
                    if (px < 0 || py < 0 || px >= size || py >= size) continue;
                    bool inside = x >= 0 && x <= 6 && y >= 0 && y <= 6;
                    bool black = inside && (x == 0 || x == 6 || y == 0 || y == 6 || (x >= 2 && x <= 4 && y >= 2 && y <= 4));
                    m[px, py] = black;
                    reserved[px, py] = true;
                }
            }
        }

        private static void Alignment(bool[,] m, bool[,] reserved, int cx, int cy)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    bool black = Math.Abs(dx) == 2 || Math.Abs(dy) == 2 || (dx == 0 && dy == 0);
                    m[cx + dx, cy + dy] = black;
                    reserved[cx + dx, cy + dy] = true;
                }
            }
        }

        private static void Append(List<bool> bits, int value, int count)
        {
            for (int i = count - 1; i >= 0; i--) bits.Add(((value >> i) & 1) == 1);
        }

        private static byte[] Generator(int degree)
        {
            byte[] poly = { 1 };
            for (int i = 0; i < degree; i++)
            {
                byte[] next = new byte[poly.Length + 1];
                for (int j = 0; j < poly.Length; j++)
                {
                    next[j] ^= Multiply(poly[j], Exp[i]);
                    next[j + 1] ^= poly[j];
                }
                poly = next;
            }
            return poly;
        }

        private static byte[] ReedSolomon(byte[] data, byte[] generator, int eccLength)
        {
            byte[] buffer = new byte[data.Length + eccLength];
            Array.Copy(data, buffer, data.Length);
            for (int i = 0; i < data.Length; i++)
            {
                byte factor = buffer[i];
                if (factor == 0) continue;
                for (int j = 0; j < generator.Length; j++)
                {
                    buffer[i + j] ^= Multiply(generator[j], factor);
                }
            }
            byte[] ecc = new byte[eccLength];
            Array.Copy(buffer, data.Length, ecc, 0, eccLength);
            return ecc;
        }

        private static byte Multiply(byte a, byte b)
        {
            if (a == 0 || b == 0) return 0;
            return Exp[Log[a] + Log[b]];
        }
    }
}

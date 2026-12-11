using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LinkControl.Core
{
    internal static class Msg
    {
        public const byte HelloHost = 0x01;
        public const byte HelloClient = 0x02;
        public const byte Locked = 0x03;
        public const byte Envelope = 0x10;

        public const byte AuthReq = 0x20;
        public const byte AuthOk = 0x21;

        public const byte FrameTiles = 0x30;
        public const byte FrameAck = 0x31;
        public const byte CursorPos = 0x32;

        public const byte InputMouse = 0x40;
        public const byte InputKey = 0x41;
        public const byte Clipboard = 0x50;

        public const byte ProCmd = 0x60;
        public const byte FileMeta = 0x61;
        public const byte FileChunk = 0x62;
        public const byte FileEnd = 0x63;
        public const byte FilePull = 0x64;

        public const int TileSize = 128;
        public const int FileChunkSize = 32768;
    }

    internal struct Tile
    {
        public int X;
        public int Y;
        public int W;
        public int H;
        public byte[] Jpeg;
    }

    internal sealed class FramePacket
    {
        public uint Seq;
        public bool FullReset;
        public bool MoreChunks;
        public int Width;
        public int Height;
        public readonly List<Tile> Tiles = new List<Tile>();

        public byte[] Build()
        {
            int size = 1 + 4 + 1 + 2 + 2 + 2;
            for (int i = 0; i < Tiles.Count; i++) size += 12 + Tiles[i].Jpeg.Length;

            byte[] buffer = new byte[size];
            int o = 0;
            buffer[o++] = Msg.FrameTiles;
            WriteU32(buffer, ref o, Seq);
            buffer[o++] = (byte)((FullReset ? 1 : 0) | (MoreChunks ? 2 : 0));
            WriteU16(buffer, ref o, Width);
            WriteU16(buffer, ref o, Height);
            WriteU16(buffer, ref o, Tiles.Count);

            for (int i = 0; i < Tiles.Count; i++)
            {
                Tile tile = Tiles[i];
                WriteU16(buffer, ref o, tile.X);
                WriteU16(buffer, ref o, tile.Y);
                WriteU16(buffer, ref o, tile.W);
                WriteU16(buffer, ref o, tile.H);
                WriteU32(buffer, ref o, (uint)tile.Jpeg.Length);
                Buffer.BlockCopy(tile.Jpeg, 0, buffer, o, tile.Jpeg.Length);
                o += tile.Jpeg.Length;
            }
            return buffer;
        }

        private static void WriteU16(byte[] b, ref int o, int value)
        {
            b[o++] = (byte)(value & 0xFF);
            b[o++] = (byte)((value >> 8) & 0xFF);
        }

        private static void WriteU32(byte[] b, ref int o, uint value)
        {
            b[o++] = (byte)(value & 0xFF);
            b[o++] = (byte)((value >> 8) & 0xFF);
            b[o++] = (byte)((value >> 16) & 0xFF);
            b[o++] = (byte)((value >> 24) & 0xFF);
        }
    }

    internal static class Proto
    {
        public static byte[] HelloHost(byte[] salt)
        {
            byte[] packet = new byte[17];
            packet[0] = Msg.HelloHost;
            Buffer.BlockCopy(salt, 0, packet, 1, 16);
            return packet;
        }

        public static byte[] Locked()
        {
            return new byte[] { Msg.Locked };
        }

        public static byte[] AuthOk(bool isPro, int monitors, int active, int width, int height)
        {
            byte[] packet = new byte[8];
            packet[0] = Msg.AuthOk;
            packet[1] = (byte)(isPro ? 1 : 0);
            packet[2] = (byte)Math.Max(0, Math.Min(255, monitors));
            packet[3] = (byte)Math.Max(0, Math.Min(255, active));
            packet[4] = (byte)(width & 0xFF);
            packet[5] = (byte)((width >> 8) & 0xFF);
            packet[6] = (byte)(height & 0xFF);
            packet[7] = (byte)((height >> 8) & 0xFF);
            return packet;
        }

        public static byte[] Cursor(int x, int y, bool visible)
        {
            byte[] packet = new byte[6];
            packet[0] = Msg.CursorPos;
            packet[1] = (byte)(x & 0xFF);
            packet[2] = (byte)((x >> 8) & 0xFF);
            packet[3] = (byte)(y & 0xFF);
            packet[4] = (byte)((y >> 8) & 0xFF);
            packet[5] = (byte)(visible ? 1 : 0);
            return packet;
        }

        public static byte[] Ack(uint seq)
        {
            byte[] packet = new byte[5];
            packet[0] = Msg.FrameAck;
            packet[1] = (byte)(seq & 0xFF);
            packet[2] = (byte)((seq >> 8) & 0xFF);
            packet[3] = (byte)((seq >> 16) & 0xFF);
            packet[4] = (byte)((seq >> 24) & 0xFF);
            return packet;
        }

        public static byte[] ClipboardPacket(byte[] utf8)
        {
            byte[] packet = new byte[1 + utf8.Length];
            packet[0] = Msg.Clipboard;
            Buffer.BlockCopy(utf8, 0, packet, 1, utf8.Length);
            return packet;
        }

        public static byte[] FileMetaPacket(ushort id, uint total, string name)
        {
            byte[] nameBytes = Encoding.UTF8.GetBytes(name ?? "file.bin");
            byte[] packet = new byte[1 + 2 + 4 + 2 + nameBytes.Length];
            int o = 0;
            packet[o++] = Msg.FileMeta;
            packet[o++] = (byte)(id & 0xFF);
            packet[o++] = (byte)((id >> 8) & 0xFF);
            packet[o++] = (byte)(total & 0xFF);
            packet[o++] = (byte)((total >> 8) & 0xFF);
            packet[o++] = (byte)((total >> 16) & 0xFF);
            packet[o++] = (byte)((total >> 24) & 0xFF);
            packet[o++] = (byte)(nameBytes.Length & 0xFF);
            packet[o++] = (byte)((nameBytes.Length >> 8) & 0xFF);
            Buffer.BlockCopy(nameBytes, 0, packet, o, nameBytes.Length);
            return packet;
        }

        public static byte[] FileChunkPacket(ushort id, uint offset, byte[] data, int count)
        {
            byte[] packet = new byte[1 + 2 + 4 + 2 + count];
            int o = 0;
            packet[o++] = Msg.FileChunk;
            packet[o++] = (byte)(id & 0xFF);
            packet[o++] = (byte)((id >> 8) & 0xFF);
            packet[o++] = (byte)(offset & 0xFF);
            packet[o++] = (byte)((offset >> 8) & 0xFF);
            packet[o++] = (byte)((offset >> 16) & 0xFF);
            packet[o++] = (byte)((offset >> 24) & 0xFF);
            packet[o++] = (byte)(count & 0xFF);
            packet[o++] = (byte)((count >> 8) & 0xFF);
            Buffer.BlockCopy(data, 0, packet, o, count);
            return packet;
        }

        public static byte[] FileEndPacket(ushort id, bool ok)
        {
            byte[] packet = new byte[4];
            packet[0] = Msg.FileEnd;
            packet[1] = (byte)(id & 0xFF);
            packet[2] = (byte)((id >> 8) & 0xFF);
            packet[3] = (byte)(ok ? 1 : 0);
            return packet;
        }

        public static string ReadUtf8(byte[] payload, int offset)
        {
            if (payload == null || payload.Length <= offset) return string.Empty;
            return Encoding.UTF8.GetString(payload, offset, payload.Length - offset);
        }
    }
}

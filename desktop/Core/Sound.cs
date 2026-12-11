using System;
using System.Collections.Generic;
using System.IO;
using System.Media;

namespace LinkControl.Core
{
    internal static class SoundFx
    {
        public static bool Enabled = true;

        private static readonly Dictionary<string, SoundPlayer> Cache = new Dictionary<string, SoundPlayer>();

        public static void Play(string kind)
        {
            if (!Enabled) return;
            try
            {
                SoundPlayer player;
                lock (Cache)
                {
                    if (!Cache.TryGetValue(kind, out player))
                    {
                        MemoryStream stream = new MemoryStream(Build(kind));
                        player = new SoundPlayer(stream);
                        player.Load();
                        Cache[kind] = player;
                    }
                }
                player.Play();
            }
            catch (Exception)
            {
                // Audio is cosmetic; never let it break the session.
            }
        }

        private static byte[] Build(string kind)
        {
            double[] notes;
            if (kind == "error") notes = new[] { 311.13, 233.08 };
            else if (kind == "tap") notes = new[] { 880.0 };
            else notes = new[] { 523.25, 659.25, 783.99 };

            int rate = 44100;
            double duration = 0.18 + notes.Length * 0.06;
            int samples = (int)(rate * duration);
            double[] mix = new double[samples];

            for (int n = 0; n < notes.Length; n++)
            {
                double start = n * 0.065;
                int first = (int)(start * rate);
                double length = 0.34;
                int count = (int)(length * rate);
                for (int i = 0; i < count; i++)
                {
                    int index = first + i;
                    if (index >= samples) break;
                    double t = i / (double)rate;
                    double attack = Math.Min(1.0, t / 0.012);
                    double decay = Math.Exp(-t * 9.5);
                    double envelope = attack * decay;
                    mix[index] += Math.Sin(2 * Math.PI * notes[n] * t) * envelope * 0.26;
                }
            }

            byte[] wav = new byte[44 + samples * 2];
            int o = 0;
            WriteAscii(wav, ref o, "RIFF");
            WriteInt32(wav, ref o, 36 + samples * 2);
            WriteAscii(wav, ref o, "WAVE");
            WriteAscii(wav, ref o, "fmt ");
            WriteInt32(wav, ref o, 16);
            WriteInt16(wav, ref o, 1);
            WriteInt16(wav, ref o, 1);
            WriteInt32(wav, ref o, rate);
            WriteInt32(wav, ref o, rate * 2);
            WriteInt16(wav, ref o, 2);
            WriteInt16(wav, ref o, 16);
            WriteAscii(wav, ref o, "data");
            WriteInt32(wav, ref o, samples * 2);

            for (int i = 0; i < samples; i++)
            {
                double value = Math.Max(-1.0, Math.Min(1.0, mix[i]));
                short pcm = (short)(value * 32000);
                wav[o++] = (byte)(pcm & 0xFF);
                wav[o++] = (byte)((pcm >> 8) & 0xFF);
            }
            return wav;
        }

        private static void WriteAscii(byte[] b, ref int o, string s)
        {
            for (int i = 0; i < s.Length; i++) b[o++] = (byte)s[i];
        }

        private static void WriteInt32(byte[] b, ref int o, int value)
        {
            b[o++] = (byte)(value & 0xFF);
            b[o++] = (byte)((value >> 8) & 0xFF);
            b[o++] = (byte)((value >> 16) & 0xFF);
            b[o++] = (byte)((value >> 24) & 0xFF);
        }

        private static void WriteInt16(byte[] b, ref int o, int value)
        {
            b[o++] = (byte)(value & 0xFF);
            b[o++] = (byte)((value >> 8) & 0xFF);
        }
    }
}

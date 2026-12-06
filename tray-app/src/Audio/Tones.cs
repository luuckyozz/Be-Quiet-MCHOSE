using System;
using System.Runtime.InteropServices;
using System.Threading;
using BeQuiet.Tray.Infrastructure;

namespace BeQuiet.Tray.Audio
{
    /// <summary>Short, quiet notification sounds, synthesized at startup.</summary>
    internal static class Tones
    {
        private const int SampleRate = 48000;
        private const string HeadsetName = "MCHOSE";
        private static readonly object PlaybackLock = new object();

        // G5 = 784 Hz, D5 = 587, A5 = 880, E5 = 659, C5 = 523, A4 = 440.
        public static readonly short[] Muted = Melody(0.075, 0.10, 784, 587);
        public static readonly short[] Unmuted = Melody(0.075, 0.10, 587, 880);
        public static readonly short[] LowBattery = Melody(0.12, 0.11, 659, 523, 440);

        /// <summary>Plays on the headset if it is connected, otherwise on the default output. Does not block.</summary>
        public static void Play(short[] pcm)
        {
            ThreadPool.QueueUserWorkItem(delegate { PlayNow(pcm); });
        }

        // Soft marimba-like note: fast attack, exponential decay and a short bright overtone at the start.
        private static void AddNote(double[] mix, double start, double frequency, double volume)
        {
            int first = (int)(start * SampleRate), length = (int)(0.32 * SampleRate), attack = SampleRate * 4 / 1000;
            for (int i = 0; i < length && first + i < mix.Length; i++)
            {
                double t = i / (double)SampleRate;
                double envelope = (i < attack ? i / (double)attack : 1.0) * Math.Exp(-t / 0.075);
                double shine = Math.Exp(-t / 0.018);
                double sample = Math.Sin(2 * Math.PI * frequency * t)
                              + 0.30 * shine * Math.Sin(2 * Math.PI * frequency * 2 * t)
                              + 0.08 * shine * Math.Sin(2 * Math.PI * frequency * 4 * t);
                mix[first + i] += sample * envelope * volume;
            }
        }

        private static short[] Melody(double spacing, double volume, params double[] frequencies)
        {
            var mix = new double[(int)((spacing * (frequencies.Length - 1) + 0.34) * SampleRate)];
            for (int k = 0; k < frequencies.Length; k++) AddNote(mix, k * spacing, frequencies[k], volume);

            var pcm = new short[mix.Length];
            for (int i = 0; i < mix.Length; i++)
            {
                double fadeOut = Math.Min(1.0, (mix.Length - 1 - i) / (SampleRate * 0.01));   // 10 ms
                pcm[i] = (short)Math.Max(-32767, Math.Min(32767, mix[i] * fadeOut * 32767));
            }
            return pcm;
        }

        private static void PlayNow(short[] pcm)
        {
            lock (PlaybackLock)
            {
                uint? headset = WinMM.FindOutputDevice(HeadsetName);
                uint device = headset.HasValue ? headset.Value : WinMM.WAVE_MAPPER;
                var format = WinMM.WAVEFORMATEX.Pcm16Mono(SampleRate);
                IntPtr handle;
                int result = WinMM.waveOutOpen(out handle, device, ref format, IntPtr.Zero, IntPtr.Zero, 0);
                if (result != 0)
                {
                    Log.Write("sound: waveOutOpen failed (" + result + ")");
                    return;
                }

                int bytes = pcm.Length * 2;
                IntPtr data = Marshal.AllocHGlobal(bytes), header = Marshal.AllocHGlobal(WinMM.HeaderSize);
                try
                {
                    Marshal.Copy(pcm, 0, data, pcm.Length);
                    var hdr = new WinMM.WAVEHDR();
                    hdr.lpData = data;
                    hdr.dwBufferLength = (uint)bytes;
                    Marshal.StructureToPtr(hdr, header, false);
                    WinMM.waveOutPrepareHeader(handle, header, (uint)WinMM.HeaderSize);
                    WinMM.waveOutWrite(handle, header, (uint)WinMM.HeaderSize);

                    DateTime deadline = DateTime.UtcNow.AddSeconds(3);
                    while ((Marshal.ReadInt32(header, WinMM.FlagsOffset) & WinMM.WHDR_DONE) == 0 && DateTime.UtcNow < deadline)
                        Thread.Sleep(10);

                    WinMM.waveOutReset(handle);
                    WinMM.waveOutUnprepareHeader(handle, header, (uint)WinMM.HeaderSize);
                }
                finally
                {
                    WinMM.waveOutClose(handle);
                    Marshal.FreeHGlobal(header);
                    Marshal.FreeHGlobal(data);
                }
            }
        }
    }
}

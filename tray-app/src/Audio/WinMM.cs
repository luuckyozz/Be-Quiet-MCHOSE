using System;
using System.Runtime.InteropServices;

namespace BeQuiet.Tray.Audio
{
    /// <summary>winmm.dll interop: 16-bit mono PCM capture (waveIn) and playback (waveOut).</summary>
    internal static class WinMM
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct WAVEFORMATEX
        {
            public ushort wFormatTag, nChannels;
            public uint nSamplesPerSec, nAvgBytesPerSec;
            public ushort nBlockAlign, wBitsPerSample, cbSize;

            public static WAVEFORMATEX Pcm16Mono(int sampleRate)
            {
                var format = new WAVEFORMATEX();
                format.wFormatTag = 1;
                format.nChannels = 1;
                format.nSamplesPerSec = (uint)sampleRate;
                format.wBitsPerSample = 16;
                format.nBlockAlign = 2;
                format.nAvgBytesPerSec = (uint)sampleRate * 2;
                return format;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct WAVEHDR
        {
            public IntPtr lpData;
            public uint dwBufferLength, dwBytesRecorded;
            public IntPtr dwUser;
            public uint dwFlags, dwLoops;
            public IntPtr lpNext, reserved;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct WAVEINCAPS
        {
            public ushort wMid, wPid;
            public uint vDriverVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szPname;
            public uint dwFormats;
            public ushort wChannels, wReserved1;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct WAVEOUTCAPS
        {
            public ushort wMid, wPid;
            public uint vDriverVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szPname;
            public uint dwFormats;
            public ushort wChannels, wReserved1;
            public uint dwSupport;
        }

        public const uint WAVE_MAPPER = 0xFFFFFFFF;
        public const uint CALLBACK_EVENT = 0x00050000;
        public const uint WHDR_DONE = 0x1;

        [DllImport("winmm.dll")] public static extern uint waveInGetNumDevs();
        [DllImport("winmm.dll", CharSet = CharSet.Unicode, EntryPoint = "waveInGetDevCapsW")]
        public static extern int waveInGetDevCaps(UIntPtr deviceId, ref WAVEINCAPS caps, uint size);
        [DllImport("winmm.dll")] public static extern int waveInOpen(out IntPtr handle, uint deviceId, ref WAVEFORMATEX format, IntPtr callback, IntPtr instance, uint flags);
        [DllImport("winmm.dll")] public static extern int waveInPrepareHeader(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")] public static extern int waveInUnprepareHeader(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")] public static extern int waveInAddBuffer(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")] public static extern int waveInStart(IntPtr handle);
        [DllImport("winmm.dll")] public static extern int waveInReset(IntPtr handle);
        [DllImport("winmm.dll")] public static extern int waveInClose(IntPtr handle);

        [DllImport("winmm.dll")] public static extern uint waveOutGetNumDevs();
        [DllImport("winmm.dll", CharSet = CharSet.Unicode, EntryPoint = "waveOutGetDevCapsW")]
        public static extern int waveOutGetDevCaps(UIntPtr deviceId, ref WAVEOUTCAPS caps, uint size);
        [DllImport("winmm.dll")] public static extern int waveOutOpen(out IntPtr handle, uint deviceId, ref WAVEFORMATEX format, IntPtr callback, IntPtr instance, uint flags);
        [DllImport("winmm.dll")] public static extern int waveOutPrepareHeader(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")] public static extern int waveOutUnprepareHeader(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")] public static extern int waveOutWrite(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")] public static extern int waveOutReset(IntPtr handle);
        [DllImport("winmm.dll")] public static extern int waveOutClose(IntPtr handle);

        public static readonly int HeaderSize = Marshal.SizeOf(typeof(WAVEHDR));
        public static readonly int FlagsOffset = (int)Marshal.OffsetOf(typeof(WAVEHDR), "dwFlags");
        public static readonly int BytesRecordedOffset = (int)Marshal.OffsetOf(typeof(WAVEHDR), "dwBytesRecorded");

        /// <summary>Finds a capture device whose name contains <paramref name="namePart"/>.</summary>
        public static uint? FindInputDevice(string namePart)
        {
            uint count = waveInGetNumDevs();
            for (uint i = 0; i < count; i++)
            {
                var caps = new WAVEINCAPS();
                if (waveInGetDevCaps(new UIntPtr(i), ref caps, (uint)Marshal.SizeOf(caps)) == 0 && Matches(caps.szPname, namePart))
                    return i;
            }
            return null;
        }

        /// <summary>Finds a playback device whose name contains <paramref name="namePart"/>.</summary>
        public static uint? FindOutputDevice(string namePart)
        {
            uint count = waveOutGetNumDevs();
            for (uint i = 0; i < count; i++)
            {
                var caps = new WAVEOUTCAPS();
                if (waveOutGetDevCaps(new UIntPtr(i), ref caps, (uint)Marshal.SizeOf(caps)) == 0 && Matches(caps.szPname, namePart))
                    return i;
            }
            return null;
        }

        private static bool Matches(string deviceName, string namePart)
        {
            return deviceName != null && deviceName.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}

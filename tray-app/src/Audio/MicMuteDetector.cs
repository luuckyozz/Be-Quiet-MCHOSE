using System;
using System.Runtime.InteropServices;
using System.Threading;
using BeQuiet.Tray.Infrastructure;

namespace BeQuiet.Tray.Audio
{
    /// <summary>
    /// Detects the headset's mic mute from the mic signal itself. When muted, the headset sends
    /// near-perfect digital silence over USB (peak around 1e-5, i.e. 0 in 16-bit); when live,
    /// the background noise alone stays around 2e-3 (about 60 in 16-bit).
    /// </summary>
    internal sealed class MicMuteDetector
    {
        private const string HeadsetName = "MCHOSE";
        private const int SampleRate = 16000;
        private const int SamplesPerBlock = SampleRate / 20;   // 50 ms
        private const int BufferCount = 4;
        private const int SilenceThreshold = 3;                // 16-bit steps, about -80 dBFS
        private const int BlocksToConfirm = 3;                 // about 150 ms before accepting a change
        private const int RetryDelayMs = 3000;

        /// <summary>Raised when the mute state changes. True means muted.</summary>
        public event Action<bool> MuteChanged;

        /// <summary>Raised once per capture session with the first detected state (no beep for it).</summary>
        public event Action<bool> InitialStateDetected;

        /// <summary>Raised when the headset mic appears or disappears.</summary>
        public event Action<bool> ConnectionChanged;

        public bool? IsMuted { get; private set; }

        public void Start()
        {
            var thread = new Thread(Run);
            thread.IsBackground = true;
            thread.Name = "mic";
            thread.Start();
        }

        private void Run()
        {
            while (true)
            {
                try
                {
                    uint? device = WinMM.FindInputDevice(HeadsetName);
                    if (device.HasValue) Capture(device.Value);
                }
                catch (Exception e)
                {
                    Log.Write("mic: " + e.Message);
                }
                Raise(ConnectionChanged, false);
                Thread.Sleep(RetryDelayMs);
            }
        }

        private void Capture(uint device)
        {
            var format = WinMM.WAVEFORMATEX.Pcm16Mono(SampleRate);
            using (var dataReady = new AutoResetEvent(false))
            {
                IntPtr handle;
                int result = WinMM.waveInOpen(out handle, device, ref format, dataReady.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, WinMM.CALLBACK_EVENT);
                if (result != 0)
                {
                    Log.Write("mic: waveInOpen failed (" + result + ")");
                    return;
                }

                int bytes = SamplesPerBlock * 2;
                var headers = new IntPtr[BufferCount];
                var buffers = new IntPtr[BufferCount];
                try
                {
                    for (int i = 0; i < BufferCount; i++)
                    {
                        buffers[i] = Marshal.AllocHGlobal(bytes);
                        headers[i] = Marshal.AllocHGlobal(WinMM.HeaderSize);
                        var hdr = new WinMM.WAVEHDR();
                        hdr.lpData = buffers[i];
                        hdr.dwBufferLength = (uint)bytes;
                        Marshal.StructureToPtr(hdr, headers[i], false);
                        WinMM.waveInPrepareHeader(handle, headers[i], (uint)WinMM.HeaderSize);
                        WinMM.waveInAddBuffer(handle, headers[i], (uint)WinMM.HeaderSize);
                    }
                    WinMM.waveInStart(handle);
                    Log.Write("mic: listening on device " + device);
                    Raise(ConnectionChanged, true);
                    ProcessBlocks(handle, dataReady, headers, buffers);
                }
                finally
                {
                    WinMM.waveInReset(handle);
                    for (int i = 0; i < BufferCount; i++)
                    {
                        if (headers[i] != IntPtr.Zero)
                        {
                            WinMM.waveInUnprepareHeader(handle, headers[i], (uint)WinMM.HeaderSize);
                            Marshal.FreeHGlobal(headers[i]);
                        }
                        if (buffers[i] != IntPtr.Zero) Marshal.FreeHGlobal(buffers[i]);
                    }
                    WinMM.waveInClose(handle);
                    IsMuted = null;
                }
            }
        }

        // Returns when audio stops arriving (headset unplugged or device lost).
        private void ProcessBlocks(IntPtr handle, AutoResetEvent dataReady, IntPtr[] headers, IntPtr[] buffers)
        {
            var samples = new short[SamplesPerBlock];
            int silentBlocks = 0, soundBlocks = 0, next = 0;
            DateTime lastBlock = DateTime.UtcNow;
            IsMuted = null;

            while (true)
            {
                dataReady.WaitOne(500);
                bool received = false;
                while ((Marshal.ReadInt32(headers[next], WinMM.FlagsOffset) & WinMM.WHDR_DONE) != 0)
                {
                    received = true;
                    int count = Math.Min(samples.Length, Marshal.ReadInt32(headers[next], WinMM.BytesRecordedOffset) / 2);
                    Marshal.Copy(buffers[next], samples, 0, count);

                    if (count > 0)
                    {
                        int peak = Peak(samples, count);
                        if (peak <= SilenceThreshold) { silentBlocks++; soundBlocks = 0; }
                        else { soundBlocks++; silentBlocks = 0; }

                        bool? state = IsMuted;
                        if (silentBlocks >= BlocksToConfirm) state = true;
                        if (soundBlocks >= BlocksToConfirm) state = false;
                        if (state != IsMuted) OnStateChanged(state.Value, peak);
                    }

                    // hand the buffer back to the driver
                    int flags = Marshal.ReadInt32(headers[next], WinMM.FlagsOffset);
                    Marshal.WriteInt32(headers[next], WinMM.FlagsOffset, flags & ~(int)WinMM.WHDR_DONE);
                    WinMM.waveInAddBuffer(handle, headers[next], (uint)WinMM.HeaderSize);
                    next = (next + 1) % BufferCount;
                }

                if (received) lastBlock = DateTime.UtcNow;
                else if ((DateTime.UtcNow - lastBlock).TotalSeconds > 2)
                {
                    Log.Write("mic: audio stopped, reopening");
                    return;
                }
            }
        }

        private void OnStateChanged(bool muted, int peak)
        {
            bool initial = !IsMuted.HasValue;
            IsMuted = muted;
            Log.Write("mic: " + (muted ? "MUTED" : "LIVE") + " (peak " + peak + ")" + (initial ? " [initial state]" : ""));
            Raise(initial ? InitialStateDetected : MuteChanged, muted);
        }

        private static int Peak(short[] samples, int count)
        {
            int peak = 0;
            for (int i = 0; i < count; i++)
            {
                int magnitude = Math.Abs((int)samples[i]);
                if (magnitude > peak) peak = magnitude;
            }
            return peak;
        }

        private static void Raise(Action<bool> handler, bool value)
        {
            if (handler != null) handler(value);
        }
    }
}

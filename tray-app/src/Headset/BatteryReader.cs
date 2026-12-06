using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using BeQuiet.Tray.Infrastructure;
using Microsoft.Win32.SafeHandles;

namespace BeQuiet.Tray.Headset
{
    /// <summary>
    /// Listens to the dongle's status channel (HID usage page 0xFF90, report 0x55). The dongle
    /// sends "65 &lt;battery %&gt; &lt;status&gt;" on its own; this class only reads and never writes.
    /// </summary>
    internal sealed class BatteryReader
    {
        private const string DongleId = "vid_291d&pid_385d";
        private const ushort StatusUsagePage = 0xFF90;
        private const byte StatusReportId = 0x55;
        private const byte BatteryMessage = 0x65;
        private const int RetryDelayMs = 3000;

        /// <summary>Battery percentage and the status byte that came with it (0x02 = connected, 0x1A = headset off).</summary>
        public event Action<int, int> BatteryReported;

        public void Start()
        {
            var thread = new Thread(Run);
            thread.IsBackground = true;
            thread.Name = "hid";
            thread.Start();
        }

        private void Run()
        {
            while (true)
            {
                try
                {
                    int reportLength;
                    SafeFileHandle handle = OpenStatusChannel(out reportLength);
                    if (handle != null)
                        using (handle) ReadReports(handle, reportLength);
                }
                catch (Exception e)
                {
                    Log.Write("hid: " + e.Message);
                }
                Thread.Sleep(RetryDelayMs);
            }
        }

        private void ReadReports(SafeFileHandle handle, int reportLength)
        {
            var buffer = new byte[reportLength];
            while (true)
            {
                uint read;
                if (!NativeMethods.ReadFile(handle, buffer, (uint)reportLength, out read, IntPtr.Zero))
                {
                    Log.Write("hid: read stopped (error " + Marshal.GetLastWin32Error() + "), reconnecting");
                    return;
                }
                if (read < 4 || buffer[0] != StatusReportId) continue;

                // log every message on this channel; it helps map what else the headset sends
                Log.Write("hid: 55 " + BitConverter.ToString(buffer, 1, Math.Min(8, (int)read - 1)).Replace("-", " "));

                Action<int, int> handler = BatteryReported;
                if (buffer[1] == BatteryMessage && buffer[2] <= 100 && handler != null) handler(buffer[2], buffer[3]);
            }
        }

        private static SafeFileHandle OpenStatusChannel(out int reportLength)
        {
            reportLength = 0;
            foreach (string path in HidDevicePaths())
            {
                if (path.ToLowerInvariant().IndexOf(DongleId, StringComparison.Ordinal) < 0) continue;

                SafeFileHandle handle = NativeMethods.CreateFile(path, NativeMethods.GENERIC_READ, NativeMethods.FILE_SHARE_READ_WRITE,
                                                                 IntPtr.Zero, NativeMethods.OPEN_EXISTING, 0, IntPtr.Zero);
                if (handle.IsInvalid) continue;

                IntPtr preparsed;
                if (NativeMethods.HidD_GetPreparsedData(handle, out preparsed))
                {
                    NativeMethods.HIDP_CAPS caps;
                    NativeMethods.HidP_GetCaps(preparsed, out caps);
                    NativeMethods.HidD_FreePreparsedData(preparsed);
                    if (caps.UsagePage == StatusUsagePage && caps.InputReportByteLength > 0)
                    {
                        reportLength = caps.InputReportByteLength;
                        Log.Write("hid: listening to the dongle status channel");
                        return handle;
                    }
                }
                handle.Dispose();
            }
            return null;
        }

        private static List<string> HidDevicePaths()
        {
            Guid hidGuid;
            NativeMethods.HidD_GetHidGuid(out hidGuid);
            IntPtr deviceSet = NativeMethods.SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero,
                                                                 NativeMethods.DIGCF_PRESENT | NativeMethods.DIGCF_DEVICEINTERFACE);
            var paths = new List<string>();
            try
            {
                var item = new NativeMethods.SP_DEVICE_INTERFACE_DATA();
                item.cbSize = (uint)Marshal.SizeOf(item);
                for (uint i = 0; NativeMethods.SetupDiEnumDeviceInterfaces(deviceSet, IntPtr.Zero, ref hidGuid, i, ref item); i++)
                {
                    uint required;
                    NativeMethods.SetupDiGetDeviceInterfaceDetail(deviceSet, ref item, IntPtr.Zero, 0, out required, IntPtr.Zero);
                    IntPtr detail = Marshal.AllocHGlobal((int)required);
                    try
                    {
                        // SP_DEVICE_INTERFACE_DETAIL_DATA.cbSize: 8 on 64-bit, 6 on 32-bit
                        Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                        if (NativeMethods.SetupDiGetDeviceInterfaceDetail(deviceSet, ref item, detail, required, out required, IntPtr.Zero))
                            paths.Add(Marshal.PtrToStringUni(new IntPtr(detail.ToInt64() + 4)));
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(detail);
                    }
                }
            }
            finally
            {
                NativeMethods.SetupDiDestroyDeviceInfoList(deviceSet);
            }
            return paths;
        }

        private static class NativeMethods
        {
            [StructLayout(LayoutKind.Sequential)]
            public struct SP_DEVICE_INTERFACE_DATA
            {
                public uint cbSize;
                public Guid InterfaceClassGuid;
                public uint Flags;
                public IntPtr Reserved;
            }

            [StructLayout(LayoutKind.Sequential)]
            public struct HIDP_CAPS
            {
                public ushort Usage, UsagePage, InputReportByteLength, OutputReportByteLength, FeatureReportByteLength;
                [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
                public ushort NumberLinkCollectionNodes, NumberInputButtonCaps, NumberInputValueCaps, NumberInputDataIndices,
                              NumberOutputButtonCaps, NumberOutputValueCaps, NumberOutputDataIndices,
                              NumberFeatureButtonCaps, NumberFeatureValueCaps, NumberFeatureDataIndices;
            }

            public const uint GENERIC_READ = 0x80000000, FILE_SHARE_READ_WRITE = 3, OPEN_EXISTING = 3;
            public const uint DIGCF_PRESENT = 0x2, DIGCF_DEVICEINTERFACE = 0x10;

            [DllImport("hid.dll")] public static extern void HidD_GetHidGuid(out Guid hidGuid);
            [DllImport("hid.dll")] public static extern bool HidD_GetPreparsedData(SafeFileHandle device, out IntPtr preparsed);
            [DllImport("hid.dll")] public static extern bool HidD_FreePreparsedData(IntPtr preparsed);
            [DllImport("hid.dll")] public static extern int HidP_GetCaps(IntPtr preparsed, out HIDP_CAPS caps);

            [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
            public static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator, IntPtr parent, uint flags);
            [DllImport("setupapi.dll", SetLastError = true)]
            public static extern bool SetupDiEnumDeviceInterfaces(IntPtr deviceSet, IntPtr deviceInfo, ref Guid classGuid, uint index, ref SP_DEVICE_INTERFACE_DATA data);
            [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr deviceSet, ref SP_DEVICE_INTERFACE_DATA data, IntPtr detail, uint detailSize, out uint requiredSize, IntPtr deviceInfo);
            [DllImport("setupapi.dll")] public static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceSet);

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            public static extern SafeFileHandle CreateFile(string fileName, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
            [DllImport("kernel32.dll", SetLastError = true)]
            public static extern bool ReadFile(SafeFileHandle file, byte[] buffer, uint toRead, out uint read, IntPtr overlapped);
        }
    }
}

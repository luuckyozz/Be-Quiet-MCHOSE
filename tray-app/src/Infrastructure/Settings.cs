using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BeQuiet.Tray.Infrastructure
{
    /// <summary>User settings stored under HKCU\Software\AvisosMCHOSE.</summary>
    internal static class Settings
    {
        private const string KeyPath = @"Software\" + AppPaths.AppId;
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

        // Registry value names, kept from the first release.
        public const string MicBeep = "BipMic";
        public const string BatteryAlert = "AvisoBateria";
        public const string LastBattery = "UltimaBateria";

        public static bool GetBool(string name, bool defaultValue)
        {
            return GetInt(name, defaultValue ? 1 : 0) != 0;
        }

        public static void SetBool(string name, bool value)
        {
            SetInt(name, value ? 1 : 0);
        }

        public static int GetInt(string name, int defaultValue)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath))
            {
                object value = key == null ? null : key.GetValue(name);
                return value == null ? defaultValue : Convert.ToInt32(value);
            }
        }

        public static void SetInt(string name, int value)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath))
                key.SetValue(name, value, RegistryValueKind.DWord);
        }

        public static bool StartWithWindows
        {
            get
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath))
                    return key != null && key.GetValue(AppPaths.AppId) != null;
            }
            set
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (value) key.SetValue(AppPaths.AppId, "\"" + Application.ExecutablePath + "\"");
                    else key.DeleteValue(AppPaths.AppId, false);
                }
            }
        }
    }
}

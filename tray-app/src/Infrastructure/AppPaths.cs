using System;
using System.IO;

namespace BeQuiet.Tray.Infrastructure
{
    internal static class AppPaths
    {
        // Used for the data folder, the registry key and the startup entry. Changing it would
        // make existing users lose their settings and presets.
        public const string AppId = "AvisosMCHOSE";

        public static string DataFolder
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppId);
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string LogFile { get { return Path.Combine(DataFolder, "log.txt"); } }

        public static string PresetsFile { get { return Path.Combine(DataFolder, "presets.txt"); } }
    }
}

using System;
using System.IO;

namespace BeQuiet.Tray.Infrastructure
{
    /// <summary>Small rolling text log in the app's data folder.</summary>
    internal static class Log
    {
        private const long MaxBytes = 512 * 1024;
        private static readonly object Sync = new object();

        public static string FilePath { get { return AppPaths.LogFile; } }

        public static void Write(string message)
        {
            lock (Sync)
            {
                try
                {
                    var file = new FileInfo(FilePath);
                    if (file.Exists && file.Length > MaxBytes) file.Delete();
                    File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + message + Environment.NewLine);
                }
                catch (IOException)
                {
                    // Logging must never take the app down, and there is nowhere else to report it.
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }
    }
}

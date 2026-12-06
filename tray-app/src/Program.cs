using System;
using System.Threading;
using System.Windows.Forms;

namespace BeQuiet.Tray
{
    internal static class Program
    {
        // Name kept from the first release so an old copy and a new one never run side by side.
        private const string SingleInstanceMutex = "AvisosMCHOSE_unico";

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (new Mutex(true, SingleInstanceMutex, out createdNew))
            {
                if (!createdNew) return;
                Application.EnableVisualStyles();
                Application.Run(new TrayApplication());
            }
        }
    }
}

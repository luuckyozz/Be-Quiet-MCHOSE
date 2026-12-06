using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

namespace BeQuiet.Tray.UI
{
    /// <summary>Nunito Sans, embedded in the executable so it looks the same on every PC.</summary>
    internal static class AppFonts
    {
        private static readonly string[] ResourceNames = { "NunitoSans-Regular.ttf", "NunitoSans-Bold.ttf", "NunitoSans-Black.ttf" };
        // The font data must stay alive for as long as the fonts are in use.
        private static readonly List<IntPtr> FontMemory = new List<IntPtr>();
        private static PrivateFontCollection _collection;
        private static FontFamily _regular, _heavy;

        [DllImport("gdi32.dll")]
        private static extern IntPtr AddFontMemResourceEx(IntPtr data, uint size, IntPtr reserved, ref uint fontCount);

        public static Font Regular(float points, FontStyle style)
        {
            EnsureLoaded();
            return _regular != null ? new Font(_regular, points, style, GraphicsUnit.Point)
                                    : new Font("Segoe UI", points, style, GraphicsUnit.Point);
        }

        public static Font Heavy(float points)
        {
            EnsureLoaded();
            return _heavy != null ? new Font(_heavy, points, FontStyle.Regular, GraphicsUnit.Point) : Regular(points, FontStyle.Bold);
        }

        public static Font HeavyPixels(float pixels)
        {
            EnsureLoaded();
            FontFamily family = _heavy ?? _regular;
            if (family == null) return new Font("Segoe UI", pixels, FontStyle.Bold, GraphicsUnit.Pixel);
            return new Font(family, pixels, _heavy != null ? FontStyle.Regular : FontStyle.Bold, GraphicsUnit.Pixel);
        }

        // Adds the embedded TTFs to a private collection (for GDI+) and to GDI (so Label and Button
        // can render them too).
        private static void EnsureLoaded()
        {
            if (_collection != null) return;
            _collection = new PrivateFontCollection();
            var assembly = typeof(AppFonts).Assembly;
            foreach (string name in ResourceNames)
            {
                using (Stream stream = assembly.GetManifestResourceStream(name))
                {
                    if (stream == null) continue;
                    var bytes = new byte[stream.Length];
                    stream.Read(bytes, 0, bytes.Length);
                    IntPtr memory = Marshal.AllocCoTaskMem(bytes.Length);
                    Marshal.Copy(bytes, 0, memory, bytes.Length);
                    FontMemory.Add(memory);
                    _collection.AddMemoryFont(memory, bytes.Length);
                    uint count = 0;
                    AddFontMemResourceEx(memory, (uint)bytes.Length, IntPtr.Zero, ref count);
                }
            }
            foreach (FontFamily family in _collection.Families)
            {
                if (family.Name.IndexOf("Black", StringComparison.OrdinalIgnoreCase) >= 0) _heavy = family;
                else if (family.Name.IndexOf("Nunito", StringComparison.OrdinalIgnoreCase) >= 0) _regular = family;
            }
        }
    }
}

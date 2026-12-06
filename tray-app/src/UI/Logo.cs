using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace BeQuiet.Tray.UI
{
    /// <summary>White headset on an indigo rounded square.</summary>
    internal static class Logo
    {
        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

        public static void Draw(Graphics g, float size)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new RectangleF(0, 0, size, size);
            using (GraphicsPath background = Theme.RoundedRect(bounds, size * 0.26f))
            using (var brush = new LinearGradientBrush(bounds, Color.FromArgb(0x3a, 0x39, 0xff), Color.FromArgb(0x1d, 0x1c, 0xb8), 45f))
                g.FillPath(brush, background);

            using (var pen = new Pen(Color.White, size * 0.085f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(pen, size * 0.24f, size * 0.22f, size * 0.52f, size * 0.52f, 180, 180);
            using (var brush = new SolidBrush(Color.White))
            {
                using (GraphicsPath cup = Theme.RoundedRect(new RectangleF(size * 0.19f, size * 0.47f, size * 0.17f, size * 0.29f), size * 0.07f))
                    g.FillPath(brush, cup);
                using (GraphicsPath cup = Theme.RoundedRect(new RectangleF(size * 0.64f, size * 0.47f, size * 0.17f, size * 0.29f), size * 0.07f))
                    g.FillPath(brush, cup);
            }
        }

        public static Bitmap CreateBitmap(int size)
        {
            var bitmap = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.Transparent);
                Draw(g, size);
            }
            return bitmap;
        }

        /// <summary>Creates an icon that owns its handle, so nothing leaks when the window closes.</summary>
        public static Icon CreateIcon(int size)
        {
            using (Bitmap bitmap = CreateBitmap(size))
            {
                IntPtr handle = bitmap.GetHicon();
                try
                {
                    using (Icon borrowed = Icon.FromHandle(handle))
                        return (Icon)borrowed.Clone();
                }
                finally
                {
                    DestroyIcon(handle);
                }
            }
        }
    }
}

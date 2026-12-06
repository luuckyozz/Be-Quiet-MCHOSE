using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BeQuiet.Tray.UI
{
    /// <summary>Dark theme shared by every window.</summary>
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(0x0f, 0x0f, 0x0f);
        public static readonly Color Surface = Color.FromArgb(0x1a, 0x1a, 0x1d);
        public static readonly Color SurfaceRaised = Color.FromArgb(0x23, 0x23, 0x27);
        public static readonly Color Border = Color.FromArgb(0x2e, 0x2e, 0x34);
        public static readonly Color Indigo = Color.FromArgb(0x27, 0x26, 0xee);
        public static readonly Color Accent = Color.FromArgb(0x81, 0x80, 0xff);
        public static readonly Color Text = Color.FromArgb(0xf2, 0xf2, 0xf5);
        public static readonly Color TextMuted = Color.FromArgb(0x8a, 0x8a, 0x96);
        public static readonly Color Success = Color.FromArgb(0x3d, 0xdc, 0x84);
        public static readonly Color Warning = Color.FromArgb(0xf5, 0xa0, 0x2a);
        public static readonly Color Danger = Color.FromArgb(0xff, 0x4d, 0x4d);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        public static Font Font(float size, FontStyle style)
        {
            return AppFonts.Regular(size, style);
        }

        public static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void UseDarkTitleBar(IntPtr hwnd)
        {
            int on = 1;
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, sizeof(int));
        }

        public static RoundedButton CreateButton(string text, bool primary)
        {
            var button = new RoundedButton();
            button.Primary = primary;
            button.Text = text;
            button.Font = Font(9.5f, FontStyle.Bold);
            button.Size = new Size(TextRenderer.MeasureText(text, button.Font).Width + 34, 36);
            return button;
        }
    }
}

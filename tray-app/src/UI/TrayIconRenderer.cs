using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace BeQuiet.Tray.UI
{
    /// <summary>
    /// Draws the tray icon: battery percentage on a rounded square whose color follows the battery
    /// level, plus a dot in the corner for the mic state.
    /// </summary>
    internal static class TrayIconRenderer
    {
        private static readonly Color Off = Color.FromArgb(0x4a, 0x4a, 0x52);
        private static readonly Color Critical = Color.FromArgb(0xe5, 0x3e, 0x3e);
        private static readonly Color Low = Color.FromArgb(0xe8, 0x8a, 0x1a);

        /// <param name="battery">Percentage, or -1 when there is no reading yet.</param>
        /// <param name="muted">Null hides the mic dot.</param>
        public static Bitmap Render(int size, int battery, bool headsetOn, bool? muted)
        {
            var bitmap = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                Color background = !headsetOn ? Off
                                 : battery >= 0 && battery <= 10 ? Critical
                                 : battery >= 0 && battery <= 20 ? Low
                                 : Theme.Indigo;
                using (GraphicsPath path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, size - 1, size - 1), size * 0.28f))
                using (var brush = new SolidBrush(background))
                    g.FillPath(brush, path);

                if (!headsetOn || battery < 0) DrawHeadset(g, size);
                else DrawNumber(g, size, battery);

                if (headsetOn && muted.HasValue) DrawMicDot(g, size, muted.Value);
            }
            return bitmap;
        }

        // headset off or no reading yet: a small headset instead of the number
        private static void DrawHeadset(Graphics g, int size)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(size * 0.1f, size * 0.1f);
            float k = size * 0.8f, width = Math.Max(1.5f, k * 0.1f);
            using (var pen = new Pen(Color.White, width) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(pen, k * 0.2f, k * 0.18f, k * 0.6f, k * 0.6f, 180, 180);
            using (var brush = new SolidBrush(Color.White))
            {
                g.FillRectangle(brush, k * 0.14f, k * 0.48f, k * 0.2f, k * 0.32f);
                g.FillRectangle(brush, k * 0.66f, k * 0.48f, k * 0.2f, k * 0.32f);
            }
            g.Restore(state);
        }

        // Digits as a vector path, centered on their real bounds and thickened with an outline;
        // DrawString looks blurry and off-center at 16 px.
        private static void DrawNumber(Graphics g, int size, int battery)
        {
            string text = battery >= 100 ? "99" : battery.ToString();
            using (Font font = AppFonts.HeavyPixels(100))
            using (var path = new GraphicsPath())
            {
                path.AddString(text, font.FontFamily, (int)font.Style, 100, new PointF(0, 0), StringFormat.GenericTypographic);
                RectangleF bounds = path.GetBounds();
                float targetWidth = size * (text.Length >= 2 ? 0.70f : 0.42f), targetHeight = size * 0.56f;
                float scale = Math.Min(targetWidth / bounds.Width, targetHeight / bounds.Height);
                using (var matrix = new Matrix())
                {
                    matrix.Translate(size / 2f, size / 2f);
                    matrix.Scale(scale, scale);
                    matrix.Translate(-(bounds.Left + bounds.Width / 2), -(bounds.Top + bounds.Height / 2));
                    path.Transform(matrix);
                }
                using (var brush = new SolidBrush(Color.White)) g.FillPath(brush, path);
                using (var pen = new Pen(Color.White, Math.Max(0.6f, size * 0.035f)) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
            }
        }

        private static void DrawMicDot(Graphics g, int size, bool muted)
        {
            float d = Math.Max(5, size * 0.36f);
            var dot = new RectangleF(size - d, size - d, d - 0.5f, d - 0.5f);
            using (var brush = new SolidBrush(Theme.Background)) g.FillEllipse(brush, dot);
            float ring = Math.Max(1, d * 0.18f);
            dot.Inflate(-ring, -ring);
            using (var brush = new SolidBrush(muted ? Theme.Danger : Theme.Success)) g.FillEllipse(brush, dot);
        }
    }
}

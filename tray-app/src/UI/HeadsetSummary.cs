using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace BeQuiet.Tray.UI
{
    /// <summary>Card at the top of the tray panel: battery on the left, mic state on the right.</summary>
    internal class HeadsetSummary : Control
    {
        private static readonly Color Idle = Color.FromArgb(0x55, 0x55, 0x60);
        private static readonly Color BarTrack = Color.FromArgb(0x33, 0x33, 0x3a);

        public HeadsetSummary()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Battery = -1;
            HeadsetOn = true;
        }

        /// <summary>Percentage, or -1 when there is no reading yet.</summary>
        public int Battery { get; set; }

        /// <summary>True when the shown battery is the last saved reading, not a live one.</summary>
        public bool BatteryStale { get; set; }

        public bool HeadsetOn { get; set; }

        public bool MicConnected { get; set; }

        public bool? Muted { get; set; }

        private static Color BatteryColor(int battery)
        {
            return battery <= 10 ? Theme.Danger : battery <= 20 ? Theme.Warning : Theme.Success;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Surface);
            float scale = DeviceDpi / 96f, w = Width, h = Height, middle = w * 0.5f;

            using (GraphicsPath card = Theme.RoundedRect(new RectangleF(0, 0, w - 1, h - 1), 14 * scale))
            using (var brush = new SolidBrush(Theme.SurfaceRaised))
                g.FillPath(brush, card);
            using (var pen = new Pen(Theme.Border, 1)) g.DrawLine(pen, middle, 12 * scale, middle, h - 12 * scale);

            using (Font caption = Theme.Font(7f, FontStyle.Bold))
            using (var muted = new SolidBrush(Theme.TextMuted))
            {
                g.DrawString("BATERIA", caption, muted, 13 * scale, 11 * scale);
                g.DrawString("MICROFONE", caption, muted, middle + 13 * scale, 11 * scale);
            }

            DrawBattery(g, scale, middle, h);
            DrawMic(g, scale, middle);
        }

        private void DrawBattery(Graphics g, float scale, float middle, float h)
        {
            bool hasReading = HeadsetOn && Battery >= 0;
            string text = !HeadsetOn ? "Desligado" : Battery < 0 ? "..." : Battery + "%";
            using (Font font = AppFonts.Heavy(hasReading ? 17f : 12f))
            using (var brush = new SolidBrush(hasReading && !BatteryStale ? Theme.Text : Theme.TextMuted))
                g.DrawString(text, font, brush, 10 * scale, (hasReading ? 25 : 30) * scale);

            float x = 13 * scale, y = h - 15 * scale, width = middle - 26 * scale, height = 5 * scale;
            using (var brush = new SolidBrush(BarTrack))
            using (GraphicsPath track = Theme.RoundedRect(new RectangleF(x, y, width, height), height / 2))
                g.FillPath(brush, track);
            if (!hasReading) return;
            float filled = Math.Max(height, width * Math.Min(1, Battery / 100f));
            using (var brush = new SolidBrush(BatteryColor(Battery)))
            using (GraphicsPath bar = Theme.RoundedRect(new RectangleF(x, y, filled, height), height / 2))
                g.FillPath(brush, bar);
        }

        private void DrawMic(Graphics g, float scale, float middle)
        {
            Color dot;
            string text;
            if (!HeadsetOn) { dot = Idle; text = "—"; }
            else if (!MicConnected) { dot = Idle; text = "Sem sinal"; }
            else if (!Muted.HasValue) { dot = Idle; text = "..."; }
            else if (Muted.Value) { dot = Theme.Danger; text = "Mutado"; }
            else { dot = Theme.Success; text = "Ligado"; }

            using (Font font = AppFonts.Heavy(12.5f))
            {
                SizeF size = g.MeasureString(text, font);
                float d = 9 * scale, x = middle + 14 * scale, centerY = 30 * scale + size.Height / 2;
                using (var brush = new SolidBrush(Color.FromArgb(50, dot))) g.FillEllipse(brush, x - d * 0.5f, centerY - d, d * 2, d * 2);
                using (var brush = new SolidBrush(dot)) g.FillEllipse(brush, x, centerY - d / 2, d, d);
                using (var brush = new SolidBrush(Theme.Text)) g.DrawString(text, font, brush, x + d + 6 * scale, centerY - size.Height / 2);
            }
        }
    }
}

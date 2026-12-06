using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BeQuiet.Tray.UI
{
    /// <summary>Fully owner-drawn rounded button. Still a Button, so DialogResult and Click work as usual.</summary>
    internal class RoundedButton : Button
    {
        private static readonly Color PrimaryHover = Color.FromArgb(0x3d, 0x3c, 0xff);
        private static readonly Color PrimaryPressed = Color.FromArgb(0x1f, 0x1e, 0xc8);
        private static readonly Color SecondaryHover = Color.FromArgb(0x2e, 0x2e, 0x34);
        private static readonly Color SecondaryPressed = Color.FromArgb(0x1d, 0x1d, 0x21);
        private static readonly Color DisabledFill = Color.FromArgb(0x1d, 0x1d, 0x21);

        private bool _hovered, _pressed;

        public RoundedButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            ForeColor = Theme.Text;
        }

        /// <summary>Indigo fill instead of the neutral one.</summary>
        public bool Primary { get; set; }

        /// <summary>Draws a dropdown chevron on the right.</summary>
        public bool ShowDropDownArrow { get; set; }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Background);

            using (GraphicsPath path = Theme.RoundedRect(new RectangleF(0, 0, Width - 1, Height - 1), Math.Min(12, Height / 2f)))
            using (var brush = new SolidBrush(FillColor()))
                g.FillPath(brush, path);

            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                                    (TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter);
            var textArea = new Rectangle(14, 0, Width - 28 - (ShowDropDownArrow ? 18 : 0), Height);
            TextRenderer.DrawText(g, Text, Font, textArea, Enabled ? ForeColor : Theme.TextMuted, flags);

            if (ShowDropDownArrow)
            {
                float x = Width - 26, y = Height / 2f - 2;
                using (var pen = new Pen(Theme.TextMuted, 2) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[] { new PointF(x, y), new PointF(x + 5, y + 5), new PointF(x + 10, y) });
            }
        }

        private Color FillColor()
        {
            if (!Enabled) return DisabledFill;
            if (_pressed) return Primary ? PrimaryPressed : SecondaryPressed;
            if (_hovered) return Primary ? PrimaryHover : SecondaryHover;
            return Primary ? Theme.Indigo : Theme.SurfaceRaised;
        }
    }
}

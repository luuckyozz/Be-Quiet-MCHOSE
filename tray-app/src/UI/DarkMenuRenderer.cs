using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BeQuiet.Tray.UI
{
    /// <summary>Dark context menus; the checked item gets a small accent dot instead of a tick.</summary>
    internal class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.Text : Theme.TextMuted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Theme.TextMuted;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = e.ImageRectangle;
            using (var brush = new SolidBrush(Theme.Accent))
                g.FillEllipse(brush, r.X + r.Width / 2 - 4, r.Y + r.Height / 2 - 4, 8, 8);
        }
    }
}

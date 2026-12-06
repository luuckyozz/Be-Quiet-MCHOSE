using System.Drawing;
using System.Windows.Forms;

namespace BeQuiet.Tray.UI
{
    /// <summary>A text label with a switch on the right; clicking anywhere on the row flips it.</summary>
    internal class ToggleRow : Control
    {
        private readonly ToggleSwitch _switch = new ToggleSwitch();
        private readonly string _label;

        public ToggleRow(string label)
        {
            _label = label;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Controls.Add(_switch);
            Cursor = Cursors.Hand;
            Click += delegate { _switch.Toggle(); };
        }

        public ToggleSwitch Switch { get { return _switch; } }

        protected override void OnLayout(LayoutEventArgs e)
        {
            float scale = DeviceDpi / 96f;
            _switch.Size = new Size((int)(36 * scale), (int)(20 * scale));
            _switch.Location = new Point(Width - _switch.Width - 2, (Height - _switch.Height) / 2);
            base.OnLayout(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent != null ? Parent.BackColor : Theme.Surface);
            using (Font font = Theme.Font(9.5f, FontStyle.Regular))
                TextRenderer.DrawText(e.Graphics, _label, font, new Rectangle(2, 0, Width - _switch.Width - 10, Height), Theme.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BeQuiet.Tray.UI
{
    /// <summary>On/off switch in the Windows 11 style.</summary>
    internal class ToggleSwitch : Control
    {
        private bool _checked;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(46, 26);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
        }

        /// <summary>Raised when the user flips the switch (not when <see cref="Checked"/> is set from code).</summary>
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set { _checked = value; Invalidate(); }
        }

        /// <summary>Flips the switch as if the user had clicked it.</summary>
        public void Toggle()
        {
            Checked = !_checked;
            EventHandler handler = CheckedChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        protected override void OnClick(EventArgs e)
        {
            Toggle();
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var track = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(track, track.Height / 2))
            using (var brush = new SolidBrush(_checked ? Theme.Indigo : Theme.SurfaceRaised))
                g.FillPath(brush, path);

            float knob = Height - 6, x = _checked ? Width - knob - 3 : 3;
            using (var brush = new SolidBrush(Color.White)) g.FillEllipse(brush, x, 3, knob, knob);
        }
    }
}

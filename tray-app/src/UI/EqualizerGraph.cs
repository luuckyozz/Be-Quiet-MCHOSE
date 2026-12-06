using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using BeQuiet.Tray.Equalizer;

namespace BeQuiet.Tray.UI
{
    /// <summary>
    /// Ten draggable band sliders with a curve through them. Drag to set a band, use the mouse
    /// wheel for 1 dB steps, double-click to reset a band to 0.
    /// </summary>
    internal class EqualizerGraph : Control
    {
        public const int MinGain = -20, MaxGain = 20;
        private static readonly string[] FrequencyLabels = { "20", "60", "100", "250", "500", "1k", "2k", "4k", "8k", "20k" };
        private static readonly Color ZeroLine = Color.FromArgb(0x3a, 0x3a, 0x42);

        private int[] _gains = new int[CMediaApo.BandCount];
        private bool _active = true;
        private int _dragging = -1, _hovered = -1;

        public EqualizerGraph()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        /// <summary>Raised while dragging, for every change: band index and new gain in dB.</summary>
        public event Action<int, int> BandChanged;

        /// <summary>Raised when an edit is finished (drag released, wheel step or double-click).</summary>
        public event Action EditFinished;

        public int[] Gains
        {
            get { return _gains; }
            set { _gains = value; Invalidate(); }
        }

        /// <summary>False draws the graph grayed out (EQ switched off).</summary>
        public bool Active
        {
            get { return _active; }
            set { _active = value; Invalidate(); }
        }

        private Rectangle PlotArea { get { return new Rectangle(24, 40, Width - 24 - 52, Height - 40 - 40); } }

        private float BandX(int band)
        {
            Rectangle a = PlotArea;
            return a.Left + a.Width * (band + 0.5f) / _gains.Length;
        }

        private float GainY(float gain)
        {
            Rectangle a = PlotArea;
            return a.Top + a.Height * (MaxGain - gain) / (MaxGain - MinGain);
        }

        private int GainAt(int y)
        {
            Rectangle a = PlotArea;
            double gain = MaxGain - (y - a.Top) * (MaxGain - MinGain) / (double)a.Height;
            return Clamp((int)Math.Round(gain));
        }

        private int BandAt(int x)
        {
            Rectangle a = PlotArea;
            int band = (int)((x - a.Left) * _gains.Length / (float)a.Width);
            return Math.Max(0, Math.Min(_gains.Length - 1, band));
        }

        private static int Clamp(int gain)
        {
            return Math.Max(MinGain, Math.Min(MaxGain, gain));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.Background);
            using (GraphicsPath card = Theme.RoundedRect(new RectangleF(0, 0, Width - 1, Height - 1), 22))
            using (var brush = new SolidBrush(Theme.Surface))
                g.FillPath(brush, card);

            Rectangle a = PlotArea;
            Color accent = _active ? Theme.Accent : Theme.TextMuted;
            using (Font small = Theme.Font(8f, FontStyle.Regular))
            using (Font valueFont = Theme.Font(9f, FontStyle.Bold))
            using (var muted = new SolidBrush(Theme.TextMuted))
            {
                // grid and dB scale
                for (int db = MinGain; db <= MaxGain; db += 10)
                {
                    float y = GainY(db);
                    using (var pen = new Pen(db == 0 ? ZeroLine : Theme.Border, 1)) g.DrawLine(pen, a.Left, y, a.Right, y);
                    g.DrawString((db > 0 ? "+" : "") + db + " dB", small, muted, a.Right + 8, y - 7);
                }

                var points = new PointF[_gains.Length];
                for (int i = 0; i < _gains.Length; i++)
                {
                    float x = BandX(i), y = GainY(_gains[i]), zero = GainY(0);
                    points[i] = new PointF(x, y);
                    using (var pen = new Pen(Theme.SurfaceRaised, 6) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawLine(pen, x, a.Top, x, a.Bottom);
                    if (_gains[i] != 0)
                        using (var pen = new Pen(Color.FromArgb(_active ? 200 : 120, accent), 6) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            g.DrawLine(pen, x, zero, x, y);

                    string value = (_gains[i] > 0 ? "+" : "") + _gains[i];
                    SizeF valueSize = g.MeasureString(value, valueFont);
                    using (var brush = new SolidBrush(i == _dragging || i == _hovered ? Theme.Text : Theme.TextMuted))
                        g.DrawString(value, valueFont, brush, x - valueSize.Width / 2, 12);
                    SizeF labelSize = g.MeasureString(FrequencyLabels[i], small);
                    g.DrawString(FrequencyLabels[i], small, muted, x - labelSize.Width / 2, a.Bottom + 14);
                }

                using (var pen = new Pen(Color.FromArgb(_active ? 150 : 70, accent), 2)) g.DrawCurve(pen, points, 0.5f);

                for (int i = 0; i < points.Length; i++)
                {
                    float r = i == _dragging ? 9 : (i == _hovered ? 8 : 7);
                    if (_active && (i == _dragging || i == _hovered))
                        using (var brush = new SolidBrush(Color.FromArgb(60, Theme.Indigo)))
                            g.FillEllipse(brush, points[i].X - r - 6, points[i].Y - r - 6, (r + 6) * 2, (r + 6) * 2);
                    using (var brush = new SolidBrush(_active ? Color.White : Theme.TextMuted))
                        g.FillEllipse(brush, points[i].X - r, points[i].Y - r, r * 2, r * 2);
                    using (var pen = new Pen(_active ? Theme.Indigo : Theme.SurfaceRaised, 3))
                        g.DrawEllipse(pen, points[i].X - r, points[i].Y - r, r * 2, r * 2);
                }
            }
        }

        private void SetGain(int band, int gain)
        {
            if (_gains[band] == gain) return;
            _gains[band] = gain;
            Invalidate();
            Action<int, int> handler = BandChanged;
            if (handler != null) handler(band, gain);
        }

        private void FinishEdit()
        {
            Action handler = EditFinished;
            if (handler != null) handler();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            _dragging = BandAt(e.X);
            Capture = true;
            SetGain(_dragging, GainAt(e.Y));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging >= 0)
            {
                SetGain(_dragging, GainAt(e.Y));
                return;
            }
            int band = BandAt(e.X);
            if (band != _hovered)
            {
                _hovered = band;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_dragging < 0) return;
            _dragging = -1;
            Capture = false;
            Invalidate();
            FinishEdit();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int band = BandAt(e.X);
            SetGain(band, Clamp(_gains[band] + Math.Sign(e.Delta)));
            FinishEdit();
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            SetGain(BandAt(e.X), 0);
            FinishEdit();
        }
    }
}

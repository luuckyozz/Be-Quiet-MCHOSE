using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BeQuiet.Tray.UI
{
    /// <summary>Flyout opened by clicking the tray icon, in the style of the Windows 11 flyouts.</summary>
    internal sealed class TrayPanel : Form
    {
        private const int ContentWidth = 280, Inset = 14;
        private const int CS_DROPSHADOW = 0x20000;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33, DWMWCP_ROUND = 2, DWMWA_BORDER_COLOR = 34;

        private readonly HeadsetSummary _summary = new HeadsetSummary();
        private readonly ToggleRow _micBeepRow = new ToggleRow("Bip ao mutar e desmutar");
        private readonly ToggleRow _batteryAlertRow = new ToggleRow("Avisar bateria fraca");
        private readonly ToggleRow _startupRow = new ToggleRow("Iniciar com o Windows");
        private readonly RoundedButton _equalizerButton = Theme.CreateButton("Abrir equalizador", true);
        private readonly RoundedButton _testSoundsButton = Theme.CreateButton("Testar sons", false);
        private readonly RoundedButton _openLogButton = Theme.CreateButton("Log", false);
        private readonly RoundedButton _exitButton = Theme.CreateButton("Sair", false);
        private readonly Label _subtitle = new Label();

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        public TrayPanel()
        {
            HiddenAt = DateTime.MinValue;
            Text = "Painel MCHOSE";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = Theme.Font(9.5f, FontStyle.Regular);

            var logo = new PictureBox { Image = Logo.CreateBitmap(64), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(30, 30), Location = new Point(Inset, Inset), BackColor = Color.Transparent };
            var title = new Label { Text = "MCHOSE V9 Pro", Font = AppFonts.Heavy(11f), AutoSize = true, Location = new Point(Inset + 38, 11), ForeColor = Theme.Text };
            _subtitle.AutoSize = true;
            _subtitle.Location = new Point(Inset + 39, 33);
            _subtitle.ForeColor = Theme.TextMuted;
            _subtitle.Font = Theme.Font(8.5f, FontStyle.Regular);

            _summary.Location = new Point(Inset, 56);
            _summary.Size = new Size(ContentWidth, 70);
            _equalizerButton.Location = new Point(Inset, 136);
            _equalizerButton.Size = new Size(ContentWidth, 36);
            _equalizerButton.Font = Theme.Font(10f, FontStyle.Bold);

            int y = 180;
            foreach (ToggleRow row in new[] { _micBeepRow, _batteryAlertRow, _startupRow })
            {
                row.Location = new Point(Inset + 2, y);
                row.Size = new Size(ContentWidth - 2, 30);
                y += 31;
            }

            y += 8;
            foreach (RoundedButton button in new[] { _testSoundsButton, _openLogButton, _exitButton })
            {
                button.Font = Theme.Font(9f, FontStyle.Bold);
                button.Size = new Size(TextRenderer.MeasureText(button.Text, button.Font).Width + 36, 30);
            }
            _testSoundsButton.Location = new Point(Inset, y);
            _openLogButton.Location = new Point(_testSoundsButton.Right + 6, y);
            _exitButton.Location = new Point(Inset + ContentWidth - _exitButton.Width, y);
            ClientSize = new Size(ContentWidth + Inset * 2, y + 30 + Inset);

            Controls.AddRange(new Control[] { logo, title, _subtitle, _summary, _equalizerButton, _micBeepRow, _batteryAlertRow, _startupRow, _testSoundsButton, _openLogButton, _exitButton });
            _subtitle.BringToFront();   // the title label's box is taller than its text and would clip the subtitle

            Deactivate += delegate
            {
                if (KeepOpen) return;
                Hide();
                HiddenAt = DateTime.UtcNow;
            };
            KeyPreview = true;
            KeyDown += (sender, e) => { if (e.KeyCode == Keys.Escape) Hide(); };
        }

        public HeadsetSummary Summary { get { return _summary; } }
        public ToggleSwitch MicBeepSwitch { get { return _micBeepRow.Switch; } }
        public ToggleSwitch BatteryAlertSwitch { get { return _batteryAlertRow.Switch; } }
        public ToggleSwitch StartupSwitch { get { return _startupRow.Switch; } }
        public Button EqualizerButton { get { return _equalizerButton; } }
        public Button TestSoundsButton { get { return _testSoundsButton; } }
        public Button OpenLogButton { get { return _openLogButton; } }
        public Button ExitButton { get { return _exitButton; } }

        /// <summary>When the panel last hid itself after losing focus.</summary>
        public DateTime HiddenAt { get; private set; }

        /// <summary>Set while a menu opened from the panel has the focus, so the panel doesn't hide.</summary>
        public bool KeepOpen { get; set; }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int corners = DWMWCP_ROUND;
            DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref corners, sizeof(int));
            int border = Theme.Border.R | (Theme.Border.G << 8) | (Theme.Border.B << 16);   // COLORREF
            DwmSetWindowAttribute(Handle, DWMWA_BORDER_COLOR, ref border, sizeof(int));
            Theme.UseDarkTitleBar(Handle);
        }

        public void SetStatus(string text)
        {
            _subtitle.Text = text;
        }

        /// <summary>Shows the panel next to the cursor, kept inside the screen's working area.</summary>
        public void ShowNearTray()
        {
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            int x = Math.Min(Math.Max(area.Left + 12, Cursor.Position.X - Width / 2), area.Right - Width - 12);
            bool taskbarAtBottom = Cursor.Position.Y > area.Bottom - 10 || Cursor.Position.Y >= area.Bottom - Height;
            int y = taskbarAtBottom ? area.Bottom - Height - 12 : area.Top + 12;
            Location = new Point(x, y);
            Show();
            Activate();
        }
    }
}

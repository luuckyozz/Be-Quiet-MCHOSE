using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using BeQuiet.Tray.Audio;
using BeQuiet.Tray.Headset;
using BeQuiet.Tray.Infrastructure;
using BeQuiet.Tray.UI;

namespace BeQuiet.Tray
{
    /// <summary>
    /// The tray icon and everything it coordinates: mic beeps, battery alerts, the panel and the
    /// equalizer window. Detector events arrive on background threads and are marshalled to the UI
    /// thread before touching any state.
    /// </summary>
    internal sealed class TrayApplication : ApplicationContext
    {
        private static readonly int[] BatteryThresholds = { 20, 10, 5 };
        private const int ThresholdRearmMargin = 5;
        private const int HeadsetOffStatus = 0x1A;
        private static readonly TimeSpan BeepQuietPeriodAfterPowerOn = TimeSpan.FromSeconds(6);
        private static readonly TimeSpan PanelReopenGuard = TimeSpan.FromMilliseconds(300);

        private readonly NotifyIcon _trayIcon = new NotifyIcon();
        private readonly Control _uiThread = new Control();
        private readonly MicMuteDetector _micDetector = new MicMuteDetector();
        private readonly BatteryReader _batteryReader = new BatteryReader();
        private readonly TrayPanel _panel = new TrayPanel();
        private readonly ContextMenuStrip _testSoundsMenu;
        private EqualizerWindow _equalizerWindow;
        private IntPtr _currentIconHandle = IntPtr.Zero;

        private int _battery;
        private bool _batteryStale;
        private int _lastThresholdAlerted = int.MaxValue;
        private bool _headsetOn = true;
        // The first reading after the headset connects comes rounded up (e.g. 50 instead of 40).
        private bool _nextReadingUnreliable = true;
        private bool? _muted;
        private bool _micConnected;
        private bool _micBeepEnabled;
        private bool _batteryAlertEnabled;
        private DateTime _noBeepUntil = DateTime.MinValue;

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

        public TrayApplication()
        {
            _uiThread.CreateControl();
            _micBeepEnabled = Settings.GetBool(Settings.MicBeep, true);
            _batteryAlertEnabled = Settings.GetBool(Settings.BatteryAlert, true);
            _battery = Settings.GetInt(Settings.LastBattery, -1);
            _batteryStale = _battery >= 0;

            _testSoundsMenu = CreateTestSoundsMenu();
            WirePanel();

            _trayIcon.MouseUp += OnTrayIconMouseUp;
            _trayIcon.DoubleClick += delegate { _panel.Hide(); OpenEqualizer(); };
            _trayIcon.Visible = true;
            RefreshView();

            _micDetector.InitialStateDetected += muted => OnUiThread(() => { _muted = muted; RefreshView(); });
            _micDetector.MuteChanged += muted => OnUiThread(() => OnMuteChanged(muted));
            _micDetector.ConnectionChanged += connected => OnUiThread(() =>
            {
                _micConnected = connected;
                if (!connected) _muted = null;
                RefreshView();
            });
            _batteryReader.BatteryReported += (percent, status) => OnUiThread(() => OnBatteryReport(percent, status));

            Log.Write("started");
            HandleCommandLine();
            _micDetector.Start();
            _batteryReader.Start();
        }

        private void WirePanel()
        {
            _panel.MicBeepSwitch.Checked = _micBeepEnabled;
            _panel.BatteryAlertSwitch.Checked = _batteryAlertEnabled;
            _panel.StartupSwitch.Checked = Settings.StartWithWindows;

            _panel.MicBeepSwitch.CheckedChanged += delegate
            {
                _micBeepEnabled = _panel.MicBeepSwitch.Checked;
                Settings.SetBool(Settings.MicBeep, _micBeepEnabled);
            };
            _panel.BatteryAlertSwitch.CheckedChanged += delegate
            {
                _batteryAlertEnabled = _panel.BatteryAlertSwitch.Checked;
                Settings.SetBool(Settings.BatteryAlert, _batteryAlertEnabled);
            };
            _panel.StartupSwitch.CheckedChanged += delegate
            {
                Settings.StartWithWindows = _panel.StartupSwitch.Checked;
                _panel.StartupSwitch.Checked = Settings.StartWithWindows;
            };

            _panel.EqualizerButton.Click += delegate { _panel.Hide(); OpenEqualizer(); };
            _panel.TestSoundsButton.Click += delegate
            {
                _testSoundsMenu.Show(_panel.TestSoundsButton, new Point(0, -_testSoundsMenu.PreferredSize.Height - 4));
            };
            _panel.OpenLogButton.Click += delegate { OpenLog(); };
            _panel.ExitButton.Click += delegate { Exit(); };
        }

        private ContextMenuStrip CreateTestSoundsMenu()
        {
            var menu = new ContextMenuStrip { Renderer = new DarkMenuRenderer(), ShowImageMargin = false, Font = Theme.Font(10f, FontStyle.Regular) };
            menu.Items.Add("Mutar", null, delegate { Tones.Play(Tones.Muted); });
            menu.Items.Add("Desmutar", null, delegate { Tones.Play(Tones.Unmuted); });
            menu.Items.Add("Bateria fraca (com notificação)", null, delegate
            {
                Tones.Play(Tones.LowBattery);
                _trayIcon.ShowBalloonTip(5000, "Bateria fraca (teste)", "O fone está com " + (_battery > 0 ? _battery : 20) + "%.", ToolTipIcon.Warning);
            });
            // the menu opens over the panel and takes the focus; the panel must not hide meanwhile
            menu.Opening += delegate { _panel.KeepOpen = true; };
            menu.Closed += delegate { _panel.KeepOpen = false; _panel.Activate(); };
            return menu;
        }

        private void HandleCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "--eq") >= 0) _uiThread.BeginInvoke((Action)OpenEqualizer);
            if (Array.IndexOf(args, "--painel") >= 0) _uiThread.BeginInvoke((Action)_panel.ShowNearTray);
        }

        private void OnTrayIconMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;
            if (_panel.Visible)
            {
                _panel.Hide();
                return;
            }
            // clicking the icon takes the focus away from the panel before this runs: don't reopen it right away
            if (DateTime.UtcNow - _panel.HiddenAt < PanelReopenGuard) return;
            _panel.ShowNearTray();
        }

        private void OpenEqualizer()
        {
            if (_equalizerWindow == null || _equalizerWindow.IsDisposed)
            {
                _equalizerWindow = new EqualizerWindow();
                _equalizerWindow.FormClosed += delegate { _equalizerWindow = null; };
                _equalizerWindow.Show();
                return;
            }
            if (_equalizerWindow.WindowState == FormWindowState.Minimized) _equalizerWindow.WindowState = FormWindowState.Normal;
            _equalizerWindow.Activate();
        }

        private void OpenLog()
        {
            try
            {
                Process.Start(Log.FilePath);
            }
            catch (Win32Exception e)
            {
                Log.Write("could not open the log: " + e.Message);
            }
        }

        private void OnUiThread(Action action)
        {
            try
            {
                _uiThread.BeginInvoke(action);
            }
            catch (InvalidOperationException)
            {
                // the UI is gone (app exiting); the event no longer matters
            }
        }

        private void OnMuteChanged(bool muted)
        {
            _muted = muted;
            RefreshView();
            // The dongle's mic flips state on its own while the headset powers on or off: no beep then.
            if (!_headsetOn || DateTime.UtcNow < _noBeepUntil)
            {
                Log.Write("mic: change ignored (headset powering on/off)");
                return;
            }
            if (_micBeepEnabled) Tones.Play(muted ? Tones.Muted : Tones.Unmuted);
        }

        private void OnBatteryReport(int percent, int status)
        {
            if (status == HeadsetOffStatus || percent == 0)
            {
                if (_headsetOn) Log.Write("headset: off");
                _headsetOn = false;
                _nextReadingUnreliable = true;
                _batteryStale = true;
                RefreshView();
                return;
            }
            if (!_headsetOn)
            {
                Log.Write("headset: on");
                _headsetOn = true;
                _noBeepUntil = DateTime.UtcNow + BeepQuietPeriodAfterPowerOn;
            }

            _battery = percent;
            _batteryStale = false;
            Settings.SetInt(Settings.LastBattery, percent);

            // shown, but not used to alert or to re-arm the alerts
            if (_nextReadingUnreliable)
            {
                _nextReadingUnreliable = false;
                RefreshView();
                return;
            }

            CheckBatteryThresholds(percent);
            RefreshView();
        }

        // Alerts once when crossing 20, 10 and 5% downwards; re-arms when the battery climbs 5 points above.
        private void CheckBatteryThresholds(int percent)
        {
            foreach (int threshold in BatteryThresholds)
            {
                if (percent > threshold || threshold >= _lastThresholdAlerted) continue;
                _lastThresholdAlerted = threshold;
                if (!_batteryAlertEnabled) continue;
                Tones.Play(Tones.LowBattery);
                _trayIcon.ShowBalloonTip(5000, "Bateria fraca", "O fone está com " + percent + "%.", ToolTipIcon.Warning);
            }

            if (_lastThresholdAlerted != int.MaxValue && percent >= _lastThresholdAlerted + ThresholdRearmMargin)
            {
                _lastThresholdAlerted = int.MaxValue;
                foreach (int threshold in BatteryThresholds)
                    if (percent <= threshold) _lastThresholdAlerted = threshold;
            }
        }

        private void RefreshView()
        {
            string battery = !_headsetOn ? "Fone desligado"
                           : _battery < 0 ? "Bateria: aguardando"
                           : "Bateria " + _battery + "%" + (_batteryStale ? " (última leitura)" : "");
            string mic = !_headsetOn ? ""
                       : !_micConnected ? "Mic não encontrado"
                       : !_muted.HasValue ? "Mic: verificando"
                       : _muted.Value ? "Mic mutado" : "Mic ligado";
            string tooltip = "MCHOSE V9 Pro\n" + battery + (mic.Length > 0 ? "\n" + mic : "");
            _trayIcon.Text = tooltip.Length > 63 ? tooltip.Substring(0, 63) : tooltip;   // NotifyIcon limit

            HeadsetSummary summary = _panel.Summary;
            summary.Battery = _battery;
            summary.HeadsetOn = _headsetOn;
            summary.BatteryStale = _batteryStale;
            summary.MicConnected = _micConnected;
            summary.Muted = _muted;
            summary.Invalidate();
            _panel.SetStatus(!_headsetOn ? "Fone desligado" : _micConnected ? "Conectado pelo receptor 2.4G" : "Procurando o receptor...");

            UpdateTrayIcon();
        }

        private void UpdateTrayIcon()
        {
            int size = SystemInformation.SmallIconSize.Width;
            using (Bitmap bitmap = TrayIconRenderer.Render(size, _battery, _headsetOn, _micConnected ? _muted : null))
            {
                IntPtr handle = bitmap.GetHicon();
                _trayIcon.Icon = Icon.FromHandle(handle);
                // the previous handle is no longer shown; free it so icons don't pile up
                if (_currentIconHandle != IntPtr.Zero) DestroyIcon(_currentIconHandle);
                _currentIconHandle = handle;
            }
        }

        private void Exit()
        {
            Log.Write("stopped");
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            ExitThread();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BeQuiet.Tray.Equalizer;

namespace BeQuiet.Tray.UI
{
    /// <summary>10-band equalizer with the built-in presets plus the user's own. Changes apply live.</summary>
    internal sealed class EqualizerWindow : Form
    {
        private const string CustomPresetName = "Personalizado";
        private static readonly Color ErrorText = Color.FromArgb(255, 110, 110);

        private readonly EqualizerGraph _graph = new EqualizerGraph();
        private readonly ToggleSwitch _enabledSwitch = new ToggleSwitch();
        private readonly RoundedButton _presetButton = Theme.CreateButton("", false);
        private readonly ContextMenuStrip _presetMenu = new ContextMenuStrip();
        private readonly RoundedButton _saveButton = Theme.CreateButton("Salvar como preset", true);
        private readonly RoundedButton _deleteButton = Theme.CreateButton("Excluir preset", false);
        private readonly RoundedButton _resetButton = Theme.CreateButton("Zerar", false);
        private readonly Label _status = new Label();
        private List<Preset> _userPresets = new List<Preset>();
        private Preset _current;
        private int? _menuClosedByButtonAt;

        public EqualizerWindow()
        {
            Text = "Equalizador · MCHOSE V9 Pro";
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.Font(9.5f, FontStyle.Regular);
            ClientSize = new Size(760, 470);
            MinimumSize = new Size(640, 420);
            StartPosition = FormStartPosition.CenterScreen;
            Icon = Logo.CreateIcon(32);
            AutoScaleMode = AutoScaleMode.Dpi;

            var title = new Label { Text = "Equalizador", Font = AppFonts.Heavy(19f), AutoSize = true, Location = new Point(22, 16), ForeColor = Theme.Text };
            var subtitle = new Label { Text = "10 bandas do driver C-Media · aplica na hora", Font = Theme.Font(9f, FontStyle.Regular), AutoSize = true, Location = new Point(27, 56), ForeColor = Theme.TextMuted };

            var switchLabel = new Label { Text = "EQ ligado", AutoSize = true, ForeColor = Theme.Text, Font = Theme.Font(9.5f, FontStyle.Bold) };
            switchLabel.Anchor = _enabledSwitch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _enabledSwitch.Location = new Point(ClientSize.Width - 24 - _enabledSwitch.Width, 26);
            switchLabel.Location = new Point(_enabledSwitch.Left - 80, 30);

            _presetButton.Size = new Size(240, 36);
            _presetButton.Location = new Point(24, 88);
            _presetButton.TextAlign = ContentAlignment.MiddleLeft;
            _presetButton.Font = Theme.Font(10f, FontStyle.Bold);
            _presetButton.ShowDropDownArrow = true;
            _presetMenu.Renderer = new DarkMenuRenderer();
            _presetMenu.Font = Theme.Font(10f, FontStyle.Regular);
            _presetMenu.ShowImageMargin = false;
            _presetMenu.ShowCheckMargin = true;

            _saveButton.Top = _deleteButton.Top = _resetButton.Top = 88;

            _graph.Location = new Point(24, 138);
            _graph.Size = new Size(ClientSize.Width - 48, ClientSize.Height - 138 - 44);
            _graph.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            _status.AutoSize = true;
            _status.Font = Theme.Font(8.5f, FontStyle.Regular);
            _status.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _status.Location = new Point(26, ClientSize.Height - 30);
            ShowHint("Arraste os pontos · roda do mouse ajusta 1 dB · clique duplo zera a banda");

            Controls.AddRange(new Control[] { title, subtitle, switchLabel, _enabledSwitch, _presetButton, _saveButton, _deleteButton, _resetButton, _graph, _status });

            _presetMenu.Closing += (sender, e) =>
            {
                // a click on the button itself closes the menu before the button sees it; remember it so
                // that click toggles the menu shut instead of opening it again
                bool onButton = _presetButton.ClientRectangle.Contains(_presetButton.PointToClient(Cursor.Position));
                _menuClosedByButtonAt = e.CloseReason == ToolStripDropDownCloseReason.AppClicked && onButton ? Environment.TickCount : (int?)null;
            };
            _presetButton.Click += delegate { TogglePresetMenu(); };
            _enabledSwitch.CheckedChanged += delegate { Apply(() => HeadsetEqualizer.SetEnabled(_enabledSwitch.Checked)); _graph.Active = _enabledSwitch.Checked; };
            _graph.BandChanged += (band, gain) => Apply(() => HeadsetEqualizer.SetBand(band, gain));
            _graph.EditFinished += SelectMatchingPreset;
            _saveButton.Click += delegate { SavePreset(); };
            _deleteButton.Click += delegate { DeletePreset(); };
            _resetButton.Click += delegate { ApplyGains(new int[CMediaApo.BandCount]); };

            Load += delegate { Theme.UseDarkTitleBar(Handle); Reload(); };
            Layout += delegate { LayOutButtons(); };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (Icon != null) Icon.Dispose();
                _presetMenu.Dispose();
            }
            base.Dispose(disposing);
        }

        private void LayOutButtons()
        {
            _saveButton.Left = _presetButton.Right + 12;
            _deleteButton.Left = _saveButton.Right + 8;
            _resetButton.Left = _deleteButton.Right + 8;
        }

        private void ShowHint(string text)
        {
            _status.Text = text;
            _status.ForeColor = Theme.TextMuted;
        }

        private void ShowError(string text)
        {
            _status.Text = text;
            _status.ForeColor = ErrorText;
        }

        private void Apply(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                ShowError("Não foi possível aplicar: " + e.Message);
            }
        }

        private void Reload()
        {
            HeadsetEqualizer.Reset();
            try
            {
                _enabledSwitch.Checked = HeadsetEqualizer.IsEnabled();
                _graph.Gains = HeadsetEqualizer.ReadBands();
            }
            catch (Exception e)
            {
                ShowError("Fone não encontrado: " + e.Message);
            }
            _graph.Active = _enabledSwitch.Checked;
            _userPresets = PresetStore.LoadUserPresets();
            SelectMatchingPreset();
        }

        // shows the preset whose gains match the current ones, or "Personalizado"
        private void SelectMatchingPreset()
        {
            _current = _userPresets.Concat(PresetStore.BuiltIn).FirstOrDefault(p => p.Bands.SequenceEqual(_graph.Gains));
            _presetButton.Text = _current != null ? _current.Name : CustomPresetName;
            _deleteButton.Enabled = _current != null && !_current.IsBuiltIn;
            _presetButton.Invalidate();
        }

        private void TogglePresetMenu()
        {
            bool justClosed = _menuClosedByButtonAt.HasValue && Environment.TickCount - _menuClosedByButtonAt.Value < 1000;
            _menuClosedByButtonAt = null;
            if (justClosed) return;
            BuildPresetMenu();
            _presetMenu.Show(_presetButton, new Point(0, _presetButton.Height + 4));
        }

        private void BuildPresetMenu()
        {
            _presetMenu.Items.Clear();
            AddMenuHeader("Meus presets");
            if (_userPresets.Count == 0) _presetMenu.Items.Add(new ToolStripMenuItem("(nenhum salvo)") { Enabled = false });
            foreach (Preset preset in _userPresets) AddMenuPreset(preset);

            AddMenuGroup("Música", PresetGroup.Music);
            AddMenuGroup("Jogos e outros", PresetGroup.Games);
        }

        private void AddMenuGroup(string title, PresetGroup group)
        {
            _presetMenu.Items.Add(new ToolStripSeparator());
            AddMenuHeader(title);
            foreach (Preset preset in PresetStore.BuiltIn.Where(p => p.Group == group)) AddMenuPreset(preset);
        }

        private void AddMenuHeader(string title)
        {
            _presetMenu.Items.Add(new ToolStripMenuItem(title.ToUpperInvariant()) { Enabled = false, Font = Theme.Font(7.5f, FontStyle.Bold) });
        }

        private void AddMenuPreset(Preset preset)
        {
            var item = new ToolStripMenuItem(preset.Name) { Checked = preset == _current };
            item.Click += delegate { ChoosePreset(preset); };
            _presetMenu.Items.Add(item);
        }

        private void ChoosePreset(Preset preset)
        {
            ApplyGains((int[])preset.Bands.Clone());
            if (!_enabledSwitch.Checked)
            {
                _enabledSwitch.Checked = true;
                _graph.Active = true;
                Apply(() => HeadsetEqualizer.SetEnabled(true));
            }
        }

        private void ApplyGains(int[] gains)
        {
            _graph.Gains = gains;
            Apply(() => HeadsetEqualizer.SetBands(gains));
            SelectMatchingPreset();
        }

        private void SavePreset()
        {
            string suggestion = _current != null && !_current.IsBuiltIn ? _current.Name : "";
            string name = PresetNameDialog.Ask(this, suggestion, Font);
            if (name == null) return;
            _userPresets.RemoveAll(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            _userPresets.Insert(0, new Preset(name, PresetGroup.User, (int[])_graph.Gains.Clone()));
            PresetStore.SaveUserPresets(_userPresets);
            SelectMatchingPreset();
        }

        private void DeletePreset()
        {
            if (_current == null || _current.IsBuiltIn) return;
            _userPresets.Remove(_current);
            PresetStore.SaveUserPresets(_userPresets);
            SelectMatchingPreset();
        }
    }
}

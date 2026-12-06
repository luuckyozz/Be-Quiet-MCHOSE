using System.Drawing;
using System.Windows.Forms;

namespace BeQuiet.Tray.UI
{
    /// <summary>Asks for the name of a preset to save.</summary>
    internal sealed class PresetNameDialog : Form
    {
        private readonly TextBox _name;

        private PresetNameDialog(string initialName, Font font)
        {
            Text = "Salvar preset";
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = font;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(360, 130);
            AutoScaleMode = AutoScaleMode.Dpi;

            var label = new Label { Text = "Nome do preset", AutoSize = true, Location = new Point(18, 16), Font = Theme.Font(9.5f, FontStyle.Bold) };
            _name = new TextBox
            {
                Location = new Point(20, 42),
                Width = 320,
                BackColor = Theme.SurfaceRaised,
                ForeColor = Theme.Text,
                BorderStyle = BorderStyle.FixedSingle,
                Font = Theme.Font(10.5f, FontStyle.Regular),
                Text = initialName ?? "",
            };
            RoundedButton save = Theme.CreateButton("Salvar", true);
            save.DialogResult = DialogResult.OK;
            RoundedButton cancel = Theme.CreateButton("Cancelar", false);
            cancel.DialogResult = DialogResult.Cancel;

            Controls.AddRange(new Control[] { label, _name, save, cancel });
            AcceptButton = save;
            CancelButton = cancel;
            Load += delegate
            {
                Theme.UseDarkTitleBar(Handle);
                save.Location = new Point(ClientSize.Width - save.Width - 20, 84);
                cancel.Location = new Point(save.Left - cancel.Width - 8, 84);
            };
        }

        /// <summary>Returns the trimmed name, or null if the user cancelled or left it empty.</summary>
        public static string Ask(IWin32Window owner, string initialName, Font font)
        {
            using (var dialog = new PresetNameDialog(initialName, font))
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK) return null;
                string name = dialog._name.Text.Trim();
                return name.Length == 0 ? null : name;
            }
        }
    }
}

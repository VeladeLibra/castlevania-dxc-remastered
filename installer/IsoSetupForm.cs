// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.ComponentModel;

namespace RuntimeSetup
{
    // A reusable form, not a game installer. No default preparation implementation.
    public sealed class IsoSetupForm : Form
    {
        readonly TextBox iso = new TextBox();
        readonly TextBox destination = new TextBox();
        readonly Label status = new Label();
        readonly Button install = new Button();
        readonly PrepareFromIso prepare;
        readonly string launcher;
        readonly string shortcutName;

        public IsoSetupForm(string appName, string defaultDestination, string launcher,
            string shortcutName, PrepareFromIso prepare)
        {
            if (prepare == null) throw new ArgumentNullException("prepare");
            this.prepare = prepare; this.launcher = launcher; this.shortcutName = shortcutName;
            Text = appName + " | Setup"; ClientSize = new Size(660, 295);
            StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedDialog;
            FormClosing += (s, e) => { if (!install.Enabled) { e.Cancel = true; } }; MaximizeBox = false; Font = new Font("Segoe UI", 10);
            BackColor = Color.FromArgb(24, 25, 29); ForeColor = Color.White;
            Controls.Add(new Label { Text = appName, Font = new Font("Segoe UI", 20, FontStyle.Bold),
                ForeColor = Color.FromArgb(221, 193, 133), Location = new Point(24, 20), AutoSize = true });
            Field("ISO original", iso, "", 78, BrowseIso);
            Field("Local de instalacao (nova pasta)", destination, defaultDestination, 143, BrowseDestination);
            status.Text = "Atalho principal criado automaticamente."; status.Location = new Point(24, 214);
            status.Size = new Size(420, 66); Controls.Add(status);
            install.Text = "INSTALAR"; install.Location = new Point(480, 222);
            install.Size = new Size(155, 38); install.Click += (s, e) => Run(); Controls.Add(install);
        }

        void Field(string label, TextBox box, string value, int y, Action browse)
        {
            Controls.Add(new Label { Text = label, Location = new Point(24, y), AutoSize = true });
            box.Text = value; box.Location = new Point(24, y + 24); box.Width = 475; Controls.Add(box);
            var button = new Button { Text = "Procurar...", Location = new Point(510, y + 23), Width = 125 };
            button.Click += (s, e) => browse(); Controls.Add(button);
        }

        void BrowseIso()
        {
            using (var dialog = new OpenFileDialog { Filter = "Imagem ISO (*.iso)|*.iso", CheckFileExists = true })
                if (dialog.ShowDialog(this) == DialogResult.OK) iso.Text = dialog.FileName;
        }

        void BrowseDestination()
        {
            using (var dialog = new FolderBrowserDialog { Description = "Selecione a pasta pai da instalacao" })
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    destination.Text = Path.Combine(dialog.SelectedPath, String.IsNullOrWhiteSpace(Path.GetFileName(destination.Text.TrimEnd('\\', '/'))) ? "Installed Runtime" : Path.GetFileName(destination.Text.TrimEnd('\\', '/')));
        }

        void Run()
        {
            string input = iso.Text.Trim(), output = destination.Text.Trim();
            install.Enabled = false;
            var worker = new BackgroundWorker();
            worker.WorkerReportsProgress = true;
            worker.DoWork += (s, e) => e.Result = InstallTransaction.Run(input, output, launcher,
                shortcutName, prepare, message => worker.ReportProgress(0, message));
            worker.ProgressChanged += (s, e) => status.Text = (string)e.UserState;
            worker.RunWorkerCompleted += (s, e) =>
            {
                install.Enabled = true;
                if (e.Error != null)
                {
                    status.Text = "Instalacao nao concluida.";
                    MessageBox.Show(this, e.Error.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    var result = (InstallationResult)e.Result;
                    status.Text = result.ShortcutWarning == null ? "Instalacao concluida." : "Instalado, mas sem atalho.";
                    if (result.ShortcutWarning != null)
                        MessageBox.Show(this, result.ShortcutWarning, "Atalho", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                worker.Dispose();
            };
            worker.RunWorkerAsync();
        }
    }
}

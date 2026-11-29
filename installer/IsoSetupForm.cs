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
        readonly ProgressBar progress = new ProgressBar();
        readonly System.Collections.Generic.List<Button> browseButtons = new System.Collections.Generic.List<Button>();
        readonly PrepareFromIso prepare;
        readonly string launcher;
        readonly string shortcutName;

        public IsoSetupForm(string appName, string defaultDestination, string launcher,
            string shortcutName, PrepareFromIso prepare)
        {
            if (prepare == null) throw new ArgumentNullException("prepare");
            this.prepare = prepare; this.launcher = launcher; this.shortcutName = shortcutName;
            Text = appName + " | Setup"; ClientSize = new Size(700, 390);
            StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedDialog;
            FormClosing += (s, e) => { if (!install.Enabled) { e.Cancel = true; } }; MaximizeBox = false; Font = new Font("Segoe UI", 10);
            BackColor = Color.FromArgb(24, 25, 29); ForeColor = Color.White;
            Controls.Add(new Label { Text = appName, Font = new Font("Segoe UI", 20, FontStyle.Bold),
                ForeColor = Color.FromArgb(221, 193, 133), Location = new Point(24, 20), AutoSize = true });
            Controls.Add(new Label { Text = "PC REMASTERED  |  ASSISTENTE DE INSTALAÇÃO", Location = new Point(25, 59), AutoSize = true, ForeColor = Color.FromArgb(185, 186, 191), Font = new Font("Segoe UI", 10) });
            Field("ISO original", iso, "", 102, BrowseIso);
            Field("Local de instalacao (nova pasta)", destination, defaultDestination, 174, BrowseDestination);
            progress.Location = new Point(24, 251); progress.Size = new Size(652, 14); Controls.Add(progress);
            status.Text = "Selecione sua ISO original e o local de instalação. O atalho será criado automaticamente."; status.Location = new Point(24, 280);
            status.Size = new Size(470, 63); Controls.Add(status);
            install.Text = "INSTALAR"; install.Location = new Point(520, 284);
            install.Size = new Size(155, 40); install.BackColor = Color.FromArgb(221, 193, 133); install.ForeColor = Color.FromArgb(24,25,29); install.FlatStyle = FlatStyle.Flat; install.Font = new Font("Segoe UI", 11, FontStyle.Bold); install.Click += (s, e) => Run(); Controls.Add(install);
            Controls.Add(new Label { Text = "Projeto não oficial • VeladeLibra", Location = new Point(24, 356), AutoSize = true, ForeColor = Color.FromArgb(160, 161, 169), Font = new Font("Segoe UI", 9) });
        }

        void Field(string label, TextBox box, string value, int y, Action browse)
        {
            Controls.Add(new Label { Text = label, Location = new Point(24, y), AutoSize = true });
            box.Text = value; box.Location = new Point(24, y + 24); box.Width = 505; Controls.Add(box);
            var button = new Button { Text = "Procurar...", Location = new Point(550, y + 23), Width = 125 };
            button.Click += (s, e) => browse(); Controls.Add(button); browseButtons.Add(button);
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
            if (String.IsNullOrWhiteSpace(input) || String.IsNullOrWhiteSpace(output)) { MessageBox.Show(this, "Selecione a ISO e a pasta de destino.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            install.Enabled = false; iso.Enabled = false; destination.Enabled = false; foreach (var b in browseButtons) b.Enabled = false;
            progress.Value = 0; progress.Style = ProgressBarStyle.Marquee; status.Text = "Preparando instalação...";
            var worker = new BackgroundWorker();
            worker.WorkerReportsProgress = true;
            worker.DoWork += (s, e) => e.Result = InstallTransaction.Run(input, output, launcher,
                shortcutName, prepare, message => worker.ReportProgress(0, message));
            worker.ProgressChanged += (s, e) => {
                string message = (string)e.UserState;
                if (message != null && message.StartsWith("progress ", StringComparison.Ordinal)) {
                    string[] parts = message.Split(new char[] { ' ' }, 3); double fraction;
                    if (parts.Length >= 2 && Double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out fraction) && !Double.IsNaN(fraction) && !Double.IsInfinity(fraction) && fraction >= 0 && fraction <= 1) {
                        progress.Style = ProgressBarStyle.Blocks; progress.Value = (int)Math.Round(fraction * 100); status.Text = parts.Length == 3 ? parts[2] : "Preparando..."; return;
                    }
                }
                status.Text = message;
            };
            worker.RunWorkerCompleted += (s, e) =>
            {
                install.Enabled = true; iso.Enabled = true; destination.Enabled = true; foreach (var b in browseButtons) b.Enabled = true; progress.Style = ProgressBarStyle.Blocks;
                if (e.Error != null)
                {
                    progress.Value = 0; status.Text = "Instalação não concluída.";
                    MessageBox.Show(this, e.Error.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    progress.Value = 100; var result = (InstallationResult)e.Result;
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

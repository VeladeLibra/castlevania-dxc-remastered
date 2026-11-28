// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;

namespace RuntimeSetup
{
    // Preparation must be supplied by a trusted, independently tested build component.
    public delegate void PrepareFromIso(string isoPath, string stagingDirectory, Action<string> status);

    public sealed class InstallationResult
    {
        public string DirectoryPath { get; internal set; }
        public string ShortcutPath { get; internal set; }
        public string ShortcutWarning { get; internal set; }
    }

    public static class InstallTransaction
    {
        public static void CheckIso(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || !String.Equals(Path.GetExtension(path), ".iso", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Select an original ISO file.");
            using (var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                // Format sanity check, not a title/authenticity verification.
                stream.Position = 16L * 2048L;
                byte[] data = new byte[7];
                if (stream.Read(data, 0, data.Length) != data.Length ||
                    data[0] != 1 || data[1] != 67 || data[2] != 68 ||
                    data[3] != 48 || data[4] != 48 || data[5] != 49 || data[6] != 1)
                    throw new InvalidDataException("ISO9660 primary volume descriptor not found.");
            }
        }

        public static InstallationResult Run(string isoPath, string destination,
            string launcher, string shortcutName, PrepareFromIso prepare, Action<string> status)
        {
            return RunCore(isoPath, destination, launcher, shortcutName, prepare, status,
                (d, f, n) => DesktopShortcut.Create(d, f, n));
        }

        internal static InstallationResult RunCore(string isoPath, string destination,
            string launcher, string shortcutName, PrepareFromIso prepare, Action<string> status,
            Func<string, string, string, string> shortcut)
        {
            if (prepare == null) throw new InvalidOperationException("No verified ISO preparation component supplied.");
            if (shortcut == null) throw new ArgumentNullException("shortcut");
            if (status == null) status = s => {};
            CheckIso(isoPath);
            if (String.IsNullOrWhiteSpace(destination)) throw new ArgumentException("Choose a destination.");
            if (String.IsNullOrWhiteSpace(launcher) || launcher != Path.GetFileName(launcher)
                || !launcher.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Invalid main launcher.");
            string target = Path.GetFullPath(destination).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string parent = Path.GetDirectoryName(target);
            if (String.IsNullOrEmpty(parent) || !Directory.Exists(parent))
                throw new DirectoryNotFoundException("Choose a new folder in an existing parent directory.");
            if (Directory.Exists(target) || File.Exists(target))
                throw new IOException("Destination already exists. Choose a new folder.");
            string stage = Path.Combine(parent, ".installing-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            try
            {
                status("Preparing original input...");
                prepare(Path.GetFullPath(isoPath), stage, status);
                string exe = Path.Combine(stage, launcher);
                if (!File.Exists(exe) || new FileInfo(exe).Length == 0)
                    throw new InvalidDataException("Preparation did not produce its main launcher.");
                status("Committing installation...");
                Directory.Move(stage, target); // Does not overwrite an existing destination.
            }
            finally
            {
                if (Directory.Exists(stage)) Directory.Delete(stage, true);
            }
            var result = new InstallationResult { DirectoryPath = target };
            try { result.ShortcutPath = shortcut(target, launcher, shortcutName); }
            catch (Exception ex) { result.ShortcutWarning = ex.Message; }
            return result;
        }
    }
}

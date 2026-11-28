// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;

internal static class DesktopShortcutTest
{
    [STAThread] static int Main()
    {
        string root = Path.Combine(Path.GetTempPath(), "shortcut-test-" + Guid.NewGuid().ToString("N"));
        string desktop = Path.Combine(root, "Test Desktop");
        string install = Path.Combine(root, "Test Install");
        Directory.CreateDirectory(desktop);
        Directory.CreateDirectory(install);
        try
        {
            File.Copy(typeof(DesktopShortcutTest).Assembly.Location, Path.Combine(install, "Jogar.exe"));
            string name = "Sample Launcher";
            string link = DesktopShortcut.CreateIn(desktop, install, "Jogar.exe", name);
            if (!File.Exists(link)) throw new Exception("Missing link.");
            if (DesktopShortcut.CreateIn(desktop, install, "Jogar.exe", name) != link)
                throw new Exception("Repeated call failed.");
            File.Copy(typeof(DesktopShortcutTest).Assembly.Location, Path.Combine(install, "Other.exe"));
            bool conflict = false;
            try { DesktopShortcut.CreateIn(desktop, install, "Other.exe", name); }
            catch (IOException) { conflict = true; }
            if (!conflict) throw new Exception("Existing shortcut was not protected.");
            bool missing = false;
            try { DesktopShortcut.CreateIn(desktop, install, "Missing.exe", "Missing"); }
            catch (FileNotFoundException) { missing = true; }
            if (!missing || File.Exists(Path.Combine(desktop, "Missing.lnk")))
                throw new Exception("Missing target not rejected.");
            if (Directory.GetFiles(desktop).Length != 1)
                throw new Exception("Unexpected extra shortcuts.");
            Console.WriteLine("PASS: target, working directory, no arguments, repeated install, conflict protection, missing target.");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        finally { Directory.Delete(root, true); }
    }
}

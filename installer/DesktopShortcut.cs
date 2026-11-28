// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

// Reusable Windows installer helper. No game data or code is embedded.
internal static class DesktopShortcut
{
    public static string Create(string installDirectory, string launcherFile, string name)
    {
        return CreateIn(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                        installDirectory, launcherFile, name);
    }

    internal static string CreateIn(string desktop, string installDirectory, string launcherFile, string name)
    {
        if (String.IsNullOrWhiteSpace(desktop) || !Directory.Exists(desktop))
            throw new DirectoryNotFoundException("Desktop folder is unavailable.");
        if (String.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || name.EndsWith(".") || name.EndsWith(" ") || name == "." || name == "..")
            throw new ArgumentException("Invalid shortcut name.");
        if (String.IsNullOrWhiteSpace(launcherFile) || launcherFile != Path.GetFileName(launcherFile)
            || !launcherFile.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Expected a simple launcher executable filename.");
        string dir = Path.GetFullPath(installDirectory);
        string target = Path.Combine(dir, launcherFile);
        if (!File.Exists(target)) throw new FileNotFoundException("Installed launcher not found.", target);
        string output = Path.Combine(desktop, name + ".lnk");
        string temp = Path.Combine(desktop, ".shortcut-" + Guid.NewGuid().ToString("N") + ".lnk");
        object shell = null, link = null;
        try
        {
            Type type = Type.GetTypeFromProgID("WScript.Shell", true);
            shell = Activator.CreateInstance(type);
            if (File.Exists(output))
            {
                link = Invoke(shell, "CreateShortcut", output);
                if (String.Equals((string)Get(link, "TargetPath"), target, StringComparison.OrdinalIgnoreCase)
                    && String.Equals((string)Get(link, "WorkingDirectory"), dir, StringComparison.OrdinalIgnoreCase)
                    && String.IsNullOrEmpty((string)Get(link, "Arguments"))) return output;
                throw new IOException("A different shortcut with this name already exists; it was not changed.");
            }
            link = Invoke(shell, "CreateShortcut", temp);
            Set(link, "TargetPath", target);
            Set(link, "WorkingDirectory", dir);
            Set(link, "Description", name);
            Set(link, "IconLocation", target + ",0");
            Set(link, "Arguments", "");
            Invoke(link, "Save");
            Marshal.FinalReleaseComObject(link);
            link = Invoke(shell, "CreateShortcut", temp);
            if (!String.Equals((string)Get(link, "TargetPath"), target, StringComparison.OrdinalIgnoreCase)
                || !String.Equals((string)Get(link, "WorkingDirectory"), dir, StringComparison.OrdinalIgnoreCase)
                || !String.IsNullOrEmpty((string)Get(link, "Arguments")))
                throw new IOException("Shortcut verification failed.");
            File.Move(temp, output); // Does not overwrite an existing shortcut.
            return output;
        }
        finally
        {
            if (link != null) Marshal.FinalReleaseComObject(link);
            if (shell != null) Marshal.FinalReleaseComObject(shell);
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    static object Invoke(object o, string name, params object[] args)
    {
        return o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, args);
    }
    static object Get(object o, string name)
    {
        return o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null);
    }
    static void Set(object o, string name, object value)
    {
        o.GetType().InvokeMember(name, BindingFlags.SetProperty, null, o, new object[] {value});
    }
}

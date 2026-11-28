// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using RuntimeSetup;
internal class SetupTransactionTest
{
    static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    static void Throws(Action action) { bool failed = false; try { action(); } catch { failed = true; } Require(failed, "Expected rejection"); }
    [STAThread] static int Main()
    {
        string root = Path.Combine(Path.GetTempPath(), "runtime-setup-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            string iso = Path.Combine(root, "synthetic.iso"), target = Path.Combine(root, "Installed");
            string desk = Path.Combine(root, "Desktop");
            Directory.CreateDirectory(desk);
            byte[] bytes = new byte[16 * 2048 + 7];
            byte[] desc = { 1, 67, 68, 48, 48, 49, 1 };
            desc.CopyTo(bytes, 16 * 2048);
            File.WriteAllBytes(iso, bytes);
            PrepareFromIso ok = (input, stage, status) => {
                Require(input == iso, "wrong input");
                File.Copy(typeof(SetupTransactionTest).Assembly.Location, Path.Combine(stage, "Main.exe"));
            };
            Func<string,string,string,string> link = (d,f,n)=> DesktopShortcut.CreateIn(desk,d,f,n);
            Throws(()=>InstallTransaction.RunCore(iso, target, "Main.exe", "Sample", null, null, link));
            Require(!Directory.Exists(target), "null preparation created destination");
            string invalid = Path.Combine(root, "invalid.iso");
            File.WriteAllText(invalid,"invalid");
            Throws(()=>InstallTransaction.RunCore(invalid, target, "Main.exe", "Sample", ok, null, link));
            Throws(()=>InstallTransaction.RunCore(iso, target, "Main.exe", "Sample", (i,s,r)=>{File.WriteAllText(Path.Combine(s,"partial"),"test");throw new IOException("simulation");}, null, link));
            Require(!Directory.Exists(target) && Directory.GetDirectories(root, ".installing-*").Length == 0, "failed preparation left files");
            Throws(()=>InstallTransaction.RunCore(iso, target, "Main.exe", "Sample", (i,s,r)=>{}, null, link));
            Require(Directory.GetFiles(desk).Length == 0, "shortcut created too early");
            var result = InstallTransaction.RunCore(iso, target, "Main.exe", "Sample", ok, null, link);
            Require(File.Exists(Path.Combine(target,"Main.exe")) && File.Exists(result.ShortcutPath) && result.ShortcutWarning == null, "commit/link failed");
            Throws(()=>InstallTransaction.RunCore(iso, target, "Main.exe", "Sample", ok, null, link));
            Require(File.Exists(Path.Combine(target,"Main.exe")), "existing destination lost");
            string other = Path.Combine(root,"Other");
            var warning = InstallTransaction.RunCore(iso, other, "Main.exe", "Sample", ok, null, link);
            Require(Directory.Exists(other) && warning.ShortcutWarning != null && Directory.GetFiles(desk).Length == 1, "conflict handling failed");
            Console.WriteLine("PASS: ISO sanity check, no unconfigured setup, failed preparation rollback, missing launcher, existing install protection, committed main shortcut, shortcut conflict.");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        finally { Directory.Delete(root, true); }
    }
}

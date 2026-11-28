// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using System.Security.Cryptography;
using RuntimeSetup;

internal class MediaVerificationTest
{
    static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    [STAThread] static int Main()
    {
        string root = Path.Combine(Path.GetTempPath(), "setup-verified-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var bytes = new byte[16*2048+7];
            new byte[]{1,67,68,48,48,49,1}.CopyTo(bytes,16*2048);
            string iso = Path.Combine(root,"synthetic.iso"), target = Path.Combine(root,"Installed");
            File.WriteAllBytes(iso,bytes);
            string expected;
            using (var sha = SHA256.Create()) expected = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
            var verifier = new MediaVerification(bytes.Length,expected,"SHA256");
            string desk = Path.Combine(root,"Desktop"); Directory.CreateDirectory(desk);
            bool invoked = false;
            PrepareFromIso prepare = (i,s,r) => { invoked = true; File.Copy(typeof(MediaVerificationTest).Assembly.Location,Path.Combine(s,"Main.exe")); };
            Func<string,string,string,string> link = (d,f,n) => DesktopShortcut.CreateIn(desk,d,f,n);
            bytes[0] = 1; File.WriteAllBytes(iso, bytes);
            try { InstallTransaction.RunCore(iso,target,"Main.exe","Sample",verifier.Wrap(prepare),null,link); throw new Exception("Accepted incorrect digest"); }
            catch (InvalidDataException) {}
            Require(!invoked && !Directory.Exists(target) && Directory.GetFiles(desk).Length==0,"Mismatch incorrectly installed");
            bytes[0] = 0; File.WriteAllBytes(iso, bytes);
            var installed = InstallTransaction.RunCore(iso,target,"Main.exe","Sample",verifier.Wrap(prepare),null,link);
            Require(invoked && File.Exists(Path.Combine(target,"Main.exe")) && File.Exists(installed.ShortcutPath), "Installation failed");
            Require(File.ReadAllBytes(iso)[0] == 0,"Original media changed");
            Console.WriteLine("PASS: digest rejection before preparation, clean folder installation, correct shortcut, unchanged input");
            return 0;
        }
        catch(Exception e){ Console.Error.WriteLine(e); return 1; }
        finally { Directory.Delete(root,true); }
    }
}

// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using System.Threading;
using System.Security.Cryptography;
using RuntimeSetup;

internal static class PreparationProcessTest
{
    static void Require(bool condition, string text) { if (!condition) throw new Exception(text); }

    // Synthetic child executable: no game data, no actual installation.
    static int Child(string[] args)
    {
        if (args.Length != 4 || args[0] != "--input" || args[2] != "--output") return 6;
        string input = args[1], stage = args[3];
        if (!File.Exists(input) || !Directory.Exists(stage)) return 7;
        byte mode = File.ReadAllBytes(input)[0];
        Console.WriteLine("PREPARATION 1/2");
        File.WriteAllText(Path.Combine(stage,"partial.txt"),"synthetic only");
        if (mode == 1) { Console.Error.WriteLine("synthetic failure"); return 23; }
        if (mode == 2) return 0; // lack of launcher must reject commit
        if (mode == 3) { Thread.Sleep(15000); return 0; }
        File.Copy(typeof(PreparationProcessTest).Assembly.Location,Path.Combine(stage,"Main.exe"));
        Console.WriteLine("PREPARATION 2/2");
        return 0;
    }

    static void Reject(Action action, Type type)
    {
        try { action(); }
        catch (Exception e) { Require(type.IsAssignableFrom(e.GetType()),"Unexpected exception: "+e); return; }
        throw new Exception("Expected action to fail.");
    }

    [STAThread] static int Main(string[] args)
    {
        if (args.Length > 0) return Child(args);
        string root = Path.Combine(Path.GetTempPath(),"setup process test "+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            string iso = Path.Combine(root,"original sample.iso"), dest = Path.Combine(root,"Installed sample");
            string desktop = Path.Combine(root,"Test Desktop"); Directory.CreateDirectory(desktop);
            string child = Path.Combine(root,"Preparation Tool.exe");
            File.Copy(typeof(PreparationProcessTest).Assembly.Location,child);
            byte[] bytes = new byte[16*2048+7];
            new byte[]{1,67,68,48,48,49,1}.CopyTo(bytes,16*2048);
            Action<int> setMode = n => { bytes[0]=(byte)n; File.WriteAllBytes(iso,bytes); };
            Func<string,string,string,string> link = (d,f,n)=>DesktopShortcut.CreateIn(desktop,d,f,n);
            var runner = new PreparationProcess(child,TimeSpan.FromSeconds(5));
            Action<PrepareFromIso> install = p => InstallTransaction.RunCore(iso,dest,"Main.exe","Sample",p,null,link);
            Action checkClean = () => Require(!Directory.Exists(dest) && Directory.GetDirectories(root,".installing-*").Length==0 && Directory.GetFiles(desktop).Length==0,"Partial install or shortcut left behind");
            setMode(1); Reject(()=>install(runner.AsDelegate()),typeof(IOException)); checkClean();
            setMode(2); Reject(()=>install(runner.AsDelegate()),typeof(InvalidDataException)); checkClean();
            setMode(3);
            var quick = new PreparationProcess(child,TimeSpan.FromMilliseconds(500));
            Reject(()=>install(quick.AsDelegate()),typeof(TimeoutException)); checkClean();
            setMode(0);
            string hash;
            using(var sha=SHA256.Create()) hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
            var verified=new MediaVerification(bytes.Length,hash,"SHA256");
            int progress=0;
            var result=InstallTransaction.RunCore(iso,dest,"Main.exe","Sample",verified.Wrap(runner.AsDelegate()),s=>{if(s.StartsWith("PREPARATION "))progress++;},link);
            Require(progress==2,"Progress missing");
            Require(File.Exists(Path.Combine(dest,"Main.exe")) && File.Exists(result.ShortcutPath),"Commit or shortcut missing");
            Require(File.ReadAllBytes(iso)[0]==0,"Original media modified");
            Console.WriteLine("PASS: external preparer, spaced paths, progress, error code, missing launcher, timeout rollback, media check and staged commit");
            return 0;
        }
        catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        finally { Directory.Delete(root,true); }
    }
}


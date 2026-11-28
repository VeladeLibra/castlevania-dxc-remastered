// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace RuntimeSetup
{
    // Adapter for a trusted, independently supplied preparation program.
    // Contract: executable --input <original ISO> --output <new staging folder>.
    // This component does not implement a game or any preparation of game data.
    public sealed class PreparationProcess
    {
        readonly string executable;
        readonly TimeSpan timeout;

        public PreparationProcess(string trustedExecutable, TimeSpan timeout)
        {
            if (String.IsNullOrWhiteSpace(trustedExecutable) || !Path.IsPathRooted(trustedExecutable))
                throw new ArgumentException("Provide an absolute path to an approved preparation executable.");
            executable = Path.GetFullPath(trustedExecutable);
            if (!File.Exists(executable)) throw new FileNotFoundException("Preparation executable missing.", executable);
            if (!String.Equals(Path.GetExtension(executable), ".exe", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Preparation program must be an executable.");
            if (timeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException("timeout");
            this.timeout = timeout;
        }

        // Windows CreateProcess / standard CRT argument quoting, without a shell.
        internal static string Quote(string value)
        {
            var result = new StringBuilder("\"");
            int backslashes = 0;
            foreach (char ch in value)
            {
                if (ch == '\\') { ++backslashes; continue; }
                if (ch == '"') { result.Append('\\', backslashes * 2 + 1); result.Append('"'); }
                else { result.Append('\\', backslashes); result.Append(ch); }
                backslashes = 0;
            }
            result.Append('\\', backslashes * 2);
            result.Append('"');
            return result.ToString();
        }

        public void Run(string input, string stage, Action<string> status)
        {
            if (status == null) status = _ => {};
            input = Path.GetFullPath(input);
            stage = Path.GetFullPath(stage);
            if (!File.Exists(input)) throw new FileNotFoundException("Original media missing.", input);
            if (!Directory.Exists(stage)) throw new DirectoryNotFoundException(stage);
            if (Directory.GetFileSystemEntries(stage).Length != 0)
                throw new IOException("Preparation staging folder is not empty.");
            var messages = new ConcurrentQueue<string>();
            var errors = new ConcurrentQueue<string>();
            using (var process = new Process())
            {
                process.StartInfo = new ProcessStartInfo {
                    FileName = executable,
                    Arguments = "--input " + Quote(input) + " --output " + Quote(stage),
                    WorkingDirectory = stage,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                process.OutputDataReceived += (s,e) => { if (e.Data != null) messages.Enqueue(e.Data); };
                process.ErrorDataReceived += (s,e) => { if (e.Data != null) errors.Enqueue(e.Data); };
                var timer = Stopwatch.StartNew();
                if (!process.Start()) throw new IOException("Preparation process could not start.");
                try
                {
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    string line;
                    while (!process.WaitForExit(100))
                    {
                        while (messages.TryDequeue(out line)) status(line);
                        if (timer.Elapsed > timeout) throw new TimeoutException("Preparation process timed out.");
                    }
                    process.WaitForExit(); // finish reading asynchronous output
                    while (messages.TryDequeue(out line)) status(line);
                    if (process.ExitCode != 0)
                    {
                        string last = "";
                        while (errors.TryDequeue(out line)) last = line;
                        throw new IOException("Preparation failed (exit " + process.ExitCode + "). " + last);
                    }
                }
                finally
                {
                    if (!process.HasExited)
                    {
                        process.Kill();
                        process.WaitForExit();
                    }
                }
            }
        }

        public PrepareFromIso AsDelegate() { return Run; }
    }
}


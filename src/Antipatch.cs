using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

static class Program
{
    const string ProductName = "Antipatch";
    const string ProductVersion = "1.0.1";

    const int ExitOk = 0;
    const int ExitError = 1;
    const int ExitNotFound = 2;
    const int ExitUnsupported = 3;
    const int ExitRunning = 4;

    static readonly string LogDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Antipatch");
    static readonly string LogFile = Path.Combine(LogDir, "patch.log");

    static bool HasConsole;
    static bool Silent;

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool AttachConsole(int dwProcessId);

    const int AttachParentProcess = -1;

    [STAThread]
    static int Main(string[] args)
    {
        bool restore = false;
        bool noLaunch = false;
        bool check = false;
        bool shortcut = false;
        string appArg = null;

        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i].ToLowerInvariant();
            if (a == "--restore") restore = true;
            else if (a == "--no-launch") noLaunch = true;
            else if (a == "--check") check = true;
            else if (a == "--shortcut") shortcut = true;
            else if (a == "--silent") Silent = true;
            else if (a == "--app" && i + 1 < args.Length) appArg = args[++i];
            else if (a == "--version")
            {
                Attach();
                Console.WriteLine(ProductName + " " + ProductVersion);
                return ExitOk;
            }
            else if (a == "--help" || a == "-h" || a == "/?")
            {
                Attach();
                PrintHelp();
                return ExitOk;
            }
        }

        Attach();

        try
        {
            List<string> dirs = new List<string>();
            if (appArg != null) dirs.Add(appArg);
            else dirs = FindAppDirs();

            if (dirs.Count == 0)
                return Fail("Antigravity not found. Install Antigravity first.", ExitNotFound);

            if (shortcut)
            {
                foreach (string dir in dirs)
                    CreateShortcut(dir);

                return ExitOk;
            }

            int result = ExitOk;
            bool launched = false;

            foreach (string dir in dirs)
            {
                int r = ProcessInstall(dir, restore, check, noLaunch, ref launched);
                if (r != ExitOk) result = r;
            }

            return result;
        }
        catch (Exception ex)
        {
            return Fail(ex.Message, ExitError);
        }
    }

    static void Attach()
    {
        try
        {
            HasConsole = AttachConsole(AttachParentProcess);
            if (HasConsole) Console.OutputEncoding = Encoding.UTF8;
        }
        catch
        {
            HasConsole = false;
        }
    }

    static int ProcessInstall(string dir, bool restore, bool check, bool noLaunch, ref bool launched)
    {
        string exe = Path.Combine(dir, "Antigravity.exe");
        string ls = Path.Combine(dir, @"resources\bin\language_server.exe");

        if (!File.Exists(exe) || !File.Exists(ls))
            return Fail("Antigravity files not found in:\r\n" + dir, ExitNotFound);

        bool running = IsAntigravityRunning();
        byte[] data = File.ReadAllBytes(ls);
        int nOrig = Count(data, "ineligible");
        int nPatch = Count(data, "inexigible");

        if (check)
        {
            string state = nOrig > 0 ? "not patched" : (nPatch > 0 ? "patched" : "unsupported");
            string ver = "";
            try { ver = FileVersionInfo.GetVersionInfo(exe).FileVersion; }
            catch { }
            if (ver == null) ver = "";

            Say(dir + ": " + state + " (ineligible=" + nOrig + ", inexigible=" + nPatch + ")"
                + (ver.Length > 0 ? " Antigravity " + ver : ""));
            return (nOrig > 0 || nPatch > 0) ? ExitOk : ExitUnsupported;
        }

        if (restore)
        {
            if (nPatch == 0)
            {
                Say("Nothing to restore: " + dir);
                return ExitOk;
            }
            if (running)
                return Fail("Close Antigravity first, then run restore again.", ExitRunning);

            int n = Replace(data, "inexigible", 3, (byte)'l');
            WriteAtomic(ls, data);
            Say("Restored " + n + " strings in " + dir);
            return ExitOk;
        }

        if (nOrig == 0 && nPatch == 0)
            return Fail("Patch markers not found in:\r\n" + ls +
                        "\r\nThis Antigravity version is not supported yet.", ExitUnsupported);

        if (nOrig > 0)
        {
            if (running)
                return Fail("Antigravity is running.\r\nClose it and run Antipatch again.", ExitRunning);

            int n = Replace(data, "ineligible", 3, (byte)'x');
            WriteAtomic(ls, data);

            int after = Count(File.ReadAllBytes(ls), "ineligible");
            if (after != 0)
                return Fail("Patch verification failed. Restore with --restore.", ExitError);

            Say("Patched " + n + " strings in " + dir);
        }
        else
        {
            Say("Already patched: " + dir);
        }

        if (!noLaunch && !launched)
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe);
            psi.WorkingDirectory = dir;
            psi.UseShellExecute = false;
            psi.EnvironmentVariables.Remove("ELECTRON_RUN_AS_NODE");
            psi.EnvironmentVariables.Remove("AG_LS_PROXY");
            Process.Start(psi);
            Say("Launched Antigravity.");
            launched = true;
        }

        return ExitOk;
    }

    static List<string> FindAppDirs()
    {
        List<string> list = new List<string>();
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        AddIfApp(list, Path.Combine(local, @"Programs\antigravity"));
        AddIfApp(list, Path.Combine(local, @"Programs\Antigravity"));
        AddIfApp(list, Path.Combine(local, @"Programs\Antigravity IDE"));

        ReadRegistry(list, Registry.CurrentUser);
        ReadRegistry(list, Registry.LocalMachine);

        return list;
    }

    static void AddIfApp(List<string> list, string dir)
    {
        if (string.IsNullOrEmpty(dir)) return;

        string full;
        try { full = Path.GetFullPath(dir).TrimEnd('\\'); }
        catch { return; }

        for (int i = 0; i < list.Count; i++)
            if (string.Equals(list[i], full, StringComparison.OrdinalIgnoreCase)) return;

        if (File.Exists(Path.Combine(full, "Antigravity.exe")) &&
            File.Exists(Path.Combine(full, @"resources\bin\language_server.exe")))
            list.Add(full);
    }

    static void ReadRegistry(List<string> list, RegistryKey root)
    {
        try
        {
            using (RegistryKey key = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall"))
            {
                if (key == null) return;
                foreach (string name in key.GetSubKeyNames())
                {
                    using (RegistryKey sub = key.OpenSubKey(name))
                    {
                        if (sub == null) continue;
                        string display = sub.GetValue("DisplayName") as string;
                        string location = sub.GetValue("InstallLocation") as string;
                        if (display != null &&
                            display.IndexOf("Antigravity", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            !string.IsNullOrEmpty(location))
                            AddIfApp(list, location);
                    }
                }
            }
        }
        catch { }
    }

    static bool IsAntigravityRunning()
    {
        return Process.GetProcessesByName("Antigravity").Length > 0
            || Process.GetProcessesByName("language_server").Length > 0;
    }

    static int Count(byte[] data, string s)
    {
        byte[] w = Encoding.ASCII.GetBytes(s);
        int c = 0;

        for (int i = 0; i <= data.Length - w.Length; i++)
        {
            if (data[i] != w[0]) continue;

            bool ok = true;
            for (int j = 1; j < w.Length; j++)
                if (data[i + j] != w[j]) { ok = false; break; }

            if (ok) c++;
        }

        return c;
    }

    static int Replace(byte[] data, string s, int pos, byte val)
    {
        byte[] w = Encoding.ASCII.GetBytes(s);
        int c = 0;

        for (int i = 0; i <= data.Length - w.Length; i++)
        {
            if (data[i] != w[0]) continue;

            bool ok = true;
            for (int j = 1; j < w.Length; j++)
                if (data[i + j] != w[j]) { ok = false; break; }

            if (ok) { data[i + pos] = val; c++; }
        }

        return c;
    }

    static void WriteAtomic(string path, byte[] data)
    {
        string tmp = path + ".antipatch.tmp";
        File.WriteAllBytes(tmp, data);

        try
        {
            File.Replace(tmp, path, null);
        }
        catch
        {
            File.Copy(tmp, path, true);
            File.Delete(tmp);
        }
    }

    static void Say(string message)
    {
        Log(message);
        if (HasConsole) Console.WriteLine(message);
    }

    static int Fail(string message, int code)
    {
        Log("ERROR: " + message);
        if (HasConsole) Console.Error.WriteLine(message);
        else if (!Silent) MessageBox.Show(message, ProductName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        return code;
    }

    static void Log(string message)
    {
        try
        {
            Directory.CreateDirectory(LogDir);
            File.AppendAllText(LogFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + "\r\n");
        }
        catch { }
    }

    static void CreateShortcut(string appDir)
    {
        string appExe = Path.Combine(appDir, "Antigravity.exe");
        string target = Application.ExecutablePath;

        string stableDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Antipatch");
        string stableExe = Path.Combine(stableDir, "Antipatch.exe");

        try
        {
            if (!string.Equals(Path.GetFullPath(target), Path.GetFullPath(stableExe), StringComparison.OrdinalIgnoreCase))
            {
                Directory.CreateDirectory(stableDir);
                File.Copy(target, stableExe, true);
                target = stableExe;
            }
        }
        catch
        {
            target = Application.ExecutablePath;
        }

        string name = "Antigravity (Antipatch).lnk";
        string[] folders =
        {
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.Programs)
        };

        Type shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null)
            throw new Exception("WScript.Shell is not available.");

        object shell = Activator.CreateInstance(shellType);

        foreach (string folder in folders)
        {
            if (string.IsNullOrEmpty(folder)) continue;

            string lnk = Path.Combine(folder, name);
            object sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
            Type t = sc.GetType();
            t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
            t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { appDir });
            t.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { appExe + ",0" });
            t.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "Antipatch - launch Antigravity patched" });
            t.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);

            Say("Shortcut: " + lnk);
        }
    }

    static void PrintHelp()
    {
        Console.WriteLine(ProductName + " " + ProductVersion);
        Console.WriteLine();
        Console.WriteLine("Tiny local patch for Antigravity. No network, no proxy, no IP changes.");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  Antipatch.exe                 Patch if needed and launch Antigravity");
        Console.WriteLine("  Antipatch.exe --check         Show patch status");
        Console.WriteLine("  Antipatch.exe --restore       Restore original strings");
        Console.WriteLine("  Antipatch.exe --no-launch     Patch without launching");
        Console.WriteLine("  Antipatch.exe --silent        Do not show message boxes");
        Console.WriteLine("  Antipatch.exe --shortcut      Create an 'Antigravity (Antipatch)' shortcut");
        Console.WriteLine("  Antipatch.exe --app <dir>     Use a specific install folder");
        Console.WriteLine("  Antipatch.exe --version       Show version");
        Console.WriteLine();
        Console.WriteLine("Log: " + LogFile);
    }
}

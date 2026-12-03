// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Program
{
    const string ProductName = "Antipatch";
    const string ProductVersion = "1.0.0";

    const int ExitOk = 0;
    const int ExitError = 1;
    const int ExitNotFound = 2;
    const int ExitUnsupported = 3;
    const int ExitRunning = 4;

    internal static readonly string LogDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Antipatch");
    internal static readonly string LogFile = Path.Combine(LogDir, "patch.log");

    static bool HasConsole;
    internal static bool Silent;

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
        bool watch = false;
        bool install = false;
        bool uninstall = false;
        bool status = false;
        string appArg = null;

        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i].ToLowerInvariant();
            if (a == "--restore") restore = true;
            else if (a == "--no-launch") noLaunch = true;
            else if (a == "--check") check = true;
            else if (a == "--shortcut") shortcut = true;
            else if (a == "--watch") watch = true;
            else if (a == "--install") install = true;
            else if (a == "--uninstall") uninstall = true;
            else if (a == "--status") status = true;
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

        if (watch) return RunWatcher();
        if (install) return Install();
        if (uninstall) return Uninstall();
        if (status) return Status();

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

    internal static int ProcessInstall(string dir, bool restore, bool check, bool noLaunch, ref bool launched)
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

    internal static List<string> FindAppDirs()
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

    internal static bool IsAntigravityRunning()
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

    internal static void Log(string message)
    {
        try
        {
            Directory.CreateDirectory(LogDir);
            File.AppendAllText(LogFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + "\r\n");
        }
        catch { }
    }

    static void CreateShortcutFile(string lnkPath, string target, string arguments,
        string workingDir, string iconLocation, string description)
    {
        Type shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null)
            throw new Exception("WScript.Shell is not available.");

        object shell = Activator.CreateInstance(shellType);
        object sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
        Type t = sc.GetType();
        t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
        t.InvokeMember("Arguments", BindingFlags.SetProperty, null, sc, new object[] { arguments });
        t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workingDir });
        t.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { iconLocation });
        t.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { description });
        t.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
    }

    static void CreateShortcut(string appDir)
    {
        string appExe = Path.Combine(appDir, "Antigravity.exe");
        string target = Application.ExecutablePath;

        string stableDir = LogDir;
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

        foreach (string folder in folders)
        {
            if (string.IsNullOrEmpty(folder)) continue;
            string lnk = Path.Combine(folder, name);
            CreateShortcutFile(lnk, target, "", appDir, appExe + ",0", "Antipatch - launch Antigravity patched");
            Say("Shortcut: " + lnk);
        }
    }

    static void StopWatcher()
    {
        try
        {
            EventWaitHandle ev = EventWaitHandle.OpenExisting(@"Local\AntipatchWatcherExit");
            ev.Set();
            ev.Close();
        }
        catch { }

        Thread.Sleep(1200);
    }

    static int Install()
    {
        List<string> dirs = FindAppDirs();
        if (dirs.Count == 0)
            return Fail("Antigravity not found. Install Antigravity first.", ExitNotFound);

        string stableDir = LogDir;
        string stableExe = Path.Combine(stableDir, "Antipatch.exe");

        try
        {
            Directory.CreateDirectory(stableDir);
            if (!string.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(stableExe), StringComparison.OrdinalIgnoreCase))
                File.Copy(Application.ExecutablePath, stableExe, true);
        }
        catch (Exception ex)
        {
            return Fail("Cannot copy Antipatch to " + stableDir + ":\r\n" + ex.Message, ExitError);
        }

        string startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        string lnk = Path.Combine(startup, "Antipatch.lnk");

        try
        {
            CreateShortcutFile(lnk, stableExe, "--watch", stableDir, stableExe + ",0", "Antipatch background watcher");
        }
        catch (Exception ex)
        {
            return Fail("Cannot create startup shortcut:\r\n" + ex.Message, ExitError);
        }

        StopWatcher();

        Silent = true;
        bool launched = false;
        foreach (string dir in dirs)
            ProcessInstall(dir, false, false, true, ref launched);

        try
        {
            ProcessStartInfo psi = new ProcessStartInfo(stableExe, "--watch");
            psi.WorkingDirectory = stableDir;
            psi.UseShellExecute = false;
            Process.Start(psi);
        }
        catch { }

        Say("Installed. Antipatch will run in the background at logon.");
        Say("Startup shortcut: " + lnk);
        return ExitOk;
    }

    static int Uninstall()
    {
        string startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        string lnk = Path.Combine(startup, "Antipatch.lnk");
        if (File.Exists(lnk)) File.Delete(lnk);

        StopWatcher();
        Say("Uninstalled. Background watcher stopped.");
        return ExitOk;
    }

    static int Status()
    {
        string startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        bool installed = File.Exists(Path.Combine(startup, "Antipatch.lnk"));

        bool running = false;
        try
        {
            Mutex m = Mutex.OpenExisting(@"Local\AntipatchWatcher");
            running = true;
            m.Close();
        }
        catch { }

        Say("Background watcher: " + (installed ? "installed" : "not installed") + ", "
            + (running ? "running" : "not running"));
        return ExitOk;
    }

    static int RunWatcher()
    {
        Silent = true;

        bool created;
        Mutex mutex = new Mutex(true, @"Local\AntipatchWatcher", out created);
        if (!created) return ExitOk;

        EventWaitHandle exitEvent = new EventWaitHandle(false, EventResetMode.ManualReset, @"Local\AntipatchWatcherExit");
        exitEvent.Reset();

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        WatcherContext ctx = new WatcherContext(mutex, exitEvent);
        Application.Run(ctx);
        return ExitOk;
    }

    static void PrintHelp()
    {
        Console.WriteLine(ProductName + " " + ProductVersion);
        Console.WriteLine();
        Console.WriteLine("Tiny local patch for Antigravity. No network, no proxy, no IP changes.");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  Antipatch.exe                 Patch if needed and launch Antigravity");
        Console.WriteLine("  Antipatch.exe --check         Show patch status and the Antigravity version");
        Console.WriteLine("  Antipatch.exe --restore       Restore original strings");
        Console.WriteLine("  Antipatch.exe --no-launch     Patch without launching");
        Console.WriteLine("  Antipatch.exe --silent        Do not show message boxes");
        Console.WriteLine("  Antipatch.exe --shortcut      Create an 'Antigravity (Antipatch)' shortcut");
        Console.WriteLine("  Antipatch.exe --install       Install the background watcher (starts at logon)");
        Console.WriteLine("  Antipatch.exe --uninstall     Remove the background watcher");
        Console.WriteLine("  Antipatch.exe --status        Show background watcher status");
        Console.WriteLine("  Antipatch.exe --watch         Run the background watcher (used by --install)");
        Console.WriteLine("  Antipatch.exe --app <dir>     Use a specific install folder");
        Console.WriteLine("  Antipatch.exe --version       Show version");
        Console.WriteLine();
        Console.WriteLine("Log: " + LogFile);
    }
}

class WatcherContext : ApplicationContext
{
    readonly NotifyIcon tray;
    readonly List<FileSystemWatcher> watchers = new List<FileSystemWatcher>();
    readonly System.Windows.Forms.Timer timer;
    readonly EventWaitHandle exitEvent;
    readonly Mutex mutex;
    readonly string watchLog;
    readonly object sync = new object();

    bool pending = true;
    DateTime lastEvent = DateTime.MinValue;
    DateTime suppressUntil = DateTime.MinValue;
    DateTime lastRunningLog = DateTime.MinValue;
    int ticks;

    public WatcherContext(Mutex mutex, EventWaitHandle exitEvent)
    {
        this.mutex = mutex;
        this.exitEvent = exitEvent;
        watchLog = Path.Combine(Program.LogDir, "watch.log");

        tray = new NotifyIcon();
        try { tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
        catch { }
        if (tray.Icon == null) tray.Icon = SystemIcons.Application;
        tray.Text = "Antipatch - watching";
        tray.Visible = true;

        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Items.Add("Patch now", null, new EventHandler(OnPatchNow));
        menu.Items.Add("Open Antigravity", null, new EventHandler(OnOpenApp));
        menu.Items.Add("Open log", null, new EventHandler(OnOpenLog));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, new EventHandler(OnExit));
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += new EventHandler(OnOpenApp);

        foreach (string dir in Program.FindAppDirs())
        {
            string bin = Path.Combine(dir, @"resources\bin");
            if (!Directory.Exists(bin)) continue;

            FileSystemWatcher w = new FileSystemWatcher(bin, "language_server.exe");
            w.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size
                           | NotifyFilters.FileName | NotifyFilters.CreationTime;
            w.Changed += new FileSystemEventHandler(OnFileChanged);
            w.Created += new FileSystemEventHandler(OnFileChanged);
            w.Renamed += new RenamedEventHandler(OnFileRenamed);
            w.EnableRaisingEvents = true;
            watchers.Add(w);
        }

        timer = new System.Windows.Forms.Timer();
        timer.Interval = 1000;
        timer.Tick += new EventHandler(OnTick);
        timer.Start();

        Log("watcher started; watching " + watchers.Count + " file(s)");
    }

    void OnTick(object sender, EventArgs e)
    {
        if (exitEvent.WaitOne(0))
        {
            timer.Stop();
            tray.Visible = false;
            ExitThread();
            return;
        }

        ticks++;
        if (ticks % 3 != 0) return;
        TryPatch();
    }

    void TryPatch()
    {
        lock (sync)
        {
            if (!pending) return;
            if ((DateTime.Now - lastEvent).TotalSeconds < 2) return;
        }

        if (DateTime.Now < suppressUntil) return;

        if (Program.IsAntigravityRunning())
        {
            if ((DateTime.Now - lastRunningLog).TotalSeconds > 60)
            {
                lastRunningLog = DateTime.Now;
                Log("Antigravity is running, waiting for it to close");
            }
            return;
        }

        lock (sync) { pending = false; }
        suppressUntil = DateTime.Now.AddSeconds(5);

        foreach (string dir in Program.FindAppDirs())
        {
            bool launched = false;
            Program.ProcessInstall(dir, false, false, true, ref launched);
        }
    }

    void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        if (DateTime.Now < suppressUntil) return;

        lock (sync)
        {
            pending = true;
            lastEvent = DateTime.Now;
        }

        Log("changed: " + e.FullPath);
    }

    void OnFileRenamed(object sender, RenamedEventArgs e)
    {
        OnFileChanged(sender, e);
    }

    void OnPatchNow(object sender, EventArgs e)
    {
        lock (sync)
        {
            pending = true;
            lastEvent = DateTime.MinValue;
        }
        suppressUntil = DateTime.MinValue;
        TryPatch();
    }

    void OnOpenApp(object sender, EventArgs e)
    {
        foreach (string dir in Program.FindAppDirs())
        {
            string exe = Path.Combine(dir, "Antigravity.exe");
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe);
                psi.WorkingDirectory = dir;
                psi.UseShellExecute = false;
                psi.EnvironmentVariables.Remove("ELECTRON_RUN_AS_NODE");
                psi.EnvironmentVariables.Remove("AG_LS_PROXY");
                Process.Start(psi);
                return;
            }
            catch { }
        }

        Log("Antigravity not found for launch");
    }

    void OnOpenLog(object sender, EventArgs e)
    {
        try
        {
            string target = File.Exists(watchLog) ? watchLog : Program.LogFile;
            Process.Start("notepad.exe", target);
        }
        catch { }
    }

    void OnExit(object sender, EventArgs e)
    {
        exitEvent.Set();
        timer.Stop();
        tray.Visible = false;
        ExitThread();
    }

    void Log(string message)
    {
        try
        {
            Directory.CreateDirectory(Program.LogDir);
            File.AppendAllText(watchLog, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + "\r\n");
        }
        catch { }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            for (int i = 0; i < watchers.Count; i++) watchers[i].Dispose();
            if (timer != null) timer.Dispose();
            if (mutex != null)
            {
                try { mutex.ReleaseMutex(); } catch { }
                try { mutex.Close(); } catch { }
            }
        }

        base.Dispose(disposing);
    }
}

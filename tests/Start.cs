// Старт с Windows: по подразбиране, при обновяване, след "Възстанови по подразбиране", скрито пускане и преки пътища.
// Компилира се с програмата от tests\start.ps1 (отделни ключове в регистъра и папка) и върви на отделен, скрит работен плот.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class StartProba
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct STARTUPINFO { public int cb; public string r, desktop, title; public int x, y, xs, ys, xc, yc, fill, flags; public short show, cb2; public IntPtr r2, i, o, e; }
    [StructLayout(LayoutKind.Sequential)]
    struct PROCESS_INFORMATION { public IntPtr p, t; public int pid, tid; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateDesktop(string n, IntPtr d, IntPtr m, int f, uint access, IntPtr sa);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool CreateProcess(string app, StringBuilder cmd, IntPtr a, IntPtr b, bool inh, uint fl, IntPtr env, string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);

    const BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly StringBuilder log = new StringBuilder();
    static int fail;
    static void Check(string n, bool ok) { if (!ok) fail++; log.AppendLine((ok ? "OK    " : "FAIL  ") + n); }
    static void Pump(int ms) { DateTime t = DateTime.Now; do { Application.DoEvents(); Thread.Sleep(5); } while ((DateTime.Now - t).TotalMilliseconds < ms); }

    static string Run() { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(App.RunKey)) return k == null ? null : (string)k.GetValue(App.RunValue); }
    static byte Approved() { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(App.ApprovedKey)) { byte[] b = k == null ? null : k.GetValue(App.RunValue) as byte[]; return b == null ? (byte)0 : b[0]; } }
    static void State(string run, byte approved)
    {
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\NumPad_proba", false);
        if (run != null) using (RegistryKey k = Registry.CurrentUser.CreateSubKey(App.RunKey)) k.SetValue(App.RunValue, run);
        if (approved != 0) using (RegistryKey k = Registry.CurrentUser.CreateSubKey(App.ApprovedKey)) k.SetValue(App.RunValue, new byte[] { approved, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, RegistryValueKind.Binary);
    }

    static void After(string name, bool fresh, int ver, string run, byte approved, bool expectOn, string expectRun)
    {
        State(run, approved);
        Settings s = new Settings(); s.DefaultsVer = ver; s.Lang = "bg"; s.NormalizeCustom();
        App.AutoStartAfterInstall(fresh, s);
        Check(name + ": " + (App.IsAutoStart() ? "on" : "off"), App.IsAutoStart() == expectOn && Run() == expectRun && s.DefaultsVer == 2);
    }

    static int Shown(int pid)
    {
        int n = 0;
        EnumWindows(delegate (IntPtr h, IntPtr l) { int p; GetWindowThreadProcessId(h, out p); if (p == pid && IsWindowVisible(h)) n++; return true; }, IntPtr.Zero);
        return n;
    }

    static bool Until(int sec, Func<bool> f) { for (int i = 0; i < sec * 10; i++) { if (f()) return true; Thread.Sleep(100); } return false; }

    static void Main2()
    {
        if (!App.RunKey.Contains("NumPad_proba") || !App.ApprovedKey.Contains("NumPad_proba")) throw new Exception("not the test copy");
        string exe = App.InstalledExe, me = "\"" + exe + "\" --tray", old = "\"C:\\old\\NumPad.exe\" --tray";

        After("new installation", true, 0, null, 0, true, me);
        After("new installation, data left from a removed one", true, 2, null, 0, true, me);
        After("update from 2.4.x (never turned on)", false, 1, null, 0, true, me);
        After("update from 2.5.0/2.6.0, turned off by the user", false, 2, null, 0, false, null);
        After("update from 2.5.0/2.6.0, turned on", false, 2, me, 0, true, me);
        After("update, turned on, old place of the file", false, 2, old, 0, true, me);
        After("update from 2.5.0/2.6.0, turned off in Task Manager", false, 2, old, 3, false, me);
        Check("  and Windows still has it as turned off", Approved() == 3);
        After("update, turned on in Task Manager", false, 2, me, 2, true, me);

        // "Възстанови по подразбиране" в прозореца с настройките, с истинския бутон
        Settings c = new Settings(); c.Langs = new List<string> { "bg", "en" }; c.QwertyLang = "bg"; c.Lang = "bg"; c.DefaultsVer = 2; c.TipShown = true; c.NormalizeCustom();
        NumPadForm f = new NumPadForm(true, new EventWaitHandle(false, EventResetMode.AutoReset), c, "qwerty");
        f.Show(); Pump(300);
        NotifyIcon tray = (NotifyIcon)typeof(NumPadForm).GetField("tray", BF).GetValue(f);
        Check("start with Windows: no window, the icon is there", !f.Visible && f.IsHandleCreated && tray.Visible && tray.Icon != null);
        Delegate click = (Delegate)((System.ComponentModel.EventHandlerList)typeof(System.ComponentModel.Component).GetProperty("Events", BF).GetValue(tray, null))[typeof(NotifyIcon).GetField("EVENT_MOUSECLICK", BF).GetValue(null)];
        click.DynamicInvoke(tray, new MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0)); Pump(300);
        Check("left click on the icon opens the keyboard", f.Visible);
        click.DynamicInvoke(tray, new MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0)); Pump(300);
        Check("the next click hides it", !f.Visible);

        foreach (bool byWindows in new[] { false, true })
        {
            State(byWindows ? me : null, (byte)(byWindows ? 3 : 0));
            f.OpenSettings(); Pump(300);
            Form st = (Form)typeof(NumPadForm).GetField("settingsForm", BF).GetValue(f);
            Check("settings: the tick is off" + (byWindows ? " (turned off in Task Manager)" : ""), !Box(st).Checked);
            Button reset = null; foreach (Control x in st.Controls) if (x is Button && x.Text == L.T("setReset")) reset = (Button)x;
            Answer(); reset.PerformClick(); Pump(900);
            Check("restore defaults: turned on, the tick shows it at once", Box(st).Checked && App.IsAutoStart() && Run() == me && Approved() == 0);
            Box(st).Checked = false; Pump(50);
            Check("the tick turns it off", !App.IsAutoStart() && Run() == null);
            Box(st).Checked = true; Pump(50);
            Check("the tick turns it on", App.IsAutoStart());
            st.Close(); Pump(100);
        }
        // не е инсталирана ("Само стартирай"): нищо не се записва в Windows
        State(null, 0); File.Move(exe, exe + ".x"); f.UiResetDefaults(); Pump(200); File.Move(exe + ".x", exe);
        Check("restore defaults, not installed: nothing is written", Run() == null);
        tray.Visible = false; f.Hide();

        // истински процеси: както ги пускат Windows и преките пътища
        string lnk = Path.Combine(Application.StartupPath, "NumPad.lnk");
        typeof(Installer).GetMethod("CreateShortcut", BF).Invoke(null, new object[] { lnk, exe });
        using (Process p = Process.Start(exe, "--tray"))
        {
            Until(15, delegate { EventWaitHandle h; if (!EventWaitHandle.TryOpenExisting(App.QuitEvent, out h)) return false; h.Dispose(); return true; }); Thread.Sleep(1500);
            Check("--tray: works, windows on the screen: " + Shown(p.Id), !p.HasExited && Shown(p.Id) == 0);
            using (Process q = Process.Start(exe, "--tray")) Check("started by Windows again: the second one leaves, still hidden", q.WaitForExit(10000) && !Until(1, delegate { return Shown(p.Id) > 0; }));
            using (Process q = Process.Start(lnk)) { if (q != null) q.WaitForExit(10000); }
            Check("the shortcut opens the hidden keyboard", Until(5, delegate { return Shown(p.Id) > 0; }) && !p.HasExited);
            Check("one copy is running", Process.GetProcessesByName("NumPad").Length - Others() == 1);
            using (EventWaitHandle h = EventWaitHandle.OpenExisting(App.QuitEvent)) h.Set();
            Check("exits when asked", p.WaitForExit(8000)); if (!p.HasExited) p.Kill();
        }
        // прекият път, докато първата още тръгва
        using (Process p = Process.Start(exe, "--tray"))
        {
            Until(15, delegate { try { using (Mutex.OpenExisting(App.InstanceMutex)) return true; } catch { return false; } });
            using (Process q = Process.Start(lnk)) { if (q != null) q.WaitForExit(10000); }
            Check("the shortcut works also while the first one is still starting", Until(8, delegate { return Shown(p.Id) > 0; }));
            using (EventWaitHandle h = EventWaitHandle.OpenExisting(App.QuitEvent)) h.Set();
            if (!p.WaitForExit(8000)) p.Kill();
        }
    }

    static int Others()
    {
        int n = 0;
        foreach (Process p in Process.GetProcessesByName("NumPad")) { string path = null; try { path = p.MainModule.FileName; } catch { } if (path == null || !Installer.SamePath(path, App.InstalledExe)) n++; }
        return n;
    }
    static CheckBox Box(Form st) { foreach (Control x in st.Controls) if (x is CheckBox && x.Text == L.T("autostart")) return (CheckBox)x; return null; }
    static void Answer()   // „Да“ на въпроса (само на този скрит работен плот)
    {
        IntPtr hd = GetThreadDesktop(GetCurrentThreadId());
        Thread t = new Thread(delegate () { SetThreadDesktop(hd); Until(5, delegate { IntPtr h = FindWindow("#32770", "NumPad"); if (h == IntPtr.Zero) return false; Thread.Sleep(200); PostMessage(h, 0x111, new IntPtr(6), IntPtr.Zero); return true; }); });
        t.IsBackground = true; t.Start();
    }
    [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(int id);
    [DllImport("user32.dll")] static extern bool SetThreadDesktop(IntPtr h);
    [DllImport("kernel32.dll")] static extern int GetCurrentThreadId();

    [STAThread]
    static int Main(string[] a)
    {
        if (a.Length > 0)
        {
            Application.EnableVisualStyles();
            try { Main2(); } catch (Exception e) { fail++; log.AppendLine("FAIL  " + (e.InnerException ?? e)); }
            KeyLayouts.UnloadAll();
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\NumPad_proba", false);
            log.AppendLine("FAILED: " + fail);
            File.WriteAllText(Path.Combine(Application.StartupPath, "log.txt"), log.ToString(), new UTF8Encoding(true));
            Environment.Exit(fail);
        }
        CreateDesktop("NumPadStart", IntPtr.Zero, IntPtr.Zero, 0, 0x1FF, IntPtr.Zero);
        STARTUPINFO si = new STARTUPINFO(); si.cb = Marshal.SizeOf(typeof(STARTUPINFO)); si.desktop = "NumPadStart";
        PROCESS_INFORMATION pi;
        if (!CreateProcess(null, new StringBuilder("\"" + Application.ExecutablePath + "\" run"), IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, null, ref si, out pi)) return 99;
        return WaitForSingleObject(pi.p, 180000) == 0 ? 0 : 98;
    }
}

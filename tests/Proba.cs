// Проба на прозореца върху отделен, скрит работен плот: не пипа мишката и не пише в чужди прозорци.
// Компилира се заедно с програмата (tests\proba.ps1). Аргументи: <папка за снимките>
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static partial class Proba
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct STARTUPINFO { public int cb; public string r, desktop, title; public int x, y, xs, ys, xc, yc, fill, flags; public short show, cb2; public IntPtr r2, i, o, e; }
    [StructLayout(LayoutKind.Sequential)]
    struct PROCESS_INFORMATION { public IntPtr p, t; public int pid, tid; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateDesktop(string n, IntPtr d, IntPtr m, int f, uint access, IntPtr sa);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr d);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool CreateProcess(string app, StringBuilder cmd, IntPtr a, IntPtr b, bool inh, uint fl, IntPtr env, string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr h, uint c);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    struct RECT { public int L, T, R, B; }

    static string outDir;
    static StringBuilder log = new StringBuilder();
    static int fail;
    static NumPadForm f;
    static Settings cfg;
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    static void Check(string name, bool ok) { if (!ok) fail++; log.AppendLine((ok ? "OK    " : "FAIL  ") + name); }
    static object Fld(string n) { return typeof(NumPadForm).GetField(n, BF).GetValue(f); }
    static void Set(string n, object v) { typeof(NumPadForm).GetField(n, BF).SetValue(f, v); }
    static object Call(string n, params object[] a) { return typeof(NumPadForm).GetMethod(n, BF).Invoke(f, a); }
    static void Pump(int ms) { DateTime t = DateTime.Now; do { Application.DoEvents(); Thread.Sleep(5); } while ((DateTime.Now - t).TotalMilliseconds < ms); }

    static void Shot(Control c, string name)
    {
        IntPtr old = SetThreadDpiAwarenessContext(new IntPtr(c is NumPadForm ? -4 : -2));
        RECT r; GetWindowRect(c.Handle, out r);
        using (Bitmap b = new Bitmap(Math.Max(1, r.R - r.L), Math.Max(1, r.B - r.T)))
        {
            using (Graphics g = Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); PrintWindow(c.Handle, dc, 0); g.ReleaseHdc(dc); }
            b.Save(Path.Combine(outDir, name + ".png"), ImageFormat.Png);
        }
        SetThreadDpiAwarenessContext(old);
    }

    static KeyDef Key(ushort vk) { foreach (KeyDef k in ((KeyboardDef)Fld("kb")).Keys) if (k.Vk == vk && k.Kind == KeyKind.Char) return k; return null; }
    static KeyDef Plain(ushort vk) { foreach (KeyDef k in ((KeyboardDef)Fld("kb")).Keys) if (k.Vk == vk && k.Kind == KeyKind.Key) return k; return null; }
    static void Hit(ushort vk, int mods)
    {
        KeyDef k = Key(vk) ?? Plain(vk);
        if (k == null) { Check("key " + vk.ToString("X"), false); return; }
        Set("stickyMods", mods);
        Call("PressKey", k); Call("ReleaseKey", k);
    }
    static string Typed(string lang, params int[] vkAndMods)
    {
        Call("SetLang", lang); Pump(30); Call("ResetWord");
        for (int i = 0; i < vkAndMods.Length; i += 2) Hit((ushort)vkAndMods[i], vkAndMods[i + 1]);
        return (string)Fld("word");
    }

    static void Run()
    {
        Application.EnableVisualStyles();
        SetKeyboardState(new byte[256]);   // включен Caps Lock да не променя пробата
        cfg = new Settings();
        cfg.Langs = new List<string> { "bg", "en", "de", "es", "fr", "cs", "pl", "hu", "tr", "el", "ro" };
        cfg.QwertyLang = "bg"; cfg.Lang = "bg"; cfg.DefaultsVer = 2;
        f = new NumPadForm(false, new EventWaitHandle(false, EventResetMode.AutoReset), cfg, "qwerty");
        f.Show(); Pump(300);
        Check("keyboard is visible, dpi " + Fld("winDpi") + ", per monitor " + Fld("perMonitor") + ", " + f.Bounds, f.Visible && (bool)Fld("perMonitor"));

        Check("bg: 'здр'", Typed("bg", 0x50, 0, 0x4F, 0, 0xBC, 0).Length == 3);
        Call("UpdateSuggestions"); Shot(f, "bg_dark");
        foreach (string t in new[] { "light", "blue", "contrast" }) { f.UiSetTheme(t); Pump(80); Shot(f, "bg_" + t); }
        f.UiSetTheme("dark"); Pump(50);

        string s;
        s = Typed("es", 0xDE, 0, 0x41, 0); Check("es: dead ´ + a = " + s, s == "á");
        s = Typed("es", 0xDE, 0, 0xDE, 0, 0x45, 0); Check("es: ´´e does not hang", Fld("dead") == null);
        s = Typed("fr", 0xDB, 0, 0x45, 0); Check("fr: ^ + e = " + s, s == "ê");
        s = Typed("cs", 0xBB, Mods.Shift, 0x44, 0); Check("cs: ˇ + d = " + s, s == "ď");
        s = Typed("pl", 0x41, Mods.AltGr); Check("pl: AltGr+a = " + s, s == "ą");
        s = Typed("pl", 0x41, Mods.Ctrl | Mods.Alt); Check("pl: Ctrl+Alt+a = " + s, s == "ą");
        s = Typed("hu", 0xE2, 0); Check("hu: key left of Shift = " + s, s == "í");
        s = Typed("el", 0xBA, 0, 0x41, 0); Check("el: ΄ + α = " + s, s == "ά");
        s = Typed("de", 0x48, Mods.Shift, 0x41, 0, 0x55, 0); Check("de: " + s, s == "Hau");
        Call("UpdateSuggestions"); Shot(f, "de_dark");
        string[] w = (string[])Fld("suggWord"); Check("de: suggestions " + string.Join(", ", w), w[0] != null);
        s = Typed("en", 0x44, 0, 0x4F, 0, 0x4E, 0, 0xDE, 0, 0x54, 0); Check("en: " + s, s == "don't");
        s = Typed("es", 0xDE, 0); Check("es: dead key waits", Fld("dead") != null); Shot(f, "es_dead");
        Hit(0x08, 0); Check("Backspace cancels the accent", Fld("dead") == null);
        Call("SetLang", "de"); Set("stickyMods", Mods.AltGr); Call("RefreshKeyFaces"); Call("LayoutKeys"); Shot(f, "de_altgr"); Set("stickyMods", 0);

        for (int i = 0; i < cfg.Langs.Count; i++) Call("NextLang");
        Check("language key goes round and returns", cfg.QwertyLang == "de");
        f.UiSetLangs(new List<string> { "bg", "en" }); Pump(60);
        Check("removed language falls back to " + cfg.QwertyLang, cfg.QwertyLang == "bg");

        // екрани с различен мащаб
        IntPtr old = SetThreadDpiAwarenessContext(new IntPtr(-4));
        Rectangle home = f.Bounds; int dpi0 = (int)Fld("winDpi");
        foreach (Screen sc in Screen.AllScreens) log.AppendLine("      screen " + sc.Bounds + " dpi " + Mon.Dpi(sc.Bounds, 0));
        Rectangle other = Rectangle.Empty; int dpi1 = dpi0;
        foreach (Screen sc in Screen.AllScreens) { int d = Mon.Dpi(sc.Bounds, dpi0); if (d != dpi0) { other = sc.Bounds; dpi1 = d; } }
        if (!other.IsEmpty)
        {
            f.Location = new Point(other.Left + 60, other.Top + 60); Pump(200);
            double k = dpi1 / (double)dpi0;
            Check("moved: dpi " + Fld("winDpi") + ", " + f.Bounds, (int)Fld("winDpi") == dpi1 && Math.Abs(f.Width - home.Width * k) < 12 && Math.Abs(f.Height - home.Height * k) < 12);
            Shot(f, "monitor2");
            Call("RememberBounds"); Rectangle there = f.Bounds;
            Call("SetKeyboard", "numpad", true, false); Pump(80); Shot(f, "monitor2_numpad");
            Call("SetKeyboard", "qwerty", true, false); Pump(80);
            Check("size and place are kept on this screen " + f.Bounds, Math.Abs(f.Left - there.Left) < 4 && Math.Abs(f.Width - there.Width) < 4 && Math.Abs(f.Height - there.Height) < 4);
            // като при нов старт
            NumPadForm f1 = f; f = new NumPadForm(false, new EventWaitHandle(false, EventResetMode.AutoReset), cfg, "qwerty"); f.Show(); Pump(200);
            Check("restart on this screen " + f.Bounds + " dpi " + Fld("winDpi"), Math.Abs(f.Left - there.Left) < 4 && Math.Abs(f.Width - there.Width) < 4 && Math.Abs(f.Height - there.Height) < 4 && (int)Fld("winDpi") == dpi1);
            f.Hide(); f = f1;
            f.Location = home.Location; Pump(200);
            Check("back: " + f.Bounds, (int)Fld("winDpi") == dpi0 && Math.Abs(f.Width - home.Width) < 6 && Math.Abs(f.Height - home.Height) < 6);
        }
        else log.AppendLine("--    only one scale on this computer, moving between screens is not checked");
        Call("KeypadDpiChanged", 192, IntPtr.Zero); f.Size = new Size(home.Width * 2, home.Height * 2); Pump(80); Shot(f, "scale200"); Call("KeypadDpiChanged", dpi0, IntPtr.Zero); f.Bounds = home; Pump(50);
        SetThreadDpiAwarenessContext(old);

        foreach (string id in Keyboards.Order) { f.UiSetKeyboard(id); Pump(60); Shot(f, "kb_" + id); }
        f.UiSetKeyboard("qwerty"); Pump(60);
        f.OpenSettings(); Pump(200);
        Form st = (Form)Fld("settingsForm"); Shot(st, "settings_bg"); Rectangle wa = Mon.PrimaryWork();
        Check("settings " + st.Size + " fit 1366x728", st.Width <= 1366 && st.Height <= 728);
        foreach (Control c in st.Controls) if (c.Right > st.ClientSize.Width || c.Bottom > st.ClientSize.Height) Check("settings: outside " + c.Text, false);
        f.UiSetLanguage("en"); st.Close(); Pump(50); f.OpenSettings(); Pump(200); Shot((Form)Fld("settingsForm"), "settings_en");
        foreach (Control c in ((Form)Fld("settingsForm")).Controls) foreach (Control d in ((Form)Fld("settingsForm")).Controls)
            if (c != d && Rectangle.Intersect(c.Bounds, d.Bounds).Height > 5 && Rectangle.Intersect(c.Bounds, d.Bounds).Width > 0 && !(c is TrackBar) && !(d is TrackBar)) Check("settings: overlap '" + c.Text + "' / '" + d.Text + "'", false);
        ((Form)Fld("settingsForm")).Close();

        // поле за писане
        Form t2 = new Form(); TextBox a = new TextBox(), ro = new TextBox(); Button bt = new Button(); ro.ReadOnly = true; ro.Top = 40; bt.Top = 80;
        t2.Controls.AddRange(new Control[] { a, ro, bt }); t2.StartPosition = FormStartPosition.Manual; t2.Location = new Point(100, 100); t2.Show(); Pump(200);
        Rectangle rr; TextFocus.At(new Point(-9999, -9999), out rr);
        Type ae = (Type)typeof(TextFocus).GetField("ae", BF).GetValue(null);
        MethodInfo wr = typeof(TextFocus).GetMethod("Writable", BF);
        List<bool> res = new List<bool>();
        List<IntPtr> hs = new List<IntPtr> { a.Handle, ro.Handle, bt.Handle };
        List<Point> ps = new List<Point>();
        IntPtr c4 = SetThreadDpiAwarenessContext(new IntPtr(-4));
        foreach (IntPtr h in hs) { RECT r; GetWindowRect(h, out r); ps.Add(new Point((r.L + r.R) / 2, (r.T + r.B) / 2)); }
        SetThreadDpiAwarenessContext(c4);
        hs.Add(a.Handle); ps.Add(new Point(ps[0].X + 2000, ps[0].Y));
        Thread th = new Thread(delegate ()
        {
            SetThreadDpiAwarenessContext(new IntPtr(-4));
            for (int i = 0; i < hs.Count; i++)
            {
                object el = ae.GetMethod("FromHandle").Invoke(null, new object[] { hs[i] });
                res.Add((bool)wr.Invoke(null, new object[] { el, ps[i], null }));
            }
        });
        th.Start(); DateTime t0 = DateTime.Now; while (th.IsAlive && (DateTime.Now - t0).TotalSeconds < 10) Pump(20);
        Check("text field yes, read-only no, button no, click elsewhere no: " + string.Join(",", res), res.Count == 4 && res[0] && !res[1] && !res[2] && !res[3]);
        t2.Close();
        cfg.Save(); Settings back = Settings.Load();
        Check("settings are saved and read: " + string.Join(",", back.Langs) + " " + back.Theme, back.Langs.Count == 2 && back.QwertyLang == cfg.QwertyLang);
        File.WriteAllText(Path.Combine(App.DataDir, "settings.json"), "{\"Layout\":\"qwerty\",\"Lang\":\"bg\",\"QwertyLang\":\"en\",\"TopMost\":true,\"Opacity\":100,\"Predict\":true,\"Learn\":true,\"DefaultsVer\":2}");
        back = Settings.Load();
        Check("settings from 2.5.0: " + string.Join(",", back.Langs) + " " + back.QwertyLang + " " + back.Theme + " rude=" + back.Rude, back.Langs.Count == 2 && back.QwertyLang == "en" && back.Theme == "dark" && !back.Rude && !back.AutoShow);
    }

    [STAThread]
    static int Main(string[] a)
    {
        outDir = a[0];
        if (a.Length > 1)
        {
            bool had = Directory.Exists(App.DataDir);
            try { if (had) throw new Exception("there are user settings on this computer - not touching them: " + App.DataDir); string part = Environment.GetEnvironmentVariable("NUMPAD_PROBA"); if (part == "snimki") Snimki(); else { Run(); if (part != "windows") Layouts(); Windows21(); } }
            catch (Exception e) { fail++; log.AppendLine("FAIL  " + (e.InnerException ?? e)); }
            KeyLayouts.UnloadAll();
            if (!had && Directory.Exists(App.DataDir)) Directory.Delete(App.DataDir, true);   // създадена от тази проба
            log.AppendLine("FAILED: " + fail);
            File.WriteAllText(Path.Combine(outDir, "log.txt"), log.ToString(), new UTF8Encoding(true));
            Environment.Exit(fail);
        }
        IntPtr d = CreateDesktop("NumPadProba", IntPtr.Zero, IntPtr.Zero, 0, 0x1FF, IntPtr.Zero);
        STARTUPINFO si = new STARTUPINFO(); si.cb = Marshal.SizeOf(typeof(STARTUPINFO)); si.desktop = "NumPadProba";
        PROCESS_INFORMATION pi;
        if (!CreateProcess(null, new StringBuilder("\"" + Application.ExecutablePath + "\" \"" + outDir + "\" run"), IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, null, ref si, out pi)) return 99;
        if (WaitForSingleObject(pi.p, 600000) != 0) { TerminateProcess(pi.p, 98); return 98; }
        CloseDesktop(d);
        return 0;
    }
}

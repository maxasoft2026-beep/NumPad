// Подредбите: всеки клавиш на екрана срещу Windows. Част от Proba.cs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static partial class Proba
{
    [DllImport("user32.dll")] static extern int GetKeyboardLayoutList(int n, IntPtr[] l);
    [DllImport("user32.dll")] static extern uint MapVirtualKeyEx(uint c, uint t, IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ToUnicodeEx(uint v, uint s, byte[] k, StringBuilder b, int n, uint f, IntPtr h);
    [DllImport("user32.dll")] static extern bool SetKeyboardState(byte[] k);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadKeyboardLayout(string s, uint f);
    [DllImport("user32.dll")] static extern bool UnloadKeyboardLayout(IntPtr h);

    // куките на tests\kopie.ps1
    public static List<int[]> Sent = new List<int[]>();
    public static IntPtr[] Pretend;
    public static List<IntPtr> Keep = new List<IntPtr>(Now());

    static IntPtr[] Now() { IntPtr[] a = new IntPtr[64]; int n = GetKeyboardLayoutList(64, a); Array.Resize(ref a, n); return a; }
    static string Hex(params IntPtr[] a) { List<string> l = new List<string>(); foreach (IntPtr x in a) l.Add(((long)x & 0xFFFFFFFFL).ToString("X8")); return string.Join(",", l); }

    // какво дава Windows за физическия клавиш (независимо от кода на програмата)
    static string Win(IntPtr h, uint scan, bool shift, bool caps, bool alt)
    {
        byte[] k = new byte[256];
        if (shift) k[0x10] = k[0xA0] = 0x80;
        if (caps) k[0x14] = 1;
        if (alt) k[0x11] = k[0xA2] = k[0x12] = k[0xA5] = 0x80;
        StringBuilder b = new StringBuilder(8);
        int n = ToUnicodeEx(MapVirtualKeyEx(scan, 3, h), scan, k, b, 8, 4, h);
        if (n < 0) n = 1;
        string s = n <= 0 ? "" : b.ToString(0, Math.Min(n, b.Length));
        return s.Length == 1 && char.IsControl(s[0]) ? "" : s;
    }

    // клавишите за знаци по мястото им на екрана -> физическият клавиш на същото място на истинска клавиатура
    static readonly uint[][] Rows = {
        new uint[] { 0x29, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 },
        new uint[] { 0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x19, 0x1A, 0x1B, 0x2B },
        new uint[] { 0x1E, 0x1F, 0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28 },
        new uint[] { 0x56, 0x2C, 0x2D, 0x2E, 0x2F, 0x30, 0x31, 0x32, 0x33, 0x34, 0x35 } };

    static int Compare(IntPtr h, out bool iso, out string bad)
    {
        int n = 0; bad = ""; iso = false;
        for (int row = 0; row < 4; row++)
        {
            List<KeyDef> ks = new List<KeyDef>();
            foreach (KeyDef k in ((KeyboardDef)Fld("kb")).Keys) if (k.Kind == KeyKind.Char && (int)k.Y == row) ks.Add(k);
            ks.Sort((x, y) => x.X.CompareTo(y.X));
            int skip = row == 3 && ks.Count == 10 ? 1 : 0;
            if (row == 3) iso = skip == 0;
            if (ks.Count + skip != Rows[row].Length) { bad += " row" + row + "=" + ks.Count; continue; }
            for (int m = 0; m < 8; m++)
            {
                bool shift = (m & 1) != 0, caps = (m & 2) != 0, alt = (m & 4) != 0;
                byte[] st = new byte[256]; if (caps) st[0x14] = 1; SetKeyboardState(st);
                int mods = (shift ? Mods.Shift : 0) | (alt ? Mods.AltGr : 0);
                for (int i = 0; i < ks.Count; i++)
                {
                    Set("dead", null); Set("stickyMods", mods);
                    if (i == 0) Call("RefreshKeyFaces");
                    uint sc = Rows[row][i + skip]; string w = Win(h, sc, shift, caps, alt), t = ks[i].Btn.Text;
                    n++;
                    if (w != t) bad += " " + sc.ToString("X") + "/" + m + ":" + t + "<>" + w;
                    // и написаното: точно знакът от клавиша (Unicode), освен чакащите ударения
                    if (w == "") continue;
                    Sent.Clear(); Call("Fire", ks[i]);
                    bool waits = Fld("dead") != null;
                    string typed = ""; foreach (int[] e in Sent) if (e[2] == 4) typed += (char)e[1];
                    if (!waits && typed != w) bad += " typed " + sc.ToString("X") + "/" + m + ":" + typed + "<>" + w;
                    if (waits) { Set("dead", null); Call("RefreshKeyFaces"); }
                }
            }
        }
        SetKeyboardState(new byte[256]); Set("stickyMods", 0); Call("RefreshKeyFaces");
        return n;
    }

    static IntPtr Hkl(string lang) { return KeyLayouts.For(lang); }
    static void Pick(string lang, string klid) { f.UiSetKeyLayout(lang, klid); Pump(30); }
    static void Full(string name, string lang)
    {
        Call("SetLang", lang); Pump(20);
        bool iso; string bad; IntPtr h = Hkl(lang); int n = Compare(h, out iso, out bad);
        bool want = Win(h, 0x56, false, false, false) != "" || Win(h, 0x56, true, false, false) != "";
        Check(name + " " + Hex(h) + ": " + n + " keys, left of Shift " + (iso ? Win(h, 0x56, false, false, false) : "no") + bad, bad == "" && iso == want && n > 0);
    }

    static void Layouts()
    {
        IntPtr[] before = new List<IntPtr>(Keep).ToArray();
        log.AppendLine("--    layouts; installed: " + Hex(before));
        List<string> all = new List<string>(); foreach (LangDef d in Langs.All) all.Add(d.Id);
        cfg = new Settings(); cfg.Langs = all; cfg.QwertyLang = "bg"; cfg.Lang = "bg"; cfg.DefaultsVer = 2;
        KeyLayouts.UnloadAll();
        f.Hide(); f = new NumPadForm(false, new EventWaitHandle(false, EventResetMode.AutoReset), cfg, "qwerty"); f.Show(); Pump(200);

        // както в Windows - всички езици
        foreach (string id in all) { Full("windows " + id, id); if (id != "bg") KeyLayouts.Forget(id); }
        // всеки избор
        foreach (string id in all)
            foreach (string klid in LayoutChoice.For(id))
            {
                Pick(id, klid); IntPtr h = Hkl(id);
                Check("choice " + id + " " + klid + " is the real one, same language and script", (string)typeof(KeyLayouts).GetMethod("Klid", BF).Invoke(null, new object[] { h }) == klid
                    && (Convert.ToInt32(klid.Substring(4), 16) & 0x3FF) == (Langs.Get(id).LangIds[0] & 0x3FF) && (bool)typeof(KeyLayouts).GetMethod("Fits", BF).Invoke(null, new object[] { Langs.Get(id), h }));
                Full("choice " + id + " " + LayoutChoice.Name(klid), id);
                Pick(id, null); KeyLayouts.Forget(id);
            }

        // английската подредба не мести клавишите на другите езици (в 2.6.0 ги местеше при британска и Дворак)
        foreach (string klid in new[] { "00000809", "00010409", "00060409" }) { Pick("en", klid); Hkl("en"); Full("bg with English " + klid, "bg"); }
        Pick("en", null);

        // снимки
        Call("SetLang", "bg");
        foreach (string[] x in new[] { new[] { "00030402", "bds" }, new[] { "00020402", "fonetichna" }, new[] { "00040402", "traditsionna" } })
        { Pick("bg", x[0]); Shot(f, "podredba_" + x[1]); Set("stickyMods", Mods.Shift); Call("RefreshKeyFaces"); Shot(f, "podredba_" + x[1] + "_shift"); Set("stickyMods", 0); Call("RefreshKeyFaces"); }

        // изборът се помни
        Settings back = Settings.Load(); string v;
        Check("choice is saved", back.KeyLayoutFor.TryGetValue("bg", out v) && v == "00040402");
        f.OpenSettings(); Pump(200); Form st = (Form)Fld("settingsForm"); Shot(st, "podredba_nastroyki_bg");
        List<ComboBox> cb = new List<ComboBox>(); foreach (Control c in st.Controls) if (c is ComboBox && c.Left > st.ClientSize.Width / 2) cb.Add((ComboBox)c);
        cb.Sort((x, y) => x.Top.CompareTo(y.Top));
        Check("settings: language " + cb[0].Text + ", layout " + cb[1].Text, cb.Count == 2 && cb[0].Text == "Български" && cb[1].SelectedIndex == 3);
        List<string> items = new List<string>(); foreach (object o in cb[1].Items) items.Add(o.ToString());
        log.AppendLine("      " + string.Join(" | ", items));
        cb[1].SelectedIndex = 2; Pump(60);
        Check("settings: the choice changes the keyboard at once, first letter " + Key(0x51).Btn.Text, Key(0x51).Btn.Text == "ч");
        cb[1].SelectedIndex = 0; Pump(60); Check("settings: back to Windows", cfg.KeyLayoutFor.Count == 0);
        st.Close(); Pump(50);

        // две български подредби, в двата реда; без българска
        IntPtr bds = LoadKeyboardLayout("00030402", 0x80), trad = LoadKeyboardLayout("00040402", 0x80), us = LoadKeyboardLayout("00000409", 0x80);
        List<IntPtr> mine = new List<IntPtr>(); foreach (IntPtr h in new[] { bds, trad, us }) if (!Keep.Contains(h)) mine.Add(h);
        object[][] cases = {
            new object[] { "BDS first", new[] { bds, trad, us }, bds, "00030402" },
            new object[] { "traditional first", new[] { trad, bds, us }, trad, "00040402" },
            new object[] { "no Bulgarian", new[] { us }, bds, "00030402" },
        };
        foreach (object[] c in cases)
        {
            Pretend = (IntPtr[])c[1]; cfg.KeyLayoutFor.Clear(); KeyLayouts.Forget("bg"); KeyLayouts.Forget("en");
            Check(c[0] + ": Windows layout shown in settings " + KeyLayouts.WindowsKlid("bg"), KeyLayouts.WindowsKlid("bg") == (string)c[3]);
            Check(c[0] + ": used " + Hex(Hkl("bg")), Hkl("bg") == (IntPtr)c[2]);
            Pick("bg", "00040402"); Check(c[0] + ": choice wins", Hkl("bg") == trad); Full(c[0] + ", chosen traditional", "bg");
            Pick("bg", "00030402"); Check(c[0] + ": choice wins", Hkl("bg") == bds); Full(c[0] + ", chosen BDS", "bg");
            Pick("bg", null); Full(c[0] + ", as in Windows", "bg");
        }
        Pretend = null;
        KeyLayouts.UnloadAll(); foreach (IntPtr h in mine) UnloadKeyboardLayout(h);

        // стари и повредени настройки
        string file = Path.Combine(App.DataDir, "settings.json");
        string old = "{'Layout':'qwerty','Lang':'en','TopMost':false,'Opacity':80,'QwertyLang':'en','TipShown':true,'Layouts':{'qwerty':{'X':20,'Y':30,'W':900,'H':300}},'Custom':[],'Predict':false,'Learn':false,'Langs':['bg','en','de'],'Rude':true,'AutoShow':true,'Theme':'blue','ShowCustom':false,'DefaultsVer':2".Replace('\'', '"');
        File.WriteAllText(file, old + "}"); back = Settings.Load();
        Check("settings from 2.6.0 are kept", back.Lang == "en" && !back.TopMost && back.Opacity == 80 && back.QwertyLang == "en" && back.TipShown && back.Layouts.Count == 1 && !back.Predict && !back.Learn
            && string.Join(",", back.Langs) == "bg,en,de" && back.Rude && back.AutoShow && back.Theme == "blue" && !back.ShowCustom && back.KeyLayoutFor.Count == 0);
        File.WriteAllText(file, old + ",'KeyLayoutFor':{'bg':'00020402','de':'xx','zz':'00030402','en':null}}".Replace('\'', '"')); back = Settings.Load();
        Check("unknown layouts are ignored, the rest is kept", back.KeyLayoutFor.Count == 1 && back.KeyLayoutFor["bg"] == "00020402" && back.Theme == "blue");
        Check("the Windows layouts and their order are the same: " + Hex(Now()), Hex(Now()) == Hex(before));
    }
}

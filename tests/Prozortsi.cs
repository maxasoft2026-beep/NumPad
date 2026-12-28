// Менютата на 21 езика: липсващи текстове, отрязани и застъпени надписи при мащаб 100 % и 150 %. Част от Proba.cs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static partial class Proba
{
    static string Marks(string s) { List<string> l = new List<string>(); foreach (Match m in Regex.Matches(s, @"\{\d\}")) l.Add(m.Value); l.Sort(); return string.Join("", l); }

    static void AllControls(Control c, List<Control> r) { foreach (Control x in c.Controls) { r.Add(x); AllControls(x, r); } }

    // всеки видим надпис се събира в своето място; връща какво не е наред
    static List<string> Cut(Form w, float s)
    {
        List<string> bad = new List<string>();
        List<Control> all = new List<Control>(); AllControls(w, all);
        foreach (Control c in all)
        {
            if (!c.Visible && !(c is KeyCaptureBox)) continue;
            string t = c.Text ?? "";
            if (c.Right > w.ClientSize.Width || c.Bottom > w.ClientSize.Height || c.Left < 0) bad.Add("outside: " + c.GetType().Name + " '" + t + "'");
            Size m = TextRenderer.MeasureText(t, c.Font);
            if (c is Button && m.Width + 6 * s > c.Width) bad.Add("button '" + t + "' " + m.Width + " > " + c.Width);
            Label l = c as Label;
            if (l != null && !l.AutoSize && t.Length > 0)
            {
                int h = l is LinkLabel ? (int)Math.Ceiling(l.CreateGraphics().MeasureString(t, l.Font, l.Width).Height) : TextRenderer.MeasureText(t, l.Font, new Size(l.Width - 6, 9999), TextFormatFlags.WordBreak).Height;
                if (h > l.Height + 1) bad.Add("label '" + t + "' height " + h + " > " + l.Height);
            }
            ComboBox b = c as ComboBox;
            if (b != null) foreach (object i in b.Items) { int iw = TextRenderer.MeasureText(i.ToString(), b.Font).Width; if (iw + 17 * s > b.Width) { bad.Add("list '" + i + "' " + iw + " > " + b.Width); } }
            CheckedListBox cl = c as CheckedListBox;
            if (cl != null) foreach (object i in cl.Items) if (TextRenderer.MeasureText(i.ToString(), cl.Font).Width + 40 * s > cl.Width) bad.Add("list '" + i + "'");
            foreach (Control d in w.Controls)
            {
                if (d == c || !d.Visible || !c.Visible || c.Parent != w || c is TrackBar || d is TrackBar) continue;
                Rectangle o = Rectangle.Intersect(c.Bounds, d.Bounds);
                if (o.Width > 1 && o.Height > 4 * s && string.CompareOrdinal(t, d.Text) <= 0) bad.Add("overlap '" + t + "' / '" + d.Text + "' " + o);
            }
        }
        return bad;
    }

    static void Window(Form w, float s, string name, string code)
    {
        w.StartPosition = FormStartPosition.Manual; w.Location = new Point(0, 0);
        w.Show(); Pump(30);
        List<string> bad = Cut(w, s);
        foreach (string b in bad) Check(code + " " + name + " " + s + ": " + b, false);
        if (w.Width > 1366 * s || w.Height > 728 * s) Check(code + " " + name + " " + s + " is too big: " + w.Size, false);
        Shot(w, "21_" + code + "_" + name + "_" + (int)(s * 100));
        w.Close(); w.Dispose();
    }

    static void Windows21()
    {
        Check("21 languages, each with a name", UiLangs.Codes.Length == 21 && UiLangs.Names.Length == 21 && Array.IndexOf(UiLangs.Codes, "uk") < 0);
        string[][] win = { new[] { "bg-BG", "bg" }, new[] { "de-AT", "de" }, new[] { "pt-BR", "pt-BR" }, new[] { "pt-PT", "pt" }, new[] { "zh-CN", "zh-CN" }, new[] { "zh-Hans", "zh-CN" }, new[] { "zh-SG", "zh-CN" },
                           new[] { "zh-TW", "en" }, new[] { "zh-Hant-HK", "en" }, new[] { "uk-UA", "en" }, new[] { "da-DK", "en" }, new[] { "ja-JP", "ja" }, new[] { "", "en" } };
        foreach (string[] x in win) Check("Windows " + x[0] + " -> " + UiLangs.From(x[0]), UiLangs.From(x[0]) == x[1]);

        List<string> keys = new List<string>(L.Keys);
        foreach (string code in UiLangs.Codes)
        {
            if (code == "bg" || code == "en") continue;
            Dictionary<string, string> t = UiLangs.Texts(code);
            List<string> bad = new List<string>();
            foreach (string k in keys)
            {
                string v;
                if (!t.TryGetValue(k, out v) || v.Trim().Length == 0) { bad.Add("missing " + k); continue; }
                L.Lang = "en"; string en = L.T(k); L.Lang = "bg"; string bg = L.T(k);
                if (Marks(v) != Marks(en) || Marks(bg) != Marks(en)) bad.Add("places " + k);
                if (v.Split('\n').Length != en.Split('\n').Length && k != "unKeepAsk") bad.Add("lines " + k + " " + v.Split('\n').Length + "/" + en.Split('\n').Length);
                if (en.EndsWith(":") != (v.TrimEnd().EndsWith(":") || v.EndsWith("："))) bad.Add("colon " + k);
                if (k == "cFilter" && v.Split('|').Length != 4) bad.Add("filter");
            }
            foreach (string k in t.Keys) if (!keys.Contains(k)) bad.Add("unused " + k);
            Check(code + ": " + t.Count + " texts " + string.Join("; ", bad), bad.Count == 0);
        }

        List<string> all = new List<string>(); foreach (LangDef d in Langs.All) all.Add(d.Id);
        cfg.Langs = all; cfg.QwertyLang = "bg"; cfg.TipShown = true; cfg.NormalizeCustom();
        float was = (float)Fld("sysScale");
        IntPtr old = SetThreadDpiAwarenessContext(new IntPtr(-2));
        foreach (string code in UiLangs.Codes)
        {
            cfg.Lang = code; L.Lang = code;
            foreach (float s in new[] { 1f, 1.5f })
            {
                Window(new SettingsForm(f, s), s, "settings", code);
                Window(new CustomForm(f, s), s, "buttons", code);
                Window(new HelpForm(s), s, "help", code);
                Window(new InstallForm(false, s), s, "install", code);
                Window(new InstallForm(true, s), s, "update", code);
                Set("sysScale", s); Call("ShowPanel"); Pump(30);
                Form p = (Form)Fld("panel");
                if (p != null) { foreach (string b in Cut(p, s)) Check(code + " panel " + s + ": " + b, false); Shot(p, "21_" + code + "_panel_" + (int)(s * 100)); p.Close(); Pump(10); }
                else Check(code + " panel opens", false);
                Set("sysScale", was);
            }
            // надписите по клавишите се смаляват сами; да останат четливи
            float min = 99; string which = "";
            foreach (string id in Keyboards.Order)
            {
                Call("SetKeyboard", id, true, false); Pump(60); Call("RefreshKeyFaces"); Call("LayoutKeys");
                foreach (KeyDef k in ((KeyboardDef)Fld("kb")).Keys)
                    if (k.Btn != null && k.Label != null && k.Label.StartsWith("k.") && k.Btn.Font.SizeInPoints < min) { min = k.Btn.Font.SizeInPoints; which = id + " '" + k.Btn.Text.Replace("\n", " ") + "'"; }
                if (id == "media") Shot(f, "21_" + code + "_kb_media");
            }
            Check(code + ": smallest word on a key " + min + " pt, " + which, min >= 5.5f);
            ContextMenuStrip m = new ContextMenuStrip(); Call("FillMenu", m);
            Check(code + ": tray menu " + m.Items.Count, m.Items.Count >= 9);
        }
        SetThreadDpiAwarenessContext(old);

        // смяна на езика от списъка в прозореца за инсталиране и в настройките
        L.Lang = "de"; InstallForm q = new InstallForm(true, 1f); q.Show(); Pump(50);
        foreach (Control c in q.Controls) if (c is ComboBox) { ((ComboBox)c).SelectedIndex = Array.IndexOf(UiLangs.Codes, "ja"); break; }
        Pump(100);
        bool jaBtn = false; foreach (Control c in q.Controls) if (c is Button && c.Text == "更新") jaBtn = true;
        Check("installer: the list changes the language at once", L.Lang == "ja" && q.LanguageChanged && jaBtn); q.Close();
        f.UiSetLanguage("sv"); Pump(50);
        Check("the chosen language is saved", Settings.Load().Lang == "sv" && L.T("exit") == "Avsluta");
        f.UiSetLanguage("xx"); Check("unknown language -> English", cfg.Lang == "en");

        // молба за излизане от инсталатора
        bool closed = false; f.FormClosed += delegate { closed = true; };
        using (EventWaitHandle h = new EventWaitHandle(false, EventResetMode.AutoReset, App.QuitEvent))
        {
            f.WatchQuit(h);
            Check("installer can ask to quit", Installer.AskToQuit());
            for (int i = 0; i < 100 && !closed; i++) Pump(30);
        }
        Check("the program exits by itself when asked", closed);
        Check("only our own copies are stopped", Installer.IsOurCopy(@"C:\Users\x\AppData\Local\Programs\MaxaSoft\NumPad\NumPad.exe") && Installer.IsOurCopy(App.InstalledExe) && !Installer.IsOurCopy(@"C:\Tools\NumPad.exe") && !Installer.IsOurCopy(null));
    }
}

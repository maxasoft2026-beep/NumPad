// Снимките за сайта: NUMPAD_PROBA=snimki, част от Proba.cs. Измислени данни, без нищо от компютъра. После tests\snimki.py ги подрежда.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static partial class Proba
{
    // само вътрешността на прозореца
    static void Client(Control c, string name)
    {
        IntPtr old = SetThreadDpiAwarenessContext(new IntPtr(c is NumPadForm ? -4 : -2));
        using (Bitmap b = new Bitmap(c.ClientSize.Width, c.ClientSize.Height))
        {
            using (Graphics g = Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); PrintWindow(c.Handle, dc, 1); g.ReleaseHdc(dc); }
            b.Save(Path.Combine(outDir, name + ".png"), ImageFormat.Png);
        }
        SetThreadDpiAwarenessContext(old);
    }

    static void Board(string id, string theme, string lang, string shot)
    {
        f.UiSetTheme(theme); Call("SetLang", lang); Pump(60);
        cfg.Layouts.Clear(); Call("SetKeyboard", id, false, true); Pump(150);
        // уголемена (размерът се избира от потребителя), за да се чете на снимката
        Call("KeypadDpiChanged", 192, IntPtr.Zero); Pump(50);
        double k = Math.Min(1300.0 / f.ClientSize.Width, 780.0 / f.ClientSize.Height);
        f.Location = new Point(50, 50); f.ClientSize = new Size((int)(f.ClientSize.Width * k), (int)(f.ClientSize.Height * k)); Pump(100);
        Call("ResetWord"); Call("RefreshKeyFaces"); Call("LayoutKeys"); Pump(60);
        if (shot != null) Client(f, shot);
    }

    static void Snimki()
    {
        Application.EnableVisualStyles();
        SetKeyboardState(new byte[256]);
        cfg = new Settings(); cfg.DefaultsVer = 2; cfg.TipShown = true; cfg.Lang = "en"; cfg.QwertyLang = "en";
        cfg.Langs = new List<string> { "en", "de", "fr", "es", "bg" };
        cfg.NormalizeCustom();
        string[][] mine = { new[] { "E-mail", "text", "name@example.com" }, new[] { "Regards", "text", "Best regards," }, new[] { "Address", "text", "12 Example Street" }, new[] { "Thanks!", "text", "" } };
        for (int i = 0; i < mine.Length; i++) cfg.Custom[i] = new CustomButton { Active = true, Label = mine[i][0], Type = "text", Text = mine[i][2] };
        cfg.Custom[4] = new CustomButton { Active = true, Label = "Copy", Type = "key", Vk = 0x43, Mods = 2 };
        cfg.Custom[5] = new CustomButton { Active = true, Label = "Paste", Type = "key", Vk = 0x56, Mods = 2 };
        cfg.ShowCustom = false;
        f = new NumPadForm(false, new EventWaitHandle(false, EventResetMode.AutoReset), cfg, "qwerty");
        f.Show(); Pump(300);

        Board("qwerty", "dark", "en", null);
        Hit(0x4B, 0); Hit(0x45, 0); Hit(0x59, 0); Call("UpdateSuggestions"); Pump(80); Client(f, "01-standard");   // "key"
        Board("numpad", "dark", "en", "02-numeric");
        Board("account", "light", "en", "03-accounting");
        Board("excel", "dark", "en", "04-spreadsheets");
        Board("qwerty", "light", "de", null); Hit(0x47, 0); Hit(0x55, 0); Call("UpdateSuggestions"); Pump(80); Client(f, "05-german");   // "gu"
        f.UiSetKeyLayout("bg", "00020402"); Pump(60);
        Board("qwerty", "blue", "bg", "06-phonetic"); f.UiSetKeyLayout("bg", null); Pump(60);
        Board("fn", "contrast", "en", "07-function");
        Board("media", "dark", "en", "08-media");
        cfg.ShowCustom = true; Board("numpad", "blue", "en", "09-buttons");

        f.UiSetTheme("dark"); cfg.Layout = "qwerty"; Call("SetKeyboard", "qwerty", false, true); Pump(100);
        if (!App.RunKey.Contains("proba")) throw new Exception("not the test copy");
        App.SetAutoStart(true);
        IntPtr old = SetThreadDpiAwarenessContext(new IntPtr(-2));
        foreach (Form w in new Form[] { new CustomForm(f, 2f), new SettingsForm(f, 2f), new InstallForm(false, 2f) })
        {
            w.StartPosition = FormStartPosition.Manual; w.Location = new Point(0, 0); w.Show(); Pump(200);
            Client(w, w is CustomForm ? "10-edit-buttons" : w is SettingsForm ? "11-settings" : "12-install");
            w.Dispose();
        }
        SetThreadDpiAwarenessContext(old);
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\NumPad_proba", false);
        Check("12 pictures", Directory.GetFiles(outDir, "??-*.png").Length == 12);
    }
}

// NumPad 2.7.0 - езиците на менютата (21), прозорецът за инсталиране и помощта.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

// Езиците на менютата (отделно от езиците на клавиатурата). Български и английски са в L (NumPad.cs), останалите - в texts.txt.
static class UiLangs
{
    public static readonly string[] Codes = { "bg", "en", "de", "fr", "es", "it", "pt", "pt-BR", "nl", "pl", "cs", "hu", "ro", "ru", "el", "tr", "sv", "ja", "ko", "zh-CN", "id" };
    public static readonly string[] Names = { "Български", "English", "Deutsch", "Français", "Español", "Italiano", "Português", "Português (Brasil)", "Nederlands", "Polski", "Čeština", "Magyar", "Română", "Русский", "Ελληνικά", "Türkçe", "Svenska", "日本語", "한국어", "简体中文", "Bahasa Indonesia" };

    public static bool Known(string code) { return Array.IndexOf(Codes, code) >= 0; }

    // езикът на Windows (напр. "de-AT", "pt-BR", "zh-Hans-CN") -> код от списъка; ако го няма - английски
    public static string From(string culture)
    {
        string c = (culture ?? "").ToLowerInvariant();
        if (c == "pt-br") return "pt-BR";
        if (c.StartsWith("zh")) return c == "zh" || c.Contains("hans") || (!c.Contains("hant") && (c.EndsWith("-cn") || c.EndsWith("-sg"))) ? "zh-CN" : "en";
        int dash = c.IndexOf('-');
        if (dash > 0) c = c.Substring(0, dash);
        return Known(c) ? c : "en";
    }

    public static ComboBox Combo(string now, Action<string> changed)
    {
        ComboBox b = new ComboBox();
        b.DropDownStyle = ComboBoxStyle.DropDownList;
        b.MaxDropDownItems = Codes.Length;
        b.Items.AddRange(Names);
        b.SelectedIndex = Math.Max(0, Array.IndexOf(Codes, now));
        b.SelectedIndexChanged += delegate { changed(Codes[b.SelectedIndex]); };
        return b;
    }

    static readonly Dictionary<string, Dictionary<string, string>> loaded = new Dictionary<string, Dictionary<string, string>>();

    // текстовете за един език; празно, ако ги няма
    public static Dictionary<string, string> Texts(string code)
    {
        Dictionary<string, string> d;
        lock (loaded)
        {
            if (loaded.TryGetValue(code, out d)) return d;
            d = new Dictionary<string, string>();
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("texts.txt"))
                using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                {
                    bool mine = false;
                    string line;
                    while ((line = r.ReadLine()) != null)
                    {
                        if (line.StartsWith("[")) { if (mine) break; mine = line == "[" + code + "]"; continue; }
                        int eq = line.IndexOf('=');
                        if (mine && eq > 0 && line[0] != '#') d[line.Substring(0, eq)] = line.Substring(eq + 1).Replace("\\n", "\n");
                    }
                }
            }
            catch { }
            loaded[code] = d;
            return d;
        }
    }
}

// Общи части на малките прозорци: всичко е в реални пиксели (логическите се умножават по мащаба)
static class Ui
{
    public const string Site = "https://maxasoft.app";

    public static float ScreenScale()
    {
        try { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f; }
        catch { return 1f; }
    }

    // логото на MaxaSoft (не се променя и не се преоцветява)
    public static Image Logo(int px)
    {
        Bitmap b = new Bitmap(px, px);
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MaxaSoft.png"))
        using (Image i = Image.FromStream(s))
        using (Graphics g = Graphics.FromImage(b))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(i, 0, 0, px, px);
        }
        return b;
    }

    // логото и „MaxaSoft · maxasoft.app“; връща десния край
    public static int Brand(Form f, int x, int y, int px, float scale, Color link)
    {
        PictureBox p = new PictureBox();
        p.Image = Logo(px);
        p.SizeMode = PictureBoxSizeMode.Zoom;
        p.Bounds = new Rectangle(x, y, px, px);
        f.Controls.Add(p);
        LinkLabel l = new LinkLabel();
        l.Text = "MaxaSoft  ·  maxasoft.app";
        l.Font = App.UiFont(9f, scale);
        l.LinkArea = new LinkArea(l.Text.IndexOf("maxasoft.app", StringComparison.Ordinal), 12);
        if (link != Color.Empty) { l.LinkColor = link; l.ActiveLinkColor = Color.White; }
        l.AutoSize = true;
        l.LinkClicked += delegate { App.OpenUrl(Site); };
        f.Controls.Add(l);
        l.Location = new Point(x + px + (int)(7 * scale), y + (px - l.PreferredHeight) / 2);
        return l.Left + l.PreferredWidth;
    }

    public static int TextWidth(string s, Font f) { return TextRenderer.MeasureText(s, f).Width; }

    public static int TextHeight(string s, Font f, int width)
    { return TextRenderer.MeasureText(s, f, new Size(width, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height; }

    public static Label Wrapped(Form f, string text, Font font, int x, int y, int width)
    {
        Label l = new Label();
        l.Text = text;
        l.Font = font;
        l.UseMnemonic = false;
        l.AutoSize = false;
        l.Bounds = new Rectangle(x, y, width, TextHeight(text, font, width - 6) + 2);
        f.Controls.Add(l);
        return l;
    }

    public static void Setup(Form f, string title, float scale)
    {
        f.Text = title;
        f.Icon = App.LoadIcon(new Size(32, 32));
        f.FormBorderStyle = FormBorderStyle.FixedDialog;
        f.MaximizeBox = false;
        f.MinimizeBox = false;
        f.TopMost = true;
        f.StartPosition = FormStartPosition.CenterScreen;
        f.AutoScaleMode = AutoScaleMode.None;
        f.Font = App.UiFont(9f, scale);
    }
}

// ======================= Инсталиране: език и избор =======================
class InstallForm : Form
{
    readonly float S;
    readonly bool update;
    public DialogResult Choice = DialogResult.Cancel;   // Yes = инсталирай, No = само стартирай
    public bool LanguageChanged;

    int P(int v) { return (int)Math.Round(v * S); }

    public InstallForm(bool isUpdate, float scale)
    {
        update = isUpdate;
        S = scale;
        Ui.Setup(this, "NumPad " + App.Version, S);
        Build();
    }

    void Build()
    {
        SuspendLayout();
        Controls.Clear();
        int m = P(18), y = m;
        string[] texts = { L.T(update ? "inUpdate" : "inInstall"), L.T("inRun"), L.T("inCancel") };
        int[] w = new int[3];
        int row = 2 * P(8);
        for (int i = 0; i < 3; i++) { w[i] = Math.Max(P(96), Ui.TextWidth(texts[i], Font) + P(26)); row += w[i]; }
        int W = Math.Max(P(430), row + 2 * m), x = m + P(64);

        PictureBox icon = new PictureBox();
        icon.Image = App.LoadIconImage(P(48));
        icon.SizeMode = PictureBoxSizeMode.Zoom;
        icon.Bounds = new Rectangle(m, y, P(48), P(48));
        Controls.Add(icon);
        Label title = Ui.Wrapped(this, string.Format(L.T(update ? "inAskUp" : "inAsk"), App.Version), App.UiFont(12f, S, FontStyle.Bold), x, y, W - x - m);
        Label help = Ui.Wrapped(this, L.T("inHelp"), Font, x, title.Bottom + P(8), W - x - m);
        y = Math.Max(icon.Bottom, help.Bottom) + P(18);

        Label ll = new Label();
        ll.Text = L.T("inLang");
        ll.AutoSize = true;
        ll.Location = new Point(x, y + P(4));
        Controls.Add(ll);
        ComboBox lang = UiLangs.Combo(L.Lang, delegate (string code)
        {
            L.Lang = code;
            LanguageChanged = true;
            BeginInvoke((MethodInvoker)Build);
        });
        int cx = x + Math.Max(P(80), ll.PreferredWidth + P(8));
        lang.Bounds = new Rectangle(cx, y, Math.Min(P(190), W - m - cx), P(24));
        Controls.Add(lang);
        y += P(46);

        int bx = W - m - row;
        for (int i = 0; i < 3; i++)
        {
            Button b = new Button();
            b.Text = texts[i];
            b.Bounds = new Rectangle(bx, y, w[i], P(30));
            bx += w[i] + P(8);
            DialogResult r = i == 0 ? DialogResult.Yes : i == 1 ? DialogResult.No : DialogResult.Cancel;
            b.Click += delegate { Choice = r; Close(); };
            Controls.Add(b);
            if (i == 0) { AcceptButton = b; ActiveControl = b; }
            if (i == 2) CancelButton = b;
        }
        y += P(30) + P(16);
        Ui.Brand(this, m, y, P(24), S, Color.Empty);
        y += P(24) + P(12);
        ClientSize = new Size(W, y);
        ResumeLayout();
    }
}

// ======================= Помощ =======================
class HelpForm : Form
{
    public HelpForm(float scale)
    {
        float S = scale <= 0 ? 1f : scale;
        Func<int, int> P = delegate (int v) { return (int)Math.Round(v * S); };
        Ui.Setup(this, "NumPad – " + L.T("help"), S);
        int m = P(18), y = m, W = P(520);

        PictureBox icon = new PictureBox();
        icon.Image = App.LoadIconImage(P(40));
        icon.SizeMode = PictureBoxSizeMode.Zoom;
        icon.Bounds = new Rectangle(m, y, P(40), P(40));
        Controls.Add(icon);
        int x = icon.Right + P(12);
        Label title = Ui.Wrapped(this, "NumPad " + App.Version, App.UiFont(12f, S, FontStyle.Bold), x, y - P(2), W - x - m);
        Label desc = Ui.Wrapped(this, L.T("kbDesc"), Font, x, title.Bottom, W - x - m);
        y = Math.Max(icon.Bottom, desc.Bottom) + P(12);

        // всяка точка е отделен надпис, за да се чете лесно
        foreach (string line in L.T("help.text").Split('\n'))
            y = Ui.Wrapped(this, line, Font, m, y, W - 2 * m).Bottom + P(5);
        y += P(12);

        Ui.Brand(this, m, y, P(28), S, Color.Empty);
        Button close = new Button();
        close.Text = L.T("setClose");
        int w = Math.Max(P(96), Ui.TextWidth(close.Text, Font) + P(24));
        close.Bounds = new Rectangle(W - m - w, y, w, P(28));
        close.Click += delegate { Close(); };
        Controls.Add(close);
        CancelButton = close;
        ActiveControl = close;
        ClientSize = new Size(W, y + P(28) + P(14));
    }
}

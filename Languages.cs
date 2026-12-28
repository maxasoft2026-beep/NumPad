// NumPad 2.7.0 - езиците на стандартната клавиатура, речниците (words.pak), темите, екраните и текстовото поле на фокус
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

class LangDef
{
    public string Id, Badge, Bg, En, Native, Klid;
    public int[] LangIds;     // езиците в Windows, чиято инсталирана подредба върши работа (първият е основният)
    public bool AnyRegion;    // става и подредба за друга държава (напр. немска за Австрия)
    public char Script;       // L латиница, C кирилица, G гръцки
}

static class Langs
{
    static LangDef D(string id, string badge, string bg, string en, string native, string klid, bool any, char script, params int[] ids)
    {
        LangDef d = new LangDef();
        d.Id = id; d.Badge = badge; d.Bg = bg; d.En = en; d.Native = native; d.Klid = klid;
        d.AnyRegion = any; d.Script = script; d.LangIds = ids;
        return d;
    }

    public static readonly LangDef[] All = {
        D("bg", "БГ", "Български", "Bulgarian", "Български", "00030402", false, 'C', 0x0402),
        D("en", "EN", "Английски", "English", "English", "00000409", true, 'L', 0x0409),
        D("sq", "SQ", "Албански", "Albanian", "Shqip", "0000041C", false, 'L', 0x041C),
        D("bs", "BS", "Босненски", "Bosnian", "Bosanski", "0000041A", false, 'L', 0x141A),
        D("hr", "HR", "Хърватски", "Croatian", "Hrvatski", "0000041A", false, 'L', 0x041A),
        D("cs", "CS", "Чешки", "Czech", "Čeština", "00000405", false, 'L', 0x0405),
        D("da", "DA", "Датски", "Danish", "Dansk", "00000406", false, 'L', 0x0406),
        D("nl", "NL", "Нидерландски", "Dutch", "Nederlands", "00020409", true, 'L', 0x0413),
        D("et", "ET", "Естонски", "Estonian", "Eesti", "00000425", false, 'L', 0x0425),
        D("fi", "FI", "Фински", "Finnish", "Suomi", "0000040B", false, 'L', 0x040B),
        D("fr", "FR", "Френски", "French", "Français", "0000040C", true, 'L', 0x040C),
        D("de", "DE", "Немски", "German", "Deutsch", "00000407", true, 'L', 0x0407),
        D("el", "ΕΛ", "Гръцки", "Greek", "Ελληνικά", "00000408", false, 'G', 0x0408),
        D("hu", "HU", "Унгарски", "Hungarian", "Magyar", "0000040E", false, 'L', 0x040E),
        D("is", "IS", "Исландски", "Icelandic", "Íslenska", "0000040F", false, 'L', 0x040F),
        D("it", "IT", "Италиански", "Italian", "Italiano", "00000410", true, 'L', 0x0410),
        D("lv", "LV", "Латвийски", "Latvian", "Latviešu", "00020426", false, 'L', 0x0426),
        D("lt", "LT", "Литовски", "Lithuanian", "Lietuvių", "00010427", false, 'L', 0x0427),
        D("mk", "МК", "Македонски", "Macedonian", "Македонски", "0001042F", false, 'C', 0x042F),
        D("no", "NO", "Норвежки", "Norwegian", "Norsk", "00000414", true, 'L', 0x0414, 0x0814),
        D("pl", "PL", "Полски", "Polish", "Polski", "00000415", false, 'L', 0x0415),
        D("pt", "PT", "Португалски", "Portuguese", "Português", "00000816", false, 'L', 0x0816),
        D("pt_br", "BR", "Португалски (Бразилия)", "Portuguese (Brazil)", "Português (Brasil)", "00000416", false, 'L', 0x0416),
        D("ro", "RO", "Румънски", "Romanian", "Română", "00010418", false, 'L', 0x0418),
        D("ru", "РУ", "Руски", "Russian", "Русский", "00000419", false, 'C', 0x0419),
        D("sr", "СР", "Сръбски (кирилица)", "Serbian (Cyrillic)", "Српски", "00000C1A", false, 'C', 0x281A, 0x0C1A),
        D("sr_latn", "SR", "Сръбски (латиница)", "Serbian (Latin)", "Srpski", "0000081A", false, 'L', 0x241A, 0x081A),
        D("sk", "SK", "Словашки", "Slovak", "Slovenčina", "0000041B", false, 'L', 0x041B),
        D("sl", "SL", "Словенски", "Slovenian", "Slovenščina", "00000424", false, 'L', 0x0424),
        D("es", "ES", "Испански", "Spanish", "Español", "0000040A", true, 'L', 0x0C0A, 0x040A),
        D("sv", "SV", "Шведски", "Swedish", "Svenska", "0000041D", true, 'L', 0x041D),
        D("tr", "TR", "Турски", "Turkish", "Türkçe", "0000041F", false, 'L', 0x041F),
    };

    public static LangDef Find(string id)
    {
        foreach (LangDef d in All) if (d.Id == id) return d;
        return null;
    }

    // името на езика на клавиатурата: на български, на английски или на самия език
    public static string Name(LangDef d) { return L.Lang == "bg" ? d.Bg : L.Lang == "en" ? d.En : d.Native; }

    public static LangDef Get(string id) { return Find(id) ?? Find("en"); }

    // само познати езици, без повторения; винаги поне един
    public static List<string> Clean(List<string> list)
    {
        List<string> r = new List<string>();
        if (list != null) foreach (string id in list) if (Find(id) != null && !r.Contains(id)) r.Add(id);
        if (r.Count == 0) r.Add("en");
        return r;
    }

    // при първо пускане: езиците, които потребителят вече има в Windows, и английски
    public static List<string> Defaults()
    {
        List<string> r = new List<string>();
        foreach (int id in KeyLayouts.InstalledLangs())
            foreach (LangDef d in All)
                if (Array.IndexOf(d.LangIds, id) >= 0 && !r.Contains(d.Id)) r.Add(d.Id);
        if (App.DefaultLang == "bg" && !r.Contains("bg")) r.Insert(0, "bg");
        if (!r.Contains("en")) r.Add("en");
        return r;
    }

    // малки/главни букви по правилата на езика (турското ı/I и i/İ)
    static readonly System.Globalization.CultureInfo tr = MakeTr();
    static System.Globalization.CultureInfo MakeTr()
    {
        try { return System.Globalization.CultureInfo.GetCultureInfo("tr-TR"); }
        catch { return System.Globalization.CultureInfo.InvariantCulture; }
    }
    static System.Globalization.CultureInfo Culture(string lang)
    { return lang == "tr" ? tr : System.Globalization.CultureInfo.InvariantCulture; }

    public static string Lower(string lang, string s)
    {
        s = s.Replace('’', '\'').ToLower(Culture(lang));
        // старата румънска подредба дава ş/ţ (със седила), речникът е с правилните ș/ț (със запетая)
        if (lang == "ro") s = s.Replace('ş', 'ș').Replace('ţ', 'ț');
        return s;
    }
    public static string Upper(string lang, string s) { return s.ToUpper(Culture(lang)); }
}

// Подредбите на Windows, които се предлагат в настройките - само за езици с повече от една за същия език и писменост.
// Знаците винаги идват от Windows; тук са само номерът (KLID) и разбираемото име.
static class LayoutChoice
{
    static readonly string[][] All = {
        // език   номер       име: [дума] се превежда (L, "kn.дума"), [left:X] = "X за лява ръка"
        new[] { "bg", "00030402", "[bds] (У Е И Ш Щ)" },
        new[] { "bg", "00020402", "[phon] (Ч Ш Е Р Т)" },
        new[] { "bg", "00040402", "[trad] (Я В Е Р Т)" },
        new[] { "en", "00000409", "[us]" },
        new[] { "en", "00020409", "[us] – [intl]" },
        new[] { "en", "00000809", "[uk]" },
        new[] { "en", "00010409", "Dvorak" },
        new[] { "en", "00030409", "[left:Dvorak]" },
        new[] { "en", "00040409", "[right:Dvorak]" },
        new[] { "en", "00060409", "Colemak" },
        new[] { "cs", "00000405", "[std] (QWERTZ)" },
        new[] { "cs", "00010405", "QWERTY" },
        new[] { "cs", "00020405", "[prog]" },
        new[] { "fr", "0000040C", "AZERTY – [legacy]" },
        new[] { "fr", "0001040C", "AZERTY – [std]" },
        new[] { "fr", "0002040C", "BÉPO" },
        new[] { "fr", "0000080C", "[be]" },
        new[] { "fr", "0000100C", "[ch]" },
        new[] { "de", "00000407", "[std] (QWERTZ)" },
        new[] { "de", "00010407", "IBM" },
        new[] { "de", "00020407", "[ext] (E1)" },
        new[] { "de", "00030407", "[ext] (E2)" },
        new[] { "de", "00000807", "[ch]" },
        new[] { "el", "00000408", "[std]" },
        new[] { "el", "00010408", "220" },
        new[] { "el", "00020408", "319" },
        new[] { "el", "00060408", "[poly]" },
        new[] { "hu", "0000040E", "[std]" },
        new[] { "hu", "0001040E", "101" },
        new[] { "it", "00000410", "[std]" },
        new[] { "it", "00010410", "142" },
        new[] { "lv", "00020426", "[std]" },
        new[] { "lv", "00010426", "QWERTY" },
        new[] { "lv", "00000426", "ŪGJRMV" },
        new[] { "lt", "00010427", "[common]" },
        new[] { "lt", "00020427", "[std] (ĄŽERTY)" },
        new[] { "lt", "00000427", "IBM" },
        new[] { "mk", "0001042F", "[std]" },
        new[] { "mk", "0000042F", "[legacy]" },
        new[] { "pl", "00000415", "[prog] (QWERTY)" },
        new[] { "pl", "00010415", "214 (QWERTZ)" },
        new[] { "pt_br", "00000416", "ABNT" },
        new[] { "pt_br", "00010416", "ABNT2" },
        new[] { "ro", "00010418", "[std]" },
        new[] { "ro", "00020418", "[prog]" },
        new[] { "ro", "00000418", "[legacy]" },
        new[] { "ru", "00000419", "[std] (Й Ц У К Е Н)" },
        new[] { "ru", "00010419", "[type]" },
        new[] { "sk", "0000041B", "[std] (QWERTZ)" },
        new[] { "sk", "0001041B", "QWERTY" },
        new[] { "es", "0000040A", "[es]" },
        new[] { "es", "0001040A", "[es] – [var]" },
        new[] { "es", "0000080A", "[la]" },
        new[] { "tr", "0000041F", "Q (Q W E R T Y)" },
        new[] { "tr", "0001041F", "F (F G Ğ I O D)" },
    };

    public static bool Known(string lang, string klid)
    {
        foreach (string[] a in All) if (a[0] == lang && a[1] == klid) return true;
        return false;
    }

    // номерата за езика, които ги има в този Windows; празно, ако няма от какво да се избира
    public static List<string> For(string lang)
    {
        List<string> r = new List<string>();
        foreach (string[] a in All) if (a[0] == lang && KeyLayouts.Exists(a[1])) r.Add(a[1]);
        if (r.Count < 2) r.Clear();
        return r;
    }

    public static string Name(string klid)
    {
        foreach (string[] a in All) if (a[1] == klid) return Text(a[2]);
        if (klid == "00000402") return L.T("kn.type");
        return KeyLayouts.WindowsName(klid);
    }

    public static IEnumerable<string> AllNames() { foreach (string[] a in All) yield return Text(a[2]); }

    static string Text(string spec)
    {
        return System.Text.RegularExpressions.Regex.Replace(spec, @"\[(\w+)(?::(\w+))?\]",
            delegate (System.Text.RegularExpressions.Match m) { return string.Format(L.T("kn." + m.Groups[1].Value), m.Groups[2].Value); });
    }

    // само познати езици и подредби (файлът може да е от друга версия)
    public static Dictionary<string, string> Clean(Dictionary<string, string> d)
    {
        Dictionary<string, string> r = new Dictionary<string, string>();
        if (d != null) foreach (KeyValuePair<string, string> x in d) if (Known(x.Key, x.Value)) r[x.Key] = x.Value;
        return r;
    }
}

// Речниците са в един ресурс words.pak: "NUMPAD-WORDS-PAK", дължина на списъка (4 байта), списък "език:начало:дължина;...", gzip данни.
// В NumPad-Setup.exe няма втори екземпляр - чете ги от вградения в него NumPad.exe.
static class WordsPak
{
    static byte[] data;
    static int start = -1;
    static Dictionary<string, int[]> index;

    static byte[] Resource(string name)
    {
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        {
            if (s == null) return null;
            byte[] b = new byte[s.Length];
            int n = 0, r;
            while (n < b.Length && (r = s.Read(b, n, b.Length - n)) > 0) n += r;
            return b;
        }
    }

    static void Open()
    {
        if (index != null) return;
        index = new Dictionary<string, int[]>();
        byte[] b = Resource("words.pak") ?? Resource("NumPad.app.exe");
        if (b == null) return;
        byte[] magic = Encoding.ASCII.GetBytes("NUMPAD-WORDS-PAK");
        for (int i = 0; i + magic.Length + 4 < b.Length; i++)
        {
            int j = 0;
            while (j < magic.Length && b[i + j] == magic[j]) j++;
            if (j < magic.Length) continue;
            int len = BitConverter.ToInt32(b, i + magic.Length);
            if (len <= 0 || len > 4096) continue;
            string list = Encoding.ASCII.GetString(b, i + magic.Length + 4, len);
            foreach (string e in list.Split(';'))
            {
                string[] p = e.Split(':');
                if (p.Length == 3) index[p[0]] = new[] { int.Parse(p[1]), int.Parse(p[2]) };
            }
            start = i + magic.Length + 4 + len;
            data = b;
            return;
        }
    }

    public static Stream Get(string lang)
    {
        Open();
        int[] e;
        if (data == null || !index.TryGetValue(lang, out e)) return null;
        return new System.IO.Compression.GZipStream(new MemoryStream(data, start + e[0], e[1], false), System.IO.Compression.CompressionMode.Decompress);
    }
}

// ======================= Теми =======================
class Theme
{
    public Color Back, Bar, Title, Key, KeyAlt, Custom, Suggest, Enter, EnterFore, Accent, AccentFore, Fore, Hover;
    public bool Dark, Border;

    public static readonly string[] Ids = { "dark", "light", "blue", "contrast", "system" };

    static Color C(int rgb) { return Color.FromArgb(255, Color.FromArgb(rgb)); }

    static Theme Make(bool dark, int back, int bar, int title, int key, int alt, int custom, int sugg, int fore, int hover)
    {
        Theme t = new Theme();
        t.Dark = dark;
        t.Back = C(back); t.Bar = C(bar); t.Title = C(title); t.Key = C(key); t.KeyAlt = C(alt); t.Custom = C(custom);
        t.Suggest = C(sugg); t.Fore = C(fore); t.Hover = C(hover);
        t.Enter = C(0x0066CC); t.EnterFore = Color.White;
        t.Accent = C(0x0078D7); t.AccentFore = Color.White;
        return t;
    }

    static bool WindowsIsLight()
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                return k != null && Convert.ToInt32(k.GetValue("AppsUseLightTheme", 1)) != 0;
        }
        catch { return false; }
    }

    public static Theme Get(string id)
    {
        if (id == "system") id = WindowsIsLight() ? "light" : "dark";
        switch (id)
        {
            case "light":
                return Make(false, 0xDDE1E6, 0xCDD3DA, 0xF4F6F8, 0xFFFFFF, 0xC3CAD3, 0xD3E4F5, 0xF4F6F8, 0x1B1F24, 0xB4BDC8);
            case "blue":
                return Make(true, 0x0F2136, 0x0A1828, 0x1F3F63, 0x24486F, 0x183453, 0x2E5F54, 0x1A3757, 0xF2F7FC, 0x33608F);
            case "contrast":
                Theme t = Make(true, 0x000000, 0x000000, 0x000000, 0x000000, 0x000000, 0x000000, 0x000000, 0xFFFFFF, 0x3A3A3A);
                t.Border = true;
                t.Enter = t.Accent = C(0xFFFF00);
                t.EnterFore = t.AccentFore = Color.Black;
                return t;
            default:
                return Make(true, 0x202020, 0x181818, 0x3A3A3A, 0x3E3E3E, 0x303030, 0x283A4C, 0x2C2C2C, 0xFFFFFF, 0x464646);
        }
    }

    // по-светъл (или при светъл цвят - по-тъмен) вариант за посочен и за натиснат клавиш
    public static Color Shade(Color c, float by)
    {
        bool lightKey = c.GetBrightness() > 0.55f;
        int to = lightKey ? 0 : 255;
        float k = lightKey ? by * 0.7f : by;
        return Color.FromArgb((int)(c.R + (to - c.R) * k), (int)(c.G + (to - c.G) * k), (int)(c.B + (to - c.B) * k));
    }
}

// ======================= Екрани =======================
// Работна площ и мащаб на екран в координатите на нишката (класът Screen пази стари стойности от друг мащаб).
static class Mon
{
    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)]
    struct INFO { public int Size; public RECT Monitor, Work; public uint Flags; }
    [DllImport("user32.dll")]
    static extern IntPtr MonitorFromRect(ref RECT r, uint flags);
    [DllImport("user32.dll")]
    static extern bool GetMonitorInfo(IntPtr m, ref INFO i);
    [DllImport("shcore.dll")]
    static extern int GetDpiForMonitor(IntPtr m, int type, out uint x, out uint y);

    static IntPtr At(Rectangle r, uint flags)
    {
        RECT q; q.L = r.Left; q.T = r.Top; q.R = r.Right; q.B = r.Bottom;
        return MonitorFromRect(ref q, flags);
    }

    static Rectangle WorkOf(IntPtr m)
    {
        INFO i = new INFO(); i.Size = Marshal.SizeOf(typeof(INFO));
        if (m == IntPtr.Zero || !GetMonitorInfo(m, ref i)) return System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
        return Rectangle.FromLTRB(i.Work.L, i.Work.T, i.Work.R, i.Work.B);
    }

    public static bool OnAny(Rectangle r) { return At(r, 0) != IntPtr.Zero; }
    public static Rectangle Work(Rectangle r) { return WorkOf(At(r, 2 /* най-близкият */)); }
    public static Rectangle PrimaryWork() { return Work(new Rectangle(0, 0, 1, 1)); }
    public static int Dpi(Rectangle r, int fallback)
    {
        try { uint x, y; return GetDpiForMonitor(At(r, 2), 0, out x, out y) == 0 && x >= 48 ? (int)x : fallback; }
        catch { return fallback; }   // Windows 7
    }
}

// ======================= Поле за писане на фокус (автоматично показване) =======================
static class TextFocus
{
    static Type ae;
    static bool tried;

    static object Prop(object o, string name) { return o.GetType().GetProperty(name).GetValue(o, null); }

    // има ли на точката поле, в което може да се пише; връща и мястото му. Вика се от отделна нишка.
    public static bool At(Point p, out Rectangle where)
    {
        where = Rectangle.Empty;
        try
        {
            if (!tried)
            {
                tried = true;
                Assembly a = Assembly.Load("UIAutomationClient, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35");
                ae = a.GetType("System.Windows.Automation.AutomationElement");
            }
            if (ae == null) return false;
            return Writable(ae.GetProperty("FocusedElement").GetValue(null, null), p, out where);
        }
        catch { return false; }
    }

    // отделно от фокуса, за да се проверява и в тестовете
    static bool Writable(object el, Point p, out Rectangle where)
    {
        where = Rectangle.Empty;
        try
        {
            if (el == null) return false;
            object cur = Prop(el, "Current");
            if (!(bool)Prop(cur, "IsEnabled")) return false;
            string type = (string)Prop(Prop(cur, "ControlType"), "ProgrammaticName");
            if (type != "ControlType.Edit" && type != "ControlType.Document") return false;
            object box = Prop(cur, "BoundingRectangle");
            if (!(bool)Prop(box, "IsEmpty"))
            {
                Rectangle r = new Rectangle((int)(double)Prop(box, "X"), (int)(double)Prop(box, "Y"), (int)(double)Prop(box, "Width"), (int)(double)Prop(box, "Height"));
                if (!r.Contains(p)) return false;    // щракнато е бутон, а фокусът е останал в полето
                where = r;
            }
            Type vp = ae.Assembly.GetType("System.Windows.Automation.ValuePattern");
            object pattern = vp.GetField("Pattern").GetValue(null);
            object[] args = { pattern, null };
            bool has = (bool)ae.GetMethod("TryGetCurrentPattern").Invoke(el, args);
            if (has) return !(bool)Prop(Prop(args[1], "Current"), "IsReadOnly");   // уеб страница = документ само за четене
            return true;
        }
        catch { return false; }
    }
}

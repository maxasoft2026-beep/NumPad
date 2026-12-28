// NumPad 2.7.0 - виртуална клавиатура за Windows: цифри + Enter и още 8 вида клавиатури.
// - предвиждане на текст при стандартната клавиатура (32 речника - Languages.cs): лента с 3 предложения, учи се от писането
// - до 8 бутона по избор (надпис + клавиш/комбинация или текст); показват се само активните
// - бутоните по избор се скриват/показват с една отметка в Настройки (2.4.0)
// NumPad-Setup.exe съдържа NumPad.exe и го инсталира в Program Files\MaxaSoft\NumPad (от 2.5.0; тихо обновяване - Update.cs)
// - винаги отгоре (по избор) и НЕ взима фокуса (натисканията отиват в активната програма чрез SendInput)
// - Shift/Ctrl/Alt/Win са залепващи; задържан бутон = автоматично повторение
// - при затваряне (X) се скрива в трея
// - ляв клик върху иконата в трея -> показва/скрива клавиатурата (2.5.0)
// - десен клик върху иконата в трея -> меню (Покажи/Скрий, Настройки, Табло, Изход)
// - настройките са в %APPDATA%\NumPad\settings.json; всеки вид клавиатура помни свой размер и позиция
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

// данни за файла (Свойства > Подробности); версията да се сменя заедно с App.Version
[assembly: AssemblyTitle("NumPad")]
[assembly: AssemblyDescription("NumPad - виртуална клавиатура за Windows")]
[assembly: AssemblyCompany("MaxaSoft")]
[assembly: AssemblyProduct("NumPad")]
[assembly: AssemblyCopyright("© 2026 MaxaSoft")]
[assembly: AssemblyVersion("2.7.0.0")]
[assembly: AssemblyFileVersion("2.7.0.0")]
[assembly: AssemblyInformationalVersion("2.7.0")]

static class App
{
    public const string Version = "2.7.0";
    public const int CustomCount = 8;      // бутони по избор
    public const int CustomLabelMax = 15;   // знаци в надписа им

    // версията на инсталирания файл (различна от работещата, когато обновяването го е сменило)
    public static string DiskVersion()
    {
        try
        {
            if (!File.Exists(InstalledExe)) return null;
            // не FileVersionInfo: за сменен файл Windows връща версията на стария, който още е зареден под това име
            return AssemblyName.GetAssemblyName(InstalledExe).Version.ToString(3);
        }
        catch { return null; }
    }

    // език на интерфейса по подразбиране - според езика на Windows
    public static string DefaultLang
    {
        get
        {
            try { return UiLangs.From(System.Globalization.CultureInfo.CurrentUICulture.Name); }
            catch { return "en"; }
        }
    }
    public const string Publisher = "MaxaSoft";
    public const string DonateUrl = "https://paypal.me/ozdravkov";
    public static readonly int[] DonateAmounts = { 2, 5, 10, 20 };

    public const string SettingsKey = @"Software\NumPad";   // стари версии (до 2.1.2) - само за миграция
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    // бележката на Windows дали стартирането е изключено от Диспечера на задачите / Настройки > Приложения > Стартиране
    public const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\NumPad";
    public const string RunValue = "NumPad";
    public const string InstanceMutex = "NumPad_ozdravkov_single_instance";
    public const string QuitEvent = "NumPad_ozdravkov_quit";   // инсталаторът моли работещата програма да излезе

    // от 2.5.0: Program Files - условие на Windows, за да пише и в програми с администраторски права (uiAccess)
    public static string InstallDir
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"MaxaSoft\NumPad"); }
    }
    // от 2.1.3 до 2.4.2 се инсталираше тук, само за един потребител
    public static string UserInstallDir
    {
        get
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                @"Programs\MaxaSoft\NumPad");
        }
    }
    public static string UserInstalledExe { get { return Path.Combine(UserInstallDir, "NumPad.exe"); } }
    public static string InstalledExe { get { return Path.Combine(InstallDir, "NumPad.exe"); } }

    // до версия 2.1 включително се инсталираше тук
    public static string OldInstallDir
    {
        get
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                @"Programs\NumPad");
        }
    }
    public static string OldInstalledExe { get { return Path.Combine(OldInstallDir, "NumPad.exe"); } }
    public static string ShortcutPath
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "NumPad.lnk"); }
    }
    public static string DesktopShortcutPath
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "NumPad.lnk"); }
    }
    public static string DataDir
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NumPad"); }
    }

    public static Icon LoadIcon(Size size)
    {
        try
        {
            Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("NumPad.ico");
            if (s != null) return new Icon(s, size);
        }
        catch { }
        return SystemIcons.Application;
    }

    // картинка на иконата в нужния размер: кадрите в NumPad.ico са PNG, а Icon.ToBitmap() ги чете грешно
    public static Image LoadIconImage(int px)
    {
        try
        {
            byte[] b;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("NumPad.ico"))
            using (MemoryStream ms = new MemoryStream()) { s.CopyTo(ms); b = ms.ToArray(); }
            int n = BitConverter.ToUInt16(b, 4), best = -1, bestW = 0;
            for (int i = 0; i < n; i++)
            {
                int w = b[6 + 16 * i] == 0 ? 256 : b[6 + 16 * i];
                bool better = best < 0 || (bestW < px ? w > bestW : (w >= px && w < bestW));
                if (better) { best = i; bestW = w; }
            }
            int len = (int)BitConverter.ToUInt32(b, 6 + 16 * best + 8);
            int off = (int)BitConverter.ToUInt32(b, 6 + 16 * best + 12);
            return new Bitmap(new MemoryStream(b, off, len));
        }
        catch { return LoadIcon(new Size(32, 32)).ToBitmap(); }
    }

    public static void OpenUrl(string url)
    {
        try { Process.Start(url); }
        catch (Exception ex) { MessageBox.Show(L.T("browserFail") + "\n" + ex.Message, "NumPad"); }
    }

    // шрифт за прозорците с настройки: размерът е директно в пиксели (вече умножен по мащаба),
    // за да не се превръща веднъж с реалния DPI, а друг път със 100% (дребен текст при 250%)
    public static Font UiFont(float pt, float scale, FontStyle style = FontStyle.Regular)
    {
        return new Font("Segoe UI", pt * 96f / 72f * scale, style, GraphicsUnit.Pixel);
    }

    public static string DonateLink(int amount) { return DonateUrl + "/" + amount + "EUR"; }

    static bool HasRunValue()
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                return k != null && k.GetValue(RunValue) != null;
        }
        catch { return false; }
    }

    // изключена ли е от Windows (първият байт е нечетен), въпреки че я има в списъка за стартиране
    static bool DisabledByWindows()
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(ApprovedKey))
            {
                byte[] b = k == null ? null : k.GetValue(RunValue) as byte[];
                return b != null && b.Length > 0 && (b[0] & 1) == 1;
            }
        }
        catch { return false; }
    }

    public static bool IsAutoStart() { return HasRunValue() && !DisabledByWindows(); }

    public static void SetAutoStart(bool on) { SetAutoStart(on, Application.ExecutablePath); }

    public static void SetAutoStart(bool on, string exe)
    {
        if (on) ForgetApproved();   // включена от нас - важи и ако е била изключена от Windows
        WriteRun(on, exe);
    }

    static void WriteRun(bool on, string exe)
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on) k.SetValue(RunValue, "\"" + exe + "\" --tray");
                else k.DeleteValue(RunValue, false);
            }
        }
        catch { }
    }

    public static void ForgetApproved()
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(ApprovedKey, true))
                if (k != null) k.DeleteValue(RunValue, false);
        }
        catch { }
    }

    // след инсталиране. Нова инсталация: включено. Обновяване: версиите преди 2.5.0 го включват веднъж,
    // после важи изборът на потребителя (изключено от него или от Windows остава изключено).
    public static void AutoStartAfterInstall(bool fresh, Settings s)
    {
        if (fresh) SetAutoStart(true, InstalledExe);
        else if (s.DefaultsVer < 2 || HasRunValue()) WriteRun(true, InstalledExe);   // и новото място на файла
        if (s.DefaultsVer < 2) { s.DefaultsVer = 2; s.Save(); }
    }
}

// ======================= Език на интерфейса =======================
static class L
{
    public static string Lang = "bg";

    static readonly Dictionary<string, string[]> S = new Dictionary<string, string[]>
    {
        // ключ             български                                   английски
        { "show",         new[] { "Покажи клавиатурата",              "Show keyboard" } },
        { "hide",         new[] { "Скрий клавиатурата",               "Hide keyboard" } },
        { "settings",     new[] { "Настройки...",                     "Settings..." } },
        { "layoutMenu",   new[] { "Вид клавиатура",                   "Keyboard type" } },
        { "autostart",    new[] { "Стартирай с Windows",              "Start with Windows" } },
        { "panel",        new[] { "Табло...",                         "Panel..." } },
        { "support",      new[] { "Подкрепи NumPad",                  "Support NumPad" } },
        { "donateN",      new[] { "Дари {0} €",                  "Donate {0} €" } },
        { "otherSum",     new[] { "Друга сума...",                    "Other amount..." } },
        { "exit",         new[] { "Изход",                            "Exit" } },
        { "exitApp",      new[] { "Изход от NumPad",                  "Exit NumPad" } },
        { "freeText",     new[] { "Безплатна е. Почерпи кафе чрез PayPal.", "It's free. Buy me a coffee via PayPal." } },
        { "otherLink",    new[] { "Друга сума  →  paypal.me/ozdravkov", "Other amount  →  paypal.me/ozdravkov" } },
        { "tipTitle",     new[] { "NumPad е в трея",                  "NumPad is in the tray" } },
        { "tipText",      new[] { "Ляв клик върху иконата до часовника показва клавиатурата. Десен бутон - меню и настройки.",
                                  "Left-click the icon near the clock to show the keyboard. Right-click for the menu and settings." } },
        { "browserFail",  new[] { "Не успях да отворя браузъра:",     "Could not open the browser:" } },
        { "setTitle",     new[] { "Настройки на NumPad",              "NumPad settings" } },
        { "setLayout",    new[] { "Вид клавиатура:",                  "Keyboard type:" } },
        { "setSize",      new[] { "Размер:",                          "Size:" } },
        { "setOpacity",   new[] { "Прозрачност (видимост):",          "Opacity:" } },
        { "setTop",       new[] { "Винаги отгоре",                    "Always on top" } },
        { "setLang",      new[] { "Език на интерфейса:",              "Interface language:" } },
        { "setReset",     new[] { "Възстанови по подразбиране",       "Restore defaults" } },
        { "setPredict",   new[] { "Предвиждане на текст (Стандартна клавиатура)", "Text prediction (Standard keyboard)" } },
        { "setLearn",     new[] { "Учи думите, които пиша",           "Learn the words I type" } },
        { "setForget",    new[] { "Изтрий научените думи",            "Delete learned words" } },
        { "setForgetAsk", new[] { "Да изтрия ли всички думи, научени от писането ти?", "Delete all words learned from your typing?" } },
        { "setForgetDone",new[] { "Научените думи са изтрити.",       "The learned words have been deleted." } },
        { "setDictSrc",   new[] { "Речници: {0} (субтитри, {1}); за български и {2} ({3})",
                                  "Dictionaries: {0} (subtitles, {1}); Bulgarian also {2} ({3})" } },
        { "setLangs",     new[] { "Езици на клавиатурата:",           "Keyboard languages:" } },
        { "setKeyLayout", new[] { "Подредба на клавишите за:",         "Key layout for:" } },
        { "klWindows",    new[] { "Както в Windows",                  "Same as Windows" } },
        { "setRude",      new[] { "Предлагай и ругатни",              "Suggest swear words too" } },
        { "setAutoShow",  new[] { "Показвай се при щракване в поле за писане", "Show when I click a text field" } },
        { "setTheme",     new[] { "Цветове:",                         "Colours:" } },
        { "th.dark",      new[] { "Тъмни",                            "Dark" } },
        { "th.light",     new[] { "Светли",                           "Light" } },
        { "th.blue",      new[] { "Сини",                             "Blue" } },
        { "th.contrast",  new[] { "Висок контраст",                   "High contrast" } },
        { "th.system",    new[] { "Като Windows",                     "Same as Windows" } },
        { "langTip",      new[] { "Смени езика; десен бутон - избор на езици", "Change language; right-click to choose languages" } },
        { "langMore",     new[] { "Избери езици...",                  "Choose languages..." } },
        { "setClose",     new[] { "Затвори",                          "Close" } },
        { "setResetAsk",  new[] { "Да върна ли всички настройки, размери и позиции по подразбиране?",
                                  "Reset all settings, sizes and positions to their defaults?" } },
        { "settingsTip",  new[] { "Настройки",                        "Settings" } },
        { "realTip",      new[] { "Истински клавиши - за отдалечен достъп (включи, ако буквите не стигат до другия компютър)",
                                  "Real keys - for remote desktop (turn on if letters do not reach the other computer)" } },
        { "upCheck",      new[] { "Провери за обновление",            "Check for updates" } },
        { "upLooking",    new[] { "Проверявам...",                    "Checking..." } },
        { "upLatest",     new[] { "Имаш последната версия",           "You have the latest version" } },
        { "upFound",      new[] { "{0}: ще се инсталира, щом скриеш клавиатурата", "{0}: installs once you hide the keyboard" } },
        { "upManual",     new[] { "Има версия {0} на maxasoft.app",   "Version {0} is on maxasoft.app" } },
        { "upFail",       new[] { "Няма връзка с maxasoft.app",       "Cannot reach maxasoft.app" } },
        { "inAsk",        new[] { "Да инсталирам ли NumPad {0}?",     "Install NumPad {0}?" } },
        { "inAskUp",      new[] { "Да обновя ли NumPad до версия {0}?", "Update NumPad to version {0}?" } },
        { "inHelp",       new[] { "Windows ще поиска разрешение (само този път).",
                                  "Windows will ask for permission (only this time)." } },
        { "inDone",       new[] { "NumPad {0} е инсталиран.\n\nСтартира с Windows като икона до часовника (изключва се от Настройки). Ляв клик върху иконата показва клавиатурата.\n\nНовите версии се инсталират сами.",
                                  "NumPad {0} is installed.\n\nIt starts with Windows as an icon near the clock (you can turn this off in Settings). Left-click the icon to show the keyboard.\n\nNew versions install themselves." } },
        { "inFail",       new[] { "Инсталирането не успя.",           "The installation failed." } },
        { "unAsk",        new[] { "Да деинсталирам ли NumPad?",       "Uninstall NumPad?" } },
        { "unDone",       new[] { "NumPad е деинсталиран.",           "NumPad has been uninstalled." } },
        { "layoutTip",    new[] { "Смени вида клавиатура",            "Change keyboard type" } },
        // бутони по избор
        { "customMenu",   new[] { "Настрой бутоните...",              "Customize buttons..." } },
        { "setShowCustom",new[] { "Покажи бутоните по избор",         "Show custom buttons" } },
        { "cTitle",       new[] { "Бутони по избор",                  "Custom buttons" } },
        { "cIntro",       new[] { "До 8 бутона по избор. На клавиатурата се показват само активните.",
                                  "Up to 8 custom buttons. Only the active ones appear on the keyboard." } },
        { "cActive",      new[] { "Активен",                          "Active" } },
        { "cLabel",       new[] { "Надпис",                           "Label" } },
        { "cType",        new[] { "Тип",                              "Type" } },
        { "cAction",      new[] { "Текст (или клавиш)",               "Text (or key)" } },
        { "cKey",         new[] { "Клавиш",                           "Key" } },
        { "cText",        new[] { "Текст",                            "Text" } },
        { "cSave",        new[] { "Запази",                           "Save" } },
        { "cClear",       new[] { "Изчисти",                          "Clear" } },
        { "cPress",       new[] { "щракни и натисни клавиш",          "click, then press a key" } },
        { "cTextCue",     new[] { "празно = изпраща надписа", "empty = sends the label" } },
        { "cPick",        new[] { "Избери клавиш от списък",          "Pick a key from a list" } },
        { "cNeedBoth",    new[] { "За да е активен, въведи надпис и действие.", "To activate it, enter a label and an action." } },
        { "cNeedLabel",   new[] { "За да е активен, въведи надпис.",  "To activate it, enter a label." } },
        { "cNeedKey",     new[] { "За да е активен, избери клавиш.",  "To activate it, choose a key." } },
        { "cNeedText",    new[] { "За да е активен, въведи текст.",   "To activate it, enter the text." } },
        { "cHint",        new[] { "Текст: бутонът изпраща надписа си. Ако искаш друго (по-дълго, напр. имейл), напиши го в широкото поле.\n" +
                                  "Клавиш: смени „Тип“ на „Клавиш“, щракни в полето и натисни клавиша (напр. Ctrl+C) или избери от ▾.",
                                  "Text: the button sends its label. For something else (longer, e.g. an e-mail) type it in the wide field.\n" +
                                  "Key: switch \"Type\" to \"Key\", click the field and press the key (e.g. Ctrl+C) or pick from ▾." } },
        { "pkKeys",       new[] { "Клавиши",                          "Keys" } },
        { "pkNum",        new[] { "Цифров блок",                      "Numeric keypad" } },
        { "pkCombo",      new[] { "Комбинации",                       "Shortcuts" } },
        { "cExport",      new[] { "Запази във файл...",               "Save to file..." } },
        { "cImport",      new[] { "Зареди от файл...",                "Load from file..." } },
        { "cExportTip",   new[] { "Запазва бутоните по избор във файл - за резервно копие или за друг компютър.",
                                  "Saves the custom buttons to a file - as a backup or for another computer." } },
        { "cImportTip",   new[] { "Зарежда бутони по избор от файл, запазен с „Запази във файл“.",
                                  "Loads custom buttons from a file saved with \"Save to file\"." } },
        { "cFilter",      new[] { "Бутони на NumPad (*.json)|*.json|Всички файлове (*.*)|*.*",
                                  "NumPad buttons (*.json)|*.json|All files (*.*)|*.*" } },
        { "cExported",    new[] { "Бутоните са запазени в:\n{0}",     "The buttons were saved to:\n{0}" } },
        { "cImportAsk",   new[] { "Да заменя ли сегашните бутони по избор с тези от файла?",
                                  "Replace the current custom buttons with the ones from the file?" } },
        { "cImportBad",   new[] { "Файлът не съдържа бутони на NumPad.", "The file does not contain NumPad buttons." } },
        { "cFileFail",    new[] { "Не успях да прочета/запиша файла:", "Could not read/write the file:" } },
        { "unKeepAsk",    new[] { "Да изтрия ли и твоите настройки (бутоните по избор, научените думи)?\n\n" +
                                  "Не – остават на компютъра и ще се върнат, ако инсталираш NumPad отново.",
                                  "Also delete your settings (custom buttons, learned words)?\n\n" +
                                  "No – they stay on this computer and come back if you install NumPad again." } },
        // прозорецът за инсталиране и помощта (2.7.0)
        { "inInstall",    new[] { "Инсталирай",                       "Install" } },
        { "inUpdate",     new[] { "Обнови",                           "Update" } },
        { "inRun",        new[] { "Само стартирай",                   "Just run it" } },
        { "inCancel",     new[] { "Отказ",                            "Cancel" } },
        { "inLang",       new[] { "Език:",                            "Language:" } },
        { "kbDesc",       new[] { "Виртуална клавиатура",             "On-screen keyboard" } },
        { "help",         new[] { "Помощ",                            "Help" } },
        { "help.text",    new[] { "• Ляв клик върху иконата до часовника: показва или скрива клавиатурата. Десен бутон: меню.\n" +
                                  "• Стартира с Windows скрита, като икона до часовника. Изключва се от ⚙ Настройки, „Стартирай с Windows“.\n" +
                                  "• Клик върху името на клавиатурата (горе вляво): смяна на вида.\n" +
                                  "• Клавишът за езика: следващият език; десен бутон: избор на език.\n" +
                                  "• Shift, Ctrl, Alt, Win и AltGr важат за следващия клавиш.\n" +
                                  "• ⚙ Настройки: езици, подредба на клавишите, размер, цветове, предвиждане на текст.\n" +
                                  "• Бутоните по избор изпращат текст, клавиш или комбинация.\n" +
                                  "• ⇄ изпраща истински клавиши, за отдалечен достъп.\n" +
                                  "• Новите версии се инсталират, докато клавиатурата е скрита.",
                                  "• Left-click the icon near the clock: show or hide the keyboard. Right-click: menu.\n" +
                                  "• It starts with Windows hidden, as an icon near the clock. To turn this off: ⚙ Settings, “Start with Windows”.\n" +
                                  "• Click the keyboard name (top left): change the type.\n" +
                                  "• Language key: next language; right-click: choose a language.\n" +
                                  "• Shift, Ctrl, Alt, Win and AltGr apply to the next key.\n" +
                                  "• ⚙ Settings: languages, key layout, size, colours, text prediction.\n" +
                                  "• Custom buttons send a text, a key or a shortcut.\n" +
                                  "• ⇄ sends real key presses, for remote desktop.\n" +
                                  "• New versions are installed while the keyboard is hidden." } },
        // части от имената на подредбите (LayoutChoice)
        { "kn.bds",         new[] { "БДС",                            "BDS" } },
        { "kn.std",         new[] { "Стандартна",                     "Standard" } },
        { "kn.legacy",      new[] { "Досегашна",                      "Legacy" } },
        { "kn.prog",        new[] { "За програмисти",                 "Programmers" } },
        { "kn.type",        new[] { "Пишеща машина",                  "Typewriter" } },
        { "kn.common",      new[] { "Обикновена",                     "Common" } },
        { "kn.poly",        new[] { "Политонична",                    "Polytonic" } },
        { "kn.phon",        new[] { "Фонетична",                      "Phonetic" } },
        { "kn.trad",        new[] { "Традиционна фонетична",          "Traditional phonetic" } },
        { "kn.var",         new[] { "Вариант",                        "Variation" } },
        { "kn.left",        new[] { "{0} за лява ръка",               "{0} for left hand" } },
        { "kn.right",       new[] { "{0} за дясна ръка",              "{0} for right hand" } },
        { "kn.intl",        new[] { "Международна",                   "International" } },
        { "kn.ext",         new[] { "Разширена",                      "Extended" } },
        { "kn.us",          new[] { "САЩ",                            "US" } },
        { "kn.uk",          new[] { "Великобритания",                 "United Kingdom" } },
        { "kn.be",          new[] { "Белгия",                         "Belgium" } },
        { "kn.ch",          new[] { "Швейцария",                      "Switzerland" } },
        { "kn.es",          new[] { "Испания",                        "Spain" } },
        { "kn.la",          new[] { "Латинска Америка",               "Latin America" } },
        { "cUnsaved",     new[] { "Има незапазени промени. Да ги запазя ли?", "There are unsaved changes. Save them?" } },
        // видове клавиатури
        { "lay.digits",   new[] { "Цифри + Enter",                    "Digits + Enter" } },
        { "lay.numpad",   new[] { "Цифров блок",                      "Numeric keypad" } },
        { "lay.account",  new[] { "Счетоводна",                       "Accounting" } },
        { "lay.excel",    new[] { "Excel / таблици",                  "Excel / spreadsheets" } },
        { "lay.qwerty",   new[] { "Стандартна (букви)",               "Standard (letters)" } },
        { "lay.nav",      new[] { "Навигация",                        "Navigation" } },
        { "lay.fn",       new[] { "Функционални",                     "Function keys" } },
        { "lay.media",    new[] { "Мултимедия",                       "Media" } },
        { "lay.symbols",  new[] { "Символи",                          "Symbols" } },
        // надписи по клавишите
        { "k.space",      new[] { "Интервал",                         "Space" } },
        { "k.prev",       new[] { "|◀◀\nПредишно",          "|◀◀\nPrevious" } },
        { "k.play",       new[] { "▶ ||\nПусни/Пауза",           "▶ ||\nPlay/Pause" } },
        { "k.next",       new[] { "▶▶|\nСледващо",          "▶▶|\nNext" } },
        { "k.stop",       new[] { "■\nСтоп",                     "■\nStop" } },
        { "k.voldown",    new[] { "♪\nЗвук -",               "♪\nVolume -" } },
        { "k.volup",      new[] { "♪\nЗвук +",               "♪\nVolume +" } },
        { "k.mute",       new[] { "♪ ×\nБез звук",             "♪ ×\nMute" } },
    };

    public static string T(string key)
    {
        string[] v;
        if (!S.TryGetValue(key, out v)) return key;
        if (Lang == "bg") return v[0];
        string t;
        return Lang != "en" && UiLangs.Texts(Lang).TryGetValue(key, out t) ? t : v[1];
    }

    public static IEnumerable<string> Keys { get { return S.Keys; } }
}

// ======================= Настройки (JSON в %APPDATA%\NumPad) =======================
public class LayoutState
{
    public int X { get; set; }
    public int Y { get; set; }
    public int W { get; set; }
    public int H { get; set; }
    public int Scale { get; set; }   // 50-200 %
    public int Dpi { get; set; }     // DPI, при който са записани X/Y/W/H
    public int ExtraRows { get; set; } // редове с бутони по избор, при които е записана височината
    public bool Bar { get; set; }      // дали височината е записана с лентата с предложения (2.4.0)
}

// бутон по избор: надпис + клавиш (с Ctrl/Shift/Alt) или текст
public class CustomButton
{
    public bool Active { get; set; }
    public string Label { get; set; }
    public string Type { get; set; }   // "key" или "text"
    public int Vk { get; set; }
    public int Mods { get; set; }
    public string Text { get; set; }

    public CustomButton() { Label = ""; Type = "text"; Text = ""; }

    public bool IsText() { return Type == "text"; }
    public string SendText() { return string.IsNullOrEmpty(Text) ? (Label ?? "").Trim() : Text; }
    public bool Complete() { return IsComplete(Label, IsText(), Vk, Text); }
    public bool Empty() { return !Active && string.IsNullOrEmpty(Label) && Vk == 0 && string.IsNullOrEmpty(Text); }

    public static bool IsComplete(string label, bool isText, int vk, string text)
    {
        if (label == null || label.Trim().Length == 0) return false;
        return isText || (vk > 0 && vk < 256);   // текст: празно поле = изпраща надписа
    }

    public CustomButton Normalized()
    {
        CustomButton c = new CustomButton();
        c.Label = (Label ?? "").Trim();
        if (c.Label.Length > App.CustomLabelMax) c.Label = c.Label.Substring(0, App.CustomLabelMax);
        c.Type = Type == "key" && Vk > 0 ? "key" : "text";   // "клавиш" без клавиш = текст
        c.Vk = Vk > 0 && Vk < 256 ? Vk : 0;
        c.Mods = Mods & (global::Mods.Ctrl | global::Mods.Shift | global::Mods.Alt | global::Mods.Win);
        c.Text = Text ?? "";
        c.Active = Active && c.Complete();
        return c;
    }
}

// файл с бутони по избор (Запази във файл / Зареди от файл, 2.4.0)
public class ButtonsFile
{
    public string App { get; set; }
    public string Version { get; set; }
    public List<CustomButton> Custom { get; set; }
}

public class Settings
{
    public string Layout { get; set; }
    public string Lang { get; set; }
    public bool TopMost { get; set; }
    public int Opacity { get; set; }
    public string QwertyLang { get; set; }
    public bool TipShown { get; set; }
    public Dictionary<string, LayoutState> Layouts { get; set; }
    public List<CustomButton> Custom { get; set; }
    public bool Predict { get; set; }   // предвиждане на текст (2.4.0), по подразбиране включено
    public bool Learn { get; set; }     // учене от писането
    public List<string> Langs { get; set; } // отметнатите езици (2.6.0); липсва в по-старите файлове
    public Dictionary<string, string> KeyLayoutFor { get; set; } // избраната подредба за език (bg -> 00030402); липсва = както в Windows
    public bool Rude { get; set; }      // предлагай и ругатни (2.6.0), по подразбиране изключено
    public bool AutoShow { get; set; }  // показвай се при щракване в поле за писане (2.6.0), по подразбиране изключено
    public string Theme { get; set; }   // цветове (2.6.0)
    public bool ShowCustom { get; set; } // бутоните по избор се показват (2.4.0); скрити - настройките им се пазят
    public int DefaultsVer { get; set; } // 1 = подразбиранията на 2.4.0 (стандартна клавиатура); 2 = на 2.5.0 (стартира с Windows)

    public Settings()
    {
        Predict = true;
        Learn = true;
        ShowCustom = true;
        DefaultsVer = 0;   // липсва в старите файлове -> 0 -> Load() прави еднократното преминаване
        Layout = "qwerty";
        Lang = App.DefaultLang;
        Custom = new List<CustomButton>();
        TopMost = true;
        Opacity = 100;
        QwertyLang = null;
        Theme = "dark";
        Layouts = new Dictionary<string, LayoutState>();
        KeyLayoutFor = new Dictionary<string, string>();
    }

    static string FilePath { get { return Path.Combine(App.DataDir, "settings.json"); } }

    public static Settings Load()
    {
        Settings s = null;
        try
        {
            if (File.Exists(FilePath))
                s = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(FilePath, Encoding.UTF8));
        }
        catch { s = null; }
        if (s == null)
        {
            s = new Settings();
            s.Langs = global::Langs.Defaults();
            // миграция: съветът за трея вече е бил показан от стара версия
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(App.SettingsKey))
                    if (k != null && k.GetValue("TipShown2") != null) s.TipShown = true;
            }
            catch { }
        }
        if (s.Layouts == null) s.Layouts = new Dictionary<string, LayoutState>();
        if (s.DefaultsVer < 1)
        {
            // настройки от версия преди 2.4.0: еднократно - стандартната клавиатура в нормален размер
            // (записаният размер на стандартната може да е от цифровата заради грешката при смяна)
            s.Layout = "qwerty";
            s.Layouts.Remove("qwerty");
            s.DefaultsVer = 1;
        }
        if (!UiLangs.Known(s.Lang)) s.Lang = App.DefaultLang;
        if (s.Langs == null) s.Langs = new List<string> { "bg", "en" };   // от версия преди 2.6.0
        s.Langs = global::Langs.Clean(s.Langs);
        if (!s.Langs.Contains(s.QwertyLang)) s.QwertyLang = s.Langs[0];
        s.KeyLayoutFor = LayoutChoice.Clean(s.KeyLayoutFor);
        if (Array.IndexOf(global::Theme.Ids, s.Theme) < 0) s.Theme = "dark";
        if (s.Opacity < 50 || s.Opacity > 100) s.Opacity = 100;
        if (Layouts_Find(s.Layout) == null) s.Layout = "qwerty";
        s.NormalizeCustom();
        return s;
    }

    // винаги точно 6 бутона по избор; празни/непълни не могат да са активни
    public void NormalizeCustom()
    {
        List<CustomButton> list = new List<CustomButton>();
        for (int i = 0; i < App.CustomCount; i++)
        {
            CustomButton c = Custom != null && i < Custom.Count ? Custom[i] : null;
            list.Add(c == null ? new CustomButton() : c.Normalized());
        }
        Custom = list;
    }

    static object Layouts_Find(string id) { return Keyboards.Find(id); }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(App.DataDir);
            string json = new JavaScriptSerializer().Serialize(this);
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, json, new UTF8Encoding(false));
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(tmp, FilePath);
        }
        catch { }
    }
}

// ======================= Инсталиране / деинсталиране =======================
static class Installer
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool DeleteFile(string path);

    public static bool SamePath(string a, string b)
    {
        try { return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase); }
        catch { return false; }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr OpenProcess(int access, bool inherit, int pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder name, ref int size);
    [DllImport("kernel32.dll")]
    static extern bool CloseHandle(IntPtr h);

    static string PathOf(int pid)
    {
        IntPtr h = OpenProcess(0x1000 /* само пътя */, false, pid);
        if (h == IntPtr.Zero) return null;
        try
        {
            StringBuilder sb = new StringBuilder(1024);
            int n = sb.Capacity;
            return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : null;
        }
        finally { CloseHandle(h); }
    }

    // NumPad.exe от нашите папки (и от старите - на всеки потребител), не чужда програма със същото име
    public static bool IsOurCopy(string path)
    {
        if (path == null) return false;
        return SamePath(path, App.InstalledExe) || SamePath(path, App.UserInstalledExe) || SamePath(path, App.OldInstalledExe) ||
               path.EndsWith(@"\AppData\Local\Programs\MaxaSoft\NumPad\NumPad.exe", StringComparison.OrdinalIgnoreCase) ||
               path.EndsWith(@"\AppData\Local\Programs\NumPad\NumPad.exe", StringComparison.OrdinalIgnoreCase);
    }

    static List<Process> OurCopies()
    {
        List<Process> r = new List<Process>();
        int me = Process.GetCurrentProcess().Id;
        foreach (Process p in Process.GetProcessesByName("NumPad"))
            if (p.Id != me && IsOurCopy(PathOf(p.Id))) r.Add(p);
        return r;
    }

    // работещата клавиатура се моли да излезе сама (записва настройките и думите, маха подредбите си);
    // версиите преди 2.7.0 не го разбират и която не излезе, се спира
    public static void StopOtherInstances()
    {
        if (AskToQuit())
            for (int i = 0; i < 60 && (IsRunning() || OurCopies().Count > 0); i++) Thread.Sleep(100);
        foreach (Process p in OurCopies())
            try { p.Kill(); p.WaitForExit(3000); } catch { }
    }

    public static bool AskToQuit()
    {
        try { using (EventWaitHandle h = EventWaitHandle.OpenExisting(App.QuitEvent)) return h.Set(); }
        catch { return false; }
    }

    static bool IsRunning()
    {
        try { using (Mutex.OpenExisting(App.InstanceMutex)) return true; }
        catch (UnauthorizedAccessException) { return true; }
        catch { return false; }
    }

    static void CreateShortcut(string lnkPath, string target)
    {
        Type t = Type.GetTypeFromProgID("WScript.Shell");
        object shell = Activator.CreateInstance(t);
        object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
        Type lt = lnk.GetType();
        lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { target });
        // съществуващ пряк път пази старите си аргументи (напр. --portable) - изчистваме ги
        lt.InvokeMember("Arguments", BindingFlags.SetProperty, null, lnk, new object[] { "" });
        lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { Path.GetDirectoryName(target) });
        lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, lnk, new object[] { target + ",0" });
        lt.InvokeMember("Description", BindingFlags.SetProperty, null, lnk, new object[] { L.T("kbDesc") });
        lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
        Marshal.FinalReleaseComObject(lnk);
        Marshal.FinalReleaseComObject(shell);
    }

    // маха копието от старото място (Programs\NumPad); папката се трие само ако остане празна
    static void RemoveOldInstall()
    {
        try
        {
            if (File.Exists(App.OldInstalledExe))
            {
                File.SetAttributes(App.OldInstalledExe, FileAttributes.Normal);
                File.Delete(App.OldInstalledExe);
            }
            if (Directory.Exists(App.OldInstallDir) &&
                Directory.GetFileSystemEntries(App.OldInstallDir).Length == 0)
                Directory.Delete(App.OldInstallDir);
        }
        catch { }
    }

    // пуска инсталатора с администраторски права; 0 = успех, -1 = потребителят е отказал
    static int RunElevated(string args)
    {
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, args);
            psi.Verb = "runas";
            psi.UseShellExecute = true;
            using (Process p = Process.Start(psi)) { p.WaitForExit(); return p.ExitCode; }
        }
        catch (System.ComponentModel.Win32Exception) { return -1; }
    }

    // системната част (файловете, задачата) е с администраторски права - SystemInstall;
    // преките пътища, "Стартирай с Windows" и настройките са на самия потребител - тук
    // quiet = без прозорци (NumPad-Setup.exe --install --quiet); lang = езикът, избран в прозореца за инсталиране
    public static int Install(string lang, bool quiet)
    {
        bool fresh = !File.Exists(App.InstalledExe) && !File.Exists(App.UserInstalledExe) && !File.Exists(App.OldInstalledExe);
        int code = RunElevated("--install-machine");
        if (code == -1) return code;
        if (code != 0 || !File.Exists(App.InstalledExe))
        {
            if (!quiet) MessageBox.Show(L.T("inFail") + " (" + code + ")", "NumPad", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return code == 0 ? 3 : code;
        }
        StopOtherInstances();
        RemoveUserInstall();
        try { CreateShortcut(App.ShortcutPath, App.InstalledExe); } catch { }
        try { CreateShortcut(App.DesktopShortcutPath, App.InstalledExe); } catch { }

        // от 2.5.0 стартира с Windows по подразбиране
        Settings s = Settings.Load();
        if (lang != null && s.Lang != lang) { s.Lang = lang; s.Save(); }
        App.AutoStartAfterInstall(fresh, s);

        if (!quiet) MessageBox.Show(string.Format(L.T("inDone"), App.Version), "NumPad", MessageBoxButtons.OK, MessageBoxIcon.Information);
        try { Process.Start(App.InstalledExe, quiet ? "--tray" : ""); }
        catch (Exception ex)
        {
            if (!quiet) MessageBox.Show(ex.Message, "NumPad", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 4;
        }
        return 0;
    }

    // маха инсталацията от версиите до 2.4.2 (само за този потребител)
    static void RemoveUserInstall()
    {
        RemoveOldInstall();
        try
        {
            if (File.Exists(App.UserInstalledExe))
            {
                File.SetAttributes(App.UserInstalledExe, FileAttributes.Normal);
                File.Delete(App.UserInstalledExe);
            }
            if (Directory.Exists(App.UserInstallDir) && Directory.GetFileSystemEntries(App.UserInstallDir).Length == 0)
                Directory.Delete(App.UserInstallDir);
        }
        catch { }
        try { Registry.CurrentUser.DeleteSubKeyTree(App.UninstallKey, false); } catch { }
    }

    // quiet = без въпроси и прозорци; настройките на потребителя остават
    public static int Uninstall(bool quiet)
    {
        bool data = false;
        if (!quiet)
        {
            if (MessageBox.Show(L.T("unAsk"), "NumPad", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 0;
            // настройките (бутони по избор, научени думи) остават, освен ако потребителят изрично не иска (2.4.0)
            data = Directory.Exists(App.DataDir) &&
                   MessageBox.Show(L.T("unKeepAsk"), "NumPad", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                                   MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }
        int code = RunElevated("--uninstall-machine");
        if (code == -1) return code;
        StopOtherInstances();

        try { File.Delete(App.ShortcutPath); } catch { }
        try { File.Delete(App.DesktopShortcutPath); } catch { }
        App.SetAutoStart(false);
        App.ForgetApproved();
        try { Registry.CurrentUser.DeleteSubKeyTree(App.SettingsKey, false); } catch { }
        RemoveUserInstall();
        if (data) try { Directory.Delete(App.DataDir, true); } catch { }
        if (!quiet) MessageBox.Show(L.T("unDone"), "NumPad", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return code;
    }
}

// ======================= Описание на клавиатурите =======================
// Всеки вид е мрежа от "единици" (колони x редове); всеки клавиш има позиция и размер в единици.
// Нов вид клавиатура = нов метод в Keyboards + ред в списъка All.
enum KeyKind { Key, Text, Char, Mod, Caps, Lang, Special }

static class Mods
{
    public const int Shift = 1, Ctrl = 2, Alt = 4, Win = 8, AltGr = 16;
}

static class VK
{
    public const ushort BACK = 0x08, TAB = 0x09, RETURN = 0x0D, CAPITAL = 0x14, ESCAPE = 0x1B, SPACE = 0x20,
        PRIOR = 0x21, NEXT = 0x22, END = 0x23, HOME = 0x24, LEFT = 0x25, UP = 0x26, RIGHT = 0x27, DOWN = 0x28,
        SNAPSHOT = 0x2C, INSERT = 0x2D, DELETE = 0x2E, LWIN = 0x5B,
        MULTIPLY = 0x6A, ADD = 0x6B, SUBTRACT = 0x6D, DIVIDE = 0x6F, F1 = 0x70,
        LSHIFT = 0xA0, LCONTROL = 0xA2, LMENU = 0xA4,
        VOLUME_MUTE = 0xAD, VOLUME_DOWN = 0xAE, VOLUME_UP = 0xAF,
        MEDIA_NEXT = 0xB0, MEDIA_PREV = 0xB1, MEDIA_STOP = 0xB2, MEDIA_PLAY_PAUSE = 0xB3,
        OEM_1 = 0xBA, OEM_PLUS = 0xBB, OEM_COMMA = 0xBC, OEM_MINUS = 0xBD, OEM_PERIOD = 0xBE, OEM_2 = 0xBF,
        OEM_3 = 0xC0, OEM_4 = 0xDB, OEM_5 = 0xDC, OEM_6 = 0xDD, OEM_7 = 0xDE, OEM_102 = 0xE2;
}

class KeyDef
{
    public string Label;      // надпис (или ключ за превод, ако започва с "k.")
    public KeyKind Kind;
    public ushort Vk;
    public int FixedMods;     // напр. Ctrl за Ctrl+C
    public int Mod;           // за залепващите модификатори
    public string Text;       // за Text: какво се въвежда
    public string Special;    // "lock" = заключи компютъра
    public bool Repeat;
    public int Style;         // 0 обикновен, 1 Enter (син), 2 служебен (по-тъмен)
    public float X, Y, W, H;
    public Button Btn;
    public string Shown;      // бутон по избор: надписът, както е показан (може на 2 реда)

    public string Caption { get { return Label != null && Label.StartsWith("k.") ? L.T(Label) : Label; } }
}

class KeyboardDef
{
    public string Id;
    public float Cols, Rows;
    public float BaseRows;    // редовете без бутоните по избор
    public int ExtraRows { get { return (int)Math.Round(Rows - BaseRows); } }
    public List<KeyDef> Keys = new List<KeyDef>();
    public string Name { get { return L.T("lay." + Id); } }
}

class KB
{
    readonly KeyboardDef d = new KeyboardDef();
    float x, y;

    public KB(string id, float cols, float rows) { d.Id = id; d.Cols = cols; d.Rows = rows; }
    public KB Row(float row) { x = 0; y = row; return this; }
    public KB At(float col, float row) { x = col; y = row; return this; }
    public KB Gap(float w) { x += w; return this; }
    public KB Add(KeyDef k, float w = 1, float h = 1)
    {
        k.X = x; k.Y = y; k.W = w; k.H = h;
        x += w;
        d.Keys.Add(k);
        return this;
    }
    public KeyboardDef Done() { return d; }

    // ---- фабрики за клавиши ----
    public static KeyDef V(string label, ushort vk, int style = 0)
    { KeyDef k = new KeyDef(); k.Label = label; k.Kind = KeyKind.Key; k.Vk = vk; k.Repeat = true; k.Style = style; return k; }

    public static KeyDef C(string label, int mods, ushort vk)
    {
        KeyDef k = V(label, vk, 2);
        k.FixedMods = mods;
        k.Repeat = (mods & (Mods.Alt | Mods.Win)) == 0;
        return k;
    }

    public static KeyDef D(char digit) { return V(digit.ToString(), (ushort)digit); }

    public static KeyDef T(string text, string label = null)
    { KeyDef k = new KeyDef(); k.Label = label ?? text; k.Kind = KeyKind.Text; k.Text = text; k.Repeat = true; return k; }

    public static KeyDef Ch(ushort vk)
    { KeyDef k = new KeyDef(); k.Label = ""; k.Kind = KeyKind.Char; k.Vk = vk; k.Repeat = true; return k; }

    public static KeyDef M(string label, int mod)
    { KeyDef k = new KeyDef(); k.Label = label; k.Kind = KeyKind.Mod; k.Mod = mod; k.Style = 2; return k; }

    public static KeyDef Caps() { KeyDef k = new KeyDef(); k.Label = "Caps"; k.Kind = KeyKind.Caps; k.Style = 2; return k; }
    public static KeyDef Lang() { KeyDef k = new KeyDef(); k.Label = "БГ"; k.Kind = KeyKind.Lang; k.Style = 2; return k; }

    public static KeyDef Sp(string label, string special)
    { KeyDef k = new KeyDef(); k.Label = label; k.Kind = KeyKind.Special; k.Special = special; k.Style = 2; return k; }

    public static KeyDef Enter(string label = "Enter\n↵") { return V(label, VK.RETURN, 1); }
    public static KeyDef Bksp() { return V("⌫", VK.BACK, 2); }
}

static class Keyboards
{
    public static readonly string[] Order = { "digits", "numpad", "account", "excel", "qwerty", "nav", "fn", "media", "symbols" };

    public static KeyboardDef Create(string id, bool iso = false)
    {
        switch (id)
        {
            case "digits": return Digits();
            case "numpad": return Numpad();
            case "account": return Accounting();
            case "excel": return Excel();
            case "qwerty": return Qwerty(iso);
            case "nav": return Navigation();
            case "fn": return Functions();
            case "media": return Media();
            case "symbols": return Symbols();
        }
        return null;
    }

    public static object Find(string id) { return id != null && Array.IndexOf(Order, id) >= 0 ? (object)id : null; }

    // Активните бутони по избор - като допълнителни редове под клавишите (по 3 на ред,
    // по 6 при широките клавиатури), разпределени равномерно по ширината.
    public static void AddCustom(KeyboardDef k, List<CustomButton> custom)
    {
        k.BaseRows = k.Rows;
        List<CustomButton> act = new List<CustomButton>();
        if (custom != null) foreach (CustomButton c in custom) if (c != null && c.Active && c.Complete()) act.Add(c);
        int n = act.Count;
        if (n == 0) return;
        int perRow = k.Cols >= 12 ? (n > 6 ? 8 : 6) : (n > 6 ? 4 : 3);
        int rows = (n + perRow - 1) / perRow;
        int idx = 0;
        for (int r = 0; r < rows; r++)
        {
            int left = rows - r;
            int cnt = (n - idx + left - 1) / left;
            float w = k.Cols / cnt;
            for (int j = 0; j < cnt; j++)
            {
                KeyDef d = Make(act[idx++]);
                d.X = j * w; d.Y = k.BaseRows + r; d.W = w; d.H = 1;
                k.Keys.Add(d);
            }
        }
        k.Rows = k.BaseRows + rows;
    }

    static KeyDef Make(CustomButton c)
    {
        KeyDef d = new KeyDef();
        d.Label = c.Label;
        d.Style = 3;
        if (c.IsText())
        {
            d.Kind = KeyKind.Text;
            d.Text = c.SendText();
            d.Repeat = d.Text.Length == 1;   // дълъг текст не се повтаря при задържане
        }
        else
        {
            d.Kind = KeyKind.Key;
            d.Vk = (ushort)c.Vk;
            d.FixedMods = c.Mods;
            d.Repeat = (c.Mods & (Mods.Alt | Mods.Win)) == 0;
        }
        return d;
    }

    // Цифри вляво (3 колони, 0 по цялата ширина отдолу), Enter вдясно на половината ширина
    static KeyboardDef Digits()
    {
        KB b = new KB("digits", 6, 4);
        b.Row(0).Add(KB.D('7')).Add(KB.D('8')).Add(KB.D('9'));
        b.Row(1).Add(KB.D('4')).Add(KB.D('5')).Add(KB.D('6'));
        b.Row(2).Add(KB.D('1')).Add(KB.D('2')).Add(KB.D('3'));
        b.Row(3).Add(KB.D('0'), 3);
        b.At(3, 0).Add(KB.Enter(), 3, 4);
        return b.Done();
    }

    static KeyboardDef Numpad()
    {
        KB b = new KB("numpad", 4, 5);
        b.Row(0).Add(KB.V("/", VK.DIVIDE, 2)).Add(KB.V("*", VK.MULTIPLY, 2)).Add(KB.V("-", VK.SUBTRACT, 2)).Add(KB.Bksp());
        b.Row(1).Add(KB.D('7')).Add(KB.D('8')).Add(KB.D('9')).Add(KB.V("+", VK.ADD, 2), 1, 2);
        b.Row(2).Add(KB.D('4')).Add(KB.D('5')).Add(KB.D('6'));
        b.Row(3).Add(KB.D('1')).Add(KB.D('2')).Add(KB.D('3')).Add(KB.Enter(), 1, 2);
        b.Row(4).Add(KB.D('0')).Add(KB.T(",")).Add(KB.T("."));
        return b.Done();
    }

    static KeyboardDef Accounting()
    {
        KB b = new KB("account", 7, 5);
        b.Row(0).Add(KB.V("Tab", VK.TAB, 2)).Add(KB.C("⇧Tab", Mods.Shift, VK.TAB)).Add(KB.T("%"))
                .Add(KB.V("/", VK.DIVIDE, 2)).Add(KB.V("Del", VK.DELETE, 2)).Add(KB.Bksp(), 2);
        b.Row(1).Add(KB.D('7')).Add(KB.D('8')).Add(KB.D('9')).Add(KB.V("*", VK.MULTIPLY, 2)).Gap(1).Add(KB.V("↑", VK.UP, 2));
        b.Row(2).Add(KB.D('4')).Add(KB.D('5')).Add(KB.D('6')).Add(KB.V("-", VK.SUBTRACT, 2))
                .Add(KB.V("←", VK.LEFT, 2)).Add(KB.V("↓", VK.DOWN, 2)).Add(KB.V("→", VK.RIGHT, 2));
        b.Row(3).Add(KB.D('1')).Add(KB.D('2')).Add(KB.D('3')).Add(KB.V("+", VK.ADD, 2)).Add(KB.T("=")).Add(KB.Enter(), 2, 2);
        b.Row(4).Add(KB.D('0')).Add(KB.T("00")).Add(KB.T("000")).Add(KB.T(",")).Add(KB.T("."));
        return b.Done();
    }

    static KeyboardDef Excel()
    {
        KB b = new KB("excel", 8, 5);
        b.Row(0).Add(KB.V("Esc", VK.ESCAPE, 2)).Add(KB.V("F2", (ushort)(VK.F1 + 1), 2)).Add(KB.V("Tab", VK.TAB, 2))
                .Add(KB.C("⇧Tab", Mods.Shift, VK.TAB)).Add(KB.V("Home", VK.HOME, 2)).Add(KB.V("End", VK.END, 2))
                .Add(KB.C("Ctrl+\nHome", Mods.Ctrl, VK.HOME)).Add(KB.V("Del", VK.DELETE, 2));
        b.Row(1).Add(KB.C("Ctrl+C", Mods.Ctrl, (ushort)'C')).Add(KB.C("Ctrl+V", Mods.Ctrl, (ushort)'V'))
                .Add(KB.C("Ctrl+X", Mods.Ctrl, (ushort)'X')).Add(KB.C("Ctrl+Z", Mods.Ctrl, (ushort)'Z'))
                .Add(KB.C("Ctrl+Y", Mods.Ctrl, (ushort)'Y')).Add(KB.C("Ctrl+S", Mods.Ctrl, (ushort)'S'))
                .Add(KB.C("Ctrl+F", Mods.Ctrl, (ushort)'F')).Add(KB.C("Alt+\nEnter", Mods.Alt, VK.RETURN));
        b.Row(2).Add(KB.D('7')).Add(KB.D('8')).Add(KB.D('9')).Add(KB.T(",")).Gap(1).Add(KB.V("↑", VK.UP, 2)).Gap(1)
                .Add(KB.C("Ctrl⇧\n↑", Mods.Ctrl | Mods.Shift, VK.UP));
        b.Row(3).Add(KB.D('4')).Add(KB.D('5')).Add(KB.D('6')).Add(KB.T("."))
                .Add(KB.V("←", VK.LEFT, 2)).Add(KB.V("↓", VK.DOWN, 2)).Add(KB.V("→", VK.RIGHT, 2))
                .Add(KB.C("Ctrl⇧\n↓", Mods.Ctrl | Mods.Shift, VK.DOWN));
        b.Row(4).Add(KB.D('1')).Add(KB.D('2')).Add(KB.D('3')).Add(KB.D('0'))
                .Add(KB.C("Ctrl⇧\n←", Mods.Ctrl | Mods.Shift, VK.LEFT))
                .Add(KB.C("Ctrl⇧\n→", Mods.Ctrl | Mods.Shift, VK.RIGHT))
                .Add(KB.Enter("Enter ↵"), 2);
        return b.Done();
    }

    // iso = европейска клавиатура: още един клавиш до левия Shift
    static KeyboardDef Qwerty(bool iso)
    {
        KB b = new KB("qwerty", 16, 5);
        b.Row(0).Add(KB.Ch(VK.OEM_3));
        foreach (char c in "1234567890") b.Add(KB.Ch((ushort)c));
        b.Add(KB.Ch(VK.OEM_MINUS)).Add(KB.Ch(VK.OEM_PLUS)).Add(KB.Bksp(), 2).Add(KB.V("Del", VK.DELETE, 2));

        b.Row(1).Add(KB.V("Tab", VK.TAB, 2), 1.5f);
        foreach (char c in "QWERTYUIOP") b.Add(KB.Ch((ushort)c));
        b.Add(KB.Ch(VK.OEM_4)).Add(KB.Ch(VK.OEM_6)).Add(KB.Ch(VK.OEM_5), 1.5f).Add(KB.V("Home", VK.HOME, 2));

        b.Row(2).Add(KB.Caps(), 1.75f);
        foreach (char c in "ASDFGHJKL") b.Add(KB.Ch((ushort)c));
        b.Add(KB.Ch(VK.OEM_1)).Add(KB.Ch(VK.OEM_7)).Add(KB.Enter("Enter ↵"), 2.25f).Add(KB.V("PgUp", VK.PRIOR, 2));

        b.Row(3).Add(KB.M("Shift", Mods.Shift), iso ? 1.25f : 2.25f);
        if (iso) b.Add(KB.Ch(VK.OEM_102));
        foreach (char c in "ZXCVBNM") b.Add(KB.Ch((ushort)c));
        b.Add(KB.Ch(VK.OEM_COMMA)).Add(KB.Ch(VK.OEM_PERIOD)).Add(KB.Ch(VK.OEM_2)).Add(KB.M("Shift", Mods.Shift), 2.75f)
                .Add(KB.V("PgDn", VK.NEXT, 2));

        b.Row(4).Add(KB.M("Ctrl", Mods.Ctrl), 1.25f).Add(KB.M("Win", Mods.Win), 1.25f).Add(KB.M("Alt", Mods.Alt), 1.25f)
                .Add(KB.V("k.space", VK.SPACE), 4).Add(KB.M("AltGr", Mods.AltGr), 1).Add(KB.Lang(), 1.25f).Add(KB.V("Esc", VK.ESCAPE, 2))
                .Add(KB.V("←", VK.LEFT, 2)).Add(KB.V("↑", VK.UP, 2)).Add(KB.V("↓", VK.DOWN, 2)).Add(KB.V("→", VK.RIGHT, 2))
                .Add(KB.V("End", VK.END, 2));
        return b.Done();
    }

    static KeyboardDef Navigation()
    {
        KB b = new KB("nav", 5, 4);
        b.Row(0).Add(KB.V("Esc", VK.ESCAPE, 2)).Add(KB.V("PrtSc", VK.SNAPSHOT, 2)).Add(KB.V("Ins", VK.INSERT, 2))
                .Add(KB.V("Home", VK.HOME, 2)).Add(KB.V("PgUp", VK.PRIOR, 2));
        b.Row(1).Add(KB.V("Tab", VK.TAB, 2)).Add(KB.Bksp()).Add(KB.V("Del", VK.DELETE, 2))
                .Add(KB.V("End", VK.END, 2)).Add(KB.V("PgDn", VK.NEXT, 2));
        b.Row(2).Gap(1).Add(KB.V("↑", VK.UP)).Gap(1).Add(KB.Enter(), 2, 2);
        b.Row(3).Add(KB.V("←", VK.LEFT)).Add(KB.V("↓", VK.DOWN)).Add(KB.V("→", VK.RIGHT));
        return b.Done();
    }

    static KeyboardDef Functions()
    {
        KB b = new KB("fn", 5, 4);
        for (int i = 0; i < 12; i++)
        {
            if (i % 5 == 0) b.Row(i / 5);
            b.Add(KB.V("F" + (i + 1), (ushort)(VK.F1 + i)));
        }
        b.Add(KB.V("Esc", VK.ESCAPE, 2)).Add(KB.V("Win", VK.LWIN, 2)).Add(KB.C("Alt+Tab", Mods.Alt, VK.TAB));
        b.Row(3).Add(KB.C("Alt+F4", Mods.Alt, (ushort)(VK.F1 + 3))).Add(KB.C("Win+D", Mods.Win, (ushort)'D'))
                .Add(KB.C("Win+E", Mods.Win, (ushort)'E')).Add(KB.Sp("Win+L", "lock"), 2);
        return b.Done();
    }

    static KeyboardDef Media()
    {
        KB b = new KB("media", 4, 2);
        b.Row(0).Add(KB.V("k.prev", VK.MEDIA_PREV, 2)).Add(KB.V("k.play", VK.MEDIA_PLAY_PAUSE, 1))
                .Add(KB.V("k.next", VK.MEDIA_NEXT, 2)).Add(KB.V("k.stop", VK.MEDIA_STOP, 2));
        b.Row(1).Add(KB.V("k.voldown", VK.VOLUME_DOWN)).Add(KB.V("k.volup", VK.VOLUME_UP)).Add(KB.V("k.mute", VK.VOLUME_MUTE, 2), 2);
        foreach (KeyDef k in b.Done().Keys) if (k.Vk != VK.VOLUME_DOWN && k.Vk != VK.VOLUME_UP) k.Repeat = false;
        return b.Done();
    }

    static KeyboardDef Symbols()
    {
        string[] sy = { "!", "@", "#", "$", "%", "^", "&", "*", "(",
                        ")", "-", "_", "=", "+", "[", "]", "{", "}",
                        ";", ":", "\"", "'", ",", ".", "<", ">", "/",
                        "?", "\\", "|", "~", "€", "лв.", "№" };
        KB b = new KB("symbols", 9, 4);
        for (int i = 0; i < sy.Length; i++)
        {
            if (i % 9 == 0) b.Row(i / 9);
            b.Add(KB.T(sy[i]));
        }
        b.Add(KB.Bksp()).Add(KB.Enter("Enter ↵"));
        return b.Done();
    }
}



// ======================= Изпращане на натисканията =======================
static class Sender
{
    const uint INPUT_KEYBOARD = 1;
    const uint KEYEVENTF_EXTENDEDKEY = 0x0001, KEYEVENTF_KEYUP = 0x0002, KEYEVENTF_UNICODE = 0x0004, KEYEVENTF_SCANCODE = 0x0008;

    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public InputUnion U; }

    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
    [DllImport("user32.dll")]
    static extern uint MapVirtualKey(uint code, uint mapType);
    [DllImport("user32.dll")]
    public static extern bool LockWorkStation();

    static bool IsExtended(ushort vk)
    {
        return (vk >= VK.PRIOR && vk <= VK.DOWN) || vk == VK.INSERT || vk == VK.DELETE || vk == VK.SNAPSHOT ||
               vk == VK.DIVIDE || vk == VK.LWIN || vk == 0x5C /* RWIN */ || vk == 0x5D /* APPS */ ||
               vk == 0x90 /* NUMLOCK */ || (vk >= VK.VOLUME_MUTE && vk <= 0xB7);
    }

    static INPUT Key(ushort vk, bool up)
    {
        INPUT i = new INPUT();
        i.type = INPUT_KEYBOARD;
        i.U.ki.wVk = vk;
        i.U.ki.wScan = (ushort)MapVirtualKey(vk, 0);
        i.U.ki.dwFlags = (up ? KEYEVENTF_KEYUP : 0) | (IsExtended(vk) ? KEYEVENTF_EXTENDEDKEY : 0);
        return i;
    }

    static void Send(List<INPUT> list)
    {
        if (list.Count == 0) return;
        INPUT[] a = list.ToArray();
        SendInput((uint)a.Length, a, Marshal.SizeOf(typeof(INPUT)));
    }

    static readonly int[] ModOrder = { Mods.Ctrl, Mods.Shift, Mods.Alt, Mods.Win };
    static ushort ModVk(int m)
    {
        return m == Mods.Ctrl ? VK.LCONTROL : m == Mods.Shift ? VK.LSHIFT : m == Mods.Alt ? VK.LMENU : VK.LWIN;
    }

    // натиска модификаторите, клавиша и пуска всичко в обратен ред
    public static void Combo(int mods, ushort vk)
    {
        List<INPUT> l = new List<INPUT>();
        foreach (int m in ModOrder) if ((mods & m) != 0) l.Add(Key(ModVk(m), false));
        l.Add(Key(vk, false));
        l.Add(Key(vk, true));
        for (int i = ModOrder.Length - 1; i >= 0; i--) if ((mods & ModOrder[i]) != 0) l.Add(Key(ModVk(ModOrder[i]), true));
        Send(l);
    }

    // натиска един клавиш n пъти (напр. Backspace при избор на предложение)
    public static void Repeat(ushort vk, int n)
    {
        List<INPUT> l = new List<INPUT>();
        for (int i = 0; i < n; i++) { l.Add(Key(vk, false)); l.Add(Key(vk, true)); }
        Send(l);
    }

    // „истински клавиши“ (2.5.0): буквите се пращат като натиснат физически клавиш, както от обикновена клавиатура.
    // За програми за отдалечен достъп, които не предават Unicode символи; езикът се избира на другия компютър.
    public static bool RealKeys;

    static INPUT Scan(ushort scan, bool up)
    {
        INPUT i = new INPUT();
        i.type = INPUT_KEYBOARD;
        i.U.ki.wScan = scan;
        i.U.ki.dwFlags = KEYEVENTF_SCANCODE | (up ? KEYEVENTF_KEYUP : 0);
        return i;
    }

    // десният Alt (AltGr) е "разширен" клавиш
    static INPUT ScanEx(ushort scan, bool up)
    {
        INPUT i = Scan(scan, up);
        i.U.ki.dwFlags |= KEYEVENTF_EXTENDEDKEY;
        return i;
    }

    // въвежда текст като Unicode символи - не зависи от подредбата в целевата програма
    public static void Text(string s, IntPtr hkl)
    {
        List<INPUT> l = new List<INPUT>();
        foreach (char c in s)
        {
            ushort scan; bool shift, altgr;
            if (RealKeys && KeyLayouts.ScanFor(c, hkl, out scan, out shift, out altgr))
            {
                if (altgr) l.Add(ScanEx(0x38, false));
                if (shift) l.Add(Scan(0x2A, false));
                l.Add(Scan(scan, false)); l.Add(Scan(scan, true));
                if (shift) l.Add(Scan(0x2A, true));
                if (altgr) l.Add(ScanEx(0x38, true));
                continue;
            }
            INPUT d = new INPUT(); d.type = INPUT_KEYBOARD; d.U.ki.wScan = c; d.U.ki.dwFlags = KEYEVENTF_UNICODE;
            INPUT u = d; u.U.ki.dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP;
            l.Add(d); l.Add(u);
        }
        Send(l);
    }
}

// ======================= Подредби БГ / EN (от инсталираните в Windows) =======================
static class KeyLayouts
{
    [DllImport("user32.dll")]
    static extern int GetKeyboardLayoutList(int n, IntPtr[] list);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr LoadKeyboardLayout(string id, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int ToUnicodeEx(uint vk, uint scan, byte[] state, StringBuilder buf, int n, uint flags, IntPtr hkl);
    [DllImport("user32.dll")]
    static extern uint MapVirtualKeyEx(uint code, uint mapType, IntPtr hkl);
    [DllImport("user32.dll")]
    static extern short VkKeyScanEx(char ch, IntPtr hkl);
    [DllImport("user32.dll")]
    public static extern short GetKeyState(int vk);

    [DllImport("user32.dll")]
    static extern bool UnloadKeyboardLayout(IntPtr hkl);

    static readonly Dictionary<string, IntPtr> hkls = new Dictionary<string, IntPtr>();
    static readonly List<IntPtr> loaded = new List<IntPtr>();   // заредените от нас - махат се при изход

    static List<IntPtr> Installed()
    {
        IntPtr[] a = new IntPtr[64];
        int n = GetKeyboardLayoutList(64, a);
        List<IntPtr> r = new List<IntPtr>();
        for (int i = 0; i < n; i++) r.Add(a[i]);
        return r;
    }

    public static List<int> InstalledLangs()
    {
        List<int> r = new List<int>();
        try { foreach (IntPtr h in Installed()) r.Add((int)((long)h & 0xFFFF)); } catch { }
        return r;
    }

    // дава ли подредбата буквите на езика (в Windows може да има напр. "български" с американска подредба)
    static bool Fits(LangDef d, IntPtr h)
    {
        bool dead;
        string s = CharFor(0x44 /* D */, false, false, false, h, out dead);
        if (string.IsNullOrEmpty(s)) return false;
        char c = s[0];
        return d.Script == 'C' ? c >= 0x400 && c < 0x530 : d.Script == 'G' ? c >= 0x370 && c < 0x400 : c < 0x250;
    }

    // инсталираната в Windows подредба за езика - първата подходяща; нула, ако няма
    static IntPtr FromWindows(LangDef d, List<IntPtr> have)
    {
        foreach (int id in d.LangIds)
            foreach (IntPtr x in have)
                if (((long)x & 0xFFFF) == id && Fits(d, x)) return x;
        if (d.AnyRegion)
            foreach (IntPtr x in have)
                if (((long)x & 0x3FF) == (d.LangIds[0] & 0x3FF) && Fits(d, x)) return x;
        return IntPtr.Zero;
    }

    // избраните в настройките подредби: език -> номер (KLID); липсва = както в Windows
    static Dictionary<string, string> chosen = new Dictionary<string, string>();
    public static void Use(Dictionary<string, string> choice) { chosen = choice; }

    public static IntPtr For(string lang)
    {
        LangDef d = Langs.Get(lang);
        IntPtr h;
        if (hkls.TryGetValue(d.Id, out h)) return h;
        try
        {
            List<IntPtr> have = Installed();
            string klid;
            if (chosen.TryGetValue(d.Id, out klid) && Exists(klid)) h = Get(klid, have);
            if (h == IntPtr.Zero) h = FromWindows(d, have);
            if (h == IntPtr.Zero) h = Get(d.Klid, have);
        }
        catch { h = IntPtr.Zero; }
        hkls[d.Id] = h;
        return h;
    }

    // подредба по номер: инсталираната, а ако я няма - заредена само докато програмата работи
    static IntPtr Get(string klid, List<IntPtr> have)
    {
        foreach (IntPtr x in have) if (Klid(x) == klid) return x;
        IntPtr h = LoadKeyboardLayout(klid, 0x80 /* KLF_NOTELLSHELL */);
        if (h != IntPtr.Zero && !have.Contains(h) && !loaded.Contains(h)) loaded.Add(h);
        return h;
    }

    // изборът за езика е променен: следващото For() го прилага; заредената от нас и вече ненужна подредба се маха веднага
    public static void Forget(string lang)
    {
        IntPtr h;
        if (!hkls.TryGetValue(lang, out h)) return;
        hkls.Remove(lang);
        if (hkls.ContainsValue(h) || !loaded.Remove(h)) return;
        try { UnloadKeyboardLayout(h); } catch { }
    }

    const string LayoutsKey = @"SYSTEM\CurrentControlSet\Control\Keyboard Layouts";

    static object LayoutValue(string klid, string name)
    {
        try { using (RegistryKey k = Registry.LocalMachine.OpenSubKey(LayoutsKey + "\\" + klid)) return k == null ? null : k.GetValue(name); }
        catch { return null; }
    }

    public static bool Exists(string klid) { return LayoutValue(klid, "Layout File") != null; }
    public static string WindowsName(string klid) { return LayoutValue(klid, "Layout Text") as string ?? klid; }

    // номерът (KLID) на заредена подредба: горната дума е самият номер или Fxxx, където xxx е "Layout Id" в регистъра
    static Dictionary<int, string> byId;
    static string Klid(IntPtr h)
    {
        int hi = (int)(((long)h >> 16) & 0xFFFF);
        if ((hi & 0xF000) != 0xF000) return hi.ToString("X8");
        if (byId == null)
        {
            Dictionary<int, string> m = new Dictionary<int, string>();
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(LayoutsKey))
                    foreach (string n in k.GetSubKeyNames())
                    {
                        int id;
                        if (int.TryParse(LayoutValue(n, "Layout Id") as string, System.Globalization.NumberStyles.HexNumber, null, out id)) m[id] = n.ToUpperInvariant();
                    }
            }
            catch { }
            byId = m;
        }
        string r;
        return byId.TryGetValue(hi & 0xFFF, out r) ? r : "";
    }

    // коя подредба се ползва за езика без избор в настройките (само за надписа, не зарежда нищо)
    public static string WindowsKlid(string lang)
    {
        LangDef d = Langs.Get(lang);
        try
        {
            List<IntPtr> have = Installed();
            have.RemoveAll(loaded.Contains);
            IntPtr h = FromWindows(d, have);
            if (h != IntPtr.Zero) return Klid(h);
        }
        catch { }
        return d.Klid;
    }

    // дава ли подредбата знак на клавиша до левия Shift
    public static bool HasIso(IntPtr hkl)
    {
        bool dead;
        return CharFor(VK.OEM_102, false, false, false, hkl, out dead) != null || CharFor(VK.OEM_102, true, false, false, hkl, out dead) != null;
    }

    public static void UnloadAll()
    {
        foreach (IntPtr h in loaded) try { UnloadKeyboardLayout(h); } catch { }
        loaded.Clear();
        hkls.Clear();
    }

    public static IntPtr Bg { get { return For("bg"); } }
    public static IntPtr En { get { return For("en"); } }

    public static bool CapsOn { get { return (GetKeyState(VK.CAPITAL) & 1) != 0; } }

    // физическият клавиш (scan code) по кода му в американската подредба. Таблицата е постоянна: ако се пита
    // инсталираната английска подредба, при британска или Дворак местата се разместват
    static readonly ushort[] usKeys = {
        VK.OEM_3, 0x29, 0x31, 0x02, 0x32, 0x03, 0x33, 0x04, 0x34, 0x05, 0x35, 0x06, 0x36, 0x07, 0x37, 0x08, 0x38, 0x09, 0x39, 0x0A, 0x30, 0x0B,
        VK.OEM_MINUS, 0x0C, VK.OEM_PLUS, 0x0D,
        'Q', 0x10, 'W', 0x11, 'E', 0x12, 'R', 0x13, 'T', 0x14, 'Y', 0x15, 'U', 0x16, 'I', 0x17, 'O', 0x18, 'P', 0x19, VK.OEM_4, 0x1A, VK.OEM_6, 0x1B, VK.OEM_5, 0x2B,
        'A', 0x1E, 'S', 0x1F, 'D', 0x20, 'F', 0x21, 'G', 0x22, 'H', 0x23, 'J', 0x24, 'K', 0x25, 'L', 0x26, VK.OEM_1, 0x27, VK.OEM_7, 0x28,
        VK.OEM_102, 0x56, 'Z', 0x2C, 'X', 0x2D, 'C', 0x2E, 'V', 0x2F, 'B', 0x30, 'N', 0x31, 'M', 0x32, VK.OEM_COMMA, 0x33, VK.OEM_PERIOD, 0x34, VK.OEM_2, 0x35 };

    static uint ScanOf(ushort usVk)
    {
        for (int i = 0; i < usKeys.Length; i += 2) if (usKeys[i] == usVk) return usKeys[i + 1];
        return 0;
    }

    static byte[] State(bool shift, bool caps, bool altgr)
    {
        byte[] ks = new byte[256];
        if (shift) { ks[0x10] = 0x80; ks[0xA0] = 0x80; }
        if (caps) ks[0x14] = 0x01;
        if (altgr) { ks[0x11] = 0x80; ks[0xA2] = 0x80; ks[0x12] = 0x80; ks[0xA5] = 0x80; }
        return ks;
    }

    // символът, който физическият клавиш дава в дадената подредба (null, ако няма).
    // usVk е кодът на клавиша в английската (US) подредба - по него намираме физическия клавиш
    // (scan code), а после кода му в избраната подредба, защото в БДС/фонетичната VK кодовете са други.
    // dead = "мъртъв" клавиш (ударение), който чака буква; тогава се връща самият знак
    public static string CharFor(ushort usVk, bool shift, bool caps, bool altgr, IntPtr hkl, out bool dead)
    {
        dead = false;
        if (hkl == IntPtr.Zero) return null;
        StringBuilder sb = new StringBuilder(8);
        uint sc = ScanOf(usVk);
        if (sc == 0) return null;
        uint vk = MapVirtualKeyEx(sc, 1 /* scan -> VK */, hkl);
        if (vk == 0) return null;
        byte[] ks = State(shift, caps, altgr);
        int r = ToUnicodeEx(vk, sc, ks, sb, 8, 0x4 /* без промяна на състоянието */, hkl);
        if (r < 0)
        {
            dead = true;
            r = 1;
            // преди Windows 10 1607 флагът 4 го няма и ударението остава в паметта - второ повикване го изчиства
            ToUnicodeEx(vk, sc, ks, new StringBuilder(8), 8, 0x4, hkl);
        }
        if (r <= 0 || sb.Length == 0) return null;
        string s = sb.ToString(0, Math.Min(r, sb.Length));
        if (s.Length == 1 && char.IsControl(s[0])) return null;
        return s;
    }

    // ударение + буква: Windows ги съчетава по правилата на подредбата ("´" + "a" -> "á", "´" + "x" -> "´x")
    public static string Compose(ushort deadVk, bool deadShift, bool deadAlt, ushort usVk, bool shift, bool caps, bool altgr, IntPtr hkl)
    {
        uint sc1 = ScanOf(deadVk), sc2 = ScanOf(usVk);
        uint vk1 = MapVirtualKeyEx(sc1, 1, hkl), vk2 = MapVirtualKeyEx(sc2, 1, hkl);
        StringBuilder sb = new StringBuilder(8);
        int r = ToUnicodeEx(vk1, sc1, State(deadShift, caps, deadAlt), sb, 8, 0, hkl);
        if (r >= 0) return null;
        sb = new StringBuilder(8);
        r = ToUnicodeEx(vk2, sc2, State(shift, caps, altgr), sb, 8, 0, hkl);
        if (r == 0) { sb = new StringBuilder(8); r = ToUnicodeEx(0x20, 0x39, new byte[256], sb, 8, 0, hkl); }   // изчиства ударението
        if (r <= 0) return null;
        return sb.ToString(0, Math.Min(r, sb.Length));
    }

    // знакът върху клавиша в английската подредба (за имена като "Ctrl+;")
    public static char UsChar(ushort vk)
    {
        try { return (char)(MapVirtualKeyEx(vk, 2 /* VK -> знак */, En) & 0xFFFF); }
        catch { return '\0'; }
    }

    // физическият клавиш (scan code), който дава знака в подредбата; без или със Shift и AltGr
    public static bool ScanFor(char c, IntPtr hkl, out ushort scan, out bool shift, out bool altgr)
    {
        scan = 0; shift = false; altgr = false;
        short r = VkKeyScanEx(c, hkl);
        if (r == -1 || ((r & 0x600) != 0 && (r & 0x600) != 0x600)) return false;
        shift = (r & 0x100) != 0;
        altgr = (r & 0x600) != 0;
        if (CapsOn && char.IsLetter(c)) shift = !shift;   // Caps Lock важи и за истинските клавиши
        scan = (ushort)MapVirtualKeyEx((uint)(r & 0xFF), 0, hkl);
        return scan != 0;
    }

    // за Ctrl/Alt/Win + символ: кой клавиш (в английската подредба) дава този символ
    public static bool VkFor(char c, out ushort vk, out int shift)
    {
        vk = 0; shift = 0;
        short r = VkKeyScanEx(c, En);
        if (r == -1) return false;
        vk = (ushort)(r & 0xFF);
        shift = (r & 0x100) != 0 ? Mods.Shift : 0;
        return true;
    }
}

// ======================= Предвиждане на текст (2.4.0) =======================
// Речник по честота (вграден: БГ 40 000 думи от субтитри, новини и Уикипедия; другите езици по 30 000 - words.pak) + думите, научени от писането на потребителя
// (%APPDATA%\NumPad\learned_<език>.txt и next_<език>.txt - само на този компютър).
// Нови думи извън речника се предлагат едва след като са написани 3 пъти.
// В полета за парола нищо не се учи (проверка през UI Automation).
static class Predictor
{
    class Dict
    {
        public string[] Words = new string[0];
        public Dictionary<string, int> Rank = new Dictionary<string, int>(StringComparer.Ordinal);
        public Dictionary<string, string> Display = new Dictionary<string, string>(StringComparer.Ordinal); // "софия" -> "София"
        public HashSet<string> Rude = new HashSet<string>(StringComparer.Ordinal);   // ругатните (в речника са с "!" отпред)
        public Dictionary<string, int> User = new Dictionary<string, int>(StringComparer.Ordinal);
        public Dictionary<string, Dictionary<string, int>> Next = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
        public bool Dirty;
    }

    const int NewWordMin = 3;       // нова дума се предлага след толкова писания
    const int MaxUser = 20000, MaxNext = 20000;
    static readonly object sync = new object();
    static readonly Dictionary<string, Dict> dicts = new Dictionary<string, Dict>();

    public static bool AllowRude;   // настройката "Предлагай и ругатни"

    static string Norm(string lang) { return Langs.Get(lang).Id; }
    static string UserFile(string lang) { return Path.Combine(App.DataDir, "learned_" + lang + ".txt"); }
    static string NextFile(string lang) { return Path.Combine(App.DataDir, "next_" + lang + ".txt"); }

    static Dict Get(string lang)
    {
        lang = Norm(lang);
        Dict d;
        if (dicts.TryGetValue(lang, out d)) return d;
        d = new Dict();
        try
        {
            Stream s = WordsPak.Get(lang);
            if (s != null)
                using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                {
                    List<string> list = new List<string>();
                    string line;
                    while ((line = r.ReadLine()) != null)
                    {
                        line = line.Trim();
                        if (line.Length == 0) continue;
                        bool rude = line[0] == '!';
                        if (rude) line = line.Substring(1);
                        string lw = Langs.Lower(lang, line);
                        if (rude) d.Rude.Add(lw);
                        if (d.Rank.ContainsKey(lw)) continue;
                        if (lw != line) d.Display[lw] = line;   // собствено име - пише се с главна буква
                        d.Rank[lw] = list.Count;
                        list.Add(lw);
                    }
                    d.Words = list.ToArray();
                }
        }
        catch { }
        try
        {
            if (File.Exists(UserFile(lang)))
                foreach (string line in File.ReadAllLines(UserFile(lang), Encoding.UTF8))
                {
                    string[] p = line.Split('\t');
                    int c;
                    if (p.Length == 2 && p[0].Length > 0 && int.TryParse(p[1], out c) && c > 0) d.User[p[0]] = c;
                }
            if (File.Exists(NextFile(lang)))
                foreach (string line in File.ReadAllLines(NextFile(lang), Encoding.UTF8))
                {
                    string[] p = line.Split('\t');
                    int c;
                    if (p.Length == 3 && p[0].Length > 0 && p[1].Length > 0 && int.TryParse(p[2], out c) && c > 0)
                    {
                        Dictionary<string, int> m;
                        if (!d.Next.TryGetValue(p[0], out m)) { m = new Dictionary<string, int>(StringComparer.Ordinal); d.Next[p[0]] = m; }
                        m[p[1]] = c;
                    }
                }
        }
        catch { }
        dicts[lang] = d;
        return d;
    }

    // зарежда речника предварително (в отделна нишка), за да не се чака при първата буква
    public static void Preload(string lang)
    {
        ThreadPool.QueueUserWorkItem(delegate { lock (sync) Get(lang); });
    }

    public static bool IsWordChar(char c) { return char.IsLetter(c) || c == '\'' || c == '’'; }

    static bool Usable(Dict d, string w, int userCount)
    {
        return d.Rank.ContainsKey(w) || userCount >= NewWordMin;
    }

    static bool Hidden(Dict d, string w) { return !AllowRude && d.Rude.Contains(w); }

    // до n предложения: за започната дума (prefix) или за следваща дума (prefix = "")
    public static List<string> Suggest(string lang, string prefix, string prev, int n)
    {
        List<string> res = new List<string>();
        lock (sync)
        {
            Dict d = Get(lang);
            lang = Norm(lang);
            string p = Langs.Lower(lang, prefix ?? "");
            string pv = string.IsNullOrEmpty(prev) ? null : Langs.Lower(lang, prev);
            Dictionary<string, int> next = null;
            if (pv != null) d.Next.TryGetValue(pv, out next);

            Dictionary<string, double> score = new Dictionary<string, double>(StringComparer.Ordinal);
            if (p.Length == 0)
            {
                // следваща дума: само от научените двойки думи
                if (next == null) return res;
                foreach (KeyValuePair<string, int> kv in next)
                {
                    int uc; d.User.TryGetValue(kv.Key, out uc);
                    if (Usable(d, kv.Key, uc) && !Hidden(d, kv.Key)) score[kv.Key] = kv.Value;
                }
            }
            else
            {
                int found = 0;
                for (int i = 0; i < d.Words.Length && found < 40; i++)
                {
                    string w = d.Words[i];
                    if (w.Length <= p.Length || !w.StartsWith(p, StringComparison.Ordinal) || Hidden(d, w)) continue;
                    found++;
                    score[w] = Score(d, w, i, next);
                }
                foreach (KeyValuePair<string, int> kv in d.User)
                {
                    string w = kv.Key;
                    if (score.ContainsKey(w) || w.Length <= p.Length || !w.StartsWith(p, StringComparison.Ordinal) || Hidden(d, w)) continue;
                    int rank;
                    if (d.Rank.TryGetValue(w, out rank)) score[w] = Score(d, w, rank, next);
                    else if (kv.Value >= NewWordMin) score[w] = Score(d, w, -1, next);
                }
                // поправка на правописа: написаното не е дума и няма как да се допълни -> най-близките думи
                int uc0; d.User.TryGetValue(p, out uc0);
                if (p.Length >= 3 && !Usable(d, p, uc0))
                {
                    // ако има допълвания ("къщ" -> "къщата"), поправката заема само последното място
                    bool hasCompletions = score.Count > 0;
                    double low = 0;
                    foreach (double v in score.Values) low = Math.Min(low, v);
                    List<KeyValuePair<string, int>> fix = hasCompletions && p.Length < 4   // "здр" е просто начало на дума
                        ? new List<KeyValuePair<string, int>>() : Corrections(d, p, hasCompletions ? 1 : n);
                    if (hasCompletions && fix.Count > 0)
                    {
                        // най-слабите допълвания отстъпват място
                        List<KeyValuePair<string, double>> comp = new List<KeyValuePair<string, double>>(score);
                        comp.Sort(delegate (KeyValuePair<string, double> a, KeyValuePair<string, double> b) { return b.Value.CompareTo(a.Value); });
                        for (int i = n - 1; i < comp.Count; i++) score.Remove(comp[i].Key);
                    }
                    for (int i = 0; i < fix.Count; i++)
                    {
                        if (score.ContainsKey(fix[i].Key)) continue;
                        int rank; if (!d.Rank.TryGetValue(fix[i].Key, out rank)) rank = -1;
                        score[fix[i].Key] = hasCompletions ? low - 1
                                          : Score(d, fix[i].Key, rank, next) * (fix[i].Value <= 1 ? 1 : 0.05);
                    }
                }
            }
            List<KeyValuePair<string, double>> all = new List<KeyValuePair<string, double>>(score);
            all.Sort(delegate (KeyValuePair<string, double> a, KeyValuePair<string, double> b)
            {
                int c = b.Value.CompareTo(a.Value);
                return c != 0 ? c : string.CompareOrdinal(a.Key, b.Key);
            });
            for (int i = 0; i < all.Count && res.Count < n; i++)
            {
                string disp;
                res.Add(d.Display.TryGetValue(all[i].Key, out disp) ? disp : all[i].Key);
            }
        }
        return res;
    }

    // най-близките думи от речника (и научените) до сгрешена дума: разлика 1 буква (2 при дълги думи)
    // - разменени, липсващи, излишни или сгрешени букви; по-близките и по-честите са първи
    static List<KeyValuePair<string, int>> Corrections(Dict d, string p, int n)
    {
        int max = p.Length >= 7 ? 2 : 1;
        List<KeyValuePair<string, double>> found = new List<KeyValuePair<string, double>>();
        for (int i = 0; i < d.Words.Length; i++)
        {
            string w = d.Words[i];
            if (Math.Abs(w.Length - p.Length) > max || Hidden(d, w)) continue;
            int dist = Distance(p, w, max);
            if (dist <= max) found.Add(new KeyValuePair<string, double>(w, dist * 1000000.0 + i - 100 * UserCount(d, w)));
        }
        foreach (KeyValuePair<string, int> kv in d.User)
        {
            if (kv.Value < NewWordMin || d.Rank.ContainsKey(kv.Key) || Math.Abs(kv.Key.Length - p.Length) > max) continue;
            int dist = Distance(p, kv.Key, max);
            if (dist > 0 && dist <= max) found.Add(new KeyValuePair<string, double>(kv.Key, dist * 1000000.0 + d.Words.Length - Math.Min(kv.Value, 1000)));
        }
        found.Sort(delegate (KeyValuePair<string, double> a, KeyValuePair<string, double> b) { return a.Value.CompareTo(b.Value); });
        List<KeyValuePair<string, int>> res = new List<KeyValuePair<string, int>>();
        for (int i = 0; i < found.Count && res.Count < n; i++)
            res.Add(new KeyValuePair<string, int>(found[i].Key, (int)(found[i].Value / 1000000.0 + 0.5)));
        return res;
    }

    static int UserCount(Dict d, string w) { int c; return d.User.TryGetValue(w, out c) ? Math.Min(c, 20) : 0; }

    // разстояние на Дамерау-Левенщайн (с размяна на две съседни букви); спира рано над max
    internal static int Distance(string a, string b, int max)
    {
        int n = a.Length, m = b.Length;
        int[,] t = new int[n + 1, m + 1];
        for (int i = 0; i <= n; i++) t[i, 0] = i;
        for (int j = 0; j <= m; j++) t[0, j] = j;
        for (int i = 1; i <= n; i++)
        {
            int rowMin = int.MaxValue;
            for (int j = 1; j <= m; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                int v = Math.Min(Math.Min(t[i - 1, j] + 1, t[i, j - 1] + 1), t[i - 1, j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) v = Math.Min(v, t[i - 2, j - 2] + 1);
                t[i, j] = v;
                if (v < rowMin) rowMin = v;
            }
            if (rowMin > max) return max + 1;
        }
        return t[n, m];
    }

    static double Score(Dict d, string w, int rank, Dictionary<string, int> next)
    {
        double s = rank >= 0 ? 1.0 / (1.0 + rank / 100.0) : 0;
        int uc;
        if (d.User.TryGetValue(w, out uc)) s += 0.25 * Math.Min(uc, 20);
        int nc;
        if (next != null && next.TryGetValue(w, out nc)) s += 0.5 * Math.Min(nc, 10);
        return s;
    }

    // запомня написана дума (и коя дума е била преди нея)
    public static void Learn(string lang, string prev, string word)
    {
        if (!Learnable(word)) return;
        lang = Norm(lang);
        string w = Langs.Lower(lang, word);
        string pv = Learnable(prev) ? Langs.Lower(lang, prev) : null;
        lock (sync)
        {
            Dict d = Get(lang);
            int c; d.User.TryGetValue(w, out c);
            d.User[w] = c + 1;
            if (pv != null)
            {
                Dictionary<string, int> m;
                if (!d.Next.TryGetValue(pv, out m))
                {
                    if (d.Next.Count >= MaxNext) Prune(d);
                    m = new Dictionary<string, int>(StringComparer.Ordinal);
                    d.Next[pv] = m;
                }
                int nc; m.TryGetValue(w, out nc);
                m[w] = nc + 1;
            }
            if (d.User.Count > MaxUser) Prune(d);
            d.Dirty = true;
        }
    }

    // само думи от букви (с апостроф), 2-40 знака, без смесени главни/малки като "pAsS"
    static bool Learnable(string w)
    {
        if (string.IsNullOrEmpty(w) || w.Length < 2 || w.Length > 40) return false;
        int upperInside = 0;
        for (int i = 0; i < w.Length; i++)
        {
            char c = w[i];
            if (!IsWordChar(c)) return false;
            if (i > 0 && char.IsUpper(c)) upperInside++;
        }
        if (!char.IsLetter(w[0]) || !char.IsLetter(w[w.Length - 1])) return false;
        return upperInside == 0 || upperInside == w.Length - 1;
    }

    static void Prune(Dict d)
    {
        List<string> drop = new List<string>();
        foreach (KeyValuePair<string, int> kv in d.User) if (kv.Value <= 1) drop.Add(kv.Key);
        foreach (string k in drop) d.User.Remove(k);
        if (d.Next.Count >= MaxNext)
        {
            List<string> dropN = new List<string>();
            foreach (KeyValuePair<string, Dictionary<string, int>> kv in d.Next)
            {
                int sum = 0; foreach (int v in kv.Value.Values) sum += v;
                if (sum <= 1) dropN.Add(kv.Key);
            }
            foreach (string k in dropN) d.Next.Remove(k);
        }
    }

    public static void Save()
    {
        lock (sync)
        {
            foreach (KeyValuePair<string, Dict> kv in dicts)
            {
                Dict d = kv.Value;
                if (!d.Dirty) continue;
                try
                {
                    Directory.CreateDirectory(App.DataDir);
                    StringBuilder u = new StringBuilder();
                    foreach (KeyValuePair<string, int> w in d.User) u.Append(w.Key).Append('\t').Append(w.Value).Append('\n');
                    WriteAtomic(UserFile(kv.Key), u.ToString());
                    StringBuilder nx = new StringBuilder();
                    foreach (KeyValuePair<string, Dictionary<string, int>> p in d.Next)
                        foreach (KeyValuePair<string, int> w in p.Value)
                            nx.Append(p.Key).Append('\t').Append(w.Key).Append('\t').Append(w.Value).Append('\n');
                    WriteAtomic(NextFile(kv.Key), nx.ToString());
                    d.Dirty = false;
                }
                catch { }
            }
        }
    }

    static void WriteAtomic(string path, string text)
    {
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, text, new UTF8Encoding(false));
        if (File.Exists(path)) File.Delete(path);
        File.Move(tmp, path);
    }

    // изтрива всичко научено (за всички езици)
    public static void Forget()
    {
        lock (sync)
        {
            foreach (Dict d in dicts.Values) { d.User.Clear(); d.Next.Clear(); d.Dirty = false; }
            foreach (LangDef ld in Langs.All)
            {
                string lang = ld.Id;
                try { File.Delete(UserFile(lang)); } catch { }
                try { File.Delete(NextFile(lang)); } catch { }
            }
        }
    }

    // дали фокусът в активната програма е поле за парола (UI Automation, зарежда се динамично)
    static Type aeType;
    static bool uiaTried;
    public static bool FocusIsPassword()
    {
        try
        {
            if (!uiaTried)
            {
                uiaTried = true;
                Assembly a = Assembly.Load("UIAutomationClient, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35");
                aeType = a.GetType("System.Windows.Automation.AutomationElement");
            }
            if (aeType == null) return false;
            object el = aeType.GetProperty("FocusedElement").GetValue(null, null);
            if (el == null) return false;
            object cur = aeType.GetProperty("Current").GetValue(el, null);
            object v = cur.GetType().GetProperty("IsPassword").GetValue(cur, null);
            return v is bool && (bool)v;
        }
        catch { return false; }
    }

    // главни букви като в написаното: "Здр" -> "Здравей", "ЗДР" -> "ЗДРАВЕЙ"; английското "i'm" -> "I'm"
    public static string MatchCase(string word, string typed, string lang)
    {
        if (string.IsNullOrEmpty(word)) return word;
        bool first = !string.IsNullOrEmpty(typed) && char.IsUpper(typed[0]);
        lang = Norm(lang);
        bool all = first && typed.Length > 1 && Langs.Upper(lang, typed) == typed && Langs.Lower(lang, typed) != typed;
        if (all) return Langs.Upper(lang, word);
        if (first || (lang == "en" && word.StartsWith("i'"))) return Langs.Upper(lang, word.Substring(0, 1)) + word.Substring(1);
        return word;
    }
}

// ======================= Клавиатурата =======================
class NoFocusButton : Button
{
    public NoFocusButton()
    {
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        UseMnemonic = false;   // "&" да се вижда като знак
    }
    protected override bool ShowFocusCues { get { return false; } }
}

class NumPadForm : Form
{
    const int WS_EX_TOPMOST = 0x00000008;
    const int WS_EX_NOACTIVATE = 0x08000000;
    const int WM_MOUSEACTIVATE = 0x0021;
    const int MA_NOACTIVATE = 3;

    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);

    // ---------- DPI: само прозорецът на клавиатурата се рисува в реални пиксели ----------
    // (System-aware за нишката само докато се създават прозорецът и бутоните му; таблото,
    //  менюто в трея, настройките и съобщенията остават мащабирани от Windows.)
    static readonly IntPtr DPI_AWARENESS_CONTEXT_UNAWARE = new IntPtr(-1);
    static readonly IntPtr DPI_AWARENESS_CONTEXT_SYSTEM_AWARE = new IntPtr(-2);
    static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);
    const int WM_DPICHANGED = 0x02E0;
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);
    [DllImport("user32.dll")]
    static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
    [DllImport("user32.dll")]
    static extern uint GetDpiForSystem();

    static IntPtr EnterDpi(IntPtr ctx)
    {
        try { return SetThreadDpiAwarenessContext(ctx); }
        catch { return IntPtr.Zero; }   // Windows 7/8 - остава мащабиране от Windows
    }

    // клавиатурата е остра на всеки екран (Windows 10 1703+); иначе - по мащаба на основния екран
    static IntPtr EnterKeypadDpi()
    {
        IntPtr old = EnterDpi(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
        return old != IntPtr.Zero ? old : EnterDpi(DPI_AWARENESS_CONTEXT_SYSTEM_AWARE);
    }

    static IntPtr EnterSystemDpi() { return EnterDpi(DPI_AWARENESS_CONTEXT_SYSTEM_AWARE); }

    static void LeaveDpi(IntPtr old)
    {
        if (old == IntPtr.Zero) return;
        try { SetThreadDpiAwarenessContext(old); } catch { }
    }

    // мащаб спрямо 96 DPI, видян от прозореца на клавиатурата
    float dpiScale = 1f;   // на екрана, на който е клавиатурата
    int winDpi = 96;
    float sysScale = 1f;   // на основния екран: по него са шрифтовете, настройките и таблото
    int sysDpi = 96;
    bool perMonitor;
    Theme theme = Theme.Get("dark");

    // размер по подразбиране на основния вид (логически пиксели при 96 DPI):
    // 2.1.2 беше 150x120, тук е x1.3
    const int DigitsW = 195, DigitsH = 165;   // 2.3.6: +9 за по-високата лента
    const float UnitW = 32f, UnitH = 30f, HeaderH = 24f;

    readonly Settings cfg;
    KeyboardDef kb;
    Panel header;
    Label headerTitle;
    NoFocusButton gear, real;
    Panel keyArea;
    int stickyMods;
    readonly System.Windows.Forms.Timer repeatTimer = new System.Windows.Forms.Timer();
    KeyDef heldKey;
    bool heldConsumed;
    readonly Dictionary<int, Font> fontCache = new Dictionary<int, Font>();
    bool applyingBounds;

    NotifyIcon tray;
    Form panel;
    SettingsForm settingsForm;
    CustomForm customForm;
    HelpForm helpForm;
    ContextMenuStrip kbMenu;
    DateTime panelClosedAt = DateTime.MinValue;
    bool exiting;
    bool startHidden;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= WS_EX_NOACTIVATE;
            if (cfg == null || cfg.TopMost) cp.ExStyle |= WS_EX_TOPMOST;
            return cp;
        }
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_MOUSEACTIVATE)
        {
            m.Result = (IntPtr)MA_NOACTIVATE;
            return;
        }
        if (m.Msg == WM_DPICHANGED && perMonitor)
        {
            m.Result = IntPtr.Zero;
            KeypadDpiChanged((int)((long)m.WParam & 0xFFFF), m.LParam);
            return;
        }
        base.WndProc(ref m);
    }

    protected override void SetVisibleCore(bool value)
    {
        if (startHidden)
        {
            startHidden = false;
            if (!IsHandleCreated) CreateHandle();
            value = false;
        }
        base.SetVisibleCore(value);
    }

    protected override void CreateHandle()
    {
        IntPtr old = EnterKeypadDpi();
        try
        {
            base.CreateHandle();
            CreateChildHandles(this);
        }
        finally { LeaveDpi(old); }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        TitleBarColour();
        LayoutKeys();
    }

    static void CreateChildHandles(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            IntPtr h = c.Handle;
            CreateChildHandles(c);
        }
    }

    // изпълнява действие в контекста на прозореца на клавиатурата (реални пиксели)
    void OnKeypad(MethodInvoker a)
    {
        if (IsHandleCreated) BeginInvoke(a);
        else a();
    }

    public bool OpenSettingsOnStart;

    public NumPadForm(bool hidden, EventWaitHandle showEvent, Settings settings, string forceLayout)
    {
        cfg = settings;
        KeyLayouts.Use(cfg.KeyLayoutFor);
        L.Lang = cfg.Lang;
        if (forceLayout != null && Keyboards.Find(forceLayout) != null) cfg.Layout = forceLayout;
        startHidden = hidden;

        Text = "NumPad";
        Icon = App.LoadIcon(new Size(32, 32));
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        TopMost = cfg.TopMost;
        ShowInTaskbar = false;
        BackColor = Color.FromArgb(32, 32, 32);
        StartPosition = FormStartPosition.Manual;
        Opacity = cfg.Opacity / 100.0;

        theme = Theme.Get(cfg.Theme);
        Predictor.AllowRude = cfg.Rude;
        IntPtr sysCtx = EnterSystemDpi();
        if (sysCtx != IntPtr.Zero)
        {
            try { sysDpi = (int)GetDpiForSystem(); } catch { sysDpi = 96; }
            LeaveDpi(sysCtx);
        }
        sysScale = sysDpi / 96f;
        winDpi = sysDpi;
        dpiScale = sysScale;
        IntPtr pm = EnterDpi(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
        perMonitor = pm != IntPtr.Zero;
        LeaveDpi(pm);
        IntPtr oldCtx = EnterKeypadDpi();
        try
        {
            BuildChrome();
            SetKeyboard(cfg.Layout, false);
        }
        finally { LeaveDpi(oldCtx); }

        BuildTray();

        // за обновяването: дали клавиатурата е на екрана и дали има нова версия на диска
        VisibleChanged += delegate
        {
            if (visibleSignal != null) { visibleSignal.Dispose(); visibleSignal = null; }
            if (Visible) visibleSignal = Signals.Raise(Signals.Visible);
        };
        updateTimer.Interval = 10000;
        updateTimer.Tick += delegate { UpdateTick(); };
        updateTimer.Start();

        repeatTimer.Tick += delegate { RepeatTick(); };
        watchTimer.Interval = 60;
        watchTimer.Tick += delegate { WatchTick(); };
        watchTimer.Start();
        saveTimer.Interval = 15000;
        saveTimer.Tick += delegate { Predictor.Save(); };
        saveTimer.Start();
        FormClosing += OnFormClosing;
        ResizeEnd += delegate
        {
            // след влачене: ако мащабът е останал от другия екран, прозорецът се изравнява
            int d = perMonitor ? Mon.Dpi(Bounds, winDpi) : winDpi;
            if (d != winDpi)
            {
                Size sz = new Size(Width * d / winDpi, Height * d / winDpi);
                SetWinDpi(d);
                Size = sz;
                LayoutHeader(); LayoutBar(); LayoutKeys();
            }
            RememberBounds();
        };
        keyArea.Resize += delegate { LayoutKeys(); };
        Shown += delegate { if (OpenSettingsOnStart) BeginInvoke((MethodInvoker)OpenSettings); };

        Thread t = new Thread(delegate ()
        {
            while (true)
            {
                showEvent.WaitOne();
                for (int i = 0; i < 100 && !IsHandleCreated; i++) Thread.Sleep(50);   // пусната втори път, докато първата още тръгва
                try { BeginInvoke((MethodInvoker)ShowKeypad); } catch { }
            }
        });
        t.IsBackground = true;
        t.Start();
    }

    IDisposable visibleSignal, aliveSignal;
    readonly System.Windows.Forms.Timer updateTimer = new System.Windows.Forms.Timer();
    readonly DateTime startedAt = DateTime.UtcNow;
    public bool RestartForUpdate;

    void UpdateTick()
    {
        if (exiting || !Installer.SamePath(Application.ExecutablePath, App.InstalledExe)) return;
        // работи вече 20 секунди -> тази версия е тръгнала добре
        if (aliveSignal == null && (DateTime.UtcNow - startedAt).TotalSeconds > 20) aliveSignal = Signals.Raise(Signals.Alive(App.Version));
        if (Visible || panel != null || settingsForm != null || customForm != null || helpForm != null) return;
        string disk = App.DiskVersion();
        if (disk == null || disk == App.Version) return;
        if (aliveSignal != null) { aliveSignal.Dispose(); aliveSignal = null; }   // вече не е тази версия, която работи
        RestartForUpdate = true;
        ExitApp();
    }

    // клавиатурата е преместена на екран с друг мащаб (или мащабът е сменен)
    void KeypadDpiChanged(int dpi, IntPtr rect)
    {
        // при нов прозорец на втория екран Windows праща първо мащаба на основния - важи истинският мащаб на екрана
        int real = rect == IntPtr.Zero ? dpi : Mon.Dpi(Bounds, dpi);
        if (real == winDpi || real < 48) return;
        SetWinDpi(real);
        if (!applyingBounds && rect != IntPtr.Zero && real == dpi)
        {
            int[] r = new int[4];
            Marshal.Copy(rect, r, 0, 4);
            applyingBounds = true;
            Bounds = Rectangle.FromLTRB(r[0], r[1], r[2], r[3]);
            applyingBounds = false;
        }
        LayoutHeader();
        LayoutBar();
        LayoutKeys();
        ApplyMenuFont(kbMenu);
    }

    void SetWinDpi(int dpi)
    {
        if (dpi == winDpi) return;
        winDpi = dpi;
        dpiScale = dpi / 96f;
        header.Height = Px(HeaderH);
        suggestBar.Height = Px(BarH);
        MinimumSize = new Size(Px(80), Px(70));
    }

    // менютата на клавиатурата - с размера на екрана, на който е тя
    void ApplyMenuFont(ToolStrip menu)
    {
        if (menu == null || !perMonitor) return;
        Font f = SystemFonts.MenuFont;
        menu.Font = new Font(f.FontFamily, f.SizeInPoints * winDpi / sysDpi, f.Style, GraphicsUnit.Point);
    }

    void TitleBarColour()
    {
        try { int on = theme.Dark ? 1 : 0; DwmSetWindowAttribute(Handle, 20 /* тъмна заглавна лента */, ref on, 4); } catch { }
    }

    void ApplyTheme()
    {
        theme = Theme.Get(cfg.Theme);
        BackColor = theme.Back;
        keyArea.BackColor = theme.Back;
        header.BackColor = theme.Bar;
        suggestBar.BackColor = theme.Bar;
        headerTitle.BackColor = theme.Title;
        headerTitle.ForeColor = theme.Fore;
        foreach (NoFocusButton b in new[] { gear, real })
        {
            b.BackColor = theme.Bar;
            b.ForeColor = theme.Fore;
            b.FlatAppearance.MouseOverBackColor = theme.Hover;
        }
        PaintReal();
        foreach (NoFocusButton b in suggBtn)
        {
            b.BackColor = theme.Suggest;
            b.ForeColor = theme.Fore;
            b.FlatAppearance.BorderSize = theme.Border ? 1 : 0;
            b.FlatAppearance.BorderColor = theme.Fore;
            b.FlatAppearance.MouseOverBackColor = Theme.Shade(theme.Suggest, 0.18f);
            b.FlatAppearance.MouseDownBackColor = Theme.Shade(theme.Suggest, 0.35f);
        }
        if (IsHandleCreated) TitleBarColour();
        RefreshKeyFaces();
    }

    void PaintReal()
    {
        real.BackColor = Sender.RealKeys ? theme.Accent : theme.Bar;
        real.ForeColor = Sender.RealKeys ? theme.AccentFore : theme.Fore;
    }

    int Px(float logical) { return (int)Math.Round(logical * dpiScale); }

    void BuildChrome()
    {
        keyArea = new Panel();
        keyArea.Dock = DockStyle.Fill;
        keyArea.BackColor = BackColor;
        Controls.Add(keyArea);

        BuildSuggestBar();
        Controls.Add(suggestBar);

        header = new Panel();
        header.Dock = DockStyle.Top;
        header.Height = Px(HeaderH);
        Controls.Add(header);

        headerTitle = new Label();
        headerTitle.AutoSize = false;
        headerTitle.TextAlign = ContentAlignment.MiddleCenter;
        headerTitle.UseMnemonic = false;
        headerTitle.AutoEllipsis = true;
        // клик върху името -> списък с видовете клавиатури (смяна направо от клавиатурата)
        headerTitle.Cursor = Cursors.Hand;
        headerTitle.MouseEnter += delegate { headerTitle.BackColor = theme.Accent; headerTitle.ForeColor = theme.AccentFore; };
        headerTitle.MouseLeave += delegate { headerTitle.BackColor = theme.Title; headerTitle.ForeColor = theme.Fore; };
        headerTitle.MouseUp += delegate (object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ShowLayoutMenu(); };
        header.Controls.Add(headerTitle);

        gear = new NoFocusButton();
        gear.Text = "⚙";
        gear.FlatStyle = FlatStyle.Flat;
        gear.FlatAppearance.BorderSize = 0;
        gear.Cursor = Cursors.Hand;
        gear.Padding = Padding.Empty;
        gear.Click += delegate { OpenSettings(); };
        header.Controls.Add(gear);

        real = new NoFocusButton();
        real.Text = "⇄";
        real.FlatStyle = FlatStyle.Flat;
        real.FlatAppearance.BorderSize = 0;
        real.Cursor = Cursors.Hand;
        real.Padding = Padding.Empty;
        real.Click += delegate
        {
            Sender.RealKeys = !Sender.RealKeys;    // само докато програмата работи; при старт е изключено
            PaintReal();
        };
        header.Controls.Add(real);
        SetTips();

        header.Resize += delegate { LayoutHeader(); };

        // десен клик върху клавиатурата -> меню
        kbMenu = new ContextMenuStrip();
        kbMenu.Opening += delegate { FillKbMenu(kbMenu); };
        kbMenu.Items.Add("-");
        keyArea.ContextMenuStrip = kbMenu;
        header.ContextMenuStrip = kbMenu;
        headerTitle.ContextMenuStrip = kbMenu;
        gear.ContextMenuStrip = kbMenu;
        real.ContextMenuStrip = kbMenu;
        suggestBar.ContextMenuStrip = kbMenu;
        foreach (NoFocusButton b in suggBtn) b.ContextMenuStrip = kbMenu;

        // бутонът за езика: десен клик -> отметнатите езици
        langMenu = new ContextMenuStrip();
        langMenu.Items.Add("-");
        langMenu.Opening += delegate { FillLangMenu(); };
        ApplyTheme();
        // тема "Като Windows": сменя се заедно с Windows
        SystemEvents.UserPreferenceChanged += OnUserPreference;
        Disposed += delegate { SystemEvents.UserPreferenceChanged -= OnUserPreference; };
    }

    void OnUserPreference(object s, UserPreferenceChangedEventArgs e)
    {
        if (cfg.Theme == "system" && e.Category == UserPreferenceCategory.General) OnKeypad(ApplyTheme);
    }

    ContextMenuStrip langMenu;
    readonly ToolTip headTips = new ToolTip();

    void SetTips()
    {
        headTips.SetToolTip(gear, L.T("settingsTip"));
        headTips.SetToolTip(headerTitle, L.T("layoutTip"));
        headTips.SetToolTip(real, L.T("realTip"));
    }

    void FillLangMenu()
    {
        ApplyMenuFont(langMenu);
        langMenu.Items.Clear();
        foreach (string id in cfg.Langs)
        {
            LangDef d = Langs.Get(id);
            ToolStripMenuItem it = new ToolStripMenuItem(Langs.Name(d));
            it.Checked = id == cfg.QwertyLang;
            it.Click += delegate { OnKeypad(delegate { SetLang(d.Id); }); };
            langMenu.Items.Add(it);
        }
        langMenu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem more = new ToolStripMenuItem(L.T("langMore"));
        more.Click += delegate { OpenSettings(); };
        langMenu.Items.Add(more);
    }

    bool Iso { get { return KeyLayouts.HasIso(QwertyHkl); } }

    void SetLang(string id)
    {
        if (id == cfg.QwertyLang) return;
        bool iso = Iso;
        cfg.QwertyLang = id;
        cfg.Save();
        dead = null;
        ResetWord();
        if (BarOn) Predictor.Preload(PredLang);
        if (iso != Iso && kb != null && kb.Id == "qwerty") { SetKeyboard("qwerty", true); return; }   // с/без клавиша до левия Shift
        RefreshKeyFaces();
        LayoutKeys();
    }

    void NextLang()
    {
        int i = cfg.Langs.IndexOf(cfg.QwertyLang);
        SetLang(cfg.Langs[(i + 1) % cfg.Langs.Count]);
    }

    // отметнатите езици са променени от Настройки
    public void UiSetLangs(List<string> list)
    {
        cfg.Langs = Langs.Clean(list);
        OnKeypad(delegate
        {
            if (!cfg.Langs.Contains(cfg.QwertyLang)) SetLang(cfg.Langs[0]);
            cfg.Save();
        });
    }

    // избрана е подредба за език (klid = null - както в Windows); прилага се веднага
    public void UiSetKeyLayout(string lang, string klid)
    {
        OnKeypad(delegate
        {
            bool iso = Iso;
            if (klid == null) cfg.KeyLayoutFor.Remove(lang); else cfg.KeyLayoutFor[lang] = klid;
            KeyLayouts.Forget(lang);
            cfg.Save();
            if (lang != cfg.QwertyLang) return;
            dead = null;
            ResetWord();
            if (iso != Iso && kb != null && kb.Id == "qwerty") { SetKeyboard("qwerty", true); return; }
            RefreshKeyFaces();
            LayoutKeys();
        });
    }

    public void UiSetRude(bool on)
    {
        cfg.Rude = on;
        Predictor.AllowRude = on;
        cfg.Save();
        OnKeypad(UpdateSuggestions);
    }

    public void UiSetAutoShow(bool on) { cfg.AutoShow = on; cfg.Save(); }

    public void UiSetTheme(string id)
    {
        cfg.Theme = id;
        cfg.Save();
        OnKeypad(ApplyTheme);
    }

    void FillKbMenu(ContextMenuStrip menu)
    {
        ApplyMenuFont(menu);
        menu.Items.Clear();

        ToolStripMenuItem custom = new ToolStripMenuItem(L.T("customMenu"));
        custom.Font = new Font(menu.Font, FontStyle.Bold);
        custom.Click += delegate { OpenCustom(); };
        menu.Items.Add(custom);

        ToolStripMenuItem settings = new ToolStripMenuItem(L.T("settings"));
        settings.Click += delegate { OpenSettings(); };
        menu.Items.Add(settings);

        menu.Items.Add(LayoutsMenu());
        menu.Items.Add(new ToolStripSeparator());

        ToolStripMenuItem hide = new ToolStripMenuItem(L.T("hide"));
        hide.Click += delegate { OnKeypad(HideKeypad); };
        menu.Items.Add(hide);
    }

    void ShowLayoutMenu()
    {
        ContextMenuStrip m = new ContextMenuStrip();
        ApplyMenuFont(m);
        foreach (string id in Keyboards.Order)
        {
            string lid = id;
            ToolStripMenuItem it = new ToolStripMenuItem(L.T("lay." + id));
            it.Checked = LayoutId == id;
            if (it.Checked) it.Font = new Font(m.Font, FontStyle.Bold);
            it.Click += delegate { UiSetKeyboard(lid); };
            m.Items.Add(it);
        }
        m.Closed += delegate { BeginInvoke((MethodInvoker)delegate { m.Dispose(); }); };
        // позицията - от курсора (менюто е в мащаба на Windows, клавиатурата - в реални пиксели)
        m.Show(Cursor.Position);
    }

    ToolStripMenuItem LayoutsMenu()
    {
        ToolStripMenuItem layouts = new ToolStripMenuItem(L.T("layoutMenu"));
        foreach (string id in Keyboards.Order)
        {
            string lid = id;
            ToolStripMenuItem it = new ToolStripMenuItem(L.T("lay." + id));
            it.Checked = LayoutId == id;
            it.Click += delegate { UiSetKeyboard(lid); };
            layouts.DropDownItems.Add(it);
        }
        return layouts;
    }

    void LayoutHeader()
    {
        int h = header.ClientSize.Height;
        if (h <= 0) return;
        gear.Bounds = new Rectangle(header.ClientSize.Width - (int)(h * 1.6f), 0, (int)(h * 1.6f), h);
        gear.Font = GetFont(h * 0.72f);
        real.Bounds = new Rectangle(gear.Left - (int)(h * 1.4f), 0, (int)(h * 1.4f), h);
        real.Font = GetFont(h * 0.62f);
        // бутонът за смяна на клавиатурата: колкото надписа, но не по-широк от лентата
        headerTitle.Font = GetFont(h * 0.5f, FontStyle.Bold);
        headerTitle.Text = kb == null ? "" : "⌨  " + kb.Name + "  ▾";
        int inset = Math.Max(1, Px(3));
        int avail = Math.Max(0, real.Left - Px(6) - Px(4));
        int tw = TextRenderer.MeasureText(headerTitle.Text, headerTitle.Font).Width + Px(16);
        headerTitle.Bounds = new Rectangle(Px(4), inset, Math.Min(avail, tw), h - 2 * inset);
    }

    // ---------- Вид клавиатура ----------

    Size WindowFrame
    {
        get
        {
            if (IsHandleCreated && Visible && WindowState == FormWindowState.Normal) return Size - ClientSize;
            Size f = SizeFromClientSize(new Size(100, 100)) - new Size(100, 100);
            return new Size((int)Math.Round(f.Width * (double)winDpi / sysDpi), (int)Math.Round(f.Height * (double)winDpi / sysDpi));
        }
    }

    // височината извън редовете с клавиши: рамка + заглавка + отстъпи
    int FixedHeightFor(KeyboardDef k) { return WindowFrame.Height + Px(HeaderH) + Px(6) + BarPx(k); }

    Size LayoutDefaultSize(KeyboardDef k)
    {
        Size frame = WindowFrame;
        if (k.Id == "digits")
        {
            Size s = new Size(Px(DigitsW), Px(DigitsH));
            if (k.ExtraRows > 0 && k.BaseRows > 0)
            {
                float rowH = (s.Height - FixedHeightFor(k)) / k.BaseRows;
                s.Height += (int)Math.Round(rowH * k.ExtraRows);
            }
            return s;
        }
        // външният размер = клавишите + заглавката + рамката на прозореца
        // мултимедийната има цели думи по малко на брой клавиши - по-едра, за да се четат (2.7.0)
        float big = k.Id == "media" ? 1.8f : 1f, wide = k.Id == "media" ? 2.7f : 1f;
        Size r = new Size((int)(k.Cols * UnitW * wide * dpiScale) + Px(6) + frame.Width,
                          (int)(k.Rows * UnitH * big * dpiScale) + Px(6) + Px(HeaderH) + BarPx(k) + frame.Height);
        if (k.Id == "qwerty")
        {
            // стандартната клавиатура: поне 40% от ширината на екрана (като истинска клавиатура), същите пропорции
            int want = MyWork().Width * 40 / 100;
            if (want > r.Width)
            {
                r.Height = (int)Math.Round(r.Height * (double)want / r.Width);
                r.Width = want;
            }
        }
        return r;
    }

    void SetKeyboard(string id, bool rememberCurrent, bool defaultPos = false)
    {
        if (rememberCurrent && kb != null) RememberBounds();
        KeyboardDef k = Keyboards.Create(id, Iso) ?? Keyboards.Create("digits");
        Keyboards.AddCustom(k, cfg.ShowCustom ? cfg.Custom : null);
        kb = k;
        cfg.Layout = k.Id;
        stickyMods = 0;
        dead = null;
        ResetWord();
        if (BarOn) Predictor.Preload(PredLang);
        StopRepeat();

        keyArea.SuspendLayout();
        Control[] old = new Control[keyArea.Controls.Count];
        keyArea.Controls.CopyTo(old, 0);
        keyArea.Controls.Clear();
        foreach (Control c in old) c.Dispose();
        keyArea.Controls.Clear();
        foreach (KeyDef d in kb.Keys)
        {
            KeyDef key = d;
            NoFocusButton b = new NoFocusButton();
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Cursor = Cursors.Hand;
            b.Padding = Padding.Empty;
            b.MouseDown += delegate (object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) PressKey(key); };
            b.MouseUp += delegate (object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ReleaseKey(key); };
            b.MouseCaptureChanged += delegate { if (heldKey == key && !b.Capture) ReleaseKey(key); };
            b.ContextMenuStrip = key.Kind == KeyKind.Lang ? langMenu : kbMenu;
            if (key.Kind == KeyKind.Lang) tips.SetToolTip(b, L.T("langTip"));
            key.Btn = b;
            keyArea.Controls.Add(b);
        }
        keyArea.ResumeLayout(false);
        RefreshKeyFaces();
        // лентата - чак след като бутоните съществуват: показването ѝ преоразмерява keyArea -> LayoutKeys
        suggestBar.Visible = BarFor(k);

        MinimumSize = new Size(Px(80), Px(70));
        ApplyBoundsFor(kb, defaultPos);
        LayoutHeader();
        LayoutKeys();
        cfg.Save();
    }

    readonly ToolTip tips = new ToolTip();

    // работната площ на екрана, на който е (или ще е) клавиатурата
    Rectangle MyWork() { return IsHandleCreated && Visible ? Mon.Work(Bounds) : targetWork; }
    Rectangle targetWork = Mon.PrimaryWork();

    void ApplyBoundsFor(KeyboardDef k, bool defaultPos)
    {
        Rectangle r;
        LayoutState st;
        bool saved = cfg.Layouts.TryGetValue(k.Id, out st) && st.W > 0 && st.H > 0;
        // мащабът на екрана, на който ще се появи - преди да се смятат размерите
        Rectangle target = saved ? new Rectangle(st.X, st.Y, st.W, st.H)
                         : !defaultPos && Width > 0 && Visible ? Bounds : new Rectangle(0, 0, 1, 1);
        if (!Mon.OnAny(target)) target = new Rectangle(0, 0, 1, 1);
        if (perMonitor) SetWinDpi(Mon.Dpi(target, winDpi));
        targetWork = Mon.Work(target);
        Size def = LayoutDefaultSize(k);
        if (saved)
        {
            float f = st.Dpi > 0 ? winDpi / (float)st.Dpi : 1f;
            r = new Rectangle(st.X, st.Y, (int)(st.W * f), (int)(st.H * f));
            bool bar = BarFor(k);
            if (st.Bar != bar)
            {
                // записано с/без лентата с предложения: прозорецът расте/се свива нагоре
                int d = Px(BarH) * (bar ? 1 : -1);
                r.Y -= d;
                r.Height += d;
            }
            if (st.ExtraRows != k.ExtraRows && k.BaseRows > 0)
            {
                // променен брой редове с бутони по избор: същата височина на ред,
                // прозорецът расте/се свива нагоре (долният ръб остава на място)
                int fixedH = FixedHeightFor(k);
                float oldRows = k.BaseRows + Math.Max(0, st.ExtraRows);
                float rowH = Math.Max(4f, (r.Height - fixedH) / oldRows);
                int newH = fixedH + (int)Math.Round(rowH * k.Rows);
                r.Y += r.Height - newH;
                r.Height = newH;
            }
        }
        else
        {
            int scale = st != null && st.Scale >= 50 ? st.Scale : 100;
            Size sz = new Size(def.Width * scale / 100, def.Height * scale / 100);
            if (!defaultPos && Width > 0 && Visible)
            {
                // нов вид - отваря се на мястото на досегашния (долният десен ъгъл остава)
                r = new Rectangle(Right - sz.Width, Bottom - sz.Height, sz.Width, sz.Height);
            }
            else
            {
                Rectangle wa = Mon.PrimaryWork();
                r = new Rectangle(wa.Right - sz.Width - Px(20), wa.Bottom - sz.Height - Px(20), sz.Width, sz.Height);
            }
        }
        r = Clamp(r);
        applyingBounds = true;
        Bounds = r;
        applyingBounds = false;
    }

    static Rectangle Clamp(Rectangle r)
    {
        Rectangle a = Mon.OnAny(r) ? Mon.Work(r) : Mon.PrimaryWork();
        r.Width = Math.Min(r.Width, a.Width);
        r.Height = Math.Min(r.Height, a.Height);
        r.X = Math.Max(a.Left, Math.Min(r.X, a.Right - r.Width));
        r.Y = Math.Max(a.Top, Math.Min(r.Y, a.Bottom - r.Height));
        return r;
    }

    void RememberBounds()
    {
        if (kb == null || applyingBounds || WindowState != FormWindowState.Normal || Width <= 0) return;
        LayoutState st;
        if (!cfg.Layouts.TryGetValue(kb.Id, out st)) { st = new LayoutState(); cfg.Layouts[kb.Id] = st; }
        st.X = Left; st.Y = Top; st.W = Width; st.H = Height; st.Dpi = winDpi; st.ExtraRows = kb.ExtraRows; st.Bar = BarOn;
        Size def = LayoutDefaultSize(kb);
        st.Scale = Math.Max(50, Math.Min(200, (int)Math.Round(100.0 * Width / def.Width)));
        cfg.Save();
        if (settingsForm != null && !settingsForm.IsDisposed)
        {
            int sc = st.Scale;
            settingsForm.BeginInvoke((MethodInvoker)delegate { settingsForm.ShowScale(sc); });
        }
    }

    public int CurrentScale
    {
        get
        {
            LayoutState st;
            if (kb != null && cfg.Layouts.TryGetValue(kb.Id, out st) && st.Scale >= 50) return st.Scale;
            if (kb != null && Width > 0) return Math.Max(50, Math.Min(200, (int)Math.Round(100.0 * Width / LayoutDefaultSize(kb).Width)));
            return 100;
        }
    }

    // ---------- Подреждане и шрифтове (от реалната височина на бутоните) ----------

    void LayoutKeys()
    {
        if (kb == null || keyArea == null || !IsHandleCreated) return;
        foreach (KeyDef k in kb.Keys) if (k.Btn == null || k.Btn.IsDisposed) return;   // бутоните още се създават
        Size cs = keyArea.ClientSize;
        if (cs.Width <= 0 || cs.Height <= 0) return;
        float pad = Px(3);
        float m = Math.Max(1, Px(2) / 2f + 0.5f);
        float uw = (cs.Width - 2 * pad) / kb.Cols;
        float uh = (cs.Height - 2 * pad) / kb.Rows;
        float rowH = uh - 2 * m;   // височина на един обикновен бутон
        keyArea.SuspendLayout();
        foreach (KeyDef k in kb.Keys)
        {
            Rectangle r = Rectangle.Round(new RectangleF(pad + k.X * uw + m, pad + k.Y * uh + m, k.W * uw - 2 * m, k.H * uh - 2 * m));
            k.Btn.Bounds = r;
        }
        keyArea.ResumeLayout(false);

        // еднакъв шрифт в група: единични знаци; думи/комбинации; високи клавиши (Enter)
        Dictionary<int, float> groupPx = new Dictionary<int, float>();
        Dictionary<KeyDef, float> fit = new Dictionary<KeyDef, float>();
        foreach (KeyDef k in kb.Keys)
        {
            float px = k.Style == 3 ? FitCustom(k, rowH) : FitPx(k, rowH);
            fit[k] = px;
            if (k.Style == 3) continue;   // бутоните по избор не влизат в общите групи
            int g = Group(k);
            float cur;
            if (!groupPx.TryGetValue(g, out cur) || px < cur) groupPx[g] = px;
        }
        // бутоните по избор - всеки със свой шрифт, за да не смалява дълъг надпис останалите
        foreach (KeyDef k in kb.Keys) k.Btn.Font = GetFont(k.Style == 3 ? fit[k] : groupPx[Group(k)]);
    }

    static int Group(KeyDef k)
    {
        if (k.H > 1) return 2;
        string t = k.Btn == null ? "" : k.Btn.Text;
        return t.Length <= 1 ? 0 : k.W < 1.2f ? 3 : 1;   // тесните с надпис (Home, PgUp, AltGr) не смаляват Shift и Enter
    }

    // дълъг надпис с интервал: на един или на два реда - което дава по-едър шрифт
    float FitCustom(KeyDef k, float rowH)
    {
        string one = k.Caption ?? "";
        k.Shown = null;
        if (k.Btn != null && k.Btn.Text != one) k.Btn.Text = one;
        float px1 = FitPx(k, rowH);
        int mid = one.Length / 2, cut = -1;
        for (int d = 0; d <= mid && cut < 0; d++)
        {
            if (mid + d < one.Length && one[mid + d] == ' ') cut = mid + d;
            else if (mid - d > 0 && one[mid - d] == ' ') cut = mid - d;
        }
        if (cut <= 0 || k.Btn == null) return px1;
        string two = one.Substring(0, cut).TrimEnd() + "\n" + one.Substring(cut + 1).TrimStart();
        k.Btn.Text = two;
        float px2 = FitPx(k, rowH);
        if (px2 > px1 * 1.1f) { k.Shown = two; return px2; }
        k.Btn.Text = one;
        return px1;
    }

    float FitPx(KeyDef k, float rowH)
    {
        Button b = k.Btn;
        // цифри: ~45% от височината на бутона; високите клавиши (Enter) - малко по-голям шрифт
        float px = 0.45f * rowH * (k.H > 1 ? 1.25f : 1f);
        if (b == null || b.Width <= 0 || b.Height <= 0) return px;
        string text = b.Text;
        if (string.IsNullOrEmpty(text)) return px;
        for (int i = 0; i < 3; i++)
        {
            Font f = GetFont(px);
            Size sz = TextRenderer.MeasureText(text, f, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
            float ratio = Math.Min(Math.Min(0.84f * b.Width, b.Width - 9) / Math.Max(1, sz.Width),   // 9 = вътрешните полета на бутона
                                    0.84f * b.Height / Math.Max(1, sz.Height));
            if (ratio >= 1f) break;
            px = Math.Max(5f, px * ratio);
        }
        return px;
    }

    Font GetFont(float px, FontStyle style = FontStyle.Bold)
    {
        // WinForms превръща шрифта в точки при 96 DPI, а прозорецът рисува при реалния DPI -
        // затова пикселите се превръщат в точки спрямо DPI на основния екран (с него рисува GDI, и на другите екрани)
        float pt = px * 72f / (96f * sysScale);
        int key = (int)Math.Round(pt * 4) * 2 + (style == FontStyle.Bold ? 1 : 0);
        Font f;
        if (!fontCache.TryGetValue(key, out f))
        {
            f = new Font("Segoe UI", Math.Max(1f, key / 2 / 4f), style, GraphicsUnit.Point);
            fontCache[key] = f;
        }
        return f;
    }

    // ---------- Надписи и цветове на клавишите ----------

    IntPtr QwertyHkl { get { return KeyLayouts.For(cfg.QwertyLang); } }

    void RefreshKeyFaces()
    {
        if (kb == null) return;
        bool caps = KeyLayouts.CapsOn;
        bool shift = (stickyMods & Mods.Shift) != 0;
        bool altgr = AltGrOn(stickyMods);
        foreach (KeyDef k in kb.Keys)
        {
            Button b = k.Btn;
            if (b == null) continue;
            string text = k.Shown ?? k.Caption;
            Color back = k.Style == 1 ? theme.Enter
                       : k.Style == 2 ? theme.KeyAlt
                       : k.Style == 3 ? theme.Custom     // бутон по избор
                       : theme.Key;
            Color fore = k.Style == 1 ? theme.EnterFore : theme.Fore;
            bool on = false;
            switch (k.Kind)
            {
                case KeyKind.Char:
                    bool isDead;
                    text = KeyLayouts.CharFor(k.Vk, shift, caps, altgr, QwertyHkl, out isDead) ?? "";
                    on = dead == k;   // ударението чака буква
                    break;
                case KeyKind.Mod:
                    on = (stickyMods & k.Mod) != 0;
                    break;
                case KeyKind.Caps:
                    on = caps;
                    break;
                case KeyKind.Lang:
                    text = Langs.Get(cfg.QwertyLang).Badge;
                    break;
            }
            if (b.Text != text) b.Text = text;
            if (on) { back = theme.Accent; fore = theme.AccentFore; }
            b.BackColor = back;
            b.ForeColor = fore;
            b.FlatAppearance.BorderSize = theme.Border ? 1 : 0;
            b.FlatAppearance.BorderColor = theme.Fore;
            b.FlatAppearance.MouseOverBackColor = Theme.Shade(back, 0.13f);
            b.FlatAppearance.MouseDownBackColor = Theme.Shade(back, 0.3f);
        }
    }

    // ---------- Натискане, залепващи модификатори, автоматично повторение ----------

    // AltGr или Ctrl+Alt (както при истинската клавиатура)
    static bool AltGrOn(int mods)
    { return (mods & Mods.AltGr) != 0 || (mods & (Mods.Ctrl | Mods.Alt | Mods.Win)) == (Mods.Ctrl | Mods.Alt); }

    KeyDef dead;              // натиснатото ударение, което чака буква
    bool deadShift, deadAlt;
    string deadText;

    void PressKey(KeyDef k)
    {
        StopRepeat();
        switch (k.Kind)
        {
            case KeyKind.Mod:
                stickyMods ^= k.Mod;
                RefreshKeyFaces();
                LayoutKeys();
                return;
            case KeyKind.Lang:
                // след края на щракването: клавишите може да се създадат наново
                BeginInvoke((MethodInvoker)NextLang);
                return;
            case KeyKind.Caps:
                Sender.Combo(0, VK.CAPITAL);
                System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                t.Interval = 60;
                t.Tick += delegate { t.Stop(); t.Dispose(); RefreshKeyFaces(); LayoutKeys(); };
                t.Start();
                return;
        }
        heldKey = k;
        heldConsumed = true;
        Fire(k);
        if (k.Repeat && dead == null)
        {
            repeatTimer.Interval = 450;
            repeatTimer.Start();
        }
        else ReleaseHeld();
    }

    void RepeatTick()
    {
        if (heldKey == null) { StopRepeat(); return; }
        repeatTimer.Interval = 55;
        Fire(heldKey);
    }

    void ReleaseKey(KeyDef k)
    {
        if (heldKey != k) return;
        ReleaseHeld();
    }

    void ReleaseHeld()
    {
        StopRepeat();
        heldKey = null;
        if (heldConsumed && stickyMods != 0)
        {
            stickyMods = 0;    // модификаторите важат само за един клавиш
            RefreshKeyFaces();
            LayoutKeys();
        }
        heldConsumed = false;
    }

    void StopRepeat() { repeatTimer.Stop(); }

    void Fire(KeyDef k)
    {
        int mods = stickyMods;
        bool combo = (mods & (Mods.Ctrl | Mods.Alt | Mods.Win)) != 0;
        string typed = null;   // буквата/знакът, въведен от клавиша (за предвиждането)
        if (dead != null && !(k.Kind == KeyKind.Char && (!combo || AltGrOn(mods))))
        {
            // чакащо ударение, а не идва буква: интервал -> самият знак, Backspace -> отказ
            string mark = deadText;
            dead = null;
            RefreshKeyFaces();
            if (k.Kind == KeyKind.Key && !combo && k.Vk == VK.BACK) return;
            if (k.Kind == KeyKind.Key && !combo && k.Vk == VK.SPACE) { Sender.Text(mark, QwertyHkl); ResetWord(); return; }
        }
        switch (k.Kind)
        {
            case KeyKind.Key:
                Sender.Combo(k.FixedMods | mods, k.Vk);
                break;
            case KeyKind.Special:
                if (k.Special == "lock") Sender.LockWorkStation();
                break;
            case KeyKind.Text:
                {
                    ushort vk; int sh;
                    if (combo && k.Text.Length == 1 && KeyLayouts.VkFor(k.Text[0], out vk, out sh))
                        Sender.Combo(mods | sh, vk);
                    else
                        Sender.Text(k.Text, QwertyHkl);
                    break;
                }
            case KeyKind.Char:
                {
                    bool altgr = AltGrOn(mods), shift = (mods & Mods.Shift) != 0, isDead = false;
                    string s = combo && !altgr ? null
                             : KeyLayouts.CharFor(k.Vk, shift, KeyLayouts.CapsOn, altgr, QwertyHkl, out isDead);
                    if (cfg.QwertyLang == "en") isDead = false;   // US-International: апострофът и кавичките се пишат веднага
                    if (s == null && (mods & Mods.AltGr) != 0) return;   // с AltGr този клавиш няма знак
                    if (dead != null)
                    {
                        s = KeyLayouts.Compose(dead.Vk, deadShift, deadAlt, k.Vk, shift, KeyLayouts.CapsOn, altgr, QwertyHkl) ?? deadText + s;
                        dead = null;
                        RefreshKeyFaces();
                    }
                    else if (isDead)
                    {
                        dead = k; deadShift = shift; deadAlt = altgr; deadText = s;
                        RefreshKeyFaces();
                        return;
                    }
                    if (s != null) { Sender.Text(s, QwertyHkl); typed = s; combo = false; }
                    else Sender.Combo(mods, k.Vk);   // Ctrl+C, Alt+F и т.н. - по физическия клавиш
                    break;
                }
        }
        Track(k, combo, typed);
    }

    // ---------- Настройки ----------

    public Settings Config { get { return cfg; } }
    public string LayoutId { get { return kb == null ? "digits" : kb.Id; } }

    public void OpenSettings()
    {
        if (settingsForm != null && !settingsForm.IsDisposed)
        {
            settingsForm.Activate();
            return;
        }
        // настройките също се рисуват в реални пиксели (координатите се мащабират по DPI)
        IntPtr old = EnterDpi(DPI_AWARENESS_CONTEXT_SYSTEM_AWARE);
        try
        {
            settingsForm = new SettingsForm(this, sysScale);
            settingsForm.FormClosed += delegate { settingsForm = null; };
            settingsForm.Show();
            CenterOnMyScreen(settingsForm);
            settingsForm.Activate();
        }
        finally { LeaveDpi(old); }
    }

    // прозорецът се отваря в средата на екрана, на който е клавиатурата, и винаги се вижда целият
    void CenterOnMyScreen(Form f)
    {
        Rectangle wa = (Visible ? Screen.FromControl(this) : Screen.PrimaryScreen).WorkingArea;
        int w = Math.Min(f.Width, wa.Width), h = Math.Min(f.Height, wa.Height);
        f.Bounds = new Rectangle(wa.Left + (wa.Width - w) / 2, wa.Top + (wa.Height - h) / 2, w, h);
    }

    public void OpenCustom()
    {
        if (customForm != null && !customForm.IsDisposed)
        {
            customForm.Activate();
            return;
        }
        IntPtr old = EnterSystemDpi();
        try
        {
            customForm = new CustomForm(this, sysScale);
            customForm.FormClosed += delegate { customForm = null; };
            customForm.Show();
            CenterOnMyScreen(customForm);
            customForm.Activate();
        }
        finally { LeaveDpi(old); }
    }

    public void OpenHelp()
    {
        if (helpForm != null && !helpForm.IsDisposed) { helpForm.Activate(); return; }
        IntPtr old = EnterSystemDpi();
        try
        {
            helpForm = new HelpForm(sysScale);
            helpForm.FormClosed += delegate { helpForm = null; };
            helpForm.Show();
            CenterOnMyScreen(helpForm);
            helpForm.Activate();
        }
        finally { LeaveDpi(old); }
    }

    // инсталаторът моли програмата да излезе
    public void WatchQuit(EventWaitHandle quit)
    {
        Thread t = new Thread(delegate ()
        {
            quit.WaitOne();
            try { BeginInvoke((MethodInvoker)delegate { if (!exiting) ExitApp(); }); } catch { }
        });
        t.IsBackground = true;
        t.Start();
    }

    // бутоните по избор са променени - клавиатурата се преподрежда веднага
    public void UiCustomChanged()
    {
        // записани промени в бутоните по избор -> показват се (ако са били скрити от Настройки)
        if (!cfg.ShowCustom) { cfg.ShowCustom = true; cfg.Save(); }
        RelayoutCustom();
    }

    void RelayoutCustom()
    {
        OnKeypad(delegate
        {
            if (kb == null) return;
            IntPtr old = EnterKeypadDpi();
            try
            {
                RememberBounds();          // текущият размер - с досегашния брой редове
                SetKeyboard(kb.Id, false); // новият брой редове -> нова височина
            }
            finally { LeaveDpi(old); }
            if (!Visible) ShowKeypad();
        });
    }

    public void UiSetKeyboard(string id)
    {
        OnKeypad(delegate
        {
            SetKeyboard(id, true);
            if (!Visible) ShowKeypad();
        });
    }

    public void UiSetScale(int pct)
    {
        OnKeypad(delegate
        {
            if (kb == null) return;
            pct = Math.Max(50, Math.Min(200, pct));
            Size def = LayoutDefaultSize(kb);
            Size sz = new Size(def.Width * pct / 100, def.Height * pct / 100);
            Rectangle r = Clamp(new Rectangle(Right - sz.Width, Bottom - sz.Height, sz.Width, sz.Height));
            applyingBounds = true;
            Bounds = r;
            applyingBounds = false;
            LayoutState st;
            if (!cfg.Layouts.TryGetValue(kb.Id, out st)) { st = new LayoutState(); cfg.Layouts[kb.Id] = st; }
            st.X = Left; st.Y = Top; st.W = Width; st.H = Height; st.Dpi = winDpi; st.Scale = pct; st.ExtraRows = kb.ExtraRows; st.Bar = BarOn;
            cfg.Save();
        });
    }

    public void UiSetOpacity(int pct)
    {
        cfg.Opacity = Math.Max(50, Math.Min(100, pct));
        OnKeypad(delegate { Opacity = cfg.Opacity / 100.0; });
        cfg.Save();
    }

    public void UiSetTopMost(bool on)
    {
        cfg.TopMost = on;
        OnKeypad(delegate { TopMost = on; });
        cfg.Save();
    }

    public void UiSetLanguage(string lang)
    {
        cfg.Lang = UiLangs.Known(lang) ? lang : "en";
        L.Lang = cfg.Lang;
        cfg.Save();
        OnKeypad(delegate { RefreshKeyFaces(); LayoutHeader(); LayoutKeys(); SetTips(); });
    }

    public void UiResetDefaults()
    {
        cfg.Layouts.Clear();
        cfg.Lang = App.DefaultLang; L.Lang = cfg.Lang;
        cfg.TopMost = true;
        cfg.Opacity = 100;
        cfg.Langs = Langs.Defaults();
        cfg.QwertyLang = cfg.Langs[0];
        cfg.Rude = false; Predictor.AllowRude = false;
        cfg.AutoShow = false;
        cfg.Theme = "dark";
        cfg.Predict = true;
        cfg.Learn = true;
        cfg.ShowCustom = true;
        if (File.Exists(App.InstalledExe)) App.SetAutoStart(true, App.InstalledExe);   // само инсталираната; "Само стартирай" не се записва в Windows
        OnKeypad(delegate
        {
            TopMost = true;
            Opacity = 1.0;
            foreach (string id in new List<string>(cfg.KeyLayoutFor.Keys)) { cfg.KeyLayoutFor.Remove(id); KeyLayouts.Forget(id); }
            ApplyTheme();
            kb = null;
            SetKeyboard("qwerty", false, true);
        });
    }

    public void UiSetPredict(bool on)
    {
        OnKeypad(delegate
        {
            if (cfg.Predict == on) return;
            bool was = BarOn;
            cfg.Predict = on;
            bool bar = BarOn;
            ResetWord();
            if (on) Predictor.Preload(PredLang);
            if (bar != was && kb != null)
            {
                // лентата се добавя/маха над клавишите: прозорецът расте/се свива нагоре
                int d = Px(BarH) * (bar ? 1 : -1);
                suggestBar.Visible = bar;
                Rectangle r = Clamp(new Rectangle(Left, Top - d, Width, Height + d));
                applyingBounds = true;
                Bounds = r;
                applyingBounds = false;
                RememberBounds();
                LayoutBar();
            }
            cfg.Save();
        });
    }

    public void UiSetShowCustom(bool on)
    {
        if (cfg.ShowCustom == on) return;
        cfg.ShowCustom = on;
        cfg.Save();
        RelayoutCustom();    // клавиатурата се преподрежда с/без редовете с бутони по избор
    }

    public void UiSetLearn(bool on)
    {
        cfg.Learn = on;
        cfg.Save();
    }

    public void UiForget()
    {
        Predictor.Forget();
        OnKeypad(ResetWord);
    }

    // ---------- Предвиждане на текст: лента с 3 предложения над стандартната клавиатура ----------
    const float BarH = 26f;
    Panel suggestBar;
    readonly NoFocusButton[] suggBtn = new NoFocusButton[3];
    readonly string[] suggWord = new string[3];
    string word = "";            // започнатата дума (буквите, натиснати от NumPad)
    string prevWord;             // предишната дума - за предлагане на следваща
    string undoWord, undoPrev;   // Backspace веднага след интервал връща думата
    IntPtr wordWindow = IntPtr.Zero;
    bool mouseWasDown;
    readonly System.Windows.Forms.Timer watchTimer = new System.Windows.Forms.Timer();
    readonly System.Windows.Forms.Timer saveTimer = new System.Windows.Forms.Timer();

    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int X; public int Y; }
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")]
    static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")]
    static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

    bool BarFor(KeyboardDef k) { return cfg != null && cfg.Predict && k != null && k.Id == "qwerty"; }
    bool BarOn { get { return BarFor(kb); } }
    int BarPx(KeyboardDef k) { return BarFor(k) ? Px(BarH) : 0; }
    string PredLang { get { return cfg.QwertyLang; } }

    void BuildSuggestBar()
    {
        suggestBar = new Panel();
        suggestBar.Dock = DockStyle.Top;
        suggestBar.Height = Px(BarH);
        suggestBar.Visible = false;
        for (int i = 0; i < suggBtn.Length; i++)
        {
            int idx = i;
            NoFocusButton b = new NoFocusButton();
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Padding = Padding.Empty;
            b.AutoEllipsis = true;
            b.Click += delegate { AcceptSuggestion(idx); };
            suggBtn[i] = b;
            suggestBar.Controls.Add(b);
        }
        suggestBar.Resize += delegate { LayoutBar(); };
    }

    void LayoutBar()
    {
        if (suggestBar == null) return;
        Size cs = suggestBar.ClientSize;
        if (cs.Width <= 0 || cs.Height <= 0) return;
        int pad = Px(3), gap = Math.Max(1, Px(2)), top = Math.Max(1, Px(2));
        float w = (cs.Width - 2 * pad - gap * (suggBtn.Length - 1)) / (float)suggBtn.Length;
        Font f = GetFont(Math.Max(6f, (cs.Height - top) * 0.5f), FontStyle.Regular);
        for (int i = 0; i < suggBtn.Length; i++)
        {
            int x = pad + (int)Math.Round(i * (w + gap));
            suggBtn[i].Bounds = new Rectangle(x, top, (int)Math.Round(w), cs.Height - top);
            suggBtn[i].Font = f;
        }
    }

    void UpdateSuggestions()
    {
        if (suggestBar == null) return;
        List<string> list = BarOn ? Predictor.Suggest(PredLang, word, prevWord, suggBtn.Length) : new List<string>();
        for (int i = 0; i < suggBtn.Length; i++)
        {
            string w = i < list.Count ? list[i] : null;
            suggWord[i] = w;
            string t = w == null ? "" : Predictor.MatchCase(w, word, PredLang);
            if (suggBtn[i].Text != t) suggBtn[i].Text = t;
            suggBtn[i].Cursor = w == null ? Cursors.Default : Cursors.Hand;
        }
    }

    void ResetWord()
    {
        word = "";
        prevWord = null;
        undoWord = null;
        UpdateSuggestions();
    }

    // след всеки клавиш: следи започнатата дума
    void Track(KeyDef k, bool combo, string typed)
    {
        if (!BarOn) return;
        IntPtr fg = GetForegroundWindow();
        if (fg != wordWindow) { word = ""; prevWord = null; undoWord = null; wordWindow = fg; }
        bool plain = !combo && k.FixedMods == 0;
        if (!plain || k.Kind == KeyKind.Special) { ResetWord(); return; }
        if (k.Kind == KeyKind.Char && typed != null)
        {
            bool letters = typed.Length > 0 && (word.Length > 0 || char.IsLetter(typed[0]));
            foreach (char c in typed) if (!Predictor.IsWordChar(c)) letters = false;
            if (letters) { word += typed; undoWord = null; }
            else
            {
                // препинателен знак: думата свършва (след цифра - не се учи)
                if (word.Length > 0 && !char.IsDigit(typed[0])) LearnWord(prevWord, word);
                word = ""; prevWord = null; undoWord = null;
            }
        }
        else if (k.Kind == KeyKind.Key && k.Vk == VK.SPACE)
        {
            if (word.Length > 0)
            {
                LearnWord(prevWord, word);
                undoWord = word; undoPrev = prevWord;
                prevWord = word; word = "";
            }
            else { prevWord = null; undoWord = null; }
        }
        else if (k.Kind == KeyKind.Key && k.Vk == VK.BACK)
        {
            if (word.Length > 0) word = word.Substring(0, word.Length - 1);
            else if (undoWord != null) { word = undoWord; prevWord = undoPrev; undoWord = null; }
            else prevWord = null;
        }
        else if (k.Kind == KeyKind.Key && (k.Vk == VK.RETURN || k.Vk == VK.TAB))
        {
            if (word.Length > 0) LearnWord(prevWord, word);
            ResetWord();
            return;
        }
        else { ResetWord(); return; }   // стрелки, Esc, Del, текстови бутони и др.
        UpdateSuggestions();
    }

    void AcceptSuggestion(int i)
    {
        if (!BarOn || i < 0 || i >= suggWord.Length || suggWord[i] == null) return;
        string shown = Predictor.MatchCase(suggWord[i], word, PredLang);
        // ако написаното е началото на думата - само допълва; иначе (напр. "i" -> "I'm") трие и пише цялата
        if (shown.StartsWith(word, StringComparison.Ordinal)) Sender.Text(shown.Substring(word.Length) + " ", QwertyHkl);
        else
        {
            if (word.Length > 0) Sender.Repeat(VK.BACK, word.Length);
            Sender.Text(shown + " ", QwertyHkl);
        }
        LearnWord(prevWord, shown);
        undoWord = shown; undoPrev = prevWord;
        prevWord = shown; word = "";
        wordWindow = GetForegroundWindow();
        if (stickyMods != 0) { stickyMods = 0; RefreshKeyFaces(); LayoutKeys(); }
        UpdateSuggestions();
    }

    void LearnWord(string prev, string w)
    {
        if (!cfg.Learn) return;
        string lang = PredLang;
        ThreadPool.QueueUserWorkItem(delegate
        {
            if (Predictor.FocusIsPassword()) return;   // в полета за парола нищо не се учи
            Predictor.Learn(lang, prev, w);
        });
    }

    // щракване с мишката извън NumPad или смяна на прозореца -> курсорът е другаде, думата се забравя
    void WatchTick()
    {
        bool down = (GetAsyncKeyState(0x01) & 0x8000) != 0 || (GetAsyncKeyState(0x02) & 0x8000) != 0;
        bool active = BarOn && (word.Length > 0 || prevWord != null || undoWord != null);
        if (active)
        {
            if (down && !mouseWasDown && !CursorOverOwnWindow()) ResetWord();
            else if (GetForegroundWindow() != wordWindow) ResetWord();
        }
        if (cfg.AutoShow && !Visible && !exiting && mouseWasDown && !down && !CursorOverOwnWindow()) LookForTextField();
        mouseWasDown = down;
    }

    bool looking;

    // щракнато е в поле за писане -> клавиатурата се показва (само с включена настройка)
    void LookForTextField()
    {
        if (looking) return;
        looking = true;
        ThreadPool.QueueUserWorkItem(delegate
        {
            bool found = false;
            Rectangle where = Rectangle.Empty;
            IntPtr old = EnterKeypadDpi();
            try
            {
                POINT p;
                if (GetCursorPos(out p))
                {
                    Thread.Sleep(180);   // програмата да премести фокуса
                    found = TextFocus.At(new Point(p.X, p.Y), out where);
                }
            }
            catch { }
            finally { LeaveDpi(old); looking = false; }
            if (found) try { BeginInvoke((MethodInvoker)delegate { if (!Visible && !exiting) { ShowKeypad(); StepAside(where); } }); } catch { }
        });
    }

    // да не закрива полето: под него или над него, ако има място
    void StepAside(Rectangle field)
    {
        if (field.IsEmpty || !Bounds.IntersectsWith(field)) return;
        Rectangle wa = Mon.Work(Bounds);
        int gap = Px(8);
        int y = field.Bottom + gap + Height <= wa.Bottom ? field.Bottom + gap
              : field.Top - gap - Height >= wa.Top ? field.Top - gap - Height : Top;
        applyingBounds = true;
        Top = y;
        applyingBounds = false;
    }

    static bool CursorOverOwnWindow()
    {
        try
        {
            POINT p;
            if (!GetCursorPos(out p)) return false;
            IntPtr h = WindowFromPoint(p);
            if (h == IntPtr.Zero) return false;
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            return pid == (uint)Process.GetCurrentProcess().Id;
        }
        catch { return false; }
    }

    // ---------- Трей: ляв бутон = табло, десен бутон = меню ----------

    void BuildTray()
    {
        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Opening += delegate { FillMenu(menu); };
        menu.Items.Add("-");   // за да се покаже менюто; съдържанието се попълва при отваряне

        tray = new NotifyIcon();
        tray.Icon = App.LoadIcon(SystemInformation.SmallIconSize);
        tray.Text = "NumPad " + App.Version;
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        tray.MouseClick += delegate (object s, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            // клик върху иконата, докато таблото е отворено -> само го затваря
            if ((DateTime.Now - panelClosedAt).TotalMilliseconds < 300) return;
            OnKeypad(ToggleKeypad);
        };
    }

    void FillMenu(ContextMenuStrip menu)
    {
        menu.Items.Clear();

        ToolStripMenuItem toggle = new ToolStripMenuItem(Visible ? L.T("hide") : L.T("show"));
        toggle.Font = new Font(toggle.Font, FontStyle.Bold);
        toggle.Click += delegate { OnKeypad(ToggleKeypad); };
        menu.Items.Add(toggle);

        ToolStripMenuItem settings = new ToolStripMenuItem(L.T("settings"));
        settings.Click += delegate { OpenSettings(); };
        menu.Items.Add(settings);

        ToolStripMenuItem custom = new ToolStripMenuItem(L.T("customMenu"));
        custom.Click += delegate { OpenCustom(); };
        menu.Items.Add(custom);

        menu.Items.Add(LayoutsMenu());

        ToolStripMenuItem auto = new ToolStripMenuItem(L.T("autostart"));
        auto.Checked = App.IsAutoStart();
        auto.Click += delegate { App.SetAutoStart(!App.IsAutoStart()); };
        menu.Items.Add(auto);

        ToolStripMenuItem panelItem = new ToolStripMenuItem(L.T("panel"));
        panelItem.Click += delegate { ShowPanel(); };
        menu.Items.Add(panelItem);

        ToolStripMenuItem help = new ToolStripMenuItem(L.T("help"));
        help.Click += delegate { OpenHelp(); };
        menu.Items.Add(help);

        menu.Items.Add(new ToolStripSeparator());

        ToolStripMenuItem donate = new ToolStripMenuItem("❤ " + L.T("support"));
        donate.ForeColor = Color.FromArgb(46, 125, 50);
        foreach (int a in App.DonateAmounts)
        {
            int amount = a;
            ToolStripMenuItem di = new ToolStripMenuItem(string.Format(L.T("donateN"), amount));
            di.Click += delegate { App.OpenUrl(App.DonateLink(amount)); };
            donate.DropDownItems.Add(di);
        }
        ToolStripMenuItem other = new ToolStripMenuItem(L.T("otherSum"));
        other.Click += delegate { App.OpenUrl(App.DonateUrl); };
        donate.DropDownItems.Add(new ToolStripSeparator());
        donate.DropDownItems.Add(other);
        menu.Items.Add(donate);

        menu.Items.Add(new ToolStripSeparator());

        ToolStripMenuItem exitItem = new ToolStripMenuItem(L.T("exit"));
        exitItem.Click += delegate { ExitApp(); };
        menu.Items.Add(exitItem);
    }

    void ShowPanel()
    {
        if (panel != null && !panel.IsDisposed) { panel.Close(); return; }

        // таблото се рисува в реални пиксели като настройките: всички размери и шрифтове се мащабират по DPI
        IntPtr oldCtx = EnterDpi(DPI_AWARENESS_CONTEXT_SYSTEM_AWARE);
        try { BuildPanel(); }
        finally { LeaveDpi(oldCtx); }
    }

    void BuildPanel()
    {
        float S = sysScale > 0 ? sysScale : 1f;
        Func<int, int> P = delegate (int v) { return (int)Math.Round(v * S); };
        int W = P(250);
        int M = P(10);
        // по-широко, ако някой надпис не се събира на избрания език
        Font measure = App.UiFont(9f, S);
        foreach (string t in new[] { L.T("hide"), L.T("show"), L.T("exitApp"), L.T("freeText"), L.T("otherLink") })
            W = Math.Max(W, Ui.TextWidth(t, measure) + 2 * M + P(8));
        W = Math.Max(W, Ui.TextWidth(L.T("autostart"), measure) + P(20) + 2 * M);
        Color bg = Color.FromArgb(32, 32, 32);
        Color card = Color.FromArgb(55, 55, 55);
        Color heart = Color.FromArgb(76, 175, 80);
        Color gray = Color.FromArgb(170, 170, 170);

        Form p = new Form();
        p.FormBorderStyle = FormBorderStyle.None;
        p.ShowInTaskbar = false;
        p.TopMost = true;
        p.StartPosition = FormStartPosition.Manual;
        p.AutoScaleMode = AutoScaleMode.None;
        p.BackColor = bg;
        p.ForeColor = Color.White;
        p.Font = App.UiFont(9f, S);
        p.Paint += delegate (object s, PaintEventArgs e)
        {
            using (Pen pen = new Pen(Color.FromArgb(80, 80, 80)))
                e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
        };

        int y = M;

        PictureBox logo = new PictureBox();
        logo.Image = App.LoadIconImage(P(24));
        logo.SizeMode = PictureBoxSizeMode.Zoom;
        logo.Bounds = new Rectangle(M, y, P(24), P(24));
        p.Controls.Add(logo);

        Label title = new Label();
        title.Text = "NumPad";
        title.Font = App.UiFont(11f, S, FontStyle.Bold);
        title.AutoSize = true;
        title.Location = new Point(M + P(30), y + P(1));
        p.Controls.Add(title);

        Label ver = new Label();
        ver.Text = "v" + App.Version;
        ver.ForeColor = gray;
        ver.Font = App.UiFont(9f, S);
        ver.AutoSize = true;
        ver.Location = new Point(M + P(100), y + P(5));
        p.Controls.Add(ver);

        Button close = PanelButton("✕", bg);
        close.Font = App.UiFont(9f, S);
        close.Bounds = new Rectangle(W - M - P(24), y, P(24), P(24));
        close.Click += delegate { p.Close(); };
        p.Controls.Add(close);
        y += P(32);

        Button toggle = PanelButton(Visible ? L.T("hide") : L.T("show"),
                                    Color.FromArgb(0, 102, 204));
        toggle.Font = App.UiFont(9f, S);
        toggle.Bounds = new Rectangle(M, y, W - 2 * M, P(28));
        toggle.Click += delegate { p.Close(); OnKeypad(ToggleKeypad); };
        p.Controls.Add(toggle);
        y += P(34);

        CheckBox auto = new CheckBox();
        auto.Text = L.T("autostart");
        auto.Font = App.UiFont(9f, S);
        auto.Checked = App.IsAutoStart();
        auto.AutoSize = true;
        auto.Location = new Point(M, y);
        auto.CheckedChanged += delegate { App.SetAutoStart(auto.Checked); };
        p.Controls.Add(auto);
        y += P(26);

        y = Separator(p, y, W, M, S);

        Label dTitle = new Label();
        dTitle.Text = "❤  " + L.T("support");
        dTitle.ForeColor = heart;
        dTitle.Font = App.UiFont(9.5f, S, FontStyle.Bold);
        dTitle.AutoSize = true;
        dTitle.Location = new Point(M, y);
        p.Controls.Add(dTitle);
        y += P(22);

        Label dText = new Label();
        dText.Text = L.T("freeText");
        dText.ForeColor = gray;
        dText.Font = App.UiFont(9f, S);
        dText.AutoSize = false;
        dText.Bounds = new Rectangle(M, y, W - 2 * M, P(20));
        p.Controls.Add(dText);
        y += P(22);

        int n = App.DonateAmounts.Length;
        int gap = P(4);
        int bw = (W - 2 * M - (n - 1) * gap) / n;
        for (int i = 0; i < n; i++)
        {
            int amount = App.DonateAmounts[i];
            Button b = PanelButton(amount + " €", card);
            b.Font = App.UiFont(9.5f, S, FontStyle.Bold);
            b.Bounds = new Rectangle(M + i * (bw + gap), y, bw, P(28));
            b.Click += delegate { p.Close(); App.OpenUrl(App.DonateLink(amount)); };
            p.Controls.Add(b);
        }
        y += P(34);

        LinkLabel otherLink = new LinkLabel();
        otherLink.Text = L.T("otherLink");
        otherLink.Font = App.UiFont(9f, S);
        otherLink.LinkColor = Color.FromArgb(110, 170, 255);
        otherLink.ActiveLinkColor = Color.White;
        otherLink.AutoSize = true;
        otherLink.Location = new Point(M, y);
        otherLink.LinkClicked += delegate { p.Close(); App.OpenUrl(App.DonateUrl); };
        p.Controls.Add(otherLink);
        y += P(22);

        y = Separator(p, y, W, M, S);

        Button exit = PanelButton(L.T("exitApp"), Color.FromArgb(64, 64, 64));
        exit.Font = App.UiFont(9f, S);
        exit.Bounds = new Rectangle(M, y, W - 2 * M, P(26));
        exit.Click += delegate { p.Close(); ExitApp(); };
        p.Controls.Add(exit);
        y += P(26) + M;
        Ui.Brand(p, M, y, P(20), S, Color.FromArgb(110, 170, 255));
        y += P(20) + M;

        // по-широк, ако някой надпис не се събира (напр. на друг език)
        foreach (Control c in p.Controls)
            if (c.AutoSize && c.Right + M > W) W = c.Right + M;
        close.Left = W - M - close.Width;

        p.ClientSize = new Size(W, y);

        // позиция: до курсора (т.е. до иконата в трея), но вътре в екрана
        Point cur = Cursor.Position;
        Rectangle wa = Screen.FromPoint(cur).WorkingArea;
        int x = Math.Max(wa.Left + P(8), Math.Min(cur.X - W / 2, wa.Right - W - P(8)));
        int top = cur.Y - y - P(12);
        if (top < wa.Top + P(8)) top = cur.Y + P(12);
        top = Math.Max(wa.Top + P(8), Math.Min(top, wa.Bottom - y - P(8)));
        p.Location = new Point(x, top);

        // затваряне: щракване извън таблото, Esc, ✕ или загуба на фокуса
        System.Windows.Forms.Timer outside = new System.Windows.Forms.Timer();
        outside.Interval = 100;
        DateTime opened = DateTime.Now;
        outside.Tick += delegate
        {
            if (p.IsDisposed) { outside.Stop(); return; }
            if ((DateTime.Now - opened).TotalMilliseconds < 400) return;
            if (Control.MouseButtons == MouseButtons.None) return;
            IntPtr o2 = EnterDpi(DPI_AWARENESS_CONTEXT_SYSTEM_AWARE);
            bool inside;
            try { inside = p.Bounds.Contains(Cursor.Position); }
            finally { LeaveDpi(o2); }
            if (!inside) p.Close();
        };
        p.Deactivate += delegate { p.Close(); };
        p.FormClosed += delegate { outside.Stop(); outside.Dispose(); panelClosedAt = DateTime.Now; panel = null; };
        p.KeyPreview = true;
        p.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) p.Close(); };

        panel = p;
        p.Show();
        p.Activate();
        SetForegroundWindow(p.Handle);
        outside.Start();
    }

    static Button PanelButton(string text, Color back)
    {
        Button b = new Button();
        b.Text = text;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.BackColor = back;
        b.ForeColor = Color.White;
        b.Cursor = Cursors.Hand;
        return b;
    }

    static int Separator(Form p, int y, int w, int m, float s)
    {
        Label line = new Label();
        line.BackColor = Color.FromArgb(70, 70, 70);
        line.Bounds = new Rectangle(m, y + (int)Math.Round(4 * s), w - 2 * m, Math.Max(1, (int)Math.Round(s)));
        p.Controls.Add(line);
        return y + (int)Math.Round(14 * s);
    }

    void ToggleKeypad()
    {
        if (Visible) HideKeypad(); else ShowKeypad();
    }

    void ShowKeypad()
    {
        if (!Visible) Show();
        if (cfg.TopMost)
        {
            TopMost = false;
            TopMost = true;
        }
    }

    void HideKeypad()
    {
        RememberBounds();
        Hide();
    }

    void ExitApp()
    {
        exiting = true;
        OnKeypad(delegate
        {
            RememberBounds();
            cfg.Save();
            Predictor.Save();
            tray.Visible = false;
            tray.Dispose();
            KeyLayouts.UnloadAll();
            if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.Close();
            if (customForm != null && !customForm.IsDisposed) customForm.Close();
            if (helpForm != null && !helpForm.IsDisposed) helpForm.Close();
            Close();
        });
    }

    void OnFormClosing(object sender, FormClosingEventArgs e)
    {
        if (!exiting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            HideKeypad();
            if (!cfg.TipShown)
            {
                tray.ShowBalloonTip(4000, L.T("tipTitle"), L.T("tipText"), ToolTipIcon.Info);
                cfg.TipShown = true;
                cfg.Save();
            }
            return;
        }
        RememberBounds();
        cfg.Save();
        Predictor.Save();
        if (tray != null) tray.Visible = false;
    }
}

// ======================= Прозорец с настройките =======================
class SettingsForm : Form
{
    readonly NumPadForm owner;
    TrackBar size, opacity;
    Label sizeVal, opacityVal;
    bool loading;

    readonly float S;   // DPI мащаб: подредбата е в логически пиксели и се умножава по него

    int P(int v) { return (int)Math.Round(v * S); }

    public SettingsForm(NumPadForm o, float scale)
    {
        owner = o;
        S = scale <= 0 ? 1f : scale;
        Text = L.T("setTitle");
        Icon = App.LoadIcon(new Size(32, 32));
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        TopMost = true;
        StartPosition = FormStartPosition.CenterScreen;
        Font = App.UiFont(9f, S);
        AutoScaleMode = AutoScaleMode.None;
        Build();
    }

    void Build()
    {
        loading = true;
        Controls.Clear();
        Text = L.T("setTitle");
        const int M = 14;
        // колоните се разширяват, ако някой надпис не се събира на избрания език
        Func<string, int> tw = delegate (string t) { return (int)Math.Ceiling(Ui.TextWidth(t, Font) / S); };
        int W = 340, side = 150, klSide = 162;
        foreach (string k in new[] { "setTop", "autostart", "setAutoShow", "setPredict", "setShowCustom" }) W = Math.Max(W, tw(L.T(k)) + 24 + 2 * M);
        foreach (string k in new[] { "setLearn", "setRude" }) W = Math.Max(W, tw(L.T(k)) + 42 + 2 * M);
        foreach (string t in new[] { L.T("customMenu"), L.T("upCheck") + "  (" + App.Version + ")", L.T("upLatest") + " (" + App.Version + ")",
                                     string.Format(L.T("upFound"), App.Version), string.Format(L.T("upManual"), App.Version), L.T("upFail") })
            W = Math.Max(W, tw(t) + 16 + 2 * M);
        foreach (string k in new[] { "setTheme", "setLang" }) side = Math.Max(side, tw(L.T(k)) + 6);
        klSide = Math.Max(klSide, tw(L.T("setKeyLayout")) + 6);
        W = Math.Max(W, Math.Max(side, klSide) + 150 + 2 * M);
        foreach (string n in LayoutChoice.AllNames()) W = Math.Max(W, tw(L.T("klWindows") + ": " + n) + 26 + 2 * M);
        int R = W;   // начало на дясната колона
        int y = M;
        Settings cfg = owner.Config;

        AddLabel(L.T("setLayout"), M, y);
        y += 20;
        ComboBox layouts = new ComboBox();
        layouts.DropDownStyle = ComboBoxStyle.DropDownList;
        layouts.Bounds = new Rectangle(M, y, W - 2 * M, 24);
        foreach (string id in Keyboards.Order) layouts.Items.Add(L.T("lay." + id));
        layouts.SelectedIndex = Math.Max(0, Array.IndexOf(Keyboards.Order, owner.LayoutId));
        layouts.SelectedIndexChanged += delegate
        {
            if (loading) return;
            owner.UiSetKeyboard(Keyboards.Order[layouts.SelectedIndex]);
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
            t.Interval = 150;
            t.Tick += delegate { t.Stop(); t.Dispose(); ShowScale(owner.CurrentScale); };
            t.Start();
        };
        Controls.Add(layouts);
        y += 36;

        AddLabel(L.T("setSize"), M, y);
        sizeVal = AddLabel("", W - M - 50, y);
        sizeVal.TextAlign = ContentAlignment.TopRight;
        sizeVal.AutoSize = false; sizeVal.Width = 50;
        y += 18;
        size = new TrackBar();
        size.Minimum = 50; size.Maximum = 200; size.SmallChange = 5; size.LargeChange = 10; size.TickFrequency = 25;
        size.Bounds = new Rectangle(M - 4, y, W - 2 * M + 8, 40);
        size.Value = Math.Max(50, Math.Min(200, owner.CurrentScale));
        sizeVal.Text = size.Value + " %";
        size.ValueChanged += delegate
        {
            sizeVal.Text = size.Value + " %";
            if (!loading) owner.UiSetScale(size.Value);
        };
        Controls.Add(size);
        y += 44;

        AddLabel(L.T("setOpacity"), M, y);
        opacityVal = AddLabel("", W - M - 50, y);
        opacityVal.TextAlign = ContentAlignment.TopRight;
        opacityVal.AutoSize = false; opacityVal.Width = 50;
        y += 18;
        opacity = new TrackBar();
        opacity.Minimum = 50; opacity.Maximum = 100; opacity.SmallChange = 5; opacity.LargeChange = 10; opacity.TickFrequency = 10;
        opacity.Bounds = new Rectangle(M - 4, y, W - 2 * M + 8, 40);
        opacity.Value = cfg.Opacity;
        opacityVal.Text = opacity.Value + " %";
        opacity.ValueChanged += delegate
        {
            opacityVal.Text = opacity.Value + " %";
            if (!loading) owner.UiSetOpacity(opacity.Value);
        };
        Controls.Add(opacity);
        y += 46;

        CheckBox top = new CheckBox();
        top.Text = L.T("setTop");
        top.AutoSize = true;
        top.Location = new Point(M, y);
        top.Checked = cfg.TopMost;
        top.CheckedChanged += delegate { if (!loading) owner.UiSetTopMost(top.Checked); };
        Controls.Add(top);
        y += 26;

        CheckBox auto = new CheckBox();
        auto.Text = L.T("autostart");
        auto.AutoSize = true;
        auto.Location = new Point(M, y);
        auto.Checked = App.IsAutoStart();
        auto.CheckedChanged += delegate { if (!loading) App.SetAutoStart(auto.Checked); };
        Controls.Add(auto);
        y += 26;

        CheckBox autoShow = new CheckBox();
        autoShow.Text = L.T("setAutoShow");
        autoShow.AutoSize = true;
        autoShow.Location = new Point(M, y);
        autoShow.Checked = cfg.AutoShow;
        autoShow.CheckedChanged += delegate { if (!loading) owner.UiSetAutoShow(autoShow.Checked); };
        Controls.Add(autoShow);
        y += 32;

        AddLabel(L.T("setTheme"), M, y + 3);
        ComboBox themes = new ComboBox();
        themes.DropDownStyle = ComboBoxStyle.DropDownList;
        foreach (string id in Theme.Ids) themes.Items.Add(L.T("th." + id));
        themes.SelectedIndex = Math.Max(0, Array.IndexOf(Theme.Ids, cfg.Theme));
        themes.Bounds = new Rectangle(M + side, y, W - 2 * M - side, 24);
        themes.SelectedIndexChanged += delegate { if (!loading) owner.UiSetTheme(Theme.Ids[themes.SelectedIndex]); };
        Controls.Add(themes);
        y += 34;

        int leftY = y;
        y = M;

        // дясна колона: езици и предвиждане
        AddLabel(L.T("setLangs"), R + M, y);
        y += 22;
        CheckedListBox langs = new CheckedListBox();
        langs.CheckOnClick = true;
        langs.IntegralHeight = false;
        langs.Bounds = new Rectangle(R + M, y, W - 2 * M, 186);
        ComboBox klLang = new ComboBox(), klName = new ComboBox();
        MethodInvoker fillLangs = null;
        List<LangDef> order = new List<LangDef>(Langs.All);
        order.Sort(delegate (LangDef a, LangDef b)
        {
            int ca = cfg.Langs.Contains(a.Id) ? 0 : 1, cb = cfg.Langs.Contains(b.Id) ? 0 : 1;   // избраните са отгоре
            return ca != cb ? ca - cb : string.Compare(Langs.Name(a), Langs.Name(b), StringComparison.CurrentCulture);
        });
        foreach (LangDef d in order)
        {
            string name = Langs.Name(d);
            langs.Items.Add(name == d.Native ? name : name + "  –  " + d.Native, cfg.Langs.Contains(d.Id));
        }
        langs.ItemCheck += delegate (object s, ItemCheckEventArgs e)
        {
            if (loading) return;
            List<string> now = new List<string>(cfg.Langs);
            string id = order[e.Index].Id;
            if (e.NewValue == CheckState.Checked) { if (!now.Contains(id)) now.Add(id); }
            else if (now.Count > 1) now.Remove(id);
            else { e.NewValue = CheckState.Checked; return; }   // поне един език остава
            owner.UiSetLangs(now);
            BeginInvoke((MethodInvoker)fillLangs);
        };
        Controls.Add(langs);
        y += 198;

        // подредба на клавишите: език (от отметнатите, които имат повече от една) и подредбата му
        AddLabel(L.T("setKeyLayout"), R + M, y + 3);
        klLang.DropDownStyle = ComboBoxStyle.DropDownList;
        klLang.Bounds = new Rectangle(R + M + klSide, y, W - 2 * M - klSide, 24);
        Controls.Add(klLang);
        y += 28;
        klName.DropDownStyle = ComboBoxStyle.DropDownList;
        klName.Bounds = new Rectangle(R + M, y, W - 2 * M, 24);
        Controls.Add(klName);
        y += 36;
        List<string> klIds = new List<string>(), klids = new List<string>();
        bool filling = false;
        MethodInvoker fillNames = delegate
        {
            filling = true;
            klName.Items.Clear(); klids.Clear();
            if (klLang.SelectedIndex >= 0)
            {
                string id = klIds[klLang.SelectedIndex], now;
                klids.Add(null);
                klName.Items.Add(L.T("klWindows") + ": " + LayoutChoice.Name(KeyLayouts.WindowsKlid(id)));
                foreach (string k in LayoutChoice.For(id)) { klids.Add(k); klName.Items.Add(LayoutChoice.Name(k)); }
                klName.SelectedIndex = cfg.KeyLayoutFor.TryGetValue(id, out now) ? Math.Max(0, klids.IndexOf(now)) : 0;
            }
            klLang.Enabled = klName.Enabled = klids.Count > 0;
            filling = false;
        };
        fillLangs = delegate
        {
            if (klLang.IsDisposed) return;
            string was = klLang.SelectedIndex >= 0 ? klIds[klLang.SelectedIndex] : cfg.QwertyLang;
            filling = true;
            klLang.Items.Clear(); klIds.Clear();
            foreach (string id in cfg.Langs)
                if (LayoutChoice.For(id).Count > 0) { klIds.Add(id); klLang.Items.Add(Langs.Name(Langs.Get(id))); }
            if (klIds.Count > 0) klLang.SelectedIndex = Math.Max(0, klIds.IndexOf(was));
            fillNames();
        };
        klLang.SelectedIndexChanged += delegate { if (!filling) fillNames(); };
        klName.SelectedIndexChanged += delegate { if (!filling && klName.SelectedIndex >= 0) owner.UiSetKeyLayout(klIds[klLang.SelectedIndex], klids[klName.SelectedIndex]); };
        fillLangs();

        // предвиждане на текст (2.4.0)
        CheckBox learn = new CheckBox();
        Button forget = new Button();
        CheckBox rude = new CheckBox();
        CheckBox pred = new CheckBox();
        pred.Text = L.T("setPredict");
        pred.AutoSize = true;
        pred.Location = new Point(R + M, y);
        pred.Checked = cfg.Predict;
        pred.CheckedChanged += delegate
        {
            learn.Enabled = pred.Checked;
            rude.Enabled = pred.Checked;
            if (!loading) owner.UiSetPredict(pred.Checked);
        };
        Controls.Add(pred);
        y += 24;

        learn.Text = L.T("setLearn");
        learn.AutoSize = true;
        learn.Location = new Point(R + M + 18, y);
        learn.Checked = cfg.Learn;
        learn.Enabled = cfg.Predict;
        learn.CheckedChanged += delegate { if (!loading) owner.UiSetLearn(learn.Checked); };
        Controls.Add(learn);
        y += 26;

        rude.Text = L.T("setRude");
        rude.AutoSize = true;
        rude.Location = new Point(R + M + 18, y);
        rude.Checked = cfg.Rude;
        rude.Enabled = cfg.Predict;
        rude.CheckedChanged += delegate { if (!loading) owner.UiSetRude(rude.Checked); };
        Controls.Add(rude);
        y += 28;

        forget.Text = L.T("setForget");
        forget.Bounds = new Rectangle(R + M + 18, y, Math.Max(200, tw(forget.Text) + 20), 26);
        forget.Click += delegate
        {
            if (MessageBox.Show(this, L.T("setForgetAsk"), "NumPad", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            owner.UiForget();
            MessageBox.Show(this, L.T("setForgetDone"), "NumPad", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };
        Controls.Add(forget);
        y += 34;

        // източници и лицензи на речниците (CC BY-SA 4.0 и CC BY 4.0 изискват посочване на източника)
        string[][] parts = {
            new[] { "FrequencyWords", "https://github.com/hermitdave/FrequencyWords" },
            new[] { "CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/" },
            new[] { "Leipzig Corpora Collection", "https://wortschatz.uni-leipzig.de/en/download" },
            new[] { "CC BY 4.0", "https://creativecommons.org/licenses/by/4.0/" } };
        string srcText = string.Format(L.T("setDictSrc"), parts[0][0], parts[1][0], parts[2][0], parts[3][0]);
        LinkLabel dictSrc = new LinkLabel();
        dictSrc.Text = srcText;
        dictSrc.AutoSize = false;
        int srcH = 48;
        using (Graphics g = CreateGraphics())
            srcH = Math.Max(srcH, (int)Math.Ceiling(g.MeasureString(srcText, Font, P(W - 2 * M) - 8).Height / S) + 2);
        dictSrc.Bounds = new Rectangle(R + M, y, W - 2 * M, srcH);
        dictSrc.ForeColor = SystemColors.GrayText;
        dictSrc.Links.Clear();
        int from = 0;
        foreach (string[] part in parts)
        {
            int at = srcText.IndexOf(part[0], from, StringComparison.Ordinal);
            if (at < 0) continue;
            dictSrc.Links.Add(at, part[0].Length, part[1]);
            from = at + part[0].Length;
        }
        dictSrc.LinkClicked += delegate (object s, LinkLabelLinkClickedEventArgs e) { App.OpenUrl((string)e.Link.LinkData); };
        Controls.Add(dictSrc);
        int rightY = y + srcH + 8;
        y = leftY;

        AddLabel(L.T("setLang"), M, y + 3);
        ComboBox lang = UiLangs.Combo(cfg.Lang, delegate (string code)
        {
            if (loading) return;
            owner.UiSetLanguage(code);
            BeginInvoke((MethodInvoker)Build);
        });
        lang.Bounds = new Rectangle(M + side, y, W - 2 * M - side, 24);
        Controls.Add(lang);
        y += 40;

        Button custom = new Button();
        custom.Text = L.T("customMenu");
        custom.Bounds = new Rectangle(M, y, W - 2 * M, 28);
        custom.Click += delegate { owner.OpenCustom(); };
        Controls.Add(custom);
        y += 34;

        CheckBox showCustom = new CheckBox();
        showCustom.Text = L.T("setShowCustom");
        showCustom.AutoSize = true;
        showCustom.Location = new Point(M, y);
        showCustom.Checked = cfg.ShowCustom;
        showCustom.CheckedChanged += delegate { if (!loading) owner.UiSetShowCustom(showCustom.Checked); };
        Controls.Add(showCustom);
        y += 32;

        y = Math.Max(y, rightY) + 4;
        Button check = new Button();
        check.Text = L.T("upCheck") + "  (" + App.Version + ")";
        check.Bounds = new Rectangle(M, y, W - 2 * M, 28);
        check.Click += delegate { CheckForUpdate(check); };
        Controls.Add(check);

        Button reset = new Button();
        reset.Text = L.T("setReset");
        reset.Bounds = new Rectangle(R + M, y, W - 2 * M, 28);
        reset.Click += delegate
        {
            if (MessageBox.Show(this, L.T("setResetAsk"), "NumPad", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            owner.UiResetDefaults();
            BeginInvoke((MethodInvoker)delegate
            {
                System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                t.Interval = 200;
                t.Tick += delegate { t.Stop(); t.Dispose(); Build(); };
                t.Start();
            });
        };
        Controls.Add(reset);

        y += 38;

        int cw = Math.Max(90, tw(L.T("setClose")) + 20), hw = Math.Max(90, tw(L.T("help")) + 20);
        Button close = new Button();
        close.Text = L.T("setClose");
        close.Bounds = new Rectangle(R + W - M - cw, y, cw, 28);
        close.Click += delegate { Close(); };
        Controls.Add(close);
        Button help = new Button();
        help.Text = L.T("help");
        help.Bounds = new Rectangle(close.Left - 8 - hw, y, hw, 28);
        help.Click += delegate { owner.OpenHelp(); };
        Controls.Add(help);
        CancelButton = close;
        y += 28 + M;

        // от логически към реални пиксели
        foreach (Control c in Controls)
        {
            bool autoText = c.AutoSize && (c is Label || c is CheckBox);
            Rectangle r = c.Bounds;
            c.Location = new Point(P(r.X), P(r.Y));
            if (!autoText) c.Size = new Size(P(r.Width), P(r.Height));
        }
        Ui.Brand(this, P(M), P(y - 28 - M + 2), P(24), S, Color.Empty);
        ClientSize = new Size(P(R + W), P(y));
        loading = false;
    }

    static IDisposable checkSignal;   // казва на системната задача да провери сега, а не след 20 часа

    void CheckForUpdate(Button b)
    {
        b.Enabled = false;
        b.Text = L.T("upLooking");
        ThreadPool.QueueUserWorkItem(delegate
        {
            string text;
            try
            {
                UpdateEntry e = Updater.Look();
                if (e == null) text = L.T("upLatest") + " (" + App.Version + ")";
                else
                {
                    if (checkSignal == null) checkSignal = Signals.Raise(Signals.CheckNow);
                    text = string.Format(L.T(Updater.RunTask() ? "upFound" : "upManual"), e.Version);
                    Thread.Sleep(15000);   // задачата чете знака още в началото
                    if (checkSignal != null) { checkSignal.Dispose(); checkSignal = null; }
                }
            }
            catch { text = L.T("upFail"); }
            try { BeginInvoke((MethodInvoker)delegate { if (!b.IsDisposed) { b.Text = text; b.Enabled = true; } }); } catch { }
        });
    }

    Label AddLabel(string text, int x, int y)
    {
        Label l = new Label();
        l.Text = text;
        l.AutoSize = true;
        l.Location = new Point(x, y);
        Controls.Add(l);
        return l;
    }

    public void ShowScale(int pct)
    {
        if (size == null || IsDisposed) return;
        loading = true;
        size.Value = Math.Max(50, Math.Min(200, pct));
        sizeVal.Text = size.Value + " %";
        loading = false;
    }
}

// ======================= Бутони по избор: имена на клавиши =======================
static class KeyNames
{
    public static string Combo(int vk, int mods)
    {
        if (vk <= 0) return "";
        StringBuilder sb = new StringBuilder();
        if ((mods & Mods.Ctrl) != 0) sb.Append("Ctrl+");
        if ((mods & Mods.Shift) != 0) sb.Append("Shift+");
        if ((mods & Mods.Alt) != 0) sb.Append("Alt+");
        if ((mods & Mods.Win) != 0) sb.Append("Win+");
        sb.Append(Key(vk));
        return sb.ToString();
    }

    public static string Key(int vk)
    {
        switch (vk)
        {
            case 0x08: return "Backspace";
            case 0x09: return "Tab";
            case 0x0C: return "Clear";
            case 0x0D: return "Enter";
            case 0x13: return "Pause";
            case 0x14: return "Caps Lock";
            case 0x1B: return "Esc";
            case 0x20: return L.T("k.space");
            case 0x21: return "PgUp";
            case 0x22: return "PgDn";
            case 0x23: return "End";
            case 0x24: return "Home";
            case 0x25: return "←";
            case 0x26: return "↑";
            case 0x27: return "→";
            case 0x28: return "↓";
            case 0x2C: return "PrtSc";
            case 0x2D: return "Insert";
            case 0x2E: return "Delete";
            case 0x5B: case 0x5C: return "Win";
            case 0x5D: return "Menu";
            case 0x6A: return "Num *";
            case 0x6B: return "Num +";
            case 0x6C: return "Num Enter";
            case 0x6D: return "Num -";
            case 0x6E: return "Num .";
            case 0x6F: return "Num /";
            case 0x90: return "Num Lock";
            case 0x91: return "Scroll Lock";
        }
        if ((vk >= 0x30 && vk <= 0x39) || (vk >= 0x41 && vk <= 0x5A)) return ((char)vk).ToString();
        if (vk >= 0x60 && vk <= 0x69) return "Num " + (vk - 0x60);
        if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
        char c = KeyLayouts.UsChar((ushort)vk);
        if (c > ' ') return c.ToString();
        return ((Keys)vk).ToString();
    }

    // готов списък (за избор с мишката, напр. на таблет без клавиатура)
    public static readonly int[][] PickList =
    {
        new int[] { VK.TAB, 0 }, new int[] { VK.TAB, Mods.Shift }, new int[] { VK.RETURN, 0 }, new int[] { VK.ESCAPE, 0 },
        new int[] { VK.BACK, 0 }, new int[] { VK.DELETE, 0 }, new int[] { VK.INSERT, 0 }, new int[] { VK.SPACE, 0 },
        new int[] { VK.HOME, 0 }, new int[] { VK.END, 0 }, new int[] { VK.PRIOR, 0 }, new int[] { VK.NEXT, 0 },
        new int[] { VK.LEFT, 0 }, new int[] { VK.RIGHT, 0 }, new int[] { VK.UP, 0 }, new int[] { VK.DOWN, 0 },
        new int[] { VK.F1, 0 }, new int[] { VK.F1 + 1, 0 }, new int[] { VK.F1 + 2, 0 }, new int[] { VK.F1 + 3, 0 },
        new int[] { VK.F1 + 4, 0 }, new int[] { VK.F1 + 5, 0 }, new int[] { VK.F1 + 6, 0 }, new int[] { VK.F1 + 7, 0 },
        new int[] { VK.F1 + 8, 0 }, new int[] { VK.F1 + 9, 0 }, new int[] { VK.F1 + 10, 0 }, new int[] { VK.F1 + 11, 0 },
        new int[] { VK.ADD, 0 }, new int[] { VK.SUBTRACT, 0 }, new int[] { VK.MULTIPLY, 0 }, new int[] { VK.DIVIDE, 0 }, new int[] { 0x6E, 0 },
        new int[] { 'C', Mods.Ctrl }, new int[] { 'V', Mods.Ctrl }, new int[] { 'X', Mods.Ctrl }, new int[] { 'Z', Mods.Ctrl },
        new int[] { 'Y', Mods.Ctrl }, new int[] { 'A', Mods.Ctrl }, new int[] { 'S', Mods.Ctrl }, new int[] { 'F', Mods.Ctrl },
        new int[] { 'P', Mods.Ctrl }, new int[] { VK.HOME, Mods.Ctrl }, new int[] { VK.END, Mods.Ctrl },
        new int[] { VK.RETURN, Mods.Alt }, new int[] { VK.F1 + 3, Mods.Alt },
    };
}

// поле, което записва натиснатия клавиш/комбинация вместо да въвежда текст
class KeyCaptureBox : TextBox
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

    public int Vk, Mods_;
    public event EventHandler KeyChanged;
    string cue = "";

    public KeyCaptureBox()
    {
        ReadOnly = true;
        BackColor = SystemColors.Window;
        ShortcutsEnabled = false;
    }

    public string Cue { set { cue = value ?? ""; ApplyCue(); } }

    void ApplyCue()
    {
        if (IsHandleCreated) SendMessage(Handle, 0x1501 /* EM_SETCUEBANNER */, (IntPtr)1, cue);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyCue();
    }

    public void SetKey(int vk, int mods)
    {
        Vk = vk; Mods_ = mods;
        Text = KeyNames.Combo(vk, mods);
        if (KeyChanged != null) KeyChanged(this, EventArgs.Empty);
    }

    protected override bool IsInputKey(Keys keyData) { return true; }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        const int WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
        if (msg.Msg != WM_KEYDOWN && msg.Msg != WM_SYSKEYDOWN) return base.ProcessCmdKey(ref msg, keyData);
        Keys code = keyData & Keys.KeyCode;
        if (code == Keys.ShiftKey || code == Keys.ControlKey || code == Keys.Menu ||
            code == Keys.LShiftKey || code == Keys.RShiftKey || code == Keys.LControlKey ||
            code == Keys.RControlKey || code == Keys.LMenu || code == Keys.RMenu ||
            code == Keys.LWin || code == Keys.RWin || code == Keys.None)
            return true;   // само модификатор - чакаме истинския клавиш
        int mods = 0;
        if ((keyData & Keys.Control) != 0) mods |= Mods.Ctrl;
        if ((keyData & Keys.Shift) != 0) mods |= Mods.Shift;
        if ((keyData & Keys.Alt) != 0) mods |= Mods.Alt;
        if (KeyLayouts.GetKeyState(VK.LWIN) < 0 || KeyLayouts.GetKeyState(0x5C) < 0) mods |= Mods.Win;
        SetKey((int)code, mods);
        return true;   // нищо не стига до прозореца (Alt+F4, Esc, Tab и т.н. само се записват)
    }
}

// ======================= Прозорец "Бутони по избор" =======================
class CustomForm : Form
{
    class Row
    {
        public int Index;
        public CheckBox Active;
        public TextBox Label;
        public ComboBox Type;
        public KeyCaptureBox Key;
        public Button Pick;
        public TextBox Text;
        public Button Save, Clear;
        public System.Windows.Forms.Label Hint;
        public bool Dirty;
    }

    readonly NumPadForm owner;
    readonly float S;
    readonly List<Row> rows = new List<Row>();
    readonly ToolTip tips = new ToolTip();
    Font boldFont;
    bool loading;

    int P(int v) { return (int)Math.Round(v * S); }
    Settings Cfg { get { return owner.Config; } }

    public CustomForm(NumPadForm o, float scale)
    {
        owner = o;
        S = scale <= 0 ? 1f : scale;
        Text = L.T("cTitle");
        Icon = App.LoadIcon(new Size(32, 32));
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        TopMost = true;
        StartPosition = FormStartPosition.CenterScreen;
        Font = App.UiFont(9f, S);
        AutoScaleMode = AutoScaleMode.None;
        Build();
        FormClosing += OnClosingAsk;
    }

    // колони (логически пиксели)
    const int M = 14, W = 828;
    const int XNum = M, XAct = 32, XLabel = 120, XType = 256, XVal = 346, WVal = 280, WPick = 24,
              XSave = 634, XClear = 726, WBtn = 88, RowPitch = 48;

    void Build()
    {
        loading = true;
        int y = M;

        System.Windows.Forms.Label intro = AddLabel(L.T("cIntro"), M, y, false);
        intro.Font = App.UiFont(9.5f, S, FontStyle.Bold);
        y += 28;

        AddLabel(L.T("cLabel"), XLabel, y, true);
        AddLabel(L.T("cType"), XType, y, true);
        AddLabel(L.T("cAction"), XVal, y, true);
        y += 20;

        for (int i = 0; i < App.CustomCount; i++)
        {
            rows.Add(BuildRow(i, y));
            y += RowPitch;
        }

        System.Windows.Forms.Label hint = new System.Windows.Forms.Label();
        hint.Text = L.T("cHint");
        hint.ForeColor = SystemColors.GrayText;
        hint.AutoSize = false;
        hint.UseMnemonic = false;
        int hintH = Math.Max(36, (int)Math.Ceiling(Ui.TextHeight(hint.Text, Font, P(W - 2 * M) - 6) / S) + 2);
        hint.Bounds = new Rectangle(M, y, W - 2 * M, hintH);
        Controls.Add(hint);
        y += hintH + 8;

        Button export = new Button();
        export.Text = L.T("cExport");
        int ew = Math.Max(170, (int)Math.Ceiling(Math.Max(Ui.TextWidth(L.T("cExport"), Font), Ui.TextWidth(L.T("cImport"), Font)) / S) + 20);
        export.Bounds = new Rectangle(M, y, ew, 28);
        export.Click += delegate { ExportButtons(); };
        tips.SetToolTip(export, L.T("cExportTip"));
        Controls.Add(export);

        Button import = new Button();
        import.Text = L.T("cImport");
        import.Bounds = new Rectangle(M + ew + 10, y, ew, 28);
        import.Click += delegate { ImportButtons(); };
        tips.SetToolTip(import, L.T("cImportTip"));
        Controls.Add(import);

        Button close = new Button();
        close.Text = L.T("setClose");
        close.Bounds = new Rectangle(W - M - 100, y, 100, 28);
        close.Click += delegate { Close(); };
        Controls.Add(close);
        CancelButton = close;
        y += 28 + M;

        // от логически към реални пиксели
        foreach (Control c in Controls)
        {
            bool autoText = c.AutoSize && (c is System.Windows.Forms.Label || c is CheckBox);
            Rectangle r = c.Bounds;
            c.Location = new Point(P(r.X), P(r.Y));
            if (!autoText) c.Size = new Size(P(r.Width), P(r.Height));
        }
        ClientSize = new Size(P(W), P(y));
        loading = false;
        foreach (Row r in rows) LoadRow(r);
    }

    Row BuildRow(int i, int y)
    {
        Row r = new Row();
        r.Index = i;

        System.Windows.Forms.Label num = AddLabel((i + 1) + ".", XNum, y + 4, false);
        num.Font = App.UiFont(9f, S, FontStyle.Bold);

        r.Active = new CheckBox();
        r.Active.Text = L.T("cActive");
        r.Active.AutoSize = true;
        r.Active.Location = new Point(XAct, y + 3);
        Controls.Add(r.Active);

        r.Label = new TextBox();
        r.Label.MaxLength = App.CustomLabelMax;
        r.Label.Bounds = new Rectangle(XLabel, y, 130, 24);
        Controls.Add(r.Label);

        r.Type = new ComboBox();
        r.Type.DropDownStyle = ComboBoxStyle.DropDownList;
        r.Type.Items.Add(L.T("cText"));   // 0 = текст (основният вид)
        r.Type.Items.Add(L.T("cKey"));    // 1 = клавиш
        r.Type.SelectedIndex = 0;
        r.Type.Bounds = new Rectangle(XType, y, 84, 24);
        Controls.Add(r.Type);

        r.Key = new KeyCaptureBox();
        r.Key.Bounds = new Rectangle(XVal, y, WVal - WPick - 2, 24);
        r.Key.Cue = L.T("cPress");
        Controls.Add(r.Key);

        // бутон "▾" -> меню с готови клавиши (строи се при щракване: падащ списък с
        // 46 елемента на ред правеше прозореца да се отваря >10 секунди)
        r.Pick = new Button();
        r.Pick.Text = "▾";
        r.Pick.Bounds = new Rectangle(XVal + WVal - WPick, y, WPick, 24);
        tips.SetToolTip(r.Pick, L.T("cPick"));
        Controls.Add(r.Pick);

        r.Text = new TextBox();
        r.Text.MaxLength = 500;
        r.Text.Bounds = new Rectangle(XVal, y, WVal, 24);
        Controls.Add(r.Text);
        SetCue(r.Text, L.T("cTextCue"));

        r.Save = new Button();
        r.Save.Text = L.T("cSave");
        r.Save.Bounds = new Rectangle(XSave, y - 1, WBtn, 26);
        Controls.Add(r.Save);

        r.Clear = new Button();
        r.Clear.Text = L.T("cClear");
        r.Clear.Bounds = new Rectangle(XClear, y - 1, WBtn, 26);
        Controls.Add(r.Clear);

        r.Hint = new System.Windows.Forms.Label();
        r.Hint.ForeColor = SystemColors.GrayText;
        r.Hint.Font = App.UiFont(8f, S);
        r.Hint.AutoSize = false;
        r.Hint.Bounds = new Rectangle(XAct, y + 26, XSave - XAct, 16);
        Controls.Add(r.Hint);

        EventHandler changed = delegate { if (!loading) UpdateRow(r); };
        r.Active.CheckedChanged += delegate
        {
            if (loading) return;
            UpdateRow(r);
            if (r.Active.Enabled) SaveRow(r);   // отметката действа веднага, без "Запази"
        };
        r.Label.TextChanged += changed;
        r.Type.SelectedIndexChanged += changed;
        r.Key.KeyChanged += changed;
        r.Text.TextChanged += changed;
        r.Pick.Click += delegate { ShowPickMenu(r); };
        r.Save.Click += delegate { SaveRow(r); };
        r.Clear.Click += delegate { ClearRow(r); };
        return r;
    }

    void ShowPickMenu(Row r)
    {
        ContextMenuStrip m = new ContextMenuStrip();
        string[] groups = { L.T("pkKeys"), "F1 – F12", L.T("pkNum"), L.T("pkCombo") };
        int[] starts = { 0, 16, 28, 33, KeyNames.PickList.Length };
        for (int g = 0; g < groups.Length; g++)
        {
            ToolStripMenuItem grp = new ToolStripMenuItem(groups[g]);
            for (int i = starts[g]; i < starts[g + 1]; i++)
            {
                int vk = KeyNames.PickList[i][0], mods = KeyNames.PickList[i][1];
                ToolStripMenuItem it = new ToolStripMenuItem(KeyNames.Combo(vk, mods));
                it.Checked = r.Key.Vk == vk && r.Key.Mods_ == mods;
                it.Click += delegate { r.Key.SetKey(vk, mods); };
                grp.DropDownItems.Add(it);
            }
            m.Items.Add(grp);
        }
        m.Closed += delegate { BeginInvoke((MethodInvoker)delegate { m.Dispose(); }); };
        m.Show(Cursor.Position);
    }

    static void SetCue(TextBox t, string cue)
    {
        t.HandleCreated += delegate { SendCue(t.Handle, cue); };
        if (t.IsHandleCreated) SendCue(t.Handle, cue);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
    static void SendCue(IntPtr h, string cue) { SendMessage(h, 0x1501, (IntPtr)1, cue); }

    System.Windows.Forms.Label AddLabel(string text, int x, int y, bool gray)
    {
        System.Windows.Forms.Label l = new System.Windows.Forms.Label();
        l.Text = text;
        l.AutoSize = true;
        l.UseMnemonic = false;
        l.Location = new Point(x, y);
        if (gray) l.ForeColor = SystemColors.GrayText;
        Controls.Add(l);
        return l;
    }

    // ---------- състояние на ред ----------

    void LoadRow(Row r)
    {
        CustomButton c = Cfg.Custom[r.Index];
        loading = true;
        r.Label.Text = c.Label ?? "";
        r.Type.SelectedIndex = c.IsText() ? 0 : 1;
        r.Key.Vk = 0; r.Key.Mods_ = 0; r.Key.Text = "";
        if (!c.IsText() && c.Vk > 0) { r.Key.Vk = c.Vk; r.Key.Mods_ = c.Mods; r.Key.Text = KeyNames.Combo(c.Vk, c.Mods); }
        r.Text.Text = c.IsText() ? (c.Text ?? "") : "";
        r.Active.Checked = c.Active;
        loading = false;
        UpdateRow(r);
    }

    CustomButton FromRow(Row r)
    {
        CustomButton c = new CustomButton();
        c.Label = r.Label.Text.Trim();
        c.Type = r.Type.SelectedIndex == 0 ? "text" : "key";
        if (c.IsText()) c.Text = r.Text.Text;
        else { c.Vk = r.Key.Vk; c.Mods = r.Key.Mods_; }
        c.Active = r.Active.Checked && c.Complete();
        return c;
    }

    static bool Same(CustomButton a, CustomButton b)
    {
        if (a.Active != b.Active || (a.Label ?? "") != (b.Label ?? "") || a.IsText() != b.IsText()) return false;
        return a.IsText() ? (a.Text ?? "") == (b.Text ?? "") : a.Vk == b.Vk && a.Mods == b.Mods;
    }

    void UpdateRow(Row r)
    {
        bool isText = r.Type.SelectedIndex == 0;
        r.Key.Visible = !isText;
        r.Pick.Visible = !isText;
        r.Text.Visible = isText;

        bool hasLabel = r.Label.Text.Trim().Length > 0;
        bool hasAction = isText || r.Key.Vk > 0;
        bool complete = hasLabel && hasAction;
        if (!complete && r.Active.Checked)
        {
            bool l = loading; loading = true;
            r.Active.Checked = false;
            loading = l;
        }
        r.Active.Enabled = complete;
        r.Hint.Text = complete ? "" :
                      !hasLabel && !hasAction ? L.T("cNeedBoth") :
                      !hasLabel ? L.T("cNeedLabel") :
                      isText ? L.T("cNeedText") : L.T("cNeedKey");

        CustomButton saved = Cfg.Custom[r.Index];
        r.Dirty = !Same(FromRow(r), saved.Normalized());
        r.Save.Enabled = r.Dirty;
        if (boldFont == null) boldFont = new Font(Font, FontStyle.Bold);
        r.Save.Font = r.Dirty ? boldFont : Font;
        r.Clear.Enabled = r.Dirty || !saved.Empty();
    }

    void SaveRow(Row r)
    {
        Cfg.Custom[r.Index] = FromRow(r).Normalized();
        Cfg.Save();
        LoadRow(r);
        owner.UiCustomChanged();
    }

    void ClearRow(Row r)
    {
        Cfg.Custom[r.Index] = new CustomButton();
        Cfg.Save();
        LoadRow(r);
        owner.UiCustomChanged();
    }

    // ---------- запазване / зареждане на бутоните във файл ----------

    void ExportButtons()
    {
        using (SaveFileDialog d = new SaveFileDialog())
        {
            d.Filter = L.T("cFilter");
            d.FileName = "NumPad-buttons.json";
            d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (d.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                ButtonsFile f = new ButtonsFile();
                f.App = "NumPad";
                f.Version = App.Version;
                f.Custom = new List<CustomButton>();
                foreach (CustomButton c in Cfg.Custom) f.Custom.Add(c.Normalized());
                File.WriteAllText(d.FileName, new JavaScriptSerializer().Serialize(f), new UTF8Encoding(false));
                MessageBox.Show(this, string.Format(L.T("cExported"), d.FileName), L.T("cTitle"),
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.T("cFileFail") + "\n" + ex.Message, L.T("cTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    void ImportButtons()
    {
        using (OpenFileDialog d = new OpenFileDialog())
        {
            d.Filter = L.T("cFilter");
            d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (d.ShowDialog(this) != DialogResult.OK) return;
            ButtonsFile f;
            try { f = new JavaScriptSerializer().Deserialize<ButtonsFile>(File.ReadAllText(d.FileName, Encoding.UTF8)); }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.T("cFileFail") + "\n" + ex.Message, L.T("cTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (f == null || f.App != "NumPad" || f.Custom == null || f.Custom.Count == 0)
            {
                MessageBox.Show(this, L.T("cImportBad"), L.T("cTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show(this, L.T("cImportAsk"), L.T("cTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            Cfg.Custom = f.Custom;
            Cfg.NormalizeCustom();   // точно 8 бутона, непълните не са активни
            Cfg.Save();
            foreach (Row r in rows) LoadRow(r);
            owner.UiCustomChanged();
        }
    }

    void OnClosingAsk(object sender, FormClosingEventArgs e)
    {
        bool dirty = false;
        foreach (Row r in rows) if (r.Dirty) dirty = true;
        if (!dirty) return;
        DialogResult a = MessageBox.Show(this, L.T("cUnsaved"), L.T("cTitle"),
                                         MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (a == DialogResult.Cancel) { e.Cancel = true; return; }
        if (a == DialogResult.Yes)
        {
            foreach (Row r in rows) if (r.Dirty) Cfg.Custom[r.Index] = FromRow(r).Normalized();
            Cfg.Save();
            owner.UiCustomChanged();
        }
    }
}

// ======================= Старт =======================
static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        bool hidden = false, install = false, uninstall = false, portable = false;
        string layout = null, mode = null;
        bool openSettings = false, quiet = false;
        foreach (string a in args)
        {
            if (a.Equals("--tray", StringComparison.OrdinalIgnoreCase)) hidden = true;
            else if (a.Equals("--install", StringComparison.OrdinalIgnoreCase)) install = true;
            else if (a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase)) uninstall = true;
            else if (a.Equals("--update", StringComparison.OrdinalIgnoreCase)) mode = "update";
            else if (a.Equals("--install-machine", StringComparison.OrdinalIgnoreCase)) mode = "install";
            else if (a.Equals("--uninstall-machine", StringComparison.OrdinalIgnoreCase)) mode = "uninstall";
            else if (a.Equals("--quiet", StringComparison.OrdinalIgnoreCase)) quiet = true;
            else if (a.Equals("--portable", StringComparison.OrdinalIgnoreCase)) portable = true;
            else if (a.StartsWith("--layout=", StringComparison.OrdinalIgnoreCase)) layout = a.Substring(9);
            else if (a.Equals("--settings", StringComparison.OrdinalIgnoreCase)) openSettings = true;
        }
        // 2.4.2: при всяко стартиране се отваря Стандартната клавиатура (без --layout= в прекия път)
        if (layout == null) layout = "qwerty";

        // без прозорци: системната задача и частта с администраторски права
        if (mode == "update") { Updater.RunUpdate(); return 0; }
        if (mode == "install") return SystemInstall.Install(quiet);
        if (mode == "uninstall") return SystemInstall.Uninstall();

        L.Lang = App.DefaultLang;
        try { if (Directory.Exists(App.DataDir)) L.Lang = Settings.Load().Lang; } catch { }
        if (uninstall) return Installer.Uninstall(quiet);
        if (install) return Installer.Install(null, quiet);

        // Пуснат извън инсталационната папка -> предложи инсталиране / обновяване
        if (!portable && !hidden && !Installer.SamePath(Application.ExecutablePath, App.InstalledExe))
        {
            bool update = File.Exists(App.InstalledExe) || File.Exists(App.UserInstalledExe) || File.Exists(App.OldInstalledExe);
            bool known = Directory.Exists(App.DataDir);
            using (InstallForm ask = new InstallForm(update, Ui.ScreenScale()))
            {
                Application.Run(ask);
                if (ask.Choice == DialogResult.Cancel) return 0;
                string chosen = ask.LanguageChanged || !known ? L.Lang : null;   // избраният тук език става език на програмата
                if (ask.Choice == DialogResult.Yes) return Installer.Install(chosen, false);
                if (chosen != null) { Settings c = Settings.Load(); c.Lang = chosen; c.Save(); }
            }
        }

        bool restart;
        IDisposable running = Signals.Raise(Signals.Running);
        bool created;
        using (Mutex mutex = new Mutex(true, App.InstanceMutex, out created))
        {
            EventWaitHandle showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "NumPad_ozdravkov_show");
            if (!created)
            {
                if (!hidden) showEvent.Set();   // прекият път я показва; стартът с Windows - не
                return 0;
            }
            Settings s = Settings.Load();
            NumPadForm form = new NumPadForm(hidden, showEvent, s, layout);
            form.OpenSettingsOnStart = openSettings;
            form.WatchQuit(new EventWaitHandle(false, EventResetMode.AutoReset, App.QuitEvent));
            Application.Run(form);
            KeyLayouts.UnloadAll();   // и когато прозорецът е затворен отвън, не само от "Изход"
            restart = form.RestartForUpdate;
            mutex.ReleaseMutex();
        }
        if (restart) HandOver();
        if (running != null) running.Dispose();
        return 0;
    }

    // пуска новата версия и изчаква да се обади; ако не тръгне, чака обновяването да върне старата и пуска нея
    static void HandOver()
    {
        string v = App.DiskVersion();
        if (v == null || !StartHidden()) return;
        for (int i = 0; i < 60; i++)
        {
            Thread.Sleep(1000);
            if (Signals.IsRaised(Signals.Alive(v))) return;
        }
        for (int i = 0; i < 90; i++)
        {
            if (Signals.IsRaised(Signals.Alive(v))) return;
            if (App.DiskVersion() == App.Version) { StartHidden(); return; }
            Thread.Sleep(5000);
        }
    }

    static bool StartHidden()
    {
        try { Process.Start(App.InstalledExe, "--tray"); return true; }
        catch { return false; }
    }
}
